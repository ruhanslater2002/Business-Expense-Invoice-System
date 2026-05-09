using Microsoft.EntityFrameworkCore;
using Business_Expense_Invoice_System.Data;
using Business_Expense_Invoice_System.Data.Models;

namespace Business_Expense_Invoice_System.Services;

public class SampleDataService(IDbContextFactory<ApplicationDbContext> dbFactory)
{
    private static readonly string[] ClientNames =
    {
        "Acme Corporation", "Globex Industries", "Initech Solutions", "Umbrella Holdings",
        "Stark Enterprises", "Wayne Industries", "Wonka Industries", "Cyberdyne Systems",
        "Soylent Corp", "Massive Dynamic", "Pied Piper", "Hooli", "Vandelay Imports",
        "Dunder Mifflin", "Tyrell Corporation", "Aperture Science", "Black Mesa", "Weyland-Yutani",
        "Oceanic Airlines", "Nakatomi Trading", "Gringotts Bank", "Olivia Pope & Associates",
        "Sterling Cooper", "Los Pollos Hermanos", "Bluth Company",
    };

    private static readonly string[] Cities =
    {
        "New York", "London", "Berlin", "Paris", "Tokyo", "Sydney", "Toronto",
        "Amsterdam", "Stockholm", "Madrid", "Singapore", "Dubai",
    };

    private static readonly string[] Countries =
    {
        "USA", "UK", "Germany", "France", "Japan", "Australia", "Canada",
        "Netherlands", "Sweden", "Spain", "Singapore", "UAE",
    };

    private static readonly string[] Services =
    {
        "Consulting hours", "Software development", "UI/UX design", "Project management",
        "Strategy workshop", "Cloud infrastructure setup", "Security audit", "Code review",
        "Training session", "Performance optimization", "Database migration", "API integration",
        "Technical writing", "Quality assurance", "Maintenance retainer",
    };

    private static readonly string[] ExpenseDescriptions =
    {
        "Train ticket", "Hotel stay", "Client lunch", "Team dinner", "Office supplies",
        "Printer paper", "Coffee for the office", "Adobe Creative Cloud", "JetBrains licence",
        "GitHub team plan", "AWS bill", "Azure subscription", "Domain renewal",
        "Electricity bill", "Internet bill", "Conference ticket", "Online course",
        "Marketing campaign", "Business cards", "Lawyer consultation",
    };

    private static readonly string[] Vendors =
    {
        "Amazon", "Apple", "Microsoft", "Google", "Adobe", "JetBrains", "Slack",
        "AWS", "Azure", "Stripe", "GitHub", "Hilton", "Marriott", "Delta",
        "United Airlines", "Starbucks", "Chipotle", "Local Cafe",
    };

