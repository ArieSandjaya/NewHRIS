using Microsoft.EntityFrameworkCore;
using Ohrm.Core.Api;
using Ohrm.Domain;
using Ohrm.Domain.Entities;

namespace Ohrm.Core.Admin;

// ------------------------------------------------------------------------------------------------------------------------
// Locations. name <= 110 (unique), countryCode required and must exist; province/city <= 60, address/note <= 255,
// zipCode/phone/fax <= 35. Hard delete; a location with employees (ohrm_emp_locations) cannot be deleted.
// ------------------------------------------------------------------------------------------------------------------------
public sealed record LocationInput(
    string? Name, string? CountryCode, string? Province, string? City, string? Address, string? ZipCode, string? Phone, string? Fax, string? Note);

public sealed record LocationView(
    int Id, string Name, string CountryCode, string? CountryName, string? Province, string? City, string? Address, string? ZipCode, string? Phone, string? Fax, string? Note,
    int NumberOfEmployees);

public sealed class LocationService
{
    public static readonly IReadOnlyCollection<string> SortFields = new[] { "name", "city", "country" };

    private readonly OhrmDbContext _db;

    public LocationService(OhrmDbContext db)
    {
        _db = db;
    }

    public async Task<PagedResult<LocationView>> ListAsync(ListQuery q, string? name, string? city, string? countryCode, CancellationToken ct = default)
    {
        IQueryable<Location> query = _db.Locations.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(name))
        {
            var n = name.Trim();
            query = query.Where(l => l.Name.Contains(n));
        }
        if (!string.IsNullOrWhiteSpace(city))
        {
            var c = city.Trim();
            query = query.Where(l => l.City != null && l.City.Contains(c));
        }
        if (!string.IsNullOrWhiteSpace(countryCode))
        {
            var cc = countryCode.Trim();
            query = query.Where(l => l.CountryCode == cc);
        }
        var total = await query.CountAsync(ct);

        query = q.SortField switch
        {
            "city" => q.Descending ? query.OrderByDescending(l => l.City) : query.OrderBy(l => l.City),
            "country" => q.Descending ? query.OrderByDescending(l => l.Country.CountryName) : query.OrderBy(l => l.Country.CountryName),
            _ => q.Descending ? query.OrderByDescending(l => l.Name) : query.OrderBy(l => l.Name),
        };
        query = query.Skip(q.Offset);
        if (!q.Unlimited)
        {
            query = query.Take(q.Limit);
        }
        var rows = await query.Include(l => l.Country).ToListAsync(ct);
        var ids = rows.Select(r => r.Id).ToList();
        var counts = await _db.EmpLocationses.Where(e => ids.Contains(e.LocationId)).GroupBy(e => e.LocationId)
            .Select(g => new { LocationId = g.Key, Count = g.Count() }).ToListAsync(ct);
        var countById = counts.ToDictionary(c => c.LocationId, c => c.Count);
        return new PagedResult<LocationView>(rows.Select(r => ToView(r, countById.GetValueOrDefault(r.Id))).ToList(), total);
    }

    public async Task<LocationView> GetAsync(int id, CancellationToken ct = default)
    {
        var row = await _db.Locations.AsNoTracking().Include(l => l.Country).FirstOrDefaultAsync(l => l.Id == id, ct);
        if (row == null)
        {
            throw new NotFoundApiException();
        }
        var count = await _db.EmpLocationses.CountAsync(e => e.LocationId == id, ct);
        return ToView(row, count);
    }

    public async Task<LocationView> CreateAsync(LocationInput input, CancellationToken ct = default)
    {
        await ValidateAsync(input, null, ct);
        var entity = new Location();
        Apply(entity, input);
        _db.Locations.Add(entity);
        await _db.SaveChangesAsync(ct);
        return await GetAsync(entity.Id, ct);
    }

    public async Task<LocationView> UpdateAsync(int id, LocationInput input, CancellationToken ct = default)
    {
        var entity = await _db.Locations.FirstOrDefaultAsync(l => l.Id == id, ct);
        if (entity == null)
        {
            throw new NotFoundApiException();
        }
        await ValidateAsync(input, id, ct);
        Apply(entity, input);
        await _db.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    public async Task<IReadOnlyList<int>> DeleteAsync(IReadOnlyList<int> ids, CancellationToken ct = default)
    {
        var idList = ids.ToList();
        var rows = await _db.Locations.Where(l => idList.Contains(l.Id)).ToListAsync(ct);
        if (rows.Count == 0)
        {
            throw new NotFoundApiException();
        }
        var inUse = await _db.EmpLocationses.AnyAsync(e => idList.Contains(e.LocationId), ct);
        if (inUse)
        {
            throw new BadRequestApiException("Cannot delete: the location has employees");
        }
        _db.Locations.RemoveRange(rows);
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            throw new BadRequestApiException("Cannot delete: the record is in use");
        }
        return rows.Select(r => r.Id).ToList();
    }

    private static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    private static void Apply(Location e, LocationInput i)
    {
        e.Name = i.Name!.Trim();
        e.CountryCode = i.CountryCode!.Trim();
        e.Province = Clean(i.Province);
        e.City = Clean(i.City);
        e.Address = Clean(i.Address);
        e.ZipCode = Clean(i.ZipCode);
        e.Phone = Clean(i.Phone);
        e.Fax = Clean(i.Fax);
        e.Note = Clean(i.Note);
    }

    private static LocationView ToView(Location l, int employees)
    {
        return new LocationView(l.Id, l.Name, l.CountryCode, l.Country?.CountryName, l.Province, l.City, l.Address, l.ZipCode, l.Phone, l.Fax, l.Note, employees);
    }

    private async Task ValidateAsync(LocationInput i, int? ignoreId, CancellationToken ct)
    {
        var errors = new FieldErrors();
        errors.RequireString("name", i.Name, 110);
        errors.RequireString("countryCode", i.CountryCode, 2);
        errors.OptionalString("province", i.Province, 60);
        errors.OptionalString("city", i.City, 60);
        errors.OptionalString("address", i.Address, 255);
        errors.OptionalString("zipCode", i.ZipCode, 35);
        errors.OptionalString("phone", i.Phone, 35);
        errors.OptionalString("fax", i.Fax, 35);
        errors.OptionalString("note", i.Note, 255);
        errors.ThrowIfAny();

        var code = i.CountryCode!.Trim();
        if (!await _db.Countries.AnyAsync(c => c.CountryCode == code, ct))
        {
            errors.Add("countryCode", "Invalid");
        }
        var name = i.Name!.Trim();
        if (await _db.Locations.AnyAsync(l => l.Name == name && (ignoreId == null || l.Id != ignoreId), ct))
        {
            errors.Add("name", "Already exists");
        }
        errors.ThrowIfAny();
    }
}
