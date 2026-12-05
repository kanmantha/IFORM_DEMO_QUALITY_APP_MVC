using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using IFormQualityApp.Models.Salesforce;
using Microsoft.Extensions.Options;

namespace IFormQualityApp.Services.Salesforce;

/// <summary>
/// Thin, resilient wrapper over the Salesforce REST API. Handles bearer tokens,
/// automatic re-authentication on 401, paging, and error parsing.
/// Relative paths are resolved against the instance URL returned by OAuth.
/// </summary>
public class SalesforceClient
{
    private readonly HttpClient _http;
    private readonly SalesforceTokenProvider _tokenProvider;
    private readonly IOptionsMonitor<SalesforceOptions> _options;
    private readonly ILogger<SalesforceClient> _logger;

    public SalesforceClient(
        HttpClient http,
        SalesforceTokenProvider tokenProvider,
        IOptionsMonitor<SalesforceOptions> options,
        ILogger<SalesforceClient> logger)
    {
        _http = http;
        _tokenProvider = tokenProvider;
        _options = options;
        _logger = logger;
    }

    public SalesforceOptions Options => _options.CurrentValue;

    /// <summary>Runs a SOQL query and returns the first page of typed records.</summary>
    public async Task<SalesforceQueryResult<T>> QueryAsync<T>(string soql, CancellationToken cancellationToken = default)
    {
        var version = _options.CurrentValue.ApiVersion;
        var path = $"/services/data/{version}/query?q={Uri.EscapeDataString(soql)}";
        using var response = await SendAsync(HttpMethod.Get, path, null, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);

        var result = await response.Content.ReadFromJsonAsync<SalesforceQueryResult<T>>(cancellationToken: cancellationToken);
        return result ?? new SalesforceQueryResult<T>();
    }

    /// <summary>Runs a SOQL query and follows nextRecordsUrl until done or maxRecords is reached.</summary>
    public async Task<List<T>> QueryAllAsync<T>(string soql, int maxRecords = 2000, CancellationToken cancellationToken = default)
    {
        var records = new List<T>();
        var page = await QueryAsync<T>(soql, cancellationToken);
        records.AddRange(page.Records);

        var guard = 0;
        while (!page.Done
               && !string.IsNullOrWhiteSpace(page.NextRecordsUrl)
               && records.Count < maxRecords
               && guard++ < 50)
        {
            using var response = await SendAsync(HttpMethod.Get, page.NextRecordsUrl!, null, cancellationToken);
            await EnsureSuccessAsync(response, cancellationToken);
            page = await response.Content.ReadFromJsonAsync<SalesforceQueryResult<T>>(cancellationToken: cancellationToken)
                   ?? new SalesforceQueryResult<T>();
            records.AddRange(page.Records);
        }

        return records.Count > maxRecords ? records.Take(maxRecords).ToList() : records;
    }

    /// <summary>Runs a SOQL query and returns the raw records as JSON objects (used by the SOQL explorer).</summary>
    public Task<SalesforceQueryResult<Dictionary<string, JsonElement>>> QueryRawAsync(
        string soql, CancellationToken cancellationToken = default) =>
        QueryAsync<Dictionary<string, JsonElement>>(soql, cancellationToken);

    /// <summary>Fetches a single record by id. Returns null when it does not exist.</summary>
    public async Task<T?> GetRecordAsync<T>(string sobject, string id, CancellationToken cancellationToken = default)
    {
        var version = _options.CurrentValue.ApiVersion;
        var path = $"/services/data/{version}/sobjects/{Uri.EscapeDataString(sobject)}/{Uri.EscapeDataString(id)}";

        try
        {
            using var document = await GetJsonAsync(path, cancellationToken);
            return document.RootElement.Deserialize<T>();
        }
        catch (SalesforceException ex) when (ex.StatusCode == (int)HttpStatusCode.NotFound)
        {
            return default;
        }
    }

    /// <summary>Creates a record and returns its new Salesforce id.</summary>
    public async Task<string> CreateAsync(string sobject, object record, CancellationToken cancellationToken = default)
    {
        var version = _options.CurrentValue.ApiVersion;
        var path = $"/services/data/{version}/sobjects/{Uri.EscapeDataString(sobject)}";

        using var response = await SendAsync(HttpMethod.Post, path, record, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);

        var result = await response.Content.ReadFromJsonAsync<SalesforceCreateResult>(cancellationToken: cancellationToken);
        if (result is null || !result.Success || string.IsNullOrWhiteSpace(result.Id))
        {
            var message = result?.Errors.FirstOrDefault()?.Message ?? "Salesforce did not return the id of the new record.";
            throw new SalesforceException(message, errors: result?.Errors);
        }

        return result.Id;
    }

