namespace IFormQualityApp.Models.Salesforce;

/// <summary>
/// Configuration for the Salesforce REST API integration.
/// Values are bound from the "Salesforce" section of appsettings / environment
/// variables / user-secrets. Never commit real client secrets to source control.
/// </summary>
public class SalesforceOptions
{
    public const string SectionName = "Salesforce";

    /// <summary>Master switch. When false the Salesforce pages render setup guidance only.</summary>
    public bool Enabled { get; set; }

    /// <summary>
    /// OAuth token endpoint host. Use https://login.salesforce.com for production,
    /// https://test.salesforce.com for a sandbox.
    /// </summary>
    public string LoginUrl { get; set; } = "https://login.salesforce.com";

    /// <summary>
    /// REST API host for the org, e.g. https://flow-agility-1060.my.salesforce.com.
    /// The token response can also supply this at runtime.
    /// </summary>
    public string InstanceUrl { get; set; } = "https://flow-agility-1060.my.salesforce.com";

    /// <summary>Connected App consumer key (client id).</summary>
    public string ClientId { get; set; } = string.Empty;

    /// <summary>Connected App consumer secret (client secret).</summary>
    public string ClientSecret { get; set; } = string.Empty;

    /// <summary>Salesforce integration user. Leave blank to use the client-credentials flow.</summary>
    public string Username { get; set; } = string.Empty;

    /// <summary>Salesforce integration user's password (password flow only).</summary>
    public string Password { get; set; } = string.Empty;

    /// <summary>Security token appended to the password (password flow only).</summary>
    public string SecurityToken { get; set; } = string.Empty;

    /// <summary>REST API version, e.g. v62.0.</summary>
    public string ApiVersion { get; set; } = "v62.0";

    /// <summary>How long a cached access token is trusted before re-authenticating.</summary>
    public int TokenLifetimeMinutes { get; set; } = 30;

    /// <summary>
    /// Lightning URL opened by the "Open Salesforce" button. Defaults to the org's
    /// Lightning home page when left blank.
    /// </summary>
    public string LaunchUrl { get; set; } = "https://flow-agility-1060.lightning.force.com/lightning/page/home";

    public bool HasClientCredentials =>
        !string.IsNullOrWhiteSpace(ClientId) && !string.IsNullOrWhiteSpace(ClientSecret);

    public bool HasPasswordFlow =>
        !string.IsNullOrWhiteSpace(Username) && !string.IsNullOrWhiteSpace(Password);

    /// <summary>
    /// True when the app has enough configuration to attempt authentication. Either a
    /// Connected App (client id/secret, with the password or client-credentials grant) or a
    /// Salesforce username/password can be used. Username/password without a Connected App
    /// authenticates through the Salesforce SOAP login endpoint and normally needs the
    /// security token unless this host's IP address is trusted by Salesforce.
    /// </summary>
    public bool IsConfigured => Enabled && (HasClientCredentials || HasPasswordFlow);

    /// <summary>
    /// True when authenticating with a Salesforce username/password instead of a Connected App.
    /// The password grant is used when client id/secret are also present; otherwise the SOAP
    /// login endpoint is used.
    /// </summary>
    public bool UsesSoapLogin => !HasClientCredentials && HasPasswordFlow;

    /// <summary>Short description of the active authentication mode, shown in the UI.</summary>
    public string AuthMode => HasClientCredentials
        ? (HasPasswordFlow ? "Connected App · username-password grant" : "Connected App · client-credentials grant")
        : (HasPasswordFlow ? "Username + password + security token" : "Not configured");

    public string EffectiveInstanceUrl =>
        string.IsNullOrWhiteSpace(InstanceUrl)
            ? string.Empty
            : InstanceUrl.TrimEnd('/');

    public string EffectiveLaunchUrl =>
        !string.IsNullOrWhiteSpace(LaunchUrl)
            ? LaunchUrl
            : $"{EffectiveInstanceUrl}/lightning/page/home";

    /// <summary>Base Lightning URL used to deep-link directly to records.</summary>
    public string LightningBaseUrl
    {
        get
        {
            var launch = EffectiveLaunchUrl;
            var index = launch.IndexOf("/lightning", StringComparison.OrdinalIgnoreCase);
            if (index > 0) return launch[..index];
            return EffectiveInstanceUrl;
        }
    }

    public string ApiBaseUrl => $"{EffectiveInstanceUrl}/services/data/{ApiVersion}";

    /// <summary>Salesforce caps the username that can be returned; show a masked version in the UI.</summary>
    public string MaskedUsername
    {
        get
        {
            if (string.IsNullOrWhiteSpace(Username)) return "(client credentials)";
            var at = Username.IndexOf('@');
            if (at <= 1) return "***";
            return $"{Username[0]}***{Username[(at - 1)..]}";
        }
    }
}
