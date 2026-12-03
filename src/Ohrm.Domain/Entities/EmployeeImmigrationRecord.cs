using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>hs_hr_emp_passport</c> (Pim module).</summary>
public class EmployeeImmigrationRecord
{
    public decimal RecordId { get; set; }
    public string Number { get; set; } = string.Empty;
    public DateTime? IssuedDate { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public string? Comment { get; set; }
    public short? Type { get; set; }
    public string? Status { get; set; }
    public DateTime? ReviewDate { get; set; }
    public string? CountryCode { get; set; }
    public int EmpNumber { get; set; }
    public Employee Employee { get; set; } = null!;
}
