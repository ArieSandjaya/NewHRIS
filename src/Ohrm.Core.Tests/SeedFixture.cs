using System.Text.Json;
using Ohrm.Core.Authorization;

namespace Ohrm.Core.Tests;

public sealed class IdName
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public sealed class ScreenRow
{
    public int Id { get; set; }
    public int ModuleId { get; set; }
    public string ActionUrl { get; set; } = string.Empty;
}

public sealed class ScreenPermissionRow
{
    public int ScreenId { get; set; }
    public int RoleId { get; set; }
    public bool R { get; set; }
    public bool C { get; set; }
    public bool U { get; set; }
    public bool D { get; set; }
}

public sealed class DataGroupPermissionRow
{
    public int DgId { get; set; }
    public int RoleId { get; set; }
    public bool Self { get; set; }
    public bool R { get; set; }
    public bool C { get; set; }
    public bool U { get; set; }
    public bool D { get; set; }
}

public sealed class ApiPermissionRow
{
    public string ApiName { get; set; } = string.Empty;
    public int DgId { get; set; }
}

/// <summary>The authorization seed (db/seed/01_authorization.sql) as exported by tools/seed/make_golden.py.</summary>
public sealed class SeedData
{
    public List<IdName> Roles { get; set; } = new();
    public List<IdName> Modules { get; set; } = new();
    public List<ScreenRow> Screens { get; set; } = new();
    public List<ScreenPermissionRow> ScreenPermissions { get; set; } = new();
    public List<IdName> DataGroups { get; set; } = new();
    public List<DataGroupPermissionRow> DataGroupPermissions { get; set; } = new();
    public List<ApiPermissionRow> ApiPermissions { get; set; } = new();
}

/// <summary>Expected permissions computed by an independent Python implementation of the PHP rules. Values are [read, create, update, delete].</summary>
public sealed class GoldenScenario
{
    public List<string> Roles { get; set; } = new();
    public Dictionary<string, bool[]> Api { get; set; } = new();
    public Dictionary<string, bool[]> Screen { get; set; } = new();
    public Dictionary<string, bool[]> DataGroup { get; set; } = new();
}

public sealed class GoldenData
{
    public List<GoldenScenario> Scenarios { get; set; } = new();
}

public static class Fixtures
{
    private static readonly JsonSerializerOptions Options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

    public static SeedData LoadSeed() => Load<SeedData>("authz_seed.json");

    public static GoldenData LoadGolden() => Load<GoldenData>("authz_golden.json");

    private static T Load<T>(string file)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", file);
        using var stream = File.OpenRead(path);
        return JsonSerializer.Deserialize<T>(stream, Options) ?? throw new InvalidOperationException("Empty fixture " + file);
    }
}

/// <summary>An in-memory <see cref="IPermissionStore"/> answering the same questions as the EF store, from the exported seed.</summary>
public sealed class FakePermissionStore : IPermissionStore
{
    private readonly SeedData _seed;

    public FakePermissionStore(SeedData seed)
    {
        _seed = seed;
    }

    public Task<IReadOnlyList<PermissionFlags>> GetScreenPermissionRowsAsync(string module, string actionUrl, IReadOnlyCollection<string> roleNames, CancellationToken ct = default)
    {
        var roleIds = RoleIds(roleNames);
        var screenIds = ScreenIds(module, actionUrl);
        IReadOnlyList<PermissionFlags> rows = _seed.ScreenPermissions
            .Where(p => roleIds.Contains(p.RoleId) && screenIds.Contains(p.ScreenId))
            .Select(p => new PermissionFlags(p.R, p.C, p.U, p.D))
            .ToList();
        return Task.FromResult(rows);
    }

    public Task<bool> ScreenExistsAsync(string module, string actionUrl, CancellationToken ct = default)
    {
        return Task.FromResult(ScreenIds(module, actionUrl).Count > 0);
    }

    public Task<IReadOnlyList<PermissionFlags>> GetApiPermissionRowsAsync(string apiName, IReadOnlyCollection<string> roleNames, CancellationToken ct = default)
    {
        var roleIds = RoleIds(roleNames);
        var dgIds = _seed.ApiPermissions.Where(a => a.ApiName == apiName).Select(a => a.DgId).ToHashSet();
        IReadOnlyList<PermissionFlags> rows = _seed.DataGroupPermissions
            .Where(p => roleIds.Contains(p.RoleId) && dgIds.Contains(p.DgId))
            .Select(p => new PermissionFlags(p.R, p.C, p.U, p.D))
            .ToList();
        return Task.FromResult(rows);
    }

    public Task<IReadOnlyList<PermissionFlags>> GetDataGroupPermissionRowsAsync(IReadOnlyCollection<string> dataGroups, IReadOnlyCollection<string> roleNames, bool self, CancellationToken ct = default)
    {
        var roleIds = RoleIds(roleNames);
        var dgIds = _seed.DataGroups.Where(d => dataGroups.Contains(d.Name)).Select(d => d.Id).ToHashSet();
        IReadOnlyList<PermissionFlags> rows = _seed.DataGroupPermissions
            .Where(p => roleIds.Contains(p.RoleId) && dgIds.Contains(p.DgId) && p.Self == self)
            .Select(p => new PermissionFlags(p.R, p.C, p.U, p.D))
            .ToList();
        return Task.FromResult(rows);
    }

    private HashSet<int> RoleIds(IReadOnlyCollection<string> roleNames)
    {
        return _seed.Roles.Where(r => roleNames.Contains(r.Name)).Select(r => r.Id).ToHashSet();
    }

    private HashSet<int> ScreenIds(string module, string actionUrl)
    {
        var moduleIds = _seed.Modules.Where(m => m.Name == module).Select(m => m.Id).ToHashSet();
        return _seed.Screens.Where(s => s.ActionUrl == actionUrl && moduleIds.Contains(s.ModuleId)).Select(s => s.Id).ToHashSet();
    }
}
