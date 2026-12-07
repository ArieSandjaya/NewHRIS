using Microsoft.EntityFrameworkCore;
using Ohrm.Core.Api;
using Ohrm.Domain;
using Ohrm.Domain.Entities;

namespace Ohrm.Core.Admin;

// ------------------------------------------------------------------------------------------------------------------------
// Locations, following OrangeHRM 5.9.1 LocationAPI: name required <= 100 (NOT unique); countryCode required and must be an existing
// country; province/city <= 50, address/note <= 250, zipCode/phone/fax <= 30; phone only digits and + - / ( ) space. Delete is a plain
// DELETE (the database refuses when employees are assigned). List filters name/city (contains) and countryCode (exact); sort fields
// location.name, location.city, location.phone, country.countryCode, country.countryName, noOfEmployees.
// ------------------------------------------------------------------------------------------------------------------------
public sealed record LocationInput(
    string? Name, string? CountryCode, string? Province, string? City, string? Address, string? ZipCode, string? Phone, string? Fax, string? Note);

public sealed record LocationCountry(string CountryCode, string? Name, string? CountryName);

public sealed record LocationView(
    int Id, string Name, LocationCountry Country, string? Province, string? City, string? Address, string? ZipCode, string? Phone, string? Fax, string? Note,
    int NoOfEmployees);

public sealed class LocationService
{
    public static readonly IReadOnlyCollection<string> SortFields = new[]
    {
        "location.name", "location.city", "location.phone", "country.countryCode", "country.countryName", "noOfEmployees",
    };

    private static readonly System.Text.RegularExpressions.Regex PhonePattern =
        new System.Text.RegularExpressions.Regex(@"^[0-9+\-/() ]+$", System.Text.RegularExpressions.RegexOptions.Compiled | System.Text.RegularExpressions.RegexOptions.CultureInvariant);

    private readonly OhrmDbContext _db;

    public LocationService(OhrmDbContext db)
    {
        _db = db;
    }

    public async Task<PagedResult<LocationView>> ListAsync(ListQuery q, string? name, string? city, string? countryCode, CancellationToken ct = default)
    {
        IQueryable<Location> query = _db.Locations.AsNoTracking();
        if (!string.IsNullOrEmpty(name))
        {
            query = query.Where(l => l.Name.Contains(name));
        }
        if (!string.IsNullOrEmpty(city))
        {
            query = query.Where(l => l.City != null && l.City.Contains(city));
        }
        if (!string.IsNullOrEmpty(countryCode))
        {
            query = query.Where(l => l.CountryCode == countryCode);
        }
        var total = await query.CountAsync(ct);

        IOrderedQueryable<Location> ordered = q.SortField switch
        {
            "location.city" => q.Descending ? query.OrderByDescending(l => l.City) : query.OrderBy(l => l.City),
            "location.phone" => q.Descending ? query.OrderByDescending(l => l.Phone) : query.OrderBy(l => l.Phone),
            "country.countryCode" => q.Descending ? query.OrderByDescending(l => l.CountryCode) : query.OrderBy(l => l.CountryCode),
            "country.countryName" => q.Descending ? query.OrderByDescending(l => l.Country.CountryName) : query.OrderBy(l => l.Country.CountryName),
            "noOfEmployees" => q.Descending
                ? query.OrderByDescending(l => _db.EmpLocationses.Count(e => e.LocationId == l.Id))
                : query.OrderBy(l => _db.EmpLocationses.Count(e => e.LocationId == l.Id)),
            _ => q.Descending ? query.OrderByDescending(l => l.Name) : query.OrderBy(l => l.Name),
        };
        var paged = ordered.ThenBy(l => l.Id).Skip(q.Offset);
        if (!q.Unlimited)
        {
            paged = paged.Take(q.Limit);
        }
        var rows = await paged.Include(l => l.Country).ToListAsync(ct);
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
        await ValidateAsync(input, ct);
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
        await ValidateAsync(input, ct);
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

    private static void Apply(Location e, LocationInput i)
    {
        e.Name = i.Name!;
        e.CountryCode = i.CountryCode!;
        e.Province = i.Province;
        e.City = i.City;
        e.Address = i.Address;
        e.ZipCode = i.ZipCode;
        e.Phone = i.Phone;
        e.Fax = i.Fax;
        e.Note = i.Note;
    }

    private static LocationView ToView(Location l, int employees)
    {
        return new LocationView(
            l.Id, l.Name, new LocationCountry(l.CountryCode, l.Country?.Name, l.Country?.CountryName),
            l.Province, l.City, l.Address, l.ZipCode, l.Phone, l.Fax, l.Note, employees);
    }

    private async Task ValidateAsync(LocationInput i, CancellationToken ct)
    {
        var errors = new FieldErrors();
        errors.RequireString("name", i.Name, 100);
        errors.RequireString("countryCode", i.CountryCode, 2);
        errors.OptionalString("province", i.Province, 50);
        errors.OptionalString("city", i.City, 50);
        errors.OptionalString("address", i.Address, 250);
        errors.OptionalString("zipCode", i.ZipCode, 30);
        errors.OptionalString("phone", i.Phone, 30);
        errors.OptionalString("fax", i.Fax, 30);
        errors.OptionalString("note", i.Note, 250);
        if (!string.IsNullOrEmpty(i.Phone) && !PhonePattern.IsMatch(i.Phone))
        {
            errors.Add("phone", "Allows numbers and only + - / ( )");
        }
        errors.ThrowIfAny();

        var code = i.CountryCode!;
        if (!await _db.Countries.AnyAsync(c => c.CountryCode == code, ct))
        {
            errors.Add("countryCode", "Invalid");
        }
        errors.ThrowIfAny();
    }
}
