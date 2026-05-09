using Microsoft.AspNetCore.Identity;
using Business_Expense_Invoice_System.Data.Models;

namespace Business_Expense_Invoice_System.Data;

public class ApplicationUser : IdentityUser
{
    public int? CompanyId { get; set; }
    public Company? Company { get; set; }

    public string? DisplayName { get; set; }
}
