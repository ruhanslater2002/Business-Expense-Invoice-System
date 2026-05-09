using Microsoft.AspNetCore.Components;
using Microsoft.EntityFrameworkCore;
using MudBlazor;
using Business_Expense_Invoice_System.Data;
using Business_Expense_Invoice_System.Data.Models;

namespace Business_Expense_Invoice_System.Components.Pages.Dialogs;

public partial class ExpenseDialog : ComponentBase
{
    [Inject] private IDbContextFactory<ApplicationDbContext> DbFactory { get; set; } = null!;
    [Inject] private ISnackbar Snackbar { get; set; } = null!;

    [CascadingParameter] private IMudDialogInstance MudDialog { get; set; } = null!;
    [Parameter, EditorRequired] public Expense Expense { get; set; } = null!;
    [Parameter, EditorRequired] public List<ExpenseCategory> Categories { get; set; } = new();
    private DateTime? _spentOn;

    protected override void OnInitialized() => _spentOn = Expense.SpentOn;

    private async Task SaveAsync()
    {
        Expense.SpentOn = _spentOn ?? DateTime.UtcNow.Date;
        await using var db = await DbFactory.CreateDbContextAsync();
        if (Expense.Id == 0) db.Expenses.Add(Expense);
        else db.Expenses.Update(Expense);
        await db.SaveChangesAsync();
        Snackbar.Add("Saved", Severity.Success);
        MudDialog.Close(DialogResult.Ok(true));
    }
}
