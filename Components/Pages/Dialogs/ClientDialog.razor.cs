using Microsoft.AspNetCore.Components;
using Microsoft.EntityFrameworkCore;
using MudBlazor;
using Business_Expense_Invoice_System.Data;
using Business_Expense_Invoice_System.Data.Models;

namespace Business_Expense_Invoice_System.Components.Pages.Dialogs;

public partial class ClientDialog : ComponentBase
{
    [Inject] private IDbContextFactory<ApplicationDbContext> DbFactory { get; set; } = null!;
    [Inject] private ISnackbar Snackbar { get; set; } = null!;

    [CascadingParameter] private IMudDialogInstance MudDialog { get; set; } = null!;
    [Parameter, EditorRequired] public Client Client { get; set; } = null!;

    private void Cancel() => MudDialog.Cancel();

    private async Task SaveAsync()
    {
        await using var db = await DbFactory.CreateDbContextAsync();
        if (Client.Id == 0) db.Clients.Add(Client);
        else db.Clients.Update(Client);
        await db.SaveChangesAsync();
        Snackbar.Add("Saved", Severity.Success);
        MudDialog.Close(DialogResult.Ok(true));
    }
}
