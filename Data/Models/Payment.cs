using System.ComponentModel.DataAnnotations;

namespace Business_Expense_Invoice_System.Data.Models;

public enum PaymentMethod
{
    BankTransfer = 0,
    Card = 1,
    Cash = 2,
    Check = 3,
    Other = 4,
}

public class Payment
{
    public int Id { get; set; }

    public int InvoiceId { get; set; }
    public Invoice Invoice { get; set; } = null!;

    public DateTime PaidOn { get; set; } = DateTime.UtcNow.Date;

    public decimal Amount { get; set; }

    public PaymentMethod Method { get; set; } = PaymentMethod.BankTransfer;

    [MaxLength(200)]
    public string? Reference { get; set; }

    [MaxLength(1000)]
    public string? Notes { get; set; }
}
