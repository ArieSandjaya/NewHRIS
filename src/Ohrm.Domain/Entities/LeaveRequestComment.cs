using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_leave_request_comment</c> (Leave module).</summary>
public class LeaveRequestComment
{
    public int Id { get; set; }
    public DateTime? CreatedAt { get; set; }
    public string? Comment { get; set; }
    public uint LeaveRequestId { get; set; }
    public int? CreatedById { get; set; }
    public int? CreatedByEmpNumber { get; set; }
    public LeaveRequest LeaveRequest { get; set; } = null!;
    public User? CreatedBy { get; set; }
    public Employee? CreatedByEmployee { get; set; }
}