    public async Task SeedAsync(int companyId)
    {
        var rng = new Random(companyId * 7919);
        await using var db = await dbFactory.CreateDbContextAsync();

        var company = await db.Companies.FirstAsync(c => c.Id == companyId);

        // ensure categories exist
        var categories = await db.ExpenseCategories.Where(c => c.CompanyId == companyId).ToListAsync();
        if (categories.Count == 0)
        {
            categories =
            [
                new ExpenseCategory { CompanyId = companyId, Name = "Travel", Color = "#1E88E5" },
                new ExpenseCategory { CompanyId = companyId, Name = "Meals", Color = "#43A047" },
                new ExpenseCategory { CompanyId = companyId, Name = "Office Supplies", Color = "#FB8C00" },
                new ExpenseCategory { CompanyId = companyId, Name = "Software", Color = "#8E24AA" },
                new ExpenseCategory { CompanyId = companyId, Name = "Utilities", Color = "#00897B" },
                new ExpenseCategory { CompanyId = companyId, Name = "Marketing", Color = "#E53935" },
            ];
            db.ExpenseCategories.AddRange(categories);
            await db.SaveChangesAsync();
        }

        // clients
        var clients = new List<Client>();
        foreach (var name in ClientNames.OrderBy(_ => rng.Next()).Take(20))
        {
            clients.Add(new Client
            {
                CompanyId = companyId,
                Name = name,
                ContactName = RandomPerson(rng),
                Email = $"contact@{Slug(name)}.com",
                Phone = $"+1 555-{rng.Next(100, 999)}-{rng.Next(1000, 9999)}",
                AddressLine1 = $"{rng.Next(1, 999)} {RandomStreet(rng)}",
                City = Pick(Cities, rng),
                PostalCode = rng.Next(10000, 99999).ToString(),
                Country = Pick(Countries, rng),
                VatNumber = $"VAT{rng.Next(10000000, 99999999)}",
                CreatedAt = DateTime.UtcNow.AddDays(-rng.Next(30, 365)),
            });
        }
        db.Clients.AddRange(clients);
        await db.SaveChangesAsync();

        // invoices spanning the last ~10 months
        var invoices = new List<Invoice>();
        var invoiceCount = 60;
        var startDate = DateTime.UtcNow.Date.AddMonths(-10);
        for (var i = 0; i < invoiceCount; i++)
        {
            var client = Pick(clients, rng);
            var issued = startDate.AddDays(rng.Next(0, 300));
            var due = issued.AddDays(rng.Next(14, 60));
            var inv = new Invoice
            {
                CompanyId = companyId,
                ClientId = client.Id,
                InvoiceNumber = $"{company.InvoicePrefix}{(company.NextInvoiceNumber + i):D4}",
                IssueDate = issued,
                DueDate = due,
                Currency = company.Currency,
                Status = InvoiceStatus.Draft,
                Notes = rng.Next(3) == 0 ? "Thanks for your business!" : null,
            };

            var lineCount = rng.Next(1, 6);
            for (var l = 0; l < lineCount; l++)
            {
                inv.Items.Add(new InvoiceItem
                {
                    Description = Pick(Services, rng),
                    Quantity = rng.Next(1, 40),
                    UnitPrice = Math.Round((decimal)(rng.NextDouble() * 280 + 20), 2),
                    TaxRate = company.DefaultVatRate,
                });
            }

            invoices.Add(inv);
        }
        db.Invoices.AddRange(invoices);
        await db.SaveChangesAsync();

        // payments + statuses
        foreach (var inv in invoices)
        {
            var roll = rng.NextDouble();
            var total = inv.Total;

            if (roll < 0.55) // paid in full
            {
                var paidOn = inv.IssueDate.AddDays(rng.Next(3, 40));
                if (paidOn > DateTime.UtcNow.Date) paidOn = DateTime.UtcNow.Date;
                db.Payments.Add(new Payment
                {
                    InvoiceId = inv.Id,
                    Amount = total,
                    PaidOn = paidOn,
                    Method = (PaymentMethod)rng.Next(0, 5),
                    Reference = $"REF-{rng.Next(100000, 999999)}",
                });
                inv.Status = InvoiceStatus.Paid;
            }
            else if (roll < 0.7) // partial
            {
                var partial = Math.Round(total * (decimal)(rng.NextDouble() * 0.6 + 0.2), 2);
                db.Payments.Add(new Payment
                {
                    InvoiceId = inv.Id,
                    Amount = partial,
                    PaidOn = inv.IssueDate.AddDays(rng.Next(3, 30)),
                    Method = (PaymentMethod)rng.Next(0, 5),
                    Reference = $"REF-{rng.Next(100000, 999999)}",
                });
                inv.Status = InvoiceStatus.PartiallyPaid;
            }
            else if (roll < 0.85) // sent, unpaid
            {
                inv.Status = inv.DueDate < DateTime.UtcNow.Date ? InvoiceStatus.Overdue : InvoiceStatus.Sent;
            }
            else if (roll < 0.95) // draft
            {
                inv.Status = InvoiceStatus.Draft;
            }
            else
            {
                inv.Status = InvoiceStatus.Cancelled;
            }
        }

        // bump invoice numbering on company
        company.NextInvoiceNumber += invoiceCount;

        // expenses
        var expenseCount = 90;
        for (var i = 0; i < expenseCount; i++)
        {
            var spentOn = DateTime.UtcNow.Date.AddDays(-rng.Next(0, 270));
            var amount = Math.Round((decimal)(rng.NextDouble() * 500 + 5), 2);
            db.Expenses.Add(new Expense
            {
                CompanyId = companyId,
                CategoryId = Pick(categories, rng).Id,
                Description = Pick(ExpenseDescriptions, rng),
                Vendor = Pick(Vendors, rng),
                SpentOn = spentOn,
                Amount = amount,
                TaxRate = rng.Next(3) == 0 ? 0 : company.DefaultVatRate,
                Currency = company.Currency,
            });
        }

        await db.SaveChangesAsync();
    }

    public async Task ClearAsync(int companyId)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var invoiceIds = await db.Invoices.Where(i => i.CompanyId == companyId).Select(i => i.Id).ToListAsync();
        if (invoiceIds.Count > 0)
        {
            await db.Payments.Where(p => invoiceIds.Contains(p.InvoiceId)).ExecuteDeleteAsync();
            await db.InvoiceItems.Where(i => invoiceIds.Contains(i.InvoiceId)).ExecuteDeleteAsync();
            await db.Invoices.Where(i => i.CompanyId == companyId).ExecuteDeleteAsync();
        }
        await db.Expenses.Where(e => e.CompanyId == companyId).ExecuteDeleteAsync();
        await db.Clients.Where(c => c.CompanyId == companyId).ExecuteDeleteAsync();
    }

    private static T Pick<T>(IList<T> list, Random rng) => list[rng.Next(list.Count)];

    private static string Slug(string input) =>
        new(input.ToLowerInvariant().Where(c => char.IsLetterOrDigit(c)).ToArray());

    private static string RandomPerson(Random rng)
    {
        string[] first = { "Alex", "Sam", "Jordan", "Casey", "Taylor", "Morgan", "Riley", "Avery", "Drew", "Quinn" };
        string[] last = { "Smith", "Johnson", "Brown", "Garcia", "Miller", "Davis", "Wilson", "Anderson", "Thomas", "Lee" };
        return $"{Pick(first, rng)} {Pick(last, rng)}";
    }

    private static string RandomStreet(Random rng)
    {
        string[] streets = { "Main St", "Oak Ave", "Pine Rd", "Maple Ln", "Cedar Blvd", "Elm St", "Park Ave", "Broadway" };
        return Pick(streets, rng);
    }
}
