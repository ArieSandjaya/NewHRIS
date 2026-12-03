using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_registration_event_queue</c> (Core module).</summary>
public class RegistrationEventQueue
{
    public int Id { get; set; }
    public int EventType { get; set; }
    public bool Published { get; set; }
    public DateTime? EventTime { get; set; }
    public DateTime? PublishTime { get; set; }
    public string? Data { get; set; }
}
