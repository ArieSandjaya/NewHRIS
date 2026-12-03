namespace Ohrm.Core.Api;

/// <summary>Collects per-field validation messages and raises one 422 <see cref="InvalidParamApiException"/> with all of them.</summary>
public sealed class FieldErrors
{
    private readonly Dictionary<string, List<string>> _errors = new Dictionary<string, List<string>>();

    public bool Any => _errors.Count > 0;

    public void Add(string field, string message)
    {
        if (!_errors.TryGetValue(field, out var list))
        {
            list = new List<string>();
            _errors[field] = list;
        }
        list.Add(message);
    }

    /// <summary>Required string (not null, not blank) with a maximum length.</summary>
    public void RequireString(string field, string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            Add(field, "Required");
        }
        else if (value.Length > maxLength)
        {
            Add(field, "Should not exceed " + maxLength + " characters");
        }
    }

    /// <summary>Optional string with a maximum length.</summary>
    public void OptionalString(string field, string? value, int maxLength)
    {
        if (value != null && value.Length > maxLength)
        {
            Add(field, "Should not exceed " + maxLength + " characters");
        }
    }

    public void ThrowIfAny()
    {
        if (_errors.Count == 0)
        {
            return;
        }
        var result = new Dictionary<string, string[]>();
        foreach (var pair in _errors)
        {
            result[pair.Key] = pair.Value.ToArray();
        }
        throw new InvalidParamApiException(result);
    }
}
