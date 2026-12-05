using IFormQualityApp.Models.Salesforce;

namespace IFormQualityApp.Services.Salesforce;

/// <summary>
/// Raised when Salesforce rejects a request or the integration is not configured.
/// The message is safe to show to an authenticated user.
/// </summary>
public class SalesforceException : Exception
{
    public int? StatusCode { get; }
    public IReadOnlyList<SalesforceError> Errors { get; }

    public SalesforceException(
        string message,
        int? statusCode = null,
        IReadOnlyList<SalesforceError>? errors = null,
        Exception? innerException = null)
        : base(message, innerException)
    {
        StatusCode = statusCode;
        Errors = errors ?? Array.Empty<SalesforceError>();
    }
}
