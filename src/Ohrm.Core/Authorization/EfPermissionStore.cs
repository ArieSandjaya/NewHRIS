using Microsoft.EntityFrameworkCore;
using Ohrm.Domain;

namespace Ohrm.Core.Authorization;

/// <summary>EF Core implementation of <see cref="IPermissionStore"/> over the OrangeHRM authorization tables.</summary>
public sealed class EfPermissionStore : IPermissionStore
{
    private readonly OhrmDbContext _db;

    public EfPermissionStore(OhrmDbContext db)
    {
        _db = db;
    }

    /// <summary>Projection target: nullable flags exactly as stored.</summary>
    private sealed class FlagRow
    {
        public bool? CanRead { get; set; }
        public bool? CanCreate { get; set; }
        public bool? CanUpdate { get; set; }
        public bool? CanDelete { get; set; }
    }

    public async Task<IReadOnlyList<PermissionFlags>> GetScreenPermissionRowsAsync(string module, string actionUrl, IReadOnlyCollection<string> roleNames, CancellationToken ct = default)
    {
        var names = roleNames.ToList();
        var rows = await _db.ScreenPermissions
            .AsNoTracking()
            .Where(p => names.Contains(p.UserRole.Name) && p.Screen.ActionUrl == actionUrl && p.Screen.Module.Name == module)
            .Select(p => new FlagRow { CanRead = p.CanRead, CanCreate = p.CanCreate, CanUpdate = p.CanUpdate, CanDelete = p.CanDelete })
            .ToListAsync(ct);
        return ToFlags(rows);
    }

    public Task<bool> ScreenExistsAsync(string module, string actionUrl, CancellationToken ct = default)
    {
        return _db.Screens
            .AsNoTracking()
            .AnyAsync(s => s.ActionUrl == actionUrl && s.Module.Name == module, ct);
    }

    public async Task<IReadOnlyList<PermissionFlags>> GetApiPermissionRowsAsync(string apiName, IReadOnlyCollection<string> roleNames, CancellationToken ct = default)
    {
        var names = roleNames.ToList();
        var rows = await _db.DataGroupPermissions
            .AsNoTracking()
            .Where(p => p.UserRole != null
                        && names.Contains(p.UserRole.Name)
                        && _db.ApiPermissions.Any(a => a.ApiName == apiName && a.DataGroupId == p.DataGroupId))
            .Select(p => new FlagRow { CanRead = p.CanRead, CanCreate = p.CanCreate, CanUpdate = p.CanUpdate, CanDelete = p.CanDelete })
            .ToListAsync(ct);
        return ToFlags(rows);
    }

    public async Task<IReadOnlyList<PermissionFlags>> GetDataGroupPermissionRowsAsync(IReadOnlyCollection<string> dataGroups, IReadOnlyCollection<string> roleNames, bool self, CancellationToken ct = default)
    {
        var names = roleNames.ToList();
        var groups = dataGroups.ToList();
        var rows = await _db.DataGroupPermissions
            .AsNoTracking()
            .Where(p => p.UserRole != null
                        && p.DataGroup != null
                        && names.Contains(p.UserRole.Name)
                        && groups.Contains(p.DataGroup.Name)
                        && p.Self == self)
            .Select(p => new FlagRow { CanRead = p.CanRead, CanCreate = p.CanCreate, CanUpdate = p.CanUpdate, CanDelete = p.CanDelete })
            .ToListAsync(ct);
        return ToFlags(rows);
    }

    // NULL flags are false, as in the PHP entities.
    private static IReadOnlyList<PermissionFlags> ToFlags(List<FlagRow> rows)
    {
        var result = new List<PermissionFlags>(rows.Count);
        foreach (var r in rows)
        {
            result.Add(new PermissionFlags(r.CanRead == true, r.CanCreate == true, r.CanUpdate == true, r.CanDelete == true));
        }
        return result;
    }
}
