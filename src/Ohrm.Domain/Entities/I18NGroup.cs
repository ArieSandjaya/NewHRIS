using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_i18n_group</c> (I18N module).</summary>
public class I18NGroup
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Title { get; set; }
}
