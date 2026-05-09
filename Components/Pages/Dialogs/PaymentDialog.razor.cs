using Microsoft.AspNetCore.Components;
using Microsoft.EntityFrameworkCore;
using MudBlazor;
using Business_Expense_Invoice_System.Data;
using Business_Expense_Invoice_System.Data.Models;

namespace Business_Expense_Invoice_System.Components.Pages.Dialogs;

public partial class PaymentDialog : ComponentBase
{
    [Inject] private IDbContextFactory<ApplicationDbContext> DbFactory { get; set; } = null!;
    [Inject] private ISnackbar Snackbar { get; set; } = null!;

    [CascadingParameter] private IMudDialogInstance MudDialog { get; set; } = null!;
    [Parameter, EditorRequired] public Payment Payment { get; set; } = null!;
    private DateTime? _paidOn;

    protected override void OnInitialized() => _paidOn = Payment.PaidOn;

    private async Task SaveAsync()
    {
        Payment.PaidOn = _paidOn ?? DateTime.UtcNow.Date;
        await using var db = await DbFactory.CreateDbContextAsync();
        if (Payment.Id == 0) db.Payments.Add(Payment);
        else db.Payments.Update(Payment);
        await db.SaveChangesAsync();
        Snackbar.Add("Payment recorded", Severity.Success);
        MudDialog.Close(DialogResult.Ok(true));
    }
}
