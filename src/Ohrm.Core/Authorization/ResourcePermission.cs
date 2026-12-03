namespace Ohrm.Core.Authorization;

/// <summary>
/// CRUD permission on a screen, API or data group. Mirrors OrangeHRM's <c>ResourcePermission</c>.
/// Combining the permissions of several roles is always a logical OR (<see cref="OrWith"/>).
/// </summary>
public readonly record struct ResourcePermission(bool CanRead, bool CanCreate, bool CanUpdate, bool CanDelete)
{
    public static readonly ResourcePermission None = new(false, false, false, false);
    public static readonly ResourcePermission All = new(true, true, true, true);

    public ResourcePermission OrWith(ResourcePermission other) =>
        new(CanRead || other.CanRead, CanCreate || other.CanCreate, CanUpdate || other.CanUpdate, CanDelete || other.CanDelete);

    public ResourcePermission AndWith(ResourcePermission other) =>
        new(CanRead && other.CanRead, CanCreate && other.CanCreate, CanUpdate && other.CanUpdate, CanDelete && other.CanDelete);

    /// <summary>HTTP method to required permission, as in ApiAuthorizationSubscriber. Unsupported methods are never permitted.</summary>
    public bool Allows(string httpMethod) => httpMethod.ToUpperInvariant() switch
    {
        "GET" => CanRead,
        "POST" => CanCreate,
        "PUT" => CanUpdate,
        "DELETE" => CanDelete,
        _ => false,
    };
}
