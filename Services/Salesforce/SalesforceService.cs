using System.Text.Json;
using IFormQualityApp.Models.Salesforce;
using IFormQualityApp.Models.ViewModels;
using Microsoft.Extensions.Caching.Memory;

namespace IFormQualityApp.Services.Salesforce;

/// <summary>
/// High-level Salesforce operations used by the controllers: dashboard metrics,
/// Cases (read/write), Accounts, Contacts and a read-only SOQL explorer.
/// </summary>
public class SalesforceService
{
    private const string CaseFields =
        "Id, CaseNumber, Subject, Description, Status, Priority, Origin, Type, Reason, " +
        "OwnerId, Owner.Name, AccountId, Account.Name, ContactId, Contact.Name, " +
        "CreatedDate, LastModifiedDate, ClosedDate, IsClosed";

    private const string AccountFields =
        "Id, Name, Type, Industry, Phone, Website, Description, BillingStreet, BillingCity, " +
        "BillingState, BillingPostalCode, BillingCountry, NumberOfEmployees, AnnualRevenue, " +
        "OwnerId, Owner.Name, CreatedDate, LastModifiedDate";

    private const string ContactFields =
        "Id, FirstName, LastName, Name, Email, Phone, MobilePhone, Title, Department, Description, " +
        "AccountId, Account.Name, MailingCity, MailingState, MailingCountry, OwnerId, " +
        "CreatedDate, LastModifiedDate";

    private static readonly string[] DefaultStatuses = { "New", "Working", "Escalated", "Closed" };
    private static readonly string[] DefaultPriorities = { "Low", "Medium", "High" };
    private static readonly string[] DefaultOrigins = { "Phone", "Email", "Web" };
    private static readonly string[] DefaultTypes = { "Mechanical", "Electrical", "Electronic", "Structural", "Other" };

    private const string NotConfiguredMessage =
        "Salesforce is not configured yet. Set either a Connected App client id/secret, or a Salesforce " +
        "username, password and security token, in the 'Salesforce' settings section, then reload this page.";

    private readonly SalesforceClient _client;
    private readonly IMemoryCache _cache;
    private readonly ILogger<SalesforceService> _logger;

    public SalesforceService(
        SalesforceClient client,
        IMemoryCache cache,
        ILogger<SalesforceService> logger)
    {
        _client = client;
        _cache = cache;
        _logger = logger;
    }

    public SalesforceOptions Options => _client.Options;

    public bool IsConfigured => _client.Options.IsConfigured;

    public string LaunchUrl => _client.Options.EffectiveLaunchUrl;

    // ---------------------------------------------------------------- Dashboard

    public async Task<SalesforceDashboardViewModel> GetDashboardAsync(CancellationToken cancellationToken = default)
    {
        var options = _client.Options;
        var vm = new SalesforceDashboardViewModel
        {
            IsConfigured = options.IsConfigured,
            LaunchUrl = options.EffectiveLaunchUrl,
            ApiVersion = options.ApiVersion,
            MissingSettings = GetMissingSettings(options)
        };

        if (!options.IsConfigured)
        {
            vm.Error = NotConfiguredMessage;
            return vm;
        }

        try
        {
            vm.Connection = await _client.GetConnectionInfoAsync(cancellationToken);
            if (!vm.Connection.Connected)
            {
                vm.Error = vm.Connection.Error ?? "Could not connect to Salesforce.";
                return vm;
            }

            vm.TotalCases = await TryCountAsync("SELECT COUNT() FROM Case", vm.Warnings, cancellationToken);
            vm.OpenCases = await TryCountAsync("SELECT COUNT() FROM Case WHERE IsClosed = false", vm.Warnings, cancellationToken);
            vm.ClosedCases = Math.Max(0, vm.TotalCases - vm.OpenCases);
            vm.AccountCount = await TryCountAsync("SELECT COUNT() FROM Account", vm.Warnings, cancellationToken);
            vm.ContactCount = await TryCountAsync("SELECT COUNT() FROM Contact", vm.Warnings, cancellationToken);

            try
            {
                vm.RecentCases = await _client.QueryAllAsync<SalesforceCase>(
                    $"SELECT {CaseFields} FROM Case ORDER BY LastModifiedDate DESC LIMIT 8", 8, cancellationToken);
                AttachCaseUrls(vm.RecentCases);
            }
            catch (SalesforceException ex)
            {
                vm.Warnings.Add($"Recent cases: {ex.Message}");
            }
        }
        catch (Exception ex) when (ex is SalesforceException or HttpRequestException or OperationCanceledException)
        {
            vm.Error = ex.Message;
        }

        return vm;
    }

