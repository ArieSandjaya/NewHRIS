using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_i18n_error</c> (I18N module).</summary>
public class I18NError
{
    public string Name { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}
