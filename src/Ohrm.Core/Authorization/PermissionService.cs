namespace Ohrm.Core.Authorization;

/// <summary>
/// The authorization rules of OrangeHRM 5.x, reimplemented from ScreenPermissionService, DataGroupService and BasicUserRoleManager.
/// <list type="bullet">
/// <item>Screen: rows for the user's roles are OR-ed. No rows: an UNREGISTERED screen is open to every authenticated user,
/// a registered screen is denied.</item>
/// <item>API: rows of the API's data group for the user's roles are OR-ed, ignoring <c>self</c>. No rows: denied.</item>
/// <item>Data group: like API, but filtered to one <c>self</c> value.</item>
/// </list>
/// </summary>
public sealed class PermissionService
{
    private readonly IPermissionStore _store;

    public PermissionService(IPermissionStore store)
    {
        _store = store;
    }

    public async Task<ResourcePermission> GetScreenPermissionsAsync(string module, string actionUrl, IReadOnlyCollection<string> roleNames, CancellationToken ct = default)
    {
        var rows = await _store.GetScreenPermissionRowsAsync(module, actionUrl, roleNames, ct);
        if (rows.Count == 0)
        {
            var registered = await _store.ScreenExistsAsync(module, actionUrl, ct);
            return registered ? ResourcePermission.None : ResourcePermission.All;
        }
        return Combine(rows);
    }

    public async Task<ResourcePermission> GetApiPermissionsAsync(string apiName, IReadOnlyCollection<string> roleNames, CancellationToken ct = default)
    {
        if (roleNames.Count == 0)
        {
            return ResourcePermission.None;
        }
        var rows = await _store.GetApiPermissionRowsAsync(apiName, roleNames, ct);
        return Combine(rows);
    }

    public async Task<ResourcePermission> GetDataGroupPermissionsAsync(string dataGroup, IReadOnlyCollection<string> roleNames, bool self, CancellationToken ct = default)
    {
        if (roleNames.Count == 0)
        {
            return ResourcePermission.None;
        }
        var rows = await _store.GetDataGroupPermissionRowsAsync(new[] { dataGroup }, roleNames, self, ct);
        return Combine(rows);
    }

    private static ResourcePermission Combine(IReadOnlyList<PermissionFlags> rows)
    {
        var result = ResourcePermission.None;
        foreach (var row in rows)
        {
            result = result.OrWith(new ResourcePermission(row.Read, row.Create, row.Update, row.Delete));
        }
        return result;
    }
}
