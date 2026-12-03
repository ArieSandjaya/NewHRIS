using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>hs_hr_unique_id</c> (Core module).</summary>
public class UniqueId
{
    public int Id { get; set; }
    public uint LastId { get; set; }
    public string TableName { get; set; } = string.Empty;
    public string FieldName { get; set; } = string.Empty;
}