    // -------------------------------------------------------------------- Cases

    public async Task<SalesforceCaseListViewModel> GetCasesAsync(
        string? search,
        string? status,
        int limit = 100,
        CancellationToken cancellationToken = default)
    {
        var vm = new SalesforceCaseListViewModel
        {
            Search = search,
            Status = status,
            Limit = Math.Clamp(limit, 1, 500),
            StatusOptions = await GetPicklistAsync("Case", "Status", DefaultStatuses, cancellationToken)
        };

        if (!IsConfigured)
        {
            vm.Error = NotConfiguredMessage;
            return vm;
        }

        var where = new List<string>();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = EscapeSoql(search.Trim());
            where.Add(
                $"(Subject LIKE '%{term}%' OR CaseNumber LIKE '%{term}%' OR Account.Name LIKE '%{term}%' OR Description LIKE '%{term}%')");
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            where.Add($"Status = '{EscapeSoql(status)}'");
        }

        var soql = $"SELECT {CaseFields} FROM Case" +
                   (where.Count > 0 ? " WHERE " + string.Join(" AND ", where) : string.Empty) +
                   $" ORDER BY LastModifiedDate DESC LIMIT {vm.Limit}";

        try
        {
            vm.Cases = await _client.QueryAllAsync<SalesforceCase>(soql, vm.Limit, cancellationToken);
            AttachCaseUrls(vm.Cases);
        }
        catch (Exception ex) when (ex is SalesforceException or HttpRequestException or OperationCanceledException)
        {
            vm.Error = ex.Message;
        }

