using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_emp_license</c> (Pim module).</summary>
public class EmployeeLicense
{
    public string? LicenseNo { get; set; }
    public DateTime? LicenseIssuedDate { get; set; }
    public DateTime? LicenseExpiryDate { get; set; }
    public int LicenseId { get; set; }
    public int EmpNumber { get; set; }
    public License License { get; set; } = null!;
    public Employee Employee { get; set; } = null!;
}
