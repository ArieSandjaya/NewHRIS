using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_i18n_language</c> (I18N module).</summary>
public class I18NLanguage
{
    public int Id { get; set; }
    public string? Name { get; set; }
    public string Code { get; set; } = string.Empty;
    public bool? Enabled { get; set; }
    public bool? Added { get; set; }
    public DateTime? ModifiedAt { get; set; }
}
