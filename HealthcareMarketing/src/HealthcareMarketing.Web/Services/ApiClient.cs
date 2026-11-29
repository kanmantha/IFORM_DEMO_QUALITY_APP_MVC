using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace HealthcareMarketing.Web.Services;

public sealed record ApiResponse<T>(bool Ok, T? Value, string? Error);

public sealed class ApiClient(
    IHttpClientFactory factory,
    IConfiguration configuration,
    ILogger<ApiClient> logger)
{
    private readonly HttpClient _http = factory.CreateClient("Api");
    private readonly string _adminKey = configuration["Admin:ApiKey"] ?? string.Empty;

    public async Task<ApiResponse<T>> GetAsync<T>(string path, bool admin = false, CancellationToken cancellationToken = default)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, path);
            if (admin)
            {
                request.Headers.Add("X-Admin-Key", _adminKey);
            }

            using var response = await _http.SendAsync(request, cancellationToken);
            return await ReadAsync<T>(response, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning(ex, "API request failed: {Path}", path);
            return new ApiResponse<T>(false, default, "Cannot reach the API. Start the Web API project and try again.");
        }
        catch (TaskCanceledException)
        {
            return new ApiResponse<T>(false, default, "The API took too long to respond. Please try again.");
        }
    }

    public async Task<ApiResponse<T>> PostAsync<T>(string path, object body, bool admin = false, CancellationToken cancellationToken = default)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, path)
            {
                Content = JsonContent.Create(body)
            };

            if (admin)
            {
                request.Headers.Add("X-Admin-Key", _adminKey);
            }

            using var response = await _http.SendAsync(request, cancellationToken);
            return await ReadAsync<T>(response, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning(ex, "API request failed: {Path}", path);
            return new ApiResponse<T>(false, default, "Cannot reach the API. Start the Web API project and try again.");
        }
        catch (TaskCanceledException)
        {
            return new ApiResponse<T>(false, default, "The API took too long to respond. Please try again.");
        }
    }

    private static async Task<ApiResponse<T>> ReadAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            return new ApiResponse<T>(false, default, ExtractError(body, response.StatusCode));
        }

        if (string.IsNullOrWhiteSpace(body))
        {
            return new ApiResponse<T>(true, default, null);
        }

        var value = await response.Content.ReadFromJsonAsync<T>(cancellationToken);
        return new ApiResponse<T>(true, value, null);
    }

    private static string ExtractError(string body, HttpStatusCode status)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            return $"Request failed ({(int)status}).";
        }

        try
        {
            using var document = JsonDocument.Parse(body);
            var root = document.RootElement;

            if (root.TryGetProperty("error", out var error) && error.ValueKind == JsonValueKind.String)
            {
                return error.GetString() ?? "Something went wrong.";
            }

            if (root.TryGetProperty("title", out var title) && title.ValueKind == JsonValueKind.String)
            {
                return title.GetString() ?? "Something went wrong.";
            }

            if (root.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Object)
            {
                var messages = errors.EnumerateObject()
                    .SelectMany(property => property.Value.EnumerateArray())
                    .Select(item => item.GetString())
                    .Where(message => !string.IsNullOrWhiteSpace(message));

                var combined = string.Join(" ", messages);
                if (!string.IsNullOrWhiteSpace(combined))
                {
                    return combined;
                }
            }
        }
        catch (JsonException)
        {
            // Fall through to the generic message.
        }

        return $"Request failed ({(int)status}).";
    }
}
