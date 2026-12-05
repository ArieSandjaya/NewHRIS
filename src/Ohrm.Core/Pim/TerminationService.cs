using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Ohrm.Core.Admin;
using Ohrm.Core.Api;
using Ohrm.Domain;
using Ohrm.Domain.Entities;

namespace Ohrm.Core.Pim;

public sealed record TerminationInput(string? Date, int? ReasonId, string? Note);

public sealed record TerminationView(int Id, string Date, IdName? Reason, string? Note);

// ------------------------------------------------------------------------------------------------------------------------
// Termination of employment. Terminate: the employee must not be terminated yet, date (yyyy-MM-dd) and reason are required, note <= 250;
// an employee cannot terminate themselves. It writes the ohrm_emp_termination row and sets hs_hr_employee.termination_id (a terminated
// employee can no longer log in, see LoginService). Activate (re-employ) removes the row and clears termination_id.
// ------------------------------------------------------------------------------------------------------------------------
public sealed class TerminationService
{
    public const int NoteMax = 250;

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
            t.Id, t.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            t.ReasonId == null ? null : new IdName(t.ReasonId.Value, t.TerminationReason?.Name ?? string.Empty), t.Note);
    }

    /// <summary>The termination record of the employee, or null when the employee is not terminated.</summary>
    public async Task<TerminationView?> GetAsync(Actor actor, int empNumber, CancellationToken ct = default)
    {
        await _access.RequireAsync(actor, PimDataGroups.Termination, empNumber, Operation.Read, ct);
        var record = await _db.EmployeeTerminationRecords.AsNoTracking().Include(t => t.TerminationReason)
            .FirstOrDefaultAsync(t => t.EmpNumber == empNumber, ct);
        return record == null ? null : ToView(record);
    }

    public async Task<TerminationView> TerminateAsync(Actor actor, int empNumber, TerminationInput input, CancellationToken ct = default)
    {
        await _access.RequireAsync(actor, PimDataGroups.Termination, empNumber, Operation.Create, ct);
        if (actor.IsSelf(empNumber))
        {
            throw new BadRequestApiException("Cannot terminate your own employment");
        }
        var employee = await _db.Employees.FirstOrDefaultAsync(e => e.EmpNumber == empNumber && e.PurgedAt == null, ct);
        if (employee == null)
        {
            throw new NotFoundApiException();
        }
        if (employee.TerminationId != null)
        {
            throw new BadRequestApiException("The employee is already terminated");
        }

        var errors = new FieldErrors();
        DateTime date = default;
        if (string.IsNullOrWhiteSpace(input.Date))
        {
            errors.Add("date", "Required");
        }
        else if (!EmployeeRules.TryParseDate(input.Date.Trim(), out date))
        {
            errors.Add("date", "Should be a date in yyyy-MM-dd format");
        }
        if (input.ReasonId == null)
        {
            errors.Add("terminationReasonId", "Required");
        }
        errors.OptionalString("note", input.Note, NoteMax);
        errors.ThrowIfAny();
        if (!await _db.TerminationReasons.AnyAsync(r => r.Id == input.ReasonId, ct))
        {
            throw new InvalidParamApiException("terminationReasonId", "Invalid");
        }

        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        var record = new EmployeeTerminationRecord
        {
            EmpNumber = empNumber,
            Date = date,
            ReasonId = input.ReasonId,
            Note = string.IsNullOrWhiteSpace(input.Note) ? null : input.Note.Trim(),
        };
        _db.EmployeeTerminationRecords.Add(record);
        await _db.SaveChangesAsync(ct);
        employee.TerminationId = record.Id;
        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        var saved = await _db.EmployeeTerminationRecords.AsNoTracking().Include(t => t.TerminationReason).FirstAsync(t => t.Id == record.Id, ct);
        return ToView(saved);
    }

    public async Task ActivateAsync(Actor actor, int empNumber, CancellationToken ct = default)
    {
        await _access.RequireAsync(actor, PimDataGroups.Termination, empNumber, Operation.Delete, ct);
        var employee = await _db.Employees.FirstOrDefaultAsync(e => e.EmpNumber == empNumber && e.PurgedAt == null, ct);
        if (employee == null)
        {
            throw new NotFoundApiException();
        }
        if (employee.TerminationId == null)
        {
            throw new BadRequestApiException("The employee is not terminated");
        }
        var records = await _db.EmployeeTerminationRecords.Where(t => t.EmpNumber == empNumber).ToListAsync(ct);

        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        employee.TerminationId = null;
        await _db.SaveChangesAsync(ct);
        _db.EmployeeTerminationRecords.RemoveRange(records);
        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }
}

// ------------------------------------------------------------------------------------------------------------------------
// Reporting methods and termination reasons: name-only configuration lists (ReportingMethodConfigurationAPI,
// TerminationReasonConfigurationAPI), same rules as the Admin name lists; the name is <= 100 characters and unique.
// ------------------------------------------------------------------------------------------------------------------------
public sealed class ReportingMethodService : NamedService<ReportingMethod>
{
    public ReportingMethodService(OhrmDbContext db) : base(db, 100) { }
    protected override int GetId(ReportingMethod e) => e.Id;
    protected override string GetName(ReportingMethod e) => e.Name;
    protected override void SetName(ReportingMethod e, string name) => e.Name = name;
}

public sealed class TerminationReasonService : NamedService<TerminationReason>
{
    public TerminationReasonService(OhrmDbContext db) : base(db, 100) { }
    protected override int GetId(TerminationReason e) => e.Id;
    protected override string GetName(TerminationReason e) => e.Name ?? string.Empty;
    protected override void SetName(TerminationReason e, string name) => e.Name = name;
}
