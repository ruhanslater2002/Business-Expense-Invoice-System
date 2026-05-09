using System.ComponentModel.DataAnnotations;

namespace Business_Expense_Invoice_System.Data.Models;

public class ExpenseCategory
{
    public int Id { get; set; }

    public int CompanyId { get; set; }
    public Company Company { get; set; } = null!;

    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(20)]
    public string? Color { get; set; }

    public List<Expense> Expenses { get; set; } = new();
}

public class Expense
{
    public int Id { get; set; }

    public int CompanyId { get; set; }
    public Company Company { get; set; } = null!;

    public int? CategoryId { get; set; }
    public ExpenseCategory? Category { get; set; }

    public DateTime SpentOn { get; set; } = DateTime.UtcNow.Date;

    [Required, MaxLength(500)]
    public string Description { get; set; } = string.Empty;

    [MaxLength(200)]
    public string? Vendor { get; set; }

    public decimal Amount { get; set; }

    public decimal TaxRate { get; set; }

    [MaxLength(10)]
    public string Currency { get; set; } = "USD";

    [MaxLength(1000)]
    public string? Notes { get; set; }

    public decimal TaxAmount => Math.Round(Amount * (TaxRate / 100m), 2);
    public decimal Total => Amount + TaxAmount;
}
