using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_work_week</c> (Leave module).</summary>
public class WorkWeek
{
    public uint Id { get; set; }
    public uint Monday { get; set; }
    public uint Tuesday { get; set; }
    public uint Wednesday { get; set; }
    public uint Thursday { get; set; }
    public uint Friday { get; set; }
    public uint Saturday { get; set; }
    public uint Sunday { get; set; }
    public uint? OperationalCountryId { get; set; }
    public OperationalCountry? OperationalCountry { get; set; }
}
