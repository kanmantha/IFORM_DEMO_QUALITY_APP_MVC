using IFormQualityApp.Models.Salesforce;
using IFormQualityApp.Models.ViewModels;
using IFormQualityApp.Services.Salesforce;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IFormQualityApp.Controllers;

/// <summary>
/// Salesforce integration: Cases (read/write), Accounts, Contacts and a read-only
/// SOQL explorer. Reads are available to every signed-in user; writes and the SOQL
/// explorer are restricted to Manager/Admin, and delete to Admin.
/// </summary>
[Authorize]
public class SalesforceController : Controller
{
    private readonly SalesforceService _salesforce;

    public SalesforceController(SalesforceService salesforce)
    {
        _salesforce = salesforce;
    }

    private bool CanWrite => User.IsInRole("Manager") || User.IsInRole("Admin");

    private bool CanDelete => User.IsInRole("Admin");

    // --------------------------------------------------------------- Overview

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var vm = await _salesforce.GetDashboardAsync(cancellationToken);
        vm.IsManager = CanWrite;

        ViewData["ActiveMenu"] = "Salesforce";
        ViewData["Title"] = "Salesforce";
        return View(vm);
    }

    // ------------------------------------------------------------------ Cases

    [HttpGet]
    public async Task<IActionResult> Cases(
        string? search,
        string? status,
        int limit = 100,
        CancellationToken cancellationToken = default)
    {
        var vm = await _salesforce.GetCasesAsync(search, status, limit, cancellationToken);
        vm.IsManager = CanWrite;

        ViewData["ActiveMenu"] = "Salesforce";
        ViewData["Title"] = "Salesforce Cases";
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> CaseDetails(string id, CancellationToken cancellationToken)
    {
        SalesforceCase? item;
        try
        {
            item = await _salesforce.GetCaseByIdAsync(id, cancellationToken);
        }
        catch (Exception ex) when (ex is SalesforceException or HttpRequestException or OperationCanceledException)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Cases));
        }

        if (item is null)
        {
            TempData["Error"] = _salesforce.IsConfigured
                ? "That case could not be found in Salesforce."
                : "Salesforce is not configured yet.";
            return RedirectToAction(nameof(Cases));
        }

        ViewData["ActiveMenu"] = "Salesforce";
        ViewData["Title"] = $"Case {item.CaseNumber}";
        ViewData["CanWrite"] = CanWrite;
        ViewData["CanDelete"] = CanDelete;
        return View(item);
    }

    [HttpGet]
    [Authorize(Roles = "Manager,Admin")]
    public async Task<IActionResult> CaseCreate(CancellationToken cancellationToken)
    {
        var vm = await _salesforce.GetCaseFormAsync(null, cancellationToken);
        vm.IsManager = true;

        ViewData["ActiveMenu"] = "Salesforce";
        ViewData["Title"] = "New Salesforce Case";
        return View("CaseForm", vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Manager,Admin")]
    public async Task<IActionResult> CaseCreate(SalesforceCaseFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return await CaseFormViewAsync(model, cancellationToken);
        }

        try
        {
            var id = await _salesforce.CreateCaseAsync(model, cancellationToken);
            TempData["Success"] = "Case created in Salesforce.";
            return RedirectToAction(nameof(CaseDetails), new { id });
        }
        catch (Exception ex) when (ex is SalesforceException or HttpRequestException or OperationCanceledException)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return await CaseFormViewAsync(model, cancellationToken);
        }
    }

    [HttpGet]
    [Authorize(Roles = "Manager,Admin")]
    public async Task<IActionResult> CaseEdit(string id, CancellationToken cancellationToken)
    {
        if (!_salesforce.IsConfigured)
        {
            TempData["Error"] = "Salesforce is not configured yet.";
            return RedirectToAction(nameof(Index));
        }

        var vm = await _salesforce.GetCaseFormAsync(id, cancellationToken);
        vm.IsManager = true;

        if (!string.IsNullOrWhiteSpace(vm.Error) && string.IsNullOrWhiteSpace(vm.Subject))
        {
            TempData["Error"] = vm.Error;
            return RedirectToAction(nameof(Cases));
        }

        ViewData["ActiveMenu"] = "Salesforce";
        ViewData["Title"] = "Edit Salesforce Case";
        return View("CaseForm", vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Manager,Admin")]
    public async Task<IActionResult> CaseEdit(SalesforceCaseFormViewModel model, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(model.Id))
        {
            ModelState.AddModelError(string.Empty, "Missing case id.");
        }

        if (!ModelState.IsValid)
        {
            return await CaseFormViewAsync(model, cancellationToken);
        }

        try
        {
            await _salesforce.UpdateCaseAsync(model, cancellationToken);
            TempData["Success"] = "Case updated in Salesforce.";
            return RedirectToAction(nameof(CaseDetails), new { id = model.Id });
        }
        catch (Exception ex) when (ex is SalesforceException or HttpRequestException or OperationCanceledException)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return await CaseFormViewAsync(model, cancellationToken);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CaseDelete(string id, CancellationToken cancellationToken)
    {
        try
        {
            await _salesforce.DeleteCaseAsync(id, cancellationToken);
            TempData["Success"] = "Case deleted from Salesforce.";
        }
        catch (Exception ex) when (ex is SalesforceException or HttpRequestException or OperationCanceledException)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Cases));
    }

    // --------------------------------------------------------------- Accounts

    [HttpGet]
    public async Task<IActionResult> Accounts(
        string? search,
        int limit = 200,
        CancellationToken cancellationToken = default)
    {
        var vm = await _salesforce.GetAccountsAsync(search, limit, cancellationToken);

        ViewData["ActiveMenu"] = "Salesforce";
        ViewData["Title"] = "Salesforce Accounts";
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> AccountDetails(string id, CancellationToken cancellationToken)
    {
        SalesforceAccountDetailsViewModel? vm;
        try
        {
            vm = await _salesforce.GetAccountDetailsAsync(id, cancellationToken);
        }
        catch (Exception ex) when (ex is SalesforceException or HttpRequestException or OperationCanceledException)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Accounts));
        }

        if (vm is null)
        {
            TempData["Error"] = _salesforce.IsConfigured
                ? "That account could not be found in Salesforce."
                : "Salesforce is not configured yet.";
            return RedirectToAction(nameof(Accounts));
        }

        ViewData["ActiveMenu"] = "Salesforce";
        ViewData["Title"] = vm.Account?.Name ?? "Account";
        return View(vm);
    }

    // --------------------------------------------------------------- Contacts

    [HttpGet]
    public async Task<IActionResult> Contacts(
        string? search,
        int limit = 200,
        CancellationToken cancellationToken = default)
    {
        var vm = await _salesforce.GetContactsAsync(search, limit, cancellationToken);

        ViewData["ActiveMenu"] = "Salesforce";
        ViewData["Title"] = "Salesforce Contacts";
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> ContactDetails(string id, CancellationToken cancellationToken)
    {
        SalesforceContactDetailsViewModel? vm;
        try
        {
            vm = await _salesforce.GetContactDetailsAsync(id, cancellationToken);
        }
        catch (Exception ex) when (ex is SalesforceException or HttpRequestException or OperationCanceledException)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Contacts));
        }

        if (vm is null)
        {
            TempData["Error"] = _salesforce.IsConfigured
                ? "That contact could not be found in Salesforce."
                : "Salesforce is not configured yet.";
            return RedirectToAction(nameof(Contacts));
        }

        ViewData["ActiveMenu"] = "Salesforce";
        ViewData["Title"] = vm.Contact?.Name ?? "Contact";
        return View(vm);
    }

    // ---------------------------------------------------------- SOQL explorer

    [HttpGet]
    [Authorize(Roles = "Manager,Admin")]
    public IActionResult Soql()
    {
        var vm = new SalesforceSoqlViewModel
        {
            IsManager = true,
            Query = "SELECT Id, CaseNumber, Subject, Status, Priority, CreatedDate\nFROM Case\nORDER BY CreatedDate DESC\nLIMIT 25"
        };

        ViewData["ActiveMenu"] = "Salesforce";
        ViewData["Title"] = "Salesforce SOQL Explorer";
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Manager,Admin")]
    public async Task<IActionResult> Soql(SalesforceSoqlViewModel model, CancellationToken cancellationToken)
    {
        var vm = await _salesforce.RunSoqlAsync(model.Query, cancellationToken);
        vm.IsManager = true;

        ViewData["ActiveMenu"] = "Salesforce";
        ViewData["Title"] = "Salesforce SOQL Explorer";
        return View(vm);
    }

    // ---------------------------------------------------------------- Helpers

    private async Task<IActionResult> CaseFormViewAsync(
        SalesforceCaseFormViewModel submitted,
        CancellationToken cancellationToken)
    {
        var form = await _salesforce.GetCaseFormAsync(submitted.Id, cancellationToken);

        // Keep the values the user entered even when the API call failed.
        form.Subject = submitted.Subject;
        form.Description = submitted.Description;
        form.Status = submitted.Status;
        form.Priority = submitted.Priority;
        form.Origin = submitted.Origin;
        form.Type = submitted.Type;
        form.Reason = submitted.Reason;
        form.AccountId = submitted.AccountId;
        form.ContactId = submitted.ContactId;
        form.IsManager = true;

        ViewData["ActiveMenu"] = "Salesforce";
        ViewData["Title"] = submitted.IsEdit ? "Edit Salesforce Case" : "New Salesforce Case";
        return View("CaseForm", form);
    }
}
