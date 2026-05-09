using Microsoft.AspNetCore.Components;
using Microsoft.EntityFrameworkCore;
using MudBlazor;
using Business_Expense_Invoice_System.Components.Pages.Dialogs;
using Business_Expense_Invoice_System.Data;
using Business_Expense_Invoice_System.Data.Models;
using Business_Expense_Invoice_System.Services;

namespace Business_Expense_Invoice_System.Components.Pages;

public partial class InvoiceDetail : ComponentBase
{
    [Inject] private IDbContextFactory<ApplicationDbContext> DbFactory { get; set; } = null!;
    [Inject] private CurrentCompanyService CurrentCompany { get; set; } = null!;
    [Inject] private NavigationManager Nav { get; set; } = null!;
    [Inject] private IDialogService DialogService { get; set; } = null!;
    [Inject] private ISnackbar Snackbar { get; set; } = null!;

    [Parameter] public int Id { get; set; }
    private bool _loading = true;
    private Invoice? _invoice;
    private Company? _company;

    protected override async Task OnInitializedAsync() => await LoadAsync();

    private async Task LoadAsync()
    {
        _loading = true;
        _company = await CurrentCompany.GetCurrentCompanyAsync();
        if (_company is null) { _loading = false; return; }
        await using var db = await DbFactory.CreateDbContextAsync();
        _invoice = await db.Invoices.AsNoTracking()
            .Include(i => i.Client)
            .Include(i => i.Items)
            .Include(i => i.Payments)
            .FirstOrDefaultAsync(i => i.Id == Id && i.CompanyId == _company.Id);
        _loading = false;
    }

    private async Task OpenPaymentAsync()
    {
        if (_invoice is null) return;
        var parameters = new DialogParameters
        {
            ["Payment"] = new Payment { InvoiceId = _invoice.Id, Amount = _invoice.Balance },
        };
        var dlg = await DialogService.ShowAsync<PaymentDialog>("Record payment", parameters);
        var result = await dlg.Result;
        if (result is not null && !result.Canceled)
        {
            await UpdateStatusAsync();
            await LoadAsync();
        }
    }

    private async Task DeletePaymentAsync(Payment p)
    {
        var ok = await DialogService.ShowMessageBox("Delete payment", "Remove this payment?", yesText: "Delete", cancelText: "Cancel");
        if (ok != true) return;
        await using var db = await DbFactory.CreateDbContextAsync();
        db.Payments.Remove(new Payment { Id = p.Id });
        await db.SaveChangesAsync();
        await UpdateStatusAsync();
        await LoadAsync();
    }

    private async Task UpdateStatusAsync()
    {
        if (_invoice is null) return;
        await using var db = await DbFactory.CreateDbContextAsync();
        var inv = await db.Invoices.Include(i => i.Items).Include(i => i.Payments).FirstAsync(i => i.Id == _invoice.Id);
        if (inv.Status == InvoiceStatus.Cancelled) return;
        var paid = inv.AmountPaid;
        var total = inv.Total;
        if (paid >= total && total > 0) inv.Status = InvoiceStatus.Paid;
        else if (paid > 0) inv.Status = InvoiceStatus.PartiallyPaid;
        else if (inv.DueDate < DateTime.UtcNow.Date && inv.Status != InvoiceStatus.Draft) inv.Status = InvoiceStatus.Overdue;
        await db.SaveChangesAsync();
    }

    private string FormatMoney(decimal amount) => $"{_invoice?.Currency ?? "USD"} {amount:N2}";

    private static Color StatusColor(InvoiceStatus s) => s switch
    {
        InvoiceStatus.Paid => Color.Success,
        InvoiceStatus.Sent => Color.Info,
        InvoiceStatus.PartiallyPaid => Color.Warning,
        InvoiceStatus.Overdue => Color.Error,
        InvoiceStatus.Cancelled => Color.Dark,
        _ => Color.Default,
    };
}
