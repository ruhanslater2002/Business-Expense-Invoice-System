using Microsoft.AspNetCore.Components;
using Microsoft.EntityFrameworkCore;
using MudBlazor;
using Business_Expense_Invoice_System.Data;
using Business_Expense_Invoice_System.Data.Models;
using Business_Expense_Invoice_System.Services;

namespace Business_Expense_Invoice_System.Components.Pages;

public partial class InvoiceEditor : ComponentBase
{
    [Inject] private IDbContextFactory<ApplicationDbContext> DbFactory { get; set; } = null!;
    [Inject] private CurrentCompanyService CurrentCompany { get; set; } = null!;
    [Inject] private NavigationManager Nav { get; set; } = null!;
    [Inject] private ISnackbar Snackbar { get; set; } = null!;

    [Parameter] public int? Id { get; set; }

    private bool _loading = true;
    private Company? _company;
    private List<Client> _clients = new();
    private Invoice _invoice = new();
    private DateTime? _issueDate;
    private DateTime? _dueDate;

    protected override async Task OnInitializedAsync()
    {
        _company = await CurrentCompany.GetCurrentCompanyAsync();
        if (_company is null) { _loading = false; return; }

        await using var db = await DbFactory.CreateDbContextAsync();
        _clients = await db.Clients.AsNoTracking()
            .Where(c => c.CompanyId == _company.Id).OrderBy(c => c.Name).ToListAsync();

        if (Id is null)
        {
            _invoice = new Invoice
            {
                CompanyId = _company.Id,
                Currency = _company.Currency,
                IssueDate = DateTime.UtcNow.Date,
                DueDate = DateTime.UtcNow.Date.AddDays(30),
                InvoiceNumber = $"{_company.InvoicePrefix}{_company.NextInvoiceNumber:D4}",
                ClientId = _clients.FirstOrDefault()?.Id ?? 0,
            };
            _invoice.Items.Add(new InvoiceItem { Description = "", Quantity = 1, TaxRate = _company.DefaultVatRate });
        }
        else
        {
            _invoice = await db.Invoices
                .Include(i => i.Items)
                .FirstAsync(i => i.Id == Id && i.CompanyId == _company.Id);
        }

        _issueDate = _invoice.IssueDate;
        _dueDate = _invoice.DueDate;
        _loading = false;
    }

    private void AddItem() => _invoice.Items.Add(new InvoiceItem
    {
        Description = "",
        Quantity = 1,
        TaxRate = _company?.DefaultVatRate ?? 0,
    });

    private async Task SaveAsync()
    {
        if (_company is null) return;
        if (_invoice.ClientId == 0) { Snackbar.Add("Pick a client", Severity.Warning); return; }
        if (string.IsNullOrWhiteSpace(_invoice.InvoiceNumber)) { Snackbar.Add("Number required", Severity.Warning); return; }

        _invoice.IssueDate = _issueDate ?? DateTime.UtcNow.Date;
        _invoice.DueDate = _dueDate ?? _invoice.IssueDate.AddDays(30);

        await using var db = await DbFactory.CreateDbContextAsync();
        if (_invoice.Id == 0)
        {
            db.Invoices.Add(_invoice);
            var company = await db.Companies.FirstAsync(c => c.Id == _company.Id);
            company.NextInvoiceNumber++;
        }
        else
        {
            var existing = await db.Invoices.Include(i => i.Items).FirstAsync(i => i.Id == _invoice.Id);
            db.Entry(existing).CurrentValues.SetValues(_invoice);
            db.InvoiceItems.RemoveRange(existing.Items);
            foreach (var item in _invoice.Items)
            {
                item.Id = 0;
                item.InvoiceId = existing.Id;
                db.InvoiceItems.Add(item);
            }
        }
        await db.SaveChangesAsync();
        Snackbar.Add("Invoice saved", Severity.Success);
        Nav.NavigateTo($"/invoices/{_invoice.Id}");
    }
}
