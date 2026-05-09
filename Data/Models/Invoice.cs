using System.ComponentModel.DataAnnotations;

namespace Business_Expense_Invoice_System.Data.Models;

public enum InvoiceStatus
{
    Draft = 0,
    Sent = 1,
    PartiallyPaid = 2,
    Paid = 3,
    Overdue = 4,
    Cancelled = 5,
}

public class Invoice
{
    public int Id { get; set; }

    public int CompanyId { get; set; }
    public Company Company { get; set; } = null!;

    public int ClientId { get; set; }
    public Client Client { get; set; } = null!;

    [Required, MaxLength(50)]
    public string InvoiceNumber { get; set; } = string.Empty;

    public DateTime IssueDate { get; set; } = DateTime.UtcNow.Date;

    public DateTime DueDate { get; set; } = DateTime.UtcNow.Date.AddDays(30);

    public InvoiceStatus Status { get; set; } = InvoiceStatus.Draft;

    [MaxLength(10)]
    public string Currency { get; set; } = "USD";

    [MaxLength(2000)]
    public string? Notes { get; set; }

    public List<InvoiceItem> Items { get; set; } = new();
    public List<Payment> Payments { get; set; } = new();

    public decimal Subtotal => Items.Sum(i => i.LineSubtotal);
    public decimal TaxTotal => Items.Sum(i => i.LineTax);
    public decimal Total => Subtotal + TaxTotal;
    public decimal AmountPaid => Payments.Sum(p => p.Amount);
    public decimal Balance => Total - AmountPaid;
}

public class InvoiceItem
{
    public int Id { get; set; }

    public int InvoiceId { get; set; }
    public Invoice Invoice { get; set; } = null!;

    [Required, MaxLength(500)]
    public string Description { get; set; } = string.Empty;

    public decimal Quantity { get; set; } = 1m;

    public decimal UnitPrice { get; set; }

    public decimal TaxRate { get; set; }

    public decimal LineSubtotal => Math.Round(Quantity * UnitPrice, 2);
    public decimal LineTax => Math.Round(LineSubtotal * (TaxRate / 100m), 2);
    public decimal LineTotal => LineSubtotal + LineTax;
}
