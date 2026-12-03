using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_workflow_state_machine</c> (Core module).</summary>
public class WorkflowStateMachine
{
    public long Id { get; set; }
    public string Workflow { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string ResultingState { get; set; } = string.Empty;
    public string? RolesToNotify { get; set; }
    public int Priority { get; set; }
}
