using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Business_Expense_Invoice_System.Data;
using Business_Expense_Invoice_System.Services;

namespace Business_Expense_Invoice_System.Endpoints;

public static class InvoicePdfEndpoint
{
    public static void MapInvoicePdf(this WebApplication app)
    {
        app.MapGet("/api/invoices/{id:int}/pdf", [Authorize] async (
            int id,
            HttpContext http,
            ApplicationDbContext db,
            InvoicePdfService pdf) =>
        {
            var userId = http.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (userId is null) return Results.Unauthorized();

            var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
            if (user?.CompanyId is null) return Results.Forbid();

            var invoice = await db.Invoices.AsNoTracking()
                .Include(i => i.Client)
                .Include(i => i.Items)
                .Include(i => i.Payments)
                .FirstOrDefaultAsync(i => i.Id == id && i.CompanyId == user.CompanyId);
            if (invoice is null) return Results.NotFound();

            var company = await db.Companies.AsNoTracking().FirstAsync(c => c.Id == user.CompanyId);
            var bytes = pdf.Render(invoice, company);
            return Results.File(bytes, "application/pdf", $"{invoice.InvoiceNumber}.pdf");
        });
    }
}
