using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_leave_period_history</c> (Leave module).</summary>
public class LeavePeriodHistory
{
    public int Id { get; set; }
    public int StartMonth { get; set; }
    public int StartDay { get; set; }
    public DateTime CreatedAt { get; set; }
}