    /// <summary>Updates an existing record (PATCH).</summary>
    public async Task UpdateAsync(string sobject, string id, object record, CancellationToken cancellationToken = default)
    {
        var version = _options.CurrentValue.ApiVersion;
        var path = $"/services/data/{version}/sobjects/{Uri.EscapeDataString(sobject)}/{Uri.EscapeDataString(id)}";

        using var response = await SendAsync(HttpMethod.Patch, path, record, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
    }

    /// <summary>Deletes a record (DELETE).</summary>
    public async Task DeleteAsync(string sobject, string id, CancellationToken cancellationToken = default)
    {
        var version = _options.CurrentValue.ApiVersion;
        var path = $"/services/data/{version}/sobjects/{Uri.EscapeDataString(sobject)}/{Uri.EscapeDataString(id)}";

        using var response = await SendAsync(HttpMethod.Delete, path, null, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
    }

    /// <summary>GETs an arbitrary REST path and returns the parsed JSON document.</summary>
    public async Task<JsonDocument> GetJsonAsync(string pathOrUrl, CancellationToken cancellationToken = default)
    {
        using var response = await SendAsync(HttpMethod.Get, pathOrUrl, null, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        return await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
    }

    /// <summary>Returns the authenticated org/user details, or an error message when unavailable.</summary>
    public async Task<SalesforceConnectionInfo> GetConnectionInfoAsync(CancellationToken cancellationToken = default)
    {
        var options = _options.CurrentValue;
        var info = new SalesforceConnectionInfo { ApiVersion = options.ApiVersion };

        try
        {
            var token = await _tokenProvider.GetAsync(false, cancellationToken);
            info.Connected = true;
            info.InstanceUrl = token.InstanceUrl;

            if (!string.IsNullOrWhiteSpace(token.Id))
            {
                try
                {
                    using var document = await GetJsonAsync(token.Id, cancellationToken);
                    var root = document.RootElement;
                    info.DisplayName = GetString(root, "display_name");
                    info.Email = GetString(root, "email");
                    info.UserId = GetString(root, "user_id");
                    info.OrgId = GetString(root, "organization_id");
                }
                catch (Exception ex) when (ex is SalesforceException or HttpRequestException or JsonException)
                {
                    // Identity endpoint can be restricted; fall back to parsing the id URL.
                    _logger.LogDebug(ex, "Could not read the Salesforce identity endpoint.");
                    PopulateIdsFromTokenId(token.Id, info);
                }
            }
        }
        catch (Exception ex) when (ex is SalesforceException or HttpRequestException or OperationCanceledException)
        {
            info.Connected = false;
            info.Error = ex.Message;
        }

        return info;
    }

    /// <summary>Deep link to a record in the Lightning UI.</summary>
    public string BuildLightningRecordUrl(string sobject, string id) =>
        $"{_options.CurrentValue.LightningBaseUrl}/lightning/r/{Uri.EscapeDataString(sobject)}/{Uri.EscapeDataString(id)}/view";

    private async Task<HttpResponseMessage> SendAsync(
        HttpMethod method,
        string pathOrUrl,
        object? body,
        CancellationToken cancellationToken)
    {
        var attempt = 0;

        while (true)
        {
            var token = await _tokenProvider.GetAsync(attempt > 0, cancellationToken);

            var url = pathOrUrl.StartsWith("http", StringComparison.OrdinalIgnoreCase)
                ? pathOrUrl
                : $"{token.InstanceUrl}{pathOrUrl}";

            using var request = new HttpRequestMessage(method, url);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.AccessToken);
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            if (body is not null)
            {
                var json = JsonSerializer.Serialize(body);
                request.Content = new StringContent(json, Encoding.UTF8, "application/json");
            }

            var response = await _http.SendAsync(request, cancellationToken);

            // Token can be revoked server-side before our cached lifetime elapses.
            if (response.StatusCode == HttpStatusCode.Unauthorized && attempt == 0)
            {
                response.Dispose();
                attempt++;
                continue;
            }

            return response;
        }
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        var errors = ParseErrors(body);
        var message = errors.FirstOrDefault()?.Message;

        if (string.IsNullOrWhiteSpace(message))
        {
            message = $"Salesforce returned {(int)response.StatusCode} {response.ReasonPhrase}.";
        }

        throw new SalesforceException(message, (int)response.StatusCode, errors);
    }

    private static List<SalesforceError> ParseErrors(string? body)
    {
        var errors = new List<SalesforceError>();
        if (string.IsNullOrWhiteSpace(body))
        {
            return errors;
        }

        try
        {
            using var document = JsonDocument.Parse(body);
            if (document.RootElement.ValueKind == JsonValueKind.Array)
            {
                foreach (var element in document.RootElement.EnumerateArray())
                {
                    var error = element.Deserialize<SalesforceError>();
                    if (error is not null) errors.Add(error);
                }
            }
            else if (document.RootElement.ValueKind == JsonValueKind.Object)
            {
                var error = document.RootElement.Deserialize<SalesforceError>();
                if (error is not null) errors.Add(error);
            }
        }
        catch (JsonException)
        {
            errors.Add(new SalesforceError { Message = body.Length > 500 ? body[..500] : body });
        }

        return errors;
    }

    private static void PopulateIdsFromTokenId(string tokenId, SalesforceConnectionInfo info)
    {
        var segments = tokenId.Split('/', StringSplitOptions.RemoveEmptyEntries);
        var idIndex = Array.FindIndex(segments, s => s.Equals("id", StringComparison.OrdinalIgnoreCase));
        if (idIndex >= 0 && segments.Length > idIndex + 2)
        {
            info.OrgId = segments[idIndex + 1];
            info.UserId = segments[idIndex + 2];
        }
    }

    private static string? GetString(JsonElement root, string property) =>
        root.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
}
