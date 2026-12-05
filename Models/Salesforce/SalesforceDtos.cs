using System.Text.Json.Serialization;

namespace IFormQualityApp.Models.Salesforce;

/// <summary>Generic envelope returned by the Salesforce REST query endpoint.</summary>
public class SalesforceQueryResult<T>
{
    [JsonPropertyName("totalSize")]
    public int TotalSize { get; set; }

    [JsonPropertyName("done")]
    public bool Done { get; set; }

    [JsonPropertyName("nextRecordsUrl")]
    public string? NextRecordsUrl { get; set; }

    [JsonPropertyName("records")]
    public List<T> Records { get; set; } = new();
}

/// <summary>Just the fields we need for a relationship (e.g. Owner.Name).</summary>
public class SalesforceReference
{
    [JsonPropertyName("Name")]
    public string? Name { get; set; }
}

public class SalesforceCase
{
    [JsonPropertyName("Id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("CaseNumber")]
    public string? CaseNumber { get; set; }

    [JsonPropertyName("Subject")]
    public string? Subject { get; set; }

    [JsonPropertyName("Description")]
    public string? Description { get; set; }

    [JsonPropertyName("Status")]
    public string? Status { get; set; }

    [JsonPropertyName("Priority")]
    public string? Priority { get; set; }

    [JsonPropertyName("Origin")]
    public string? Origin { get; set; }

    [JsonPropertyName("Type")]
    public string? Type { get; set; }

    [JsonPropertyName("Reason")]
    public string? Reason { get; set; }

    [JsonPropertyName("OwnerId")]
    public string? OwnerId { get; set; }

    [JsonPropertyName("Owner")]
    public SalesforceReference? Owner { get; set; }

    [JsonPropertyName("AccountId")]
    public string? AccountId { get; set; }

    [JsonPropertyName("Account")]
    public SalesforceReference? Account { get; set; }

    [JsonPropertyName("ContactId")]
    public string? ContactId { get; set; }

    [JsonPropertyName("Contact")]
    public SalesforceReference? Contact { get; set; }

    [JsonPropertyName("CreatedDate")]
    public DateTimeOffset? CreatedDate { get; set; }

    [JsonPropertyName("LastModifiedDate")]
    public DateTimeOffset? LastModifiedDate { get; set; }

    [JsonPropertyName("ClosedDate")]
    public DateTimeOffset? ClosedDate { get; set; }

    [JsonPropertyName("IsClosed")]
    public bool IsClosed { get; set; }

    /// <summary>Lightning UI deep link, populated by the service (not part of the API payload).</summary>
    [JsonIgnore]
    public string? LightningUrl { get; set; }
}

public class SalesforceAccount
{
    [JsonPropertyName("Id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("Name")]
    public string? Name { get; set; }

    [JsonPropertyName("Type")]
    public string? Type { get; set; }

    [JsonPropertyName("Industry")]
    public string? Industry { get; set; }

    [JsonPropertyName("Phone")]
    public string? Phone { get; set; }

    [JsonPropertyName("Website")]
    public string? Website { get; set; }

    [JsonPropertyName("Description")]
    public string? Description { get; set; }

    [JsonPropertyName("BillingStreet")]
    public string? BillingStreet { get; set; }

    [JsonPropertyName("BillingCity")]
    public string? BillingCity { get; set; }

    [JsonPropertyName("BillingState")]
    public string? BillingState { get; set; }

    [JsonPropertyName("BillingPostalCode")]
    public string? BillingPostalCode { get; set; }

    [JsonPropertyName("BillingCountry")]
    public string? BillingCountry { get; set; }

    [JsonPropertyName("NumberOfEmployees")]
    public int? NumberOfEmployees { get; set; }

    [JsonPropertyName("AnnualRevenue")]
    public decimal? AnnualRevenue { get; set; }

    [JsonPropertyName("OwnerId")]
    public string? OwnerId { get; set; }

    [JsonPropertyName("Owner")]
    public SalesforceReference? Owner { get; set; }

    [JsonPropertyName("CreatedDate")]
    public DateTimeOffset? CreatedDate { get; set; }

    [JsonPropertyName("LastModifiedDate")]
    public DateTimeOffset? LastModifiedDate { get; set; }

    [JsonIgnore]
    public string? LightningUrl { get; set; }
}

public class SalesforceContact
{
    [JsonPropertyName("Id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("FirstName")]
    public string? FirstName { get; set; }

    [JsonPropertyName("LastName")]
    public string? LastName { get; set; }

    [JsonPropertyName("Name")]
    public string? Name { get; set; }

    [JsonPropertyName("Email")]
    public string? Email { get; set; }

    [JsonPropertyName("Phone")]
    public string? Phone { get; set; }

    [JsonPropertyName("MobilePhone")]
    public string? MobilePhone { get; set; }

    [JsonPropertyName("Title")]
    public string? Title { get; set; }

    [JsonPropertyName("Department")]
    public string? Department { get; set; }

    [JsonPropertyName("Description")]
    public string? Description { get; set; }

    [JsonPropertyName("AccountId")]
    public string? AccountId { get; set; }

    [JsonPropertyName("Account")]
    public SalesforceReference? Account { get; set; }

    [JsonPropertyName("MailingCity")]
    public string? MailingCity { get; set; }

    [JsonPropertyName("MailingState")]
    public string? MailingState { get; set; }

    [JsonPropertyName("MailingCountry")]
    public string? MailingCountry { get; set; }

    [JsonPropertyName("OwnerId")]
    public string? OwnerId { get; set; }

    [JsonPropertyName("CreatedDate")]
    public DateTimeOffset? CreatedDate { get; set; }

    [JsonPropertyName("LastModifiedDate")]
    public DateTimeOffset? LastModifiedDate { get; set; }

    [JsonIgnore]
    public string? LightningUrl { get; set; }
}

/// <summary>Result of an sObject create call.</summary>
public class SalesforceCreateResult
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("success")]
    public bool Success { get; set; }

    [JsonPropertyName("errors")]
    public List<SalesforceError> Errors { get; set; } = new();
}

public class SalesforceError
{
    [JsonPropertyName("errorCode")]
    public string? ErrorCode { get; set; }

    [JsonPropertyName("message")]
    public string? Message { get; set; }

    [JsonPropertyName("statusCode")]
    public string? StatusCode { get; set; }

    [JsonPropertyName("fields")]
    public List<string> Fields { get; set; } = new();
}

public class SalesforceTokenResponse
{
    [JsonPropertyName("access_token")]
    public string? AccessToken { get; set; }

    [JsonPropertyName("instance_url")]
    public string? InstanceUrl { get; set; }

    [JsonPropertyName("token_type")]
    public string? TokenType { get; set; }

    [JsonPropertyName("issued_at")]
    public string? IssuedAt { get; set; }

    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("error")]
    public string? Error { get; set; }

    [JsonPropertyName("error_description")]
    public string? ErrorDescription { get; set; }
}

/// <summary>Details about the currently authenticated Salesforce user/org.</summary>
public class SalesforceConnectionInfo
{
    public bool Connected { get; set; }
    public string? InstanceUrl { get; set; }
    public string? ApiVersion { get; set; }
    public string? UserId { get; set; }
    public string? OrgId { get; set; }
    public string? DisplayName { get; set; }
    public string? Email { get; set; }
    public string? Error { get; set; }
}
