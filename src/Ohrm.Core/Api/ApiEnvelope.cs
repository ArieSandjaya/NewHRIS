namespace Ohrm.Core.Api;

/// <summary>Success body: <c>{"data": ..., "meta": {...}, "rels": [...]}</c> (OrangeHRM API v2 envelope).</summary>
public sealed class ApiEnvelope<T>
{
    public ApiEnvelope(T data, IDictionary<string, object?> meta, IList<object> rels)
    {
        Data = data;
        Meta = meta;
        Rels = rels;
    }

    public T Data { get; }

    public IDictionary<string, object?> Meta { get; }

    public IList<object> Rels { get; }
}

public static class ApiResponse
{
    public static ApiEnvelope<T> Ok<T>(T data)
    {
        return new ApiEnvelope<T>(data, new Dictionary<string, object?>(), new List<object>());
    }

    /// <summary>Success body with extra meta entries (for example leavePeriodDefined).</summary>
    public static ApiEnvelope<T> Ok<T>(T data, IDictionary<string, object?> meta)
    {
        return new ApiEnvelope<T>(data, meta, new List<object>());
    }

    /// <summary>List body; <c>meta.total</c> is the total number of rows ignoring limit/offset.</summary>
    public static ApiEnvelope<IReadOnlyList<T>> List<T>(IReadOnlyList<T> items, int total)
    {
        var meta = new Dictionary<string, object?> { ["total"] = total };
        return new ApiEnvelope<IReadOnlyList<T>>(items, meta, new List<object>());
    }
}

/// <summary>Error body: <c>{"error": {"status": 422, "message": "...", "data": ...}}</c>.</summary>
public sealed class ApiErrorEnvelope
{
    public ApiErrorEnvelope(int status, string message, object? data = null)
    {
        Error = new ApiErrorBody(status, message, data);
    }

    public ApiErrorBody Error { get; }
}

public sealed class ApiErrorBody
{
    public ApiErrorBody(int status, string message, object? data)
    {
        Status = status;
        Message = message;
        Data = data;
    }

    public int Status { get; }

    public string Message { get; }

    public object? Data { get; }
}
