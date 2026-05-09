using Microsoft.AspNetCore.Components;
using Microsoft.EntityFrameworkCore;
using MudBlazor;
using Business_Expense_Invoice_System.Data;
using Business_Expense_Invoice_System.Data.Models;

namespace Business_Expense_Invoice_System.Components.Pages.Dialogs;

public partial class CategoriesDialog : ComponentBase
{
    [Inject] private IDbContextFactory<ApplicationDbContext> DbFactory { get; set; } = null!;
    [Inject] private ISnackbar Snackbar { get; set; } = null!;

    [CascadingParameter] private IMudDialogInstance MudDialog { get; set; } = null!;
    [Parameter, EditorRequired] public int CompanyId { get; set; }

    private List<ExpenseCategory> _categories = new();

    protected override async Task OnInitializedAsync()
    {
        await using var db = await DbFactory.CreateDbContextAsync();
        _categories = await db.ExpenseCategories
            .Where(c => c.CompanyId == CompanyId)
            .OrderBy(c => c.Name).ToListAsync();
    }

    private void AddNew() => _categories.Add(new ExpenseCategory { CompanyId = CompanyId, Name = "New" });

    private async Task SaveAsync()
    {
        await using var db = await DbFactory.CreateDbContextAsync();
        var existing = await db.ExpenseCategories.Where(c => c.CompanyId == CompanyId).ToListAsync();
        var keepIds = _categories.Where(c => c.Id != 0).Select(c => c.Id).ToHashSet();
        var toRemove = existing.Where(e => !keepIds.Contains(e.Id)).ToList();
        if (toRemove.Count > 0)
        {
            var removeIds = toRemove.Select(c => c.Id).ToList();
            var orphans = await db.Expenses.Where(e => e.CategoryId != null && removeIds.Contains(e.CategoryId!.Value)).ToListAsync();
            foreach (var o in orphans) o.CategoryId = null;
            foreach (var e in toRemove) db.ExpenseCategories.Remove(e);
        }
        foreach (var c in _categories)
        {
            if (string.IsNullOrWhiteSpace(c.Name)) continue;
            if (c.Id == 0) db.ExpenseCategories.Add(c);
            else
            {
                var tracked = existing.First(x => x.Id == c.Id);
                tracked.Name = c.Name;
                tracked.Color = c.Color;
            }
        }
        await db.SaveChangesAsync();
        Snackbar.Add("Categories saved", Severity.Success);
        MudDialog.Close(DialogResult.Ok(true));
    }
}
