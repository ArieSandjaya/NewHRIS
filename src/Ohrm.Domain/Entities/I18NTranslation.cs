using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_i18n_translate</c> (I18N module).</summary>
public class I18NTranslation
{
    public int Id { get; set; }
    public string? Value { get; set; }
    public bool Customized { get; set; }
    public DateTime? ModifiedAt { get; set; }
    public int? LangStringId { get; set; }
    public int? LanguageId { get; set; }
    public I18NLangString? LangString { get; set; }
    public I18NLanguage? Language { get; set; }
}
