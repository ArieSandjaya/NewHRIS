using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>hs_hr_emp_locations</c> (Pim module).</summary>
public class EmpLocations
{
    public int EmpNumber { get; set; }
    public int LocationId { get; set; }
    public Employee Employee { get; set; } = null!;
    public Location Location { get; set; } = null!;
}
