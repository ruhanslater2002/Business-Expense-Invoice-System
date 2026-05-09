using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Business_Expense_Invoice_System.Data.Models;

namespace Business_Expense_Invoice_System.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Company> Companies => Set<Company>();
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceItem> InvoiceItems => Set<InvoiceItem>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Expense> Expenses => Set<Expense>();
    public DbSet<ExpenseCategory> ExpenseCategories => Set<ExpenseCategory>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>()
            .HasOne(u => u.Company)
            .WithMany(c => c.Members)
            .HasForeignKey(u => u.CompanyId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<Client>(b =>
        {
            b.HasIndex(x => new { x.CompanyId, x.Name });
            b.HasOne(x => x.Company).WithMany(c => c.Clients)
                .HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Invoice>(b =>
        {
            b.HasIndex(x => new { x.CompanyId, x.InvoiceNumber }).IsUnique();
            b.HasOne(x => x.Company).WithMany(c => c.Invoices)
                .HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.Client).WithMany(c => c.Invoices)
                .HasForeignKey(x => x.ClientId).OnDelete(DeleteBehavior.Restrict);
            b.Property(x => x.Status).HasConversion<int>();
        });

        builder.Entity<InvoiceItem>(b =>
        {
            b.HasOne(x => x.Invoice).WithMany(i => i.Items)
                .HasForeignKey(x => x.InvoiceId).OnDelete(DeleteBehavior.Cascade);
            b.Property(x => x.Quantity).HasPrecision(18, 4);
            b.Property(x => x.UnitPrice).HasPrecision(18, 4);
            b.Property(x => x.TaxRate).HasPrecision(5, 2);
        });

        builder.Entity<Payment>(b =>
        {
            b.HasOne(x => x.Invoice).WithMany(i => i.Payments)
                .HasForeignKey(x => x.InvoiceId).OnDelete(DeleteBehavior.Cascade);
            b.Property(x => x.Method).HasConversion<int>();
            b.Property(x => x.Amount).HasPrecision(18, 2);
        });

        builder.Entity<ExpenseCategory>(b =>
        {
            b.HasIndex(x => new { x.CompanyId, x.Name }).IsUnique();
            b.HasOne(x => x.Company).WithMany(c => c.ExpenseCategories)
                .HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Expense>(b =>
        {
            b.HasOne(x => x.Company).WithMany(c => c.Expenses)
                .HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.Category).WithMany(c => c.Expenses)
                .HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.NoAction);
            b.Property(x => x.Amount).HasPrecision(18, 2);
            b.Property(x => x.TaxRate).HasPrecision(5, 2);
        });

        builder.Entity<Company>().Property(x => x.DefaultVatRate).HasPrecision(5, 2);
    }
}
