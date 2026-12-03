using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_job_title</c> (Admin module).</summary>
public class JobTitle
{
    public int Id { get; set; }
    public string JobTitleName { get; set; } = string.Empty;
    public string? JobDescription { get; set; }
    public string? Note { get; set; }
    public bool? IsDeleted { get; set; }
}
