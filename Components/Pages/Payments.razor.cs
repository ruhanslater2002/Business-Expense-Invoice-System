using Microsoft.AspNetCore.Components;
using Microsoft.EntityFrameworkCore;
using Business_Expense_Invoice_System.Data;
using Business_Expense_Invoice_System.Data.Models;
using Business_Expense_Invoice_System.Services;

namespace Business_Expense_Invoice_System.Components.Pages;

public partial class Payments : ComponentBase
{
    [Inject] private IDbContextFactory<ApplicationDbContext> DbFactory { get; set; } = null!;
    [Inject] private CurrentCompanyService CurrentCompany { get; set; } = null!;

    private bool _loading = true;
    private int? _companyId;
    private List<Payment> _payments = new();

    protected override async Task OnInitializedAsync()
    {
        _companyId = await CurrentCompany.GetCurrentCompanyIdAsync();
        if (_companyId is null) { _loading = false; return; }
        await using var db = await DbFactory.CreateDbContextAsync();
        _payments = await db.Payments.AsNoTracking()
            .Include(p => p.Invoice).ThenInclude(i => i.Client)
            .Where(p => p.Invoice.CompanyId == _companyId)
            .OrderByDescending(p => p.PaidOn)
            .ToListAsync();
        _loading = false;
    }
}
