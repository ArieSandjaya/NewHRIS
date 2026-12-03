using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_employee_work_shift</c> (Pim module).</summary>
public class EmployeeWorkShift
{
    public int WorkShiftId { get; set; }
    public int EmpNumber { get; set; }
    public WorkShift WorkShift { get; set; } = null!;
    public Employee Employee { get; set; } = null!;
}
