using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Ohrm.Core.Api;
using Ohrm.Domain;
using Ohrm.Domain.Entities;

namespace Ohrm.Core.Admin;

// ------------------------------------------------------------------------------------------------------------------------
// Organization general information, following OrangeHRM 5.9.1 OrganizationAPI: name required <= 100; taxId, registrationNumber, phone,
// fax, email, country, province, city, zipCode <= 30; street1/street2 <= 100; note <= 255. country is free text (not checked against
// the country list); phone only digits and + - / ( ) space; email must look like an address. GET with no data returns an empty
// record; PUT creates the row when missing, and saving also renames the root subunit (level 0) to the organization name.
// ------------------------------------------------------------------------------------------------------------------------
public sealed record OrganizationInput(
    string? Name, string? TaxId, string? RegistrationNumber, string? Phone, string? Fax, string? Email, string? Country,
    string? Province, string? City, string? ZipCode, string? Street1, string? Street2, string? Note);

public sealed record OrganizationView(
    string Name, string? TaxId, string? RegistrationNumber, string? Phone, string? Fax, string? Email, string? Country,
    string? Province, string? City, string? ZipCode, string? Street1, string? Street2, string? Note);

public sealed class OrganizationService
{
    private static readonly Regex EmailPattern = new Regex(@"^[a-zA-Z0-9.!#$%&'*+/=?^_`{|}~-]+@[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?(?:\.[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?)+$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex PhonePattern = new Regex(@"^[0-9+\-/() ]+$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private readonly OhrmDbContext _db;

    public OrganizationService(OhrmDbContext db)
    {
        _db = db;
    }

    public async Task<OrganizationView> GetAsync(CancellationToken ct = default)
    {
        var row = await _db.Organizations.AsNoTracking().OrderBy(o => o.Id).FirstOrDefaultAsync(ct);
        return row == null
            ? new OrganizationView(string.Empty, string.Empty, string.Empty, null, null, null, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty)
            : ToView(row);
    }

    public async Task<OrganizationView> UpdateAsync(OrganizationInput i, CancellationToken ct = default)
    {
        var errors = new FieldErrors();
        errors.RequireString("name", i.Name, 100);
        errors.OptionalString("taxId", i.TaxId, 30);
        errors.OptionalString("registrationNumber", i.RegistrationNumber, 30);
        errors.OptionalString("phone", i.Phone, 30);
        errors.OptionalString("fax", i.Fax, 30);
        errors.OptionalString("email", i.Email, 30);
        errors.OptionalString("country", i.Country, 30);
        errors.OptionalString("province", i.Province, 30);
        errors.OptionalString("city", i.City, 30);
        errors.OptionalString("zipCode", i.ZipCode, 30);
        errors.OptionalString("street1", i.Street1, 100);
        errors.OptionalString("street2", i.Street2, 100);
        errors.OptionalString("note", i.Note, 255);
        if (!string.IsNullOrEmpty(i.Email) && !EmailPattern.IsMatch(i.Email))
        {
            errors.Add("email", "Expected format: admin@example.com");
        }
        if (!string.IsNullOrEmpty(i.Phone) && !PhonePattern.IsMatch(i.Phone))
        {
            errors.Add("phone", "Allows numbers and only + - / ( )");
        }
        errors.ThrowIfAny();

        var row = await _db.Organizations.OrderBy(o => o.Id).FirstOrDefaultAsync(ct);
        if (row == null)
        {
            row = new Ohrm.Domain.Entities.Organization();
            _db.Organizations.Add(row);
        }
        row.Name = i.Name!;
        row.TaxId = i.TaxId;
        row.RegistrationNumber = i.RegistrationNumber;
        row.Phone = i.Phone;
        row.Fax = i.Fax;
        row.Email = i.Email;
        row.Country = i.Country;
        row.Province = i.Province;
        row.City = i.City;
        row.ZipCode = i.ZipCode;
        row.Street1 = i.Street1;
        row.Street2 = i.Street2;
        row.Note = i.Note;

        var root = await _db.Subunits.FirstOrDefaultAsync(s => s.Level == 0, ct);
        if (root != null)
        {
            root.Name = row.Name;
        }
        await _db.SaveChangesAsync(ct);
        return ToView(row);
    }

    private static OrganizationView ToView(Ohrm.Domain.Entities.Organization o)
    {
        return new OrganizationView(o.Name, o.TaxId, o.RegistrationNumber, o.Phone, o.Fax, o.Email, o.Country, o.Province, o.City, o.ZipCode, o.Street1, o.Street2, o.Note);
    }
}
