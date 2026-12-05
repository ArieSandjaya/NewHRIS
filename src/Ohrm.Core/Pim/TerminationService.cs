using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Ohrm.Core.Admin;
using Ohrm.Core.Api;
using Ohrm.Core.Authorization;
using Ohrm.Domain;
using Ohrm.Domain.Entities;

namespace Ohrm.Core.Pim;

public sealed record TerminationInput(string? Date, int? TerminationReasonId, string? Note);

public sealed record TerminationView(int Id, string? Note, string Date, IdName? TerminationReason);

// ------------------------------------------------------------------------------------------------------------------------
// Terminations, following OrangeHRM 5.9.1 EmployeeTerminationAPI. The employee must be accessible (422 otherwise). POST creates a
// record (date yyyy-MM-dd required, terminationReasonId required, note <= 255) and makes it the employee's current termination record;
// there is no "already terminated" check. PUT /terminations/{id} edits a record. DELETE re-activates: it only clears the employee's
// current termination record and keeps the record as history. There is no list endpoint (501).
// ------------------------------------------------------------------------------------------------------------------------
public sealed class TerminationService
{
    public const int NoteMax = 255;

    private readonly OhrmDbContext _db;
    private readonly EmployeeAccessService _access;

    public TerminationService(OhrmDbContext db, EmployeeAccessService access)
    {
        _db = db;
        _access = access;
    }

    private static TerminationView ToView(EmployeeTerminationRecord t)
    {
        return new TerminationView(
            t.Id, t.Note, t.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            t.ReasonId == null ? null : new IdName(t.ReasonId.Value, t.TerminationReason?.Name ?? string.Empty));
    }

    public async Task<TerminationView> GetAsync(Actor actor, int empNumber, int id, CancellationToken ct = default)
    {
        await _access.RequireAccessibleAsync(actor, empNumber, "empNumber", ct);
        var record = await _db.EmployeeTerminationRecords.AsNoTracking().Include(t => t.TerminationReason).FirstOrDefaultAsync(t => t.Id == id, ct);
        return record == null ? throw new NotFoundApiException() : ToView(record);
    }

    private async Task<DateTime> ValidateAsync(TerminationInput input, CancellationToken ct)
    {
        var errors = new FieldErrors();
        DateTime date = default;
        if (string.IsNullOrEmpty(input.Date))
        {
            errors.Add("date", "Required");
        }
        else if (!EmployeeRules.TryParseDate(input.Date, out date))
        {
            errors.Add("date", "Should be a date in yyyy-MM-dd format");
        }
        if (input.TerminationReasonId is null or <= 0)
        {
            errors.Add("terminationReasonId", "Required");
        }
        errors.OptionalString("note", input.Note, NoteMax);
        errors.ThrowIfAny();
        if (!await _db.TerminationReasons.AnyAsync(r => r.Id == input.TerminationReasonId, ct))
        {
            throw new InvalidParamApiException("terminationReasonId", "Invalid");
        }
        return date;
    }

    public async Task<TerminationView> TerminateAsync(Actor actor, int empNumber, TerminationInput input, CancellationToken ct = default)
    {
        await _access.RequireAccessibleAsync(actor, empNumber, "empNumber", ct);
        var date = await ValidateAsync(input, ct);
        var employee = await _db.Employees.FirstOrDefaultAsync(e => e.EmpNumber == empNumber, ct);
        if (employee == null)
        {
            throw new NotFoundApiException();
        }
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        var record = new EmployeeTerminationRecord { EmpNumber = empNumber, Date = date, ReasonId = input.TerminationReasonId, Note = input.Note };
        _db.EmployeeTerminationRecords.Add(record);
        await _db.SaveChangesAsync(ct);
        employee.TerminationId = record.Id;
        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return await GetAsync(actor, empNumber, record.Id, ct);
    }

    public async Task<TerminationView> UpdateAsync(Actor actor, int empNumber, int id, TerminationInput input, CancellationToken ct = default)
    {
        await _access.RequireAccessibleAsync(actor, empNumber, "empNumber", ct);
        var date = await ValidateAsync(input, ct);
        var record = await _db.EmployeeTerminationRecords.FirstOrDefaultAsync(t => t.Id == id, ct);
        if (record == null)
        {
            throw new NotFoundApiException();
        }
        record.Date = date;
        record.ReasonId = input.TerminationReasonId;
        record.Note = input.Note;
        await _db.SaveChangesAsync(ct);
        return await GetAsync(actor, empNumber, id, ct);
    }

    /// <summary>DELETE /terminations: re-activate. Returns the record that was current.</summary>
    public async Task<TerminationView> ActivateAsync(Actor actor, int empNumber, CancellationToken ct = default)
    {
        await _access.RequireAccessibleAsync(actor, empNumber, "empNumber", ct);
        var employee = await _db.Employees.FirstOrDefaultAsync(e => e.EmpNumber == empNumber, ct);
        if (employee == null || employee.TerminationId == null)
        {
            throw new NotFoundApiException();
        }
        var record = await _db.EmployeeTerminationRecords.AsNoTracking().Include(t => t.TerminationReason).FirstAsync(t => t.Id == employee.TerminationId, ct);
        employee.TerminationId = null;
        await _db.SaveChangesAsync(ct);
        return ToView(record);
    }
}

// ------------------------------------------------------------------------------------------------------------------------
// Reporting methods and termination reasons: name-only configuration lists (ReportingMethodConfigurationAPI,
// TerminationReasonConfigurationAPI); the name is <= 100 characters and unique; sortable by rm.name / tr.name.
// ------------------------------------------------------------------------------------------------------------------------
public sealed class ReportingMethodService : NamedService<ReportingMethod>
{
    public ReportingMethodService(OhrmDbContext db) : base(db, 100, "rm.name") { }
    protected override int GetId(ReportingMethod e) => e.Id;
    protected override string GetName(ReportingMethod e) => e.Name;
    protected override void SetName(ReportingMethod e, string name) => e.Name = name;
}

public sealed class TerminationReasonService : NamedService<TerminationReason>
{
    public TerminationReasonService(OhrmDbContext db) : base(db, 100, "tr.name") { }
    protected override int GetId(TerminationReason e) => e.Id;
    protected override string GetName(TerminationReason e) => e.Name ?? string.Empty;
    protected override void SetName(TerminationReason e, string name) => e.Name = name;
}