        return vm;
    }

    public async Task<SalesforceCase?> GetCaseByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return null;
        }

        var soql = $"SELECT {CaseFields} FROM Case WHERE Id = '{EscapeSoql(id)}' LIMIT 1";
        var rows = await _client.QueryAllAsync<SalesforceCase>(soql, 1, cancellationToken);
        AttachCaseUrls(rows);
        return rows.FirstOrDefault();
    }

    public async Task<SalesforceCaseFormViewModel> GetCaseFormAsync(
        string? id,
        CancellationToken cancellationToken = default)
    {
        var vm = new SalesforceCaseFormViewModel { Id = id };

        vm.StatusOptions = await GetPicklistAsync("Case", "Status", DefaultStatuses, cancellationToken);
        vm.PriorityOptions = await GetPicklistAsync("Case", "Priority", DefaultPriorities, cancellationToken);
        vm.OriginOptions = await GetPicklistAsync("Case", "Origin", DefaultOrigins, cancellationToken);
        vm.TypeOptions = await GetPicklistAsync("Case", "Type", DefaultTypes, cancellationToken);
        vm.ReasonOptions = await GetPicklistAsync("Case", "Reason", Array.Empty<string>(), cancellationToken);

        if (!IsConfigured)
        {
            vm.Error = NotConfiguredMessage;
            return vm;
        }

        try
        {
            if (!string.IsNullOrWhiteSpace(id))
            {
                var existing = await GetCaseByIdAsync(id, cancellationToken);
                if (existing is null)
                {
                    vm.Error = "The requested case was not found in Salesforce.";
                    return vm;
                }

                vm.Subject = existing.Subject ?? string.Empty;
                vm.Description = existing.Description;
                vm.Status = existing.Status;
                vm.Priority = existing.Priority;
                vm.Origin = existing.Origin;
                vm.Type = existing.Type;
                vm.Reason = existing.Reason;
                vm.AccountId = existing.AccountId;
                vm.ContactId = existing.ContactId;
            }

            try
            {
                vm.Accounts = await _client.QueryAllAsync<SalesforceAccount>(
                    "SELECT Id, Name FROM Account ORDER BY Name LIMIT 200", 200, cancellationToken);
            }
            catch (SalesforceException ex)
            {
                _logger.LogWarning(ex, "Could not load Salesforce accounts for the case form.");
            }

            try
            {
                vm.Contacts = await _client.QueryAllAsync<SalesforceContact>(
                    "SELECT Id, Name, Email, AccountId FROM Contact ORDER BY Name LIMIT 200", 200, cancellationToken);
            }
            catch (SalesforceException ex)
            {
                _logger.LogWarning(ex, "Could not load Salesforce contacts for the case form.");
            }
        }
        catch (Exception ex) when (ex is SalesforceException or HttpRequestException or OperationCanceledException)
        {
            vm.Error = ex.Message;
        }

        vm.Status ??= vm.StatusOptions.FirstOrDefault();
        vm.Priority ??= vm.PriorityOptions.FirstOrDefault();

        return vm;
    }

    public Task<string> CreateCaseAsync(SalesforceCaseFormViewModel vm, CancellationToken cancellationToken = default) =>
        _client.CreateAsync("Case", BuildCaseRecord(vm), cancellationToken);

    public Task UpdateCaseAsync(SalesforceCaseFormViewModel vm, CancellationToken cancellationToken = default) =>
        _client.UpdateAsync("Case", vm.Id!, BuildCaseRecord(vm), cancellationToken);

    public Task DeleteCaseAsync(string id, CancellationToken cancellationToken = default) =>
        _client.DeleteAsync("Case", id, cancellationToken);

    // ----------------------------------------------------------------- Accounts

    public async Task<SalesforceAccountListViewModel> GetAccountsAsync(
        string? search,
        int limit = 200,
        CancellationToken cancellationToken = default)
    {
        limit = Math.Clamp(limit, 1, 500);
        var vm = new SalesforceAccountListViewModel { Search = search };

        if (!IsConfigured)
        {
            vm.Error = NotConfiguredMessage;
            return vm;
        }

        var where = string.Empty;
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = EscapeSoql(search.Trim());
            where = $" WHERE (Name LIKE '%{term}%' OR Industry LIKE '%{term}%' OR BillingCity LIKE '%{term}%' " +
                    $"OR Website LIKE '%{term}%' OR Phone LIKE '%{term}%')";
        }

        var soql = $"SELECT {AccountFields} FROM Account{where} ORDER BY Name LIMIT {limit}";

        try
        {
            vm.Accounts = await _client.QueryAllAsync<SalesforceAccount>(soql, limit, cancellationToken);
            AttachAccountUrls(vm.Accounts);
        }
        catch (Exception ex) when (ex is SalesforceException or HttpRequestException or OperationCanceledException)
        {
            vm.Error = ex.Message;
        }

        return vm;
    }

    public async Task<SalesforceAccountDetailsViewModel?> GetAccountDetailsAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        if (!IsConfigured || string.IsNullOrWhiteSpace(id))
        {
            return null;
        }

        var account = await _client.GetRecordAsync<SalesforceAccount>("Account", id, cancellationToken);
        if (account is null)
        {
            return null;
        }

        var vm = new SalesforceAccountDetailsViewModel { Account = account };
        account.LightningUrl = RecordUrl("Account", account.Id);

        try
        {
            vm.Contacts = await _client.QueryAllAsync<SalesforceContact>(
                $"SELECT {ContactFields} FROM Contact WHERE AccountId = '{EscapeSoql(id)}' ORDER BY Name LIMIT 100",
                100, cancellationToken);
            AttachContactUrls(vm.Contacts);
        }
        catch (SalesforceException ex)
        {
            _logger.LogWarning(ex, "Could not load contacts for Salesforce account {AccountId}.", id);
        }

        try
        {
            vm.Cases = await _client.QueryAllAsync<SalesforceCase>(
                $"SELECT {CaseFields} FROM Case WHERE AccountId = '{EscapeSoql(id)}' ORDER BY LastModifiedDate DESC LIMIT 50",
                50, cancellationToken);
            AttachCaseUrls(vm.Cases);
        }
        catch (SalesforceException ex)
        {
            _logger.LogWarning(ex, "Could not load cases for Salesforce account {AccountId}.", id);
        }

        return vm;
    }

    // ----------------------------------------------------------------- Contacts

    public async Task<SalesforceContactListViewModel> GetContactsAsync(
        string? search,
        int limit = 200,
        CancellationToken cancellationToken = default)
    {
        limit = Math.Clamp(limit, 1, 500);
        var vm = new SalesforceContactListViewModel { Search = search };

        if (!IsConfigured)
        {
            vm.Error = NotConfiguredMessage;
            return vm;
        }

        var where = string.Empty;
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = EscapeSoql(search.Trim());
            where = $" WHERE (Name LIKE '%{term}%' OR Email LIKE '%{term}%' OR Phone LIKE '%{term}%' " +
                    $"OR Title LIKE '%{term}%' OR Account.Name LIKE '%{term}%')";
        }

        var soql = $"SELECT {ContactFields} FROM Contact{where} ORDER BY Name LIMIT {limit}";

        try
        {
            vm.Contacts = await _client.QueryAllAsync<SalesforceContact>(soql, limit, cancellationToken);
            AttachContactUrls(vm.Contacts);
        }
        catch (Exception ex) when (ex is SalesforceException or HttpRequestException or OperationCanceledException)
        {
            vm.Error = ex.Message;
        }

        return vm;
    }

    public async Task<SalesforceContactDetailsViewModel?> GetContactDetailsAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        if (!IsConfigured || string.IsNullOrWhiteSpace(id))
        {
            return null;
        }

        var contact = await _client.GetRecordAsync<SalesforceContact>("Contact", id, cancellationToken);
        if (contact is null)
        {
            return null;
        }

        var vm = new SalesforceContactDetailsViewModel { Contact = contact };
        contact.LightningUrl = RecordUrl("Contact", contact.Id);

        try
        {
            vm.Cases = await _client.QueryAllAsync<SalesforceCase>(
                $"SELECT {CaseFields} FROM Case WHERE ContactId = '{EscapeSoql(id)}' ORDER BY LastModifiedDate DESC LIMIT 50",
                50, cancellationToken);
            AttachCaseUrls(vm.Cases);
        }
        catch (SalesforceException ex)
        {
            _logger.LogWarning(ex, "Could not load cases for Salesforce contact {ContactId}.", id);
        }

        return vm;
    }

    // ------------------------------------------------------------- SOQL explorer

    public async Task<SalesforceSoqlViewModel> RunSoqlAsync(
        string? query,
        CancellationToken cancellationToken = default)
    {
        var vm = new SalesforceSoqlViewModel
        {
            Query = (query ?? string.Empty).Trim().TrimEnd(';').Trim(),
            HasRun = true
        };

        if (!IsConfigured)
        {
            vm.Error = NotConfiguredMessage;
            return vm;
        }

        if (string.IsNullOrWhiteSpace(vm.Query))
        {
            vm.Error = "Enter a SOQL query to run.";
            return vm;
        }

        if (!vm.Query.StartsWith("SELECT", StringComparison.OrdinalIgnoreCase) ||
            (vm.Query.Length > 6 && !char.IsWhiteSpace(vm.Query[6])))
        {
            vm.Error = "This explorer is read-only. Only SELECT queries are allowed.";
            return vm;
        }

        if (vm.Query.Contains(';'))
        {
            vm.Error = "Run a single SOQL query without semicolons.";
            return vm;
        }

        try
        {
            var result = await _client.QueryRawAsync(vm.Query, cancellationToken);
            vm.TotalSize = result.TotalSize;
            vm.Done = result.Done;

            var columns = new List<string>();
            foreach (var record in result.Records)
            {
                foreach (var key in record.Keys)
                {
                    if (key.Equals("attributes", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    if (!columns.Contains(key))
                    {
                        columns.Add(key);
                    }
                }
            }

            vm.Columns = columns;

            foreach (var record in result.Records)
            {
                var row = new Dictionary<string, string>();
                foreach (var column in columns)
                {
                    row[column] = record.TryGetValue(column, out var element)
                        ? FormatElement(element)
                        : string.Empty;
                }

                vm.Rows.Add(row);
            }
        }
        catch (Exception ex) when (ex is SalesforceException or HttpRequestException or OperationCanceledException)
        {
            vm.Error = ex.Message;
        }

        return vm;
    }

    /// <summary>Lightning UI deep link for a record.</summary>
    public string RecordUrl(string sobject, string id) => _client.BuildLightningRecordUrl(sobject, id);

    // ------------------------------------------------------------------- Helpers

    private static List<string> GetMissingSettings(SalesforceOptions options)
    {
        var missing = new List<string>();

        if (!options.Enabled) missing.Add("Enabled = true");

        if (!options.HasClientCredentials && !options.HasPasswordFlow)
        {
            missing.Add("ClientId + ClientSecret (Connected App), or Username + Password (security-token login)");
        }

        if (!string.IsNullOrWhiteSpace(options.Username) && string.IsNullOrWhiteSpace(options.Password))
        {
            missing.Add("Password (a username is set, so the password login will be used)");
        }

        if (options.HasPasswordFlow && string.IsNullOrWhiteSpace(options.SecurityToken))
        {
            missing.Add("SecurityToken (required unless this host's IP is trusted by Salesforce)");
        }

        return missing;
    }

    private void AttachCaseUrls(IEnumerable<SalesforceCase> cases)
    {
        foreach (var item in cases)
        {
            if (!string.IsNullOrWhiteSpace(item.Id))
            {
                item.LightningUrl = RecordUrl("Case", item.Id);
            }
        }
    }

    private void AttachAccountUrls(IEnumerable<SalesforceAccount> accounts)
    {
        foreach (var item in accounts)
        {
            if (!string.IsNullOrWhiteSpace(item.Id))
            {
                item.LightningUrl = RecordUrl("Account", item.Id);
            }
        }
    }

    private void AttachContactUrls(IEnumerable<SalesforceContact> contacts)
    {
        foreach (var item in contacts)
        {
            if (!string.IsNullOrWhiteSpace(item.Id))
            {
                item.LightningUrl = RecordUrl("Contact", item.Id);
            }
        }
    }

    private static Dictionary<string, object?> BuildCaseRecord(SalesforceCaseFormViewModel vm)
    {
        var record = new Dictionary<string, object?>
        {
            ["Subject"] = vm.Subject.Trim()
        };

        AddIfPresent(record, "Description", vm.Description);
        AddIfPresent(record, "Status", vm.Status);
        AddIfPresent(record, "Priority", vm.Priority);
        AddIfPresent(record, "Origin", vm.Origin);
        AddIfPresent(record, "Type", vm.Type);
        AddIfPresent(record, "Reason", vm.Reason);
        AddIfPresent(record, "AccountId", vm.AccountId);
        AddIfPresent(record, "ContactId", vm.ContactId);

        return record;
    }

    private static void AddIfPresent(Dictionary<string, object?> record, string field, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            record[field] = value.Trim();
        }
    }

    private async Task<int> TryCountAsync(string soql, List<string> warnings, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _client.QueryAsync<JsonElement>(soql, cancellationToken);
            return result.TotalSize;
        }
        catch (SalesforceException ex)
        {
            warnings.Add(ex.Message);
            return 0;
        }
    }

    private async Task<List<string>> GetPicklistAsync(
        string sobject,
        string field,
        string[] defaults,
        CancellationToken cancellationToken)
    {
        var picklists = await GetPicklistsAsync(sobject, cancellationToken);
        return picklists.TryGetValue(field, out var values) && values.Count > 0
            ? values
            : defaults.ToList();
    }

    private async Task<Dictionary<string, List<string>>> GetPicklistsAsync(
        string sobject,
        CancellationToken cancellationToken)
    {
        var options = _client.Options;
        var cacheKey = $"salesforce:picklists:{options.EffectiveInstanceUrl}:{options.ApiVersion}:{sobject}";

        if (_cache.TryGetValue(cacheKey, out Dictionary<string, List<string>>? cached) && cached is not null)
        {
            return cached;
        }

        var result = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        if (!options.IsConfigured)
        {
            return result;
        }

        try
        {
            using var document = await _client.GetJsonAsync(
                $"/services/data/{options.ApiVersion}/sobjects/{Uri.EscapeDataString(sobject)}/describe",
                cancellationToken);

            if (document.RootElement.TryGetProperty("fields", out var fields) &&
                fields.ValueKind == JsonValueKind.Array)
            {
                foreach (var field in fields.EnumerateArray())
                {
                    if (!field.TryGetProperty("name", out var nameElement) ||
                        nameElement.ValueKind != JsonValueKind.String)
                    {
                        continue;
                    }

                    var name = nameElement.GetString();
                    if (string.IsNullOrWhiteSpace(name) ||
                        !field.TryGetProperty("picklistValues", out var values) ||
                        values.ValueKind != JsonValueKind.Array)
                    {
                        continue;
                    }

                    var list = new List<string>();
                    foreach (var value in values.EnumerateArray())
                    {
                        if (value.TryGetProperty("active", out var active) &&
                            active.ValueKind == JsonValueKind.False)
                        {
                            continue;
                        }

                        if (value.TryGetProperty("value", out var valueElement) &&
                            valueElement.ValueKind == JsonValueKind.String)
                        {
                            var text = valueElement.GetString();
                            if (!string.IsNullOrWhiteSpace(text))
                            {
                                list.Add(text);
                            }
                        }
                    }

                    result[name] = list;
                }
            }

            _cache.Set(cacheKey, result, TimeSpan.FromMinutes(30));
        }
        catch (Exception ex) when (ex is SalesforceException or JsonException or HttpRequestException or OperationCanceledException)
        {
            _logger.LogWarning(ex, "Could not load Salesforce picklist metadata for {SObject}; using defaults.", sobject);
            _cache.Set(cacheKey, result, TimeSpan.FromMinutes(2));
        }

        return result;
    }

    private static string EscapeSoql(string value) =>
        value.Replace("\\", "\\\\").Replace("'", "\\'");

    private static string FormatElement(JsonElement element)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.String:
                return element.GetString() ?? string.Empty;
            case JsonValueKind.Null:
            case JsonValueKind.Undefined:
                return string.Empty;
            case JsonValueKind.Object:
                return element.TryGetProperty("Name", out var name) && name.ValueKind == JsonValueKind.String
                    ? name.GetString() ?? string.Empty
                    : element.GetRawText();
            default:
                return element.ToString();
        }
    }
}
