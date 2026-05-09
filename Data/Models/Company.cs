using System.ComponentModel.DataAnnotations;

namespace Business_Expense_Invoice_System.Data.Models;

public class Company
{
    public int Id { get; set; }

    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(200)]
    public string? AddressLine1 { get; set; }

    [MaxLength(200)]
    public string? AddressLine2 { get; set; }

    [MaxLength(100)]
    public string? City { get; set; }

    [MaxLength(50)]
    public string? PostalCode { get; set; }

    [MaxLength(100)]
    public string? Country { get; set; }

    [MaxLength(100)]
    public string? Email { get; set; }

    [MaxLength(50)]
    public string? Phone { get; set; }

    [MaxLength(50)]
    public string? VatNumber { get; set; }

    [MaxLength(10)]
    public string Currency { get; set; } = "USD";

    public decimal DefaultVatRate { get; set; } = 20m;

    [MaxLength(50)]
    public string InvoicePrefix { get; set; } = "INV-";

    public int NextInvoiceNumber { get; set; } = 1;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<ApplicationUser> Members { get; set; } = new();
    public List<Client> Clients { get; set; } = new();
    public List<Invoice> Invoices { get; set; } = new();
    public List<Expense> Expenses { get; set; } = new();
    public List<ExpenseCategory> ExpenseCategories { get; set; } = new();
}
