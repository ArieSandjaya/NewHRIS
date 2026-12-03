using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_leave_comment</c> (Leave module).</summary>
public class LeaveComment
{
    public int Id { get; set; }
    public DateTime? CreatedAt { get; set; }
    public string? Comment { get; set; }
    public int LeaveId { get; set; }
    public int? CreatedById { get; set; }
    public int? CreatedByEmpNumber { get; set; }
    public Leave Leave { get; set; } = null!;
    public User? CreatedBy { get; set; }
    public Employee? CreatedByEmployee { get; set; }
}
