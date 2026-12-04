using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Ohrm.Core.Api;
using Ohrm.Domain;
using Ohrm.Domain.Entities;

namespace Ohrm.Core.Admin;

// ------------------------------------------------------------------------------------------------------------------------
// Organization general information: one row created by setup (SetupService). name required <= 100; taxId, registrationNumber,
// phone, fax, email, country (a country CODE, as setup stores it), province, city, zipCode <= 30; street1/street2 <= 100; note <= 255.
// OPEN QUESTION: whether PHP also renames the root subunit when the organization name changes is not verified; it is NOT done here.
// ------------------------------------------------------------------------------------------------------------------------
public sealed record OrganizationInput(
    string? Name, string? TaxId, string? RegistrationNumber, string? Phone, string? Fax, string? Email, string? Country,
    string? Province, string? City, string? ZipCode, string? Street1, string? Street2, string? Note);

public sealed record OrganizationView(
    string Name, string? TaxId, string? RegistrationNumber, string? Phone, string? Fax, string? Email, string? Country,
    string? Province, string? City, string? ZipCode, string? Street1, string? Street2, string? Note, int NumberOfEmployees);

public sealed class OrganizationService
{
    private static readonly Regex EmailPattern = new Regex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private readonly OhrmDbContext _db;

    public OrganizationService(OhrmDbContext db)
    {
        _db = db;
    }

    public async Task<OrganizationView> GetAsync(CancellationToken ct = default)
    {
        var row = await _db.Organizations.AsNoTracking().OrderBy(o => o.Id).FirstOrDefaultAsync(ct);
        if (row == null)
        {
            throw new NotFoundApiException();
        }
        var employees = await _db.Employees.CountAsync(e => e.TerminationId == null, ct);
        return ToView(row, employees);
    }

    public async Task<OrganizationView> UpdateAsync(OrganizationInput i, CancellationToken ct = default)
    {
        var row = await _db.Organizations.OrderBy(o => o.Id).FirstOrDefaultAsync(ct);
        if (row == null)
        {
            throw new NotFoundApiException();
        }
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
        if (!string.IsNullOrWhiteSpace(i.Email) && !EmailPattern.IsMatch(i.Email.Trim()))
        {
            errors.Add("email", "Expected format: admin@example.com");
        }
        errors.ThrowIfAny();

        if (!string.IsNullOrWhiteSpace(i.Country))
        {
            var code = i.Country.Trim();
            if (!await _db.Countries.AnyAsync(c => c.CountryCode == code, ct))
            {
                throw new InvalidParamApiException("country", "Invalid");
            }
        }

        row.Name = i.Name!.Trim();
        row.TaxId = Clean(i.TaxId);
        row.RegistrationNumber = Clean(i.RegistrationNumber);
        row.Phone = Clean(i.Phone);
        row.Fax = Clean(i.Fax);
        row.Email = Clean(i.Email);
        row.Country = Clean(i.Country);
        row.Province = Clean(i.Province);
        row.City = Clean(i.City);
        row.ZipCode = Clean(i.ZipCode);
        row.Street1 = Clean(i.Street1);
        row.Street2 = Clean(i.Street2);
        row.Note = Clean(i.Note);
        await _db.SaveChangesAsync(ct);
        return await GetAsync(ct);
    }

    private static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    private static OrganizationView ToView(Organization o, int employees)
    {
        return new OrganizationView(o.Name, o.TaxId, o.RegistrationNumber, o.Phone, o.Fax, o.Email, o.Country, o.Province, o.City, o.ZipCode, o.Street1, o.Street2, o.Note, employees);
    }
}
