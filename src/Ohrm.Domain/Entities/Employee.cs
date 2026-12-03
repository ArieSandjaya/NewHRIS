using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>hs_hr_employee</c> (Pim module).</summary>
public class Employee
{
    public int EmpNumber { get; set; }
    public string? EmployeeId { get; set; }
    public string LastName { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string MiddleName { get; set; } = string.Empty;
    public string? NickName { get; set; }
    public short? Smoker { get; set; }
    public string? EthnicRaceCode { get; set; }
    public DateTime? Birthday { get; set; }
    public short? Gender { get; set; }
    public string? MaritalStatus { get; set; }
    public string? SsnNumber { get; set; }
    public string? SinNumber { get; set; }
    public string? OtherId { get; set; }
    public string? DrivingLicenseNo { get; set; }
    public DateTime? DrivingLicenseExpiredDate { get; set; }
    public string? MilitaryService { get; set; }
    public string? Street1 { get; set; }
    public string? Street2 { get; set; }
    public string? City { get; set; }
    public string? Country { get; set; }
    public string? Province { get; set; }
    public string? Zipcode { get; set; }
    public string? HomeTelephone { get; set; }
    public string? Mobile { get; set; }
    public string? WorkTelephone { get; set; }
    public string? WorkEmail { get; set; }
    public string? SalaryGradeCode { get; set; }
    public DateTime? JoinedDate { get; set; }
    public string? OtherEmail { get; set; }
    public string? Custom1 { get; set; }
    public string? Custom2 { get; set; }
    public string? Custom3 { get; set; }
    public string? Custom4 { get; set; }
    public string? Custom5 { get; set; }
    public string? Custom6 { get; set; }
    public string? Custom7 { get; set; }
    public string? Custom8 { get; set; }
    public string? Custom9 { get; set; }
    public string? Custom10 { get; set; }
    public DateTime? PurgedAt { get; set; }
    public int? NationCode { get; set; }
    public int? EmpStatus { get; set; }
    public int? JobTitleCode { get; set; }
    public int? EeoCatCode { get; set; }
    public int? WorkStation { get; set; }
    public int? TerminationId { get; set; }
    public Nationality? Nationality { get; set; }
    public EmploymentStatus? EmpStatusNav { get; set; }
    public JobTitle? JobTitle { get; set; }
    public JobCategory? JobCategory { get; set; }
    public Subunit? SubDivision { get; set; }
    public EmployeeTerminationRecord? EmployeeTerminationRecord { get; set; }
}
