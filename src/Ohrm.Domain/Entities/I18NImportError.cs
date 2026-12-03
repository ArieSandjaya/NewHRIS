using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_i18n_import_error</c> (I18N module).</summary>
public class I18NImportError
{
    public int Id { get; set; }
    public int LangStringId { get; set; }
    public int LanguageId { get; set; }
    public string ErrorName { get; set; }
    public int ImportedBy { get; set; }
    public I18NLangString LangString { get; set; } = null!;
    public I18NLanguage Language { get; set; } = null!;
    public I18NError Error { get; set; } = null!;
    public Employee ImportedByNav { get; set; } = null!;
}
