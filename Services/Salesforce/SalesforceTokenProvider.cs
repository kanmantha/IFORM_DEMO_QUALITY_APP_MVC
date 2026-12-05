using System.Net.Http.Json;
using System.Text.Json;
using IFormQualityApp.Models.Salesforce;
using Microsoft.Extensions.Options;

namespace IFormQualityApp.Services.Salesforce;

public sealed record SalesforceToken(
    string AccessToken,
    string InstanceUrl,
    DateTimeOffset ExpiresAt,
    string? Id = null);

/// <summary>
/// Acquires and caches a Salesforce OAuth access token (single-flight, thread-safe).
/// Supports the username-password grant and the client-credentials grant.
/// </summary>
public class SalesforceTokenProvider
{
    private readonly IOptionsMonitor<SalesforceOptions> _options;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<SalesforceTokenProvider> _logger;
    private readonly SemaphoreSlim _gate = new(1, 1);

    private SalesforceToken? _cached;
    private string? _cachedClientId;

    public SalesforceTokenProvider(
        IOptionsMonitor<SalesforceOptions> options,
        IHttpClientFactory httpClientFactory,
        ILogger<SalesforceTokenProvider> logger)
    {
        _options = options;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public async Task<SalesforceToken> GetAsync(bool forceRefresh, CancellationToken cancellationToken)
    {
        var options = _options.CurrentValue;

        if (!options.IsConfigured)
        {
            throw new SalesforceException(
                "Salesforce is not configured. Add the 'Salesforce' section (enabled, client id/secret and " +
                "a username/password or client-credentials grant) to appsettings or environment variables.");
        }

        if (!forceRefresh && IsValid(options))
        {
            return _cached!;
        }

        await _gate.WaitAsync(cancellationToken);
        try
        {
            // Another request may have refreshed the token while we waited.
            if (!forceRefresh && IsValid(options))
            {
                return _cached!;
            }

            _cached = await AuthenticateAsync(options, cancellationToken);
            _cachedClientId = options.ClientId;
            return _cached;
        }
        finally
        {
            _gate.Release();
        }
    }

    private bool IsValid(SalesforceOptions options) =>
        _cached != null &&
        _cached.ExpiresAt > DateTimeOffset.UtcNow.AddSeconds(30) &&
        _cachedClientId == options.ClientId;

    private async Task<SalesforceToken> AuthenticateAsync(SalesforceOptions options, CancellationToken cancellationToken)
    {
        var tokenUrl = $"{options.LoginUrl.TrimEnd('/')}/services/oauth2/token";

        var form = new Dictionary<string, string>
        {
            ["client_id"] = options.ClientId,
            ["client_secret"] = options.ClientSecret
        };

        if (options.HasPasswordFlow)
        {
            form["grant_type"] = "password";
            form["username"] = options.Username;
            form["password"] = options.Password + options.SecurityToken;
        }
        else
        {
            form["grant_type"] = "client_credentials";
        }

        var client = _httpClientFactory.CreateClient("salesforce-auth");

        HttpResponseMessage response;
        try
        {
            response = await client.PostAsync(tokenUrl, new FormUrlEncodedContent(form), cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _logger.LogError(ex, "Could not reach the Salesforce token endpoint at {TokenUrl}.", tokenUrl);
            throw new SalesforceException(
                $"Could not reach Salesforce at {tokenUrl}. Check outbound network access and the LoginUrl setting.",
                innerException: ex);
        }

        using (response)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            SalesforceTokenResponse? payload = null;
            try
            {
                payload = JsonSerializer.Deserialize<SalesforceTokenResponse>(body);
            }
            catch (JsonException)
            {
                // Fall through to the generic error below.
            }

            if (!response.IsSuccessStatusCode || string.IsNullOrWhiteSpace(payload?.AccessToken))
            {
                var message = payload?.ErrorDescription
                              ?? payload?.Error
                              ?? $"Salesforce authentication failed ({(int)response.StatusCode} {response.ReasonPhrase}).";

                _logger.LogWarning(
                    "Salesforce authentication failed with {StatusCode}: {Message}",
                    (int)response.StatusCode, message);

                throw new SalesforceException(message, (int)response.StatusCode);
            }

            var instanceUrl = string.IsNullOrWhiteSpace(payload.InstanceUrl)
                ? options.EffectiveInstanceUrl
                : payload.InstanceUrl.TrimEnd('/');

            var lifetime = options.TokenLifetimeMinutes > 0
                ? TimeSpan.FromMinutes(options.TokenLifetimeMinutes)
                : TimeSpan.FromMinutes(30);

            _logger.LogInformation("Salesforce access token acquired for {InstanceUrl}.", instanceUrl);

            return new SalesforceToken(payload.AccessToken, instanceUrl, DateTimeOffset.UtcNow.Add(lifetime), payload.Id);
        }
    }
}
