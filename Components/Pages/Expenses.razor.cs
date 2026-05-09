using Microsoft.AspNetCore.Components;
using Microsoft.EntityFrameworkCore;
using MudBlazor;
using Business_Expense_Invoice_System.Components.Pages.Dialogs;
using Business_Expense_Invoice_System.Data;
using Business_Expense_Invoice_System.Data.Models;
using Business_Expense_Invoice_System.Services;

namespace Business_Expense_Invoice_System.Components.Pages;

public partial class Expenses : ComponentBase
{
    [Inject] private IDbContextFactory<ApplicationDbContext> DbFactory { get; set; } = null!;
    [Inject] private CurrentCompanyService CurrentCompany { get; set; } = null!;
    [Inject] private IDialogService DialogService { get; set; } = null!;
    [Inject] private ISnackbar Snackbar { get; set; } = null!;

    private bool _loading = true;
    private int? _companyId;
    private List<Expense> _expenses = new();
    private List<ExpenseCategory> _categories = new();
    private string _search = string.Empty;
    private int? _categoryFilter;

    private IEnumerable<Expense> Filtered => _expenses
        .Where(e => _categoryFilter is null || e.CategoryId == _categoryFilter)
        .Where(e => string.IsNullOrWhiteSpace(_search)
                    || (e.Description ?? "").Contains(_search, StringComparison.OrdinalIgnoreCase)
                    || (e.Vendor ?? "").Contains(_search, StringComparison.OrdinalIgnoreCase));

    protected override async Task OnInitializedAsync()
    {
        _companyId = await CurrentCompany.GetCurrentCompanyIdAsync();
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        if (_companyId is null) { _loading = false; return; }
        _loading = true;
        await using var db = await DbFactory.CreateDbContextAsync();
        _categories = await db.ExpenseCategories.AsNoTracking()
            .Where(c => c.CompanyId == _companyId).OrderBy(c => c.Name).ToListAsync();
        _expenses = await db.Expenses.AsNoTracking()
            .Include(e => e.Category)
            .Where(e => e.CompanyId == _companyId)
            .OrderByDescending(e => e.SpentOn).ToListAsync();
        _loading = false;
    }

    private async Task OpenCreateAsync()
    {
        var p = new DialogParameters
        {
            ["Expense"] = new Expense { CompanyId = _companyId!.Value, SpentOn = DateTime.UtcNow.Date },
            ["Categories"] = _categories,
        };
        var r = await (await DialogService.ShowAsync<ExpenseDialog>("New expense", p)).Result;
        if (r is not null && !r.Canceled) await LoadAsync();
    }

    private async Task OpenEditAsync(Expense e)
    {
        var p = new DialogParameters { ["Expense"] = e, ["Categories"] = _categories };
        var r = await (await DialogService.ShowAsync<ExpenseDialog>("Edit expense", p)).Result;
        if (r is not null && !r.Canceled) await LoadAsync();
    }

    private async Task DeleteAsync(Expense e)
    {
        var ok = await DialogService.ShowMessageBox("Delete expense", $"Delete '{e.Description}'?", yesText: "Delete", cancelText: "Cancel");
        if (ok != true) return;
        await using var db = await DbFactory.CreateDbContextAsync();
        db.Expenses.Remove(new Expense { Id = e.Id });
        await db.SaveChangesAsync();
        Snackbar.Add("Expense deleted", Severity.Success);
        await LoadAsync();
    }

    private async Task OpenCategoriesAsync()
    {
        var p = new DialogParameters { ["CompanyId"] = _companyId!.Value };
        await (await DialogService.ShowAsync<CategoriesDialog>("Expense categories", p)).Result;
        await LoadAsync();
    }
}
