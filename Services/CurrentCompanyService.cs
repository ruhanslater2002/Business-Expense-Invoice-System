using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.EntityFrameworkCore;
using Business_Expense_Invoice_System.Data;
using Business_Expense_Invoice_System.Data.Models;

namespace Business_Expense_Invoice_System.Services;

public class CurrentCompanyService(
    AuthenticationStateProvider authStateProvider,
    IDbContextFactory<ApplicationDbContext> dbFactory)
{
    public async Task<ApplicationUser?> GetCurrentUserAsync()
    {
        var auth = await authStateProvider.GetAuthenticationStateAsync();
        var userId = auth.User.FindFirst("sub")?.Value
                     ?? auth.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId)) return null;

        await using var db = await dbFactory.CreateDbContextAsync();
        return await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
    }

    public async Task<Company?> GetCurrentCompanyAsync()
    {
        var user = await GetCurrentUserAsync();
        if (user?.CompanyId is null) return null;

        await using var db = await dbFactory.CreateDbContextAsync();
        return await db.Companies.AsNoTracking().FirstOrDefaultAsync(c => c.Id == user.CompanyId);
    }

    public async Task<int?> GetCurrentCompanyIdAsync()
    {
        var user = await GetCurrentUserAsync();
        return user?.CompanyId;
    }

    public async Task<Company> EnsureCompanyAsync(string defaultName)
    {
        var auth = await authStateProvider.GetAuthenticationStateAsync();
        var userId = auth.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
                     ?? auth.User.FindFirst("sub")?.Value
                     ?? throw new InvalidOperationException("No user");

        await using var db = await dbFactory.CreateDbContextAsync();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId)
                   ?? throw new InvalidOperationException("User not found");

        if (user.CompanyId is not null)
        {
            return await db.Companies.FirstAsync(c => c.Id == user.CompanyId);
        }

        var company = new Company { Name = defaultName };
        db.Companies.Add(company);
        await db.SaveChangesAsync();

        // seed default expense categories
        db.ExpenseCategories.AddRange(
            new ExpenseCategory { CompanyId = company.Id, Name = "Travel", Color = "#1E88E5" },
            new ExpenseCategory { CompanyId = company.Id, Name = "Meals", Color = "#43A047" },
            new ExpenseCategory { CompanyId = company.Id, Name = "Office Supplies", Color = "#FB8C00" },
            new ExpenseCategory { CompanyId = company.Id, Name = "Software", Color = "#8E24AA" },
            new ExpenseCategory { CompanyId = company.Id, Name = "Utilities", Color = "#00897B" });

        user.CompanyId = company.Id;
        await db.SaveChangesAsync();
        return company;
    }
}
