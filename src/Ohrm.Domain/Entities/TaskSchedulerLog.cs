using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_task_scheduler_log</c> (Core module).</summary>
public class TaskSchedulerLog
{
    public int Id { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? FinishedAt { get; set; }
    public string Command { get; set; } = string.Empty;
    public string? Input { get; set; }
    public int Status { get; set; }
}
