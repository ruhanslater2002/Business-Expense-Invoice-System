using Microsoft.AspNetCore.Components;
using Microsoft.EntityFrameworkCore;
using MudBlazor;
using Business_Expense_Invoice_System.Data;
using Business_Expense_Invoice_System.Data.Models;
using Business_Expense_Invoice_System.Services;

namespace Business_Expense_Invoice_System.Components.Pages;

public partial class Invoices : ComponentBase
{
    [Inject] private IDbContextFactory<ApplicationDbContext> DbFactory { get; set; } = null!;
    [Inject] private CurrentCompanyService CurrentCompany { get; set; } = null!;

    private bool _loading = true;
    private int? _companyId;
    private List<Invoice> _invoices = new();
    private string _search = string.Empty;
    private InvoiceStatus? _statusFilter;

    private IEnumerable<Invoice> Filtered => _invoices
        .Where(i => _statusFilter is null || i.Status == _statusFilter)
        .Where(i => string.IsNullOrWhiteSpace(_search)
                    || i.InvoiceNumber.Contains(_search, StringComparison.OrdinalIgnoreCase)
                    || (i.Client?.Name ?? "").Contains(_search, StringComparison.OrdinalIgnoreCase));

    protected override async Task OnInitializedAsync()
    {
        _companyId = await CurrentCompany.GetCurrentCompanyIdAsync();
        if (_companyId is null) { _loading = false; return; }
        await using var db = await DbFactory.CreateDbContextAsync();
        _invoices = await db.Invoices.AsNoTracking()
            .Include(i => i.Client)
            .Include(i => i.Items)
            .Include(i => i.Payments)
            .Where(i => i.CompanyId == _companyId)
            .OrderByDescending(i => i.IssueDate)
            .ToListAsync();
        _loading = false;
    }

    private static string FormatMoney(decimal amount, string currency) => $"{currency} {amount:N2}";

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
