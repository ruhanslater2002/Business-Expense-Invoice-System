using Microsoft.AspNetCore.Components;
using Microsoft.EntityFrameworkCore;
using MudBlazor;
using Business_Expense_Invoice_System.Data;
using Business_Expense_Invoice_System.Data.Models;
using Business_Expense_Invoice_System.Services;

namespace Business_Expense_Invoice_System.Components.Pages;

public partial class CompanySettings : ComponentBase
{
    [Inject] private IDbContextFactory<ApplicationDbContext> DbFactory { get; set; } = null!;
    [Inject] private CurrentCompanyService CurrentCompany { get; set; } = null!;
    [Inject] private ISnackbar Snackbar { get; set; } = null!;

    private bool _loading = true;
    private Company? _company;
    private List<ApplicationUser> _members = new();
    private string _inviteEmail = string.Empty;

    protected override async Task OnInitializedAsync() => await LoadAsync();

    private async Task LoadAsync()
    {
        _loading = true;
        _company = await CurrentCompany.GetCurrentCompanyAsync();
        if (_company is not null)
        {
            await using var db = await DbFactory.CreateDbContextAsync();
            _members = await db.Users.Where(u => u.CompanyId == _company.Id).ToListAsync();
        }
        _loading = false;
    }

    private async Task SaveAsync()
    {
        if (_company is null) return;
        await using var db = await DbFactory.CreateDbContextAsync();
        db.Companies.Update(_company);
        await db.SaveChangesAsync();
        Snackbar.Add("Saved", Severity.Success);
    }

    private async Task AddMemberAsync()
    {
        if (_company is null || string.IsNullOrWhiteSpace(_inviteEmail)) return;
        await using var db = await DbFactory.CreateDbContextAsync();
        var user = await db.Users.FirstOrDefaultAsync(u => u.NormalizedEmail == _inviteEmail.Trim().ToUpperInvariant());
        if (user is null) { Snackbar.Add("No user with that email", Severity.Warning); return; }
        if (user.CompanyId is not null && user.CompanyId != _company.Id)
        {
            Snackbar.Add("User is already in another company", Severity.Warning); return;
        }
        user.CompanyId = _company.Id;
        await db.SaveChangesAsync();
        _inviteEmail = string.Empty;
        Snackbar.Add("Member added", Severity.Success);
        await LoadAsync();
    }

    private async Task RemoveMemberAsync(ApplicationUser member)
    {
        await using var db = await DbFactory.CreateDbContextAsync();
        var u = await db.Users.FirstAsync(x => x.Id == member.Id);
        u.CompanyId = null;
        await db.SaveChangesAsync();
        Snackbar.Add("Removed", Severity.Success);
        await LoadAsync();
    }
}
