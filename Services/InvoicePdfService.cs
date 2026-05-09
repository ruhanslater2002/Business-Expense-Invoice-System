using Business_Expense_Invoice_System.Data.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Business_Expense_Invoice_System.Services;

public class InvoicePdfService
{
    public byte[] Render(Invoice invoice, Company company)
    {
        QuestPDF.Settings.License = LicenseType.Community;

        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Margin(40);
                page.Size(PageSizes.A4);
                page.DefaultTextStyle(t => t.FontSize(10));

                page.Header().Element(h => Header(h, invoice, company));
                page.Content().Element(c => Body(c, invoice, company));
                page.Footer().AlignCenter().Text(t =>
                {
                    t.Span("Page ");
                    t.CurrentPageNumber();
                    t.Span(" / ");
                    t.TotalPages();
                });
            });
        });

        return document.GeneratePdf();
    }

    private static void Header(IContainer container, Invoice invoice, Company company)
    {
        container.Row(row =>
        {
            row.RelativeItem().Column(col =>
            {
                col.Item().Text(company.Name).FontSize(18).Bold();
                if (!string.IsNullOrWhiteSpace(company.AddressLine1)) col.Item().Text(company.AddressLine1);
                if (!string.IsNullOrWhiteSpace(company.AddressLine2)) col.Item().Text(company.AddressLine2);
                var cityLine = string.Join(", ",
                    new[] { company.City, company.PostalCode, company.Country }
                        .Where(s => !string.IsNullOrWhiteSpace(s)));
                if (!string.IsNullOrWhiteSpace(cityLine)) col.Item().Text(cityLine);
                if (!string.IsNullOrWhiteSpace(company.Email)) col.Item().Text(company.Email);
                if (!string.IsNullOrWhiteSpace(company.VatNumber)) col.Item().Text($"VAT: {company.VatNumber}");
            });

            row.RelativeItem().AlignRight().Column(col =>
            {
                col.Item().Text("INVOICE").FontSize(22).Bold().FontColor(Colors.Blue.Medium);
                col.Item().Text($"# {invoice.InvoiceNumber}").FontSize(12);
                col.Item().Text($"Issued: {invoice.IssueDate:yyyy-MM-dd}");
                col.Item().Text($"Due: {invoice.DueDate:yyyy-MM-dd}");
                col.Item().Text($"Status: {invoice.Status}");
            });
        });
    }

    private static void Body(IContainer container, Invoice invoice, Company company)
    {
        container.PaddingVertical(15).Column(col =>
        {
            col.Spacing(10);

            col.Item().Background(Colors.Grey.Lighten4).Padding(10).Column(c =>
            {
                c.Item().Text("Bill To").Bold();
                c.Item().Text(invoice.Client.Name);
                if (!string.IsNullOrWhiteSpace(invoice.Client.AddressLine1)) c.Item().Text(invoice.Client.AddressLine1);
                if (!string.IsNullOrWhiteSpace(invoice.Client.AddressLine2)) c.Item().Text(invoice.Client.AddressLine2);
                var cityLine = string.Join(", ",
                    new[] { invoice.Client.City, invoice.Client.PostalCode, invoice.Client.Country }
                        .Where(s => !string.IsNullOrWhiteSpace(s)));
                if (!string.IsNullOrWhiteSpace(cityLine)) c.Item().Text(cityLine);
                if (!string.IsNullOrWhiteSpace(invoice.Client.Email)) c.Item().Text(invoice.Client.Email);
                if (!string.IsNullOrWhiteSpace(invoice.Client.VatNumber)) c.Item().Text($"VAT: {invoice.Client.VatNumber}");
            });

            col.Item().Table(t =>
            {
                t.ColumnsDefinition(c =>
                {
                    c.RelativeColumn(5);
                    c.RelativeColumn();
                    c.RelativeColumn();
                    c.RelativeColumn();
                    c.RelativeColumn();
                });

                t.Header(header =>
                {
                    header.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text("Description").Bold();
                    header.Cell().Background(Colors.Grey.Lighten3).Padding(5).AlignRight().Text("Qty").Bold();
                    header.Cell().Background(Colors.Grey.Lighten3).Padding(5).AlignRight().Text("Unit").Bold();
                    header.Cell().Background(Colors.Grey.Lighten3).Padding(5).AlignRight().Text("Tax%").Bold();
                    header.Cell().Background(Colors.Grey.Lighten3).Padding(5).AlignRight().Text("Total").Bold();
                });

                foreach (var item in invoice.Items)
                {
                    t.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(item.Description);
                    t.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(5).AlignRight().Text(item.Quantity.ToString("0.##"));
                    t.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(5).AlignRight().Text(item.UnitPrice.ToString("0.00"));
                    t.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(5).AlignRight().Text(item.TaxRate.ToString("0.##"));
                    t.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(5).AlignRight().Text(item.LineTotal.ToString("0.00"));
                }
            });

            col.Item().AlignRight().Column(totals =>
            {
                totals.Item().Text($"Subtotal: {invoice.Currency} {invoice.Subtotal:0.00}");
                totals.Item().Text($"Tax: {invoice.Currency} {invoice.TaxTotal:0.00}");
                totals.Item().Text($"Total: {invoice.Currency} {invoice.Total:0.00}").Bold().FontSize(12);
                totals.Item().Text($"Paid: {invoice.Currency} {invoice.AmountPaid:0.00}");
                totals.Item().Text($"Balance Due: {invoice.Currency} {invoice.Balance:0.00}").Bold();
            });

            if (!string.IsNullOrWhiteSpace(invoice.Notes))
            {
                col.Item().PaddingTop(10).Column(n =>
                {
                    n.Item().Text("Notes").Bold();
                    n.Item().Text(invoice.Notes);
                });
            }
        });
    }
}
