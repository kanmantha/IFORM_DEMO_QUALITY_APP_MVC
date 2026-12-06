using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;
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
    private string? _cachedKey;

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
            _cachedKey = CacheKey(options);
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
        _cachedKey == CacheKey(options);

    private static string CacheKey(SalesforceOptions options) =>
        $"{options.ClientId}|{options.Username}|{options.SecurityToken}";

    private Task<SalesforceToken> AuthenticateAsync(SalesforceOptions options, CancellationToken cancellationToken) =>
        options.HasClientCredentials
            ? AuthenticateWithOAuthAsync(options, cancellationToken)
            : AuthenticateWithSoapLoginAsync(options, cancellationToken);

    private async Task<SalesforceToken> AuthenticateWithOAuthAsync(SalesforceOptions options, CancellationToken cancellationToken)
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

    /// <summary>
    /// Authenticates with a Salesforce username/password through the SOAP login endpoint.
    /// This path does not need a Connected App. The security token (if any) is appended to
    /// the password, exactly as when signing in to Salesforce from an untrusted IP. The
    /// returned session id is used as the REST bearer token.
    /// </summary>
    private async Task<SalesforceToken> AuthenticateWithSoapLoginAsync(
        SalesforceOptions options,
        CancellationToken cancellationToken)
    {
        var loginUrl = $"{options.LoginUrl.TrimEnd('/')}/services/Soap/u/{options.ApiVersion}";
        var password = options.Password + options.SecurityToken;

        var envelope =
            "<?xml version=\"1.0\" encoding=\"utf-8\"?>" +
            "<soapenv:Envelope xmlns:soapenv=\"http://schemas.xmlsoap.org/soap/envelope/\" " +
            "xmlns:urn=\"urn:partner.soap.sforce.com\">" +
            "<soapenv:Body><urn:login>" +
            $"<urn:username>{XmlEscape(options.Username)}</urn:username>" +
            $"<urn:password>{XmlEscape(password)}</urn:password>" +
            "</urn:login></soapenv:Body></soapenv:Envelope>";

        var client = _httpClientFactory.CreateClient("salesforce-auth");
        using var request = new HttpRequestMessage(HttpMethod.Post, loginUrl)
        {
            Content = new StringContent(envelope, Encoding.UTF8, "text/xml")
        };
        request.Headers.TryAddWithoutValidation("SOAPAction", "\"\"");

        HttpResponseMessage response;
        try
        {
            response = await client.SendAsync(request, cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _logger.LogError(ex, "Could not reach the Salesforce SOAP login endpoint at {LoginUrl}.", loginUrl);
            throw new SalesforceException(
                $"Could not reach Salesforce at {loginUrl}. Check outbound network access and the LoginUrl setting.",
                innerException: ex);
        }

        using (response)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);

            string? sessionId = null;
            string? serverUrl = null;
            string? userId = null;
            string? organizationId = null;
            string? faultCode = null;
            string? faultString = null;

            try
            {
                var document = XDocument.Parse(body);
                sessionId = FindValue(document, "sessionId");
                serverUrl = FindValue(document, "serverUrl");
                userId = FindValue(document, "userId");
                organizationId = FindValue(document, "organizationId");
                faultCode = FindValue(document, "faultcode");
                faultString = FindValue(document, "faultstring");
            }
            catch (System.Xml.XmlException)
            {
                // Fall through to the generic error below.
            }

            if (!response.IsSuccessStatusCode || string.IsNullOrWhiteSpace(sessionId))
            {
                var message = DescribeSoapLoginFailure(faultCode, faultString, response);

                _logger.LogWarning(
                    "Salesforce SOAP login failed with {StatusCode} ({FaultCode}): {Message}",
                    (int)response.StatusCode, faultCode ?? "none", message);

                throw new SalesforceException(message, (int)response.StatusCode);
            }

            var instanceUrl = ResolveInstanceUrl(serverUrl, options.EffectiveInstanceUrl);

            var identityUrl = !string.IsNullOrWhiteSpace(userId) && !string.IsNullOrWhiteSpace(organizationId)
                ? $"{options.LoginUrl.TrimEnd('/')}/id/{organizationId}/{userId}"
                : null;

            var lifetime = options.TokenLifetimeMinutes > 0
                ? TimeSpan.FromMinutes(options.TokenLifetimeMinutes)
                : TimeSpan.FromMinutes(30);

            _logger.LogInformation(
                "Salesforce SOAP login succeeded for {InstanceUrl} (security token {TokenState}).",
                instanceUrl,
                string.IsNullOrWhiteSpace(options.SecurityToken) ? "not supplied" : "supplied");

            return new SalesforceToken(sessionId, instanceUrl, DateTimeOffset.UtcNow.Add(lifetime), identityUrl);
        }
    }

    private static string XmlEscape(string value) =>
        System.Security.SecurityElement.Escape(value) ?? string.Empty;

    private static string? FindValue(XDocument document, string localName) =>
        document.Descendants()
            .FirstOrDefault(element => element.Name.LocalName.Equals(localName, StringComparison.OrdinalIgnoreCase))
            ?.Value;

    private static string ResolveInstanceUrl(string? serverUrl, string fallback)
    {
        if (!string.IsNullOrWhiteSpace(serverUrl) &&
            Uri.TryCreate(serverUrl, UriKind.Absolute, out var uri))
        {
            return uri.GetLeftPart(UriPartial.Authority);
        }

        return fallback;
    }

    private static string DescribeSoapLoginFailure(
        string? faultCode,
        string? faultString,
        HttpResponseMessage response)
    {
        var code = faultCode?.Replace("sf:", string.Empty, StringComparison.OrdinalIgnoreCase) ?? string.Empty;

        return code.ToUpperInvariant() switch
        {
            "INVALID_LOGIN" =>
                "Salesforce rejected the login (INVALID_LOGIN). Check Salesforce__Username and " +
                "Salesforce__Password. If the password is correct, reset the security token in " +
                "Salesforce (Settings → My Personal Information → Reset My Security Token) and set " +
                "Salesforce__SecurityToken to the token that Salesforce emails you.",
            "LOGIN_MUST_USE_SECURITY_TOKEN" =>
                "Salesforce requires a security token for this host's IP address. Set " +
                "Salesforce__SecurityToken to the token that Salesforce emails you.",
            "API_DISABLED_FOR_ORG" =>
                "API access is disabled for this Salesforce org. Ask an administrator to enable " +
                "\"API Enabled\" on the integration user's profile.",
            "INVALID_CLIENT_ID" or "INVALID_CLIENT" =>
                "The Salesforce Connected App credentials are invalid.",
            _ when !string.IsNullOrWhiteSpace(faultString) => faultString,
            _ => $"Salesforce login failed ({(int)response.StatusCode} {response.ReasonPhrase})."
        };
    }
}
