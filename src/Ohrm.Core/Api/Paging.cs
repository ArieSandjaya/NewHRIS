namespace Ohrm.Core.Api;

/// <summary>A page of rows plus the total number of matching rows (<c>meta.total</c>).</summary>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Total);

public static class IdList
{
    public const int MaxIds = 1000;

    /// <summary>Validates the <c>ids</c> body of a bulk-delete request: required, non-empty, all positive, at most <see cref="MaxIds"/>; duplicates are removed.</summary>
    public static IReadOnlyList<int> Require(IReadOnlyList<int>? ids)
    {
        var errors = new FieldErrors();
        if (ids == null || ids.Count == 0)
        {
            errors.Add("ids", "Required");
        }
        else if (ids.Count > MaxIds)
        {
            errors.Add("ids", "Should not contain more than " + MaxIds + " ids");
        }
        else if (ids.Any(i => i <= 0))
        {
            errors.Add("ids", "Should contain positive integers only");
        }
        errors.ThrowIfAny();
        return ids!.Distinct().ToList();
    }
}
