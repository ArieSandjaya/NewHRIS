using System.Globalization;

namespace Ohrm.Core.Api;

/// <summary>
/// Paging and sorting parameters of list endpoints: <c>limit</c> (default 50), <c>offset</c> (default 0), <c>sortField</c>, <c>sortOrder</c> (ASC/DESC).
/// Unlike the PHP original, the sort field must be on an explicit whitelist (it is never used as a raw column name) and
/// <c>limit</c> is capped. <c>limit=0</c> ("all rows" in PHP) is only accepted by endpoints that opt in, which is meant for small reference tables.
/// </summary>
public sealed class ListQuery
{
    public const int DefaultLimit = 50;
    public const int MaxLimit = 1000;

    private ListQuery(int limit, int offset, string sortField, bool descending)
    {
        Limit = limit;
        Offset = offset;
        SortField = sortField;
        Descending = descending;
    }

    /// <summary>Page size; 0 means unlimited (only possible when the endpoint allows it).</summary>
    public int Limit { get; }

    public int Offset { get; }

    public string SortField { get; }

    public bool Descending { get; }

    public bool Unlimited => Limit == 0;

    public static ListQuery Parse(
        string? limit,
        string? offset,
        string? sortField,
        string? sortOrder,
        IReadOnlyCollection<string> allowedSortFields,
        string defaultSortField,
        bool allowUnlimited = false,
        bool defaultDescending = false)
    {
        var errors = new Dictionary<string, string[]>();

        var limitValue = DefaultLimit;
        if (!string.IsNullOrEmpty(limit))
        {
            if (!int.TryParse(limit, NumberStyles.None, CultureInfo.InvariantCulture, out limitValue))
            {
                errors["limit"] = new[] { "Should be a non-negative integer" };
            }
            else if (limitValue == 0 && !allowUnlimited)
            {
                errors["limit"] = new[] { "Should be between 1 and " + MaxLimit };
            }
            else if (limitValue > MaxLimit)
            {
                errors["limit"] = new[] { "Should be between 1 and " + MaxLimit };
            }
        }

        var offsetValue = 0;
        if (!string.IsNullOrEmpty(offset) && !int.TryParse(offset, NumberStyles.None, CultureInfo.InvariantCulture, out offsetValue))
        {
            errors["offset"] = new[] { "Should be a non-negative integer" };
        }

        var field = defaultSortField;
        if (!string.IsNullOrEmpty(sortField))
        {
            if (allowedSortFields.Contains(sortField))
            {
                field = sortField;
            }
            else
            {
                errors["sortField"] = new[] { "Should be one of: " + string.Join(", ", allowedSortFields) };
            }
        }

        var descending = defaultDescending;
        if (!string.IsNullOrEmpty(sortOrder))
        {
            if (string.Equals(sortOrder, "DESC", StringComparison.OrdinalIgnoreCase))
            {
                descending = true;
            }
            else if (!string.Equals(sortOrder, "ASC", StringComparison.OrdinalIgnoreCase))
            {
                errors["sortOrder"] = new[] { "Should be ASC or DESC" };
            }
        }

        if (errors.Count > 0)
        {
            throw new InvalidParamApiException(errors);
        }
        return new ListQuery(limitValue, offsetValue, field, descending);
    }
}
