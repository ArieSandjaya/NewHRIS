using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_api_permission</c> (Core module).</summary>
public class ApiPermission
{
    public int Id { get; set; }
    public string ApiName { get; set; } = string.Empty;
    public int? ModuleId { get; set; }
    public int? DataGroupId { get; set; }
    public Module? Module { get; set; }
    public DataGroup? DataGroup { get; set; }
}
