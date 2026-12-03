using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_expense</c> (Claim module).</summary>
public class ClaimExpense
{
    public int Id { get; set; }
    public DateTime? Date { get; set; }
    public decimal? Amount { get; set; }
    public string? Note { get; set; }
    public bool IsDeleted { get; set; }
    public int? ExpenseTypeId { get; set; }
    public int? RequestId { get; set; }
    public ExpenseType? ExpenseType { get; set; }
    public ClaimRequest? ClaimRequest { get; set; }
}
