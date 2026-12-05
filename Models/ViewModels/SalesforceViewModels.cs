using System.ComponentModel.DataAnnotations;
using IFormQualityApp.Models.Salesforce;

namespace IFormQualityApp.Models.ViewModels;

public class SalesforceDashboardViewModel
{
    public bool IsConfigured { get; set; }
    public bool IsManager { get; set; }
    public string LaunchUrl { get; set; } = string.Empty;
    public string ApiVersion { get; set; } = string.Empty;
    public SalesforceConnectionInfo Connection { get; set; } = new();

    public int TotalCases { get; set; }
    public int OpenCases { get; set; }
    public int ClosedCases { get; set; }
    public int AccountCount { get; set; }
    public int ContactCount { get; set; }

    public List<SalesforceCase> RecentCases { get; set; } = new();
    public List<string> Warnings { get; set; } = new();
    public List<string> MissingSettings { get; set; } = new();
    public string? Error { get; set; }
}

public class SalesforceCaseListViewModel
{
    public string? Search { get; set; }
    public string? Status { get; set; }
    public bool IsManager { get; set; }
    public int Limit { get; set; } = 100;
    public List<SalesforceCase> Cases { get; set; } = new();
    public List<string> StatusOptions { get; set; } = new();
    public string? Error { get; set; }
}

public class SalesforceCaseFormViewModel
{
    public string? Id { get; set; }

    [Required(ErrorMessage = "Subject is required.")]
    [StringLength(255)]
    [Display(Name = "Subject")]
    public string Subject { get; set; } = string.Empty;

    [Display(Name = "Description")]
    public string? Description { get; set; }

    [Display(Name = "Status")]
    public string? Status { get; set; }

    [Display(Name = "Priority")]
    public string? Priority { get; set; }

    [Display(Name = "Origin")]
    public string? Origin { get; set; }

    [Display(Name = "Type")]
    public string? Type { get; set; }

    [Display(Name = "Reason")]
    public string? Reason { get; set; }

    [Display(Name = "Account")]
    public string? AccountId { get; set; }

    [Display(Name = "Contact")]
    public string? ContactId { get; set; }

    public bool IsEdit => !string.IsNullOrWhiteSpace(Id);
    public bool IsManager { get; set; }
    public string? Error { get; set; }

    public List<string> StatusOptions { get; set; } = new();
    public List<string> PriorityOptions { get; set; } = new();
    public List<string> OriginOptions { get; set; } = new();
    public List<string> TypeOptions { get; set; } = new();
    public List<string> ReasonOptions { get; set; } = new();
    public List<SalesforceAccount> Accounts { get; set; } = new();
    public List<SalesforceContact> Contacts { get; set; } = new();
}

public class SalesforceAccountListViewModel
{
    public string? Search { get; set; }
    public List<SalesforceAccount> Accounts { get; set; } = new();
    public string? Error { get; set; }
}

public class SalesforceAccountDetailsViewModel
{
    public SalesforceAccount? Account { get; set; }
    public List<SalesforceContact> Contacts { get; set; } = new();
    public List<SalesforceCase> Cases { get; set; } = new();
    public string? Error { get; set; }
}

public class SalesforceContactListViewModel
{
    public string? Search { get; set; }
    public List<SalesforceContact> Contacts { get; set; } = new();
    public string? Error { get; set; }
}

public class SalesforceContactDetailsViewModel
{
    public SalesforceContact? Contact { get; set; }
    public List<SalesforceCase> Cases { get; set; } = new();
    public string? Error { get; set; }
}

public class SalesforceSoqlViewModel
{
    public string Query { get; set; } = string.Empty;
    public bool IsManager { get; set; }
    public List<string> Columns { get; set; } = new();
    public List<Dictionary<string, string>> Rows { get; set; } = new();
    public int TotalSize { get; set; }
    public bool Done { get; set; }
    public bool HasRun { get; set; }
    public string? Error { get; set; }
}
