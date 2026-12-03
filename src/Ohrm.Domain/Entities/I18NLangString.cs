using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_i18n_lang_string</c> (I18N module).</summary>
public class I18NLangString
{
    public int Id { get; set; }
    public string UnitId { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string? Note { get; set; }
    public string? Version { get; set; }
    public int? GroupId { get; set; }
    public I18NGroup? Group { get; set; }
}
