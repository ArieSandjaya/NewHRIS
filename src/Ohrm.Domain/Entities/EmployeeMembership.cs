using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>hs_hr_emp_member_detail</c> (Pim module).</summary>
public class EmployeeMembership
{
    public int Id { get; set; }
    public decimal? SubscriptionFee { get; set; }
    public string? SubscriptionPaidBy { get; set; }
    public string? SubscriptionCurrency { get; set; }
    public DateTime? SubscriptionCommenceDate { get; set; }
    public DateTime? SubscriptionRenewalDate { get; set; }
    public int EmpNumber { get; set; }
    public int MembshipCode { get; set; }
    public Employee Employee { get; set; } = null!;
    public Membership Membership { get; set; } = null!;
}
