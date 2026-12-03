namespace Ohrm.Core.Api;

/// <summary>An error that maps to an HTTP status and the standard error body <c>{"error":{"status","message","data"}}</c>.</summary>
public abstract class ApiException : Exception
{
    protected ApiException(int status, string message) : base(message)
    {
        Status = status;
    }

    public int Status { get; }

    /// <summary>Optional structured details (e.g. per-field validation errors).</summary>
    public virtual object? ErrorData => null;
}

/// <summary>401 - not signed in, or the session is no longer valid.</summary>
public sealed class UnauthorizedApiException : ApiException
{
    public UnauthorizedApiException(string message = "Unauthorized") : base(401, message) { }
}

/// <summary>403 - signed in but not permitted (ForbiddenException in PHP).</summary>
public sealed class ForbiddenApiException : ApiException
{
    public ForbiddenApiException(string message = "Unauthorized") : base(403, message) { }
}

/// <summary>404 - RecordNotFoundException in PHP.</summary>
public sealed class NotFoundApiException : ApiException
{
    public NotFoundApiException(string message = "Record Not Found") : base(404, message) { }
}

/// <summary>400 - BadRequestException in PHP.</summary>
public sealed class BadRequestApiException : ApiException
{
    public BadRequestApiException(string message) : base(400, message) { }
}

/// <summary>422 - InvalidParamException in PHP; carries the invalid parameter names with their messages.</summary>
public sealed class InvalidParamApiException : ApiException
{
    private readonly IReadOnlyDictionary<string, string[]> _errors;

    public InvalidParamApiException(IReadOnlyDictionary<string, string[]> errors) : base(422, "Invalid Parameter")
    {
        _errors = errors;
    }

    public InvalidParamApiException(string parameter, string message)
        : this(new Dictionary<string, string[]> { [parameter] = new[] { message } })
    {
    }

    public IReadOnlyDictionary<string, string[]> Errors => _errors;

    public override object? ErrorData => new { errors = _errors };
}
