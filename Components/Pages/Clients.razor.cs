using Microsoft.AspNetCore.Components;
using Microsoft.EntityFrameworkCore;
using MudBlazor;
using Business_Expense_Invoice_System.Components.Pages.Dialogs;
using Business_Expense_Invoice_System.Data;
using Business_Expense_Invoice_System.Data.Models;
using Business_Expense_Invoice_System.Services;

namespace Business_Expense_Invoice_System.Components.Pages;

public partial class Clients : ComponentBase
{
    [Inject] private IDbContextFactory<ApplicationDbContext> DbFactory { get; set; } = null!;
    [Inject] private CurrentCompanyService CurrentCompany { get; set; } = null!;
    [Inject] private IDialogService DialogService { get; set; } = null!;
    [Inject] private ISnackbar Snackbar { get; set; } = null!;

    private bool _loading = true;
    private int? _companyId;
    private List<Client> _clients = new();
    private string _search = string.Empty;

    private IEnumerable<Client> Filtered => string.IsNullOrWhiteSpace(_search)
        ? _clients
        : _clients.Where(c =>
            (c.Name ?? "").Contains(_search, StringComparison.OrdinalIgnoreCase) ||
            (c.Email ?? "").Contains(_search, StringComparison.OrdinalIgnoreCase) ||
            (c.ContactName ?? "").Contains(_search, StringComparison.OrdinalIgnoreCase));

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
        _clients = await db.Clients.AsNoTracking()
            .Where(c => c.CompanyId == _companyId)
            .OrderBy(c => c.Name).ToListAsync();
        _loading = false;
    }

    private async Task OpenCreateAsync()
    {
        var parameters = new DialogParameters { ["Client"] = new Client { CompanyId = _companyId!.Value } };
        var result = await (await DialogService.ShowAsync<ClientDialog>("New client", parameters)).Result;
        if (result is not null && !result.Canceled) await LoadAsync();
    }

    private async Task OpenEditAsync(Client client)
    {
        var parameters = new DialogParameters { ["Client"] = client };
        var result = await (await DialogService.ShowAsync<ClientDialog>("Edit client", parameters)).Result;
        if (result is not null && !result.Canceled) await LoadAsync();
    }

    private async Task DeleteAsync(Client client)
    {
        var confirm = await DialogService.ShowMessageBox("Delete client", $"Delete '{client.Name}'?", yesText: "Delete", cancelText: "Cancel");
        if (confirm != true) return;
        await using var db = await DbFactory.CreateDbContextAsync();
        var hasInvoices = await db.Invoices.AnyAsync(i => i.ClientId == client.Id);
        if (hasInvoices)
        {
            Snackbar.Add("Cannot delete: client has invoices.", Severity.Warning);
            return;
        }
        db.Clients.Remove(new Client { Id = client.Id });
        await db.SaveChangesAsync();
        Snackbar.Add("Client deleted", Severity.Success);
        await LoadAsync();
    }
}
