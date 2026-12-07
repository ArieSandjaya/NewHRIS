using Microsoft.EntityFrameworkCore;
using Ohrm.Domain;

namespace Ohrm.Core.Authorization;

/// <summary>MenuDao::enableModuleMenuItems: switches on the menu items whose screen belongs to the module, and their parents.</summary>
public sealed class MenuService
{
    private readonly OhrmDbContext _db;

    public MenuService(OhrmDbContext db)
    {
        _db = db;
    }

    /// <summary>Returns the number of menu items that were switched on.</summary>
    public async Task<int> EnableModuleMenuItemsAsync(string moduleName, CancellationToken ct = default)
    {
        var items = await _db.MenuItems.Where(m => m.Screen != null && m.Screen.Module.Name == moduleName).Select(m => new { m.Id, m.ParentId }).ToListAsync(ct);
        var ids = items.Select(i => i.Id).Concat(items.Where(i => i.ParentId != null).Select(i => i.ParentId!.Value)).Distinct().ToList();
        var rows = await _db.MenuItems.Where(m => ids.Contains(m.Id) && !m.Status).ToListAsync(ct);
        foreach (var row in rows)
        {
            row.Status = true;
        }
        await _db.SaveChangesAsync(ct);
        return rows.Count;
    }
}
