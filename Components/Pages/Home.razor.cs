using Microsoft.AspNetCore.Components;
using Microsoft.EntityFrameworkCore;
using MudBlazor;
using Business_Expense_Invoice_System.Data;
using Business_Expense_Invoice_System.Data.Models;
using Business_Expense_Invoice_System.Services;

namespace Business_Expense_Invoice_System.Components.Pages;

public partial class Home : ComponentBase
{
    [Inject] private IDbContextFactory<ApplicationDbContext> DbFactory { get; set; } = null!;
    [Inject] private CurrentCompanyService CurrentCompany { get; set; } = null!;
    [Inject] private SampleDataService SampleData { get; set; } = null!;
    [Inject] private IDialogService DialogService { get; set; } = null!;
    [Inject] private ISnackbar Snackbar { get; set; } = null!;

    private bool _loading = true;
    private bool _seeding;
    private Company? _company;
    private string _newCompanyName = string.Empty;

    private decimal _outstanding;
    private int _unpaidCount;
    private decimal _revenue30;
    private decimal _expenses30;

    private List<ChartSeries> _revenueSeries = new();
    private string[] _months = Array.Empty<string>();

    private double[] _expenseValues = Array.Empty<double>();
    private string[] _expenseLabels = Array.Empty<string>();

    private List<Invoice> _recentInvoices = new();

    protected override async Task OnInitializedAsync()
    {
        _company = await CurrentCompany.GetCurrentCompanyAsync();
        if (_company is not null) await LoadAsync();
        _loading = false;
    }

    private async Task CreateCompanyAsync()
    {
        _company = await CurrentCompany.EnsureCompanyAsync(_newCompanyName.Trim());
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        if (_company is null) return;
        await using var db = await DbFactory.CreateDbContextAsync();
        var companyId = _company.Id;

        var invoices = await db.Invoices.AsNoTracking()
            .Include(i => i.Client)
            .Include(i => i.Items)
            .Include(i => i.Payments)
            .Where(i => i.CompanyId == companyId)
            .ToListAsync();

        _outstanding = invoices
            .Where(i => i.Status != InvoiceStatus.Cancelled && i.Status != InvoiceStatus.Draft)
            .Sum(i => i.Balance);
        _unpaidCount = invoices
            .Count(i => i.Balance > 0 && i.Status != InvoiceStatus.Cancelled && i.Status != InvoiceStatus.Draft);

        var since30 = DateTime.UtcNow.AddDays(-30);
        _revenue30 = invoices.SelectMany(i => i.Payments).Where(p => p.PaidOn >= since30).Sum(p => p.Amount);

        var expenses = await db.Expenses.AsNoTracking()
            .Include(e => e.Category)
            .Where(e => e.CompanyId == companyId)
            .ToListAsync();
        _expenses30 = expenses.Where(e => e.SpentOn >= since30).Sum(e => e.Total);

        var months = new List<DateTime>();
        var startMonth = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1).AddMonths(-5);
        for (var i = 0; i < 6; i++) months.Add(startMonth.AddMonths(i));
        _months = months.Select(m => m.ToString("MMM")).ToArray();
        var monthlyRev = months.Select(m =>
            (double)invoices.SelectMany(inv => inv.Payments)
                .Where(p => p.PaidOn.Year == m.Year && p.PaidOn.Month == m.Month)
                .Sum(p => p.Amount)).ToArray();
        _revenueSeries = new List<ChartSeries> { new() { Name = "Revenue", Data = monthlyRev } };

        var since90 = DateTime.UtcNow.AddDays(-90);
        var byCat = expenses.Where(e => e.SpentOn >= since90)
            .GroupBy(e => e.Category?.Name ?? "Uncategorized")
            .Select(g => new { Name = g.Key, Total = (double)g.Sum(e => e.Total) })
            .Where(x => x.Total > 0)
            .ToList();
        _expenseLabels = byCat.Select(x => x.Name).ToArray();
        _expenseValues = byCat.Select(x => x.Total).ToArray();

        _recentInvoices = invoices.OrderByDescending(i => i.IssueDate).Take(8).ToList();
    }

    private async Task GenerateSampleAsync()
    {
        if (_company is null) return;
        _seeding = true;
        try
        {
            await SampleData.SeedAsync(_company.Id);
            Snackbar.Add("Sample data generated", Severity.Success);
            await LoadAsync();
        }
        finally { _seeding = false; }
    }

    private async Task ClearSampleAsync()
    {
        if (_company is null) return;
        var ok = await DialogService.ShowMessageBox(
            "Clear all data",
            "This will delete every client, invoice, payment, and expense for this company. Continue?",
            yesText: "Delete everything", cancelText: "Cancel");
        if (ok != true) return;

        _seeding = true;
        try
        {
            await SampleData.ClearAsync(_company.Id);
            Snackbar.Add("All data cleared", Severity.Info);
            await LoadAsync();
        }
        finally { _seeding = false; }
    }

    private string FormatMoney(decimal amount) => $"{_company?.Currency ?? "USD"} {amount:N2}";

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
