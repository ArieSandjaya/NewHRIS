using Microsoft.EntityFrameworkCore;
using Ohrm.Domain;

namespace Ohrm.Core.Authorization;

/// <summary>EF Core implementation of <see cref="IRoleFacts"/>; each predicate is the exact PHP DAO condition.</summary>
public sealed class EfRoleFacts : IRoleFacts
{
    /// <summary>PerformanceTracker::STATUS_TRACKER_NOT_DELETED</summary>
    private const int TrackerNotDeleted = 1;

    private readonly OhrmDbContext _db;

    public EfRoleFacts(OhrmDbContext db)
    {
        _db = db;
    }

    // ProjectDao::isProjectAdmin - project admin of a project that is not deleted
    public Task<bool> IsProjectAdminAsync(int empNumber, CancellationToken ct = default)
    {
        return _db.ProjectAdmins
            .AsNoTracking()
            .AnyAsync(pa => pa.EmpNumber == empNumber && pa.Project.Deleted == false, ct);
    }

    // VacancyDao::isHiringManager - no status filter
    public Task<bool> IsHiringManagerAsync(int empNumber, CancellationToken ct = default)
    {
        return _db.Vacancies
            .AsNoTracking()
            .AnyAsync(v => v.HiringManagerId == empNumber, ct);
    }

    // CandidateDao::isInterviewer - the interview must belong to a candidate vacancy
    public Task<bool> IsInterviewerAsync(int empNumber, CancellationToken ct = default)
    {
        return _db.InterviewInterviewers
            .AsNoTracking()
            .AnyAsync(ii => ii.InterviewerId == empNumber && ii.Interview.CandidateVacancyId != null, ct);
    }

    // EmployeeDao::isSupervisor - any reporting line; terminated subordinates are not excluded
    public Task<bool> IsSupervisorAsync(int empNumber, CancellationToken ct = default)
    {
        return _db.ReportTos
            .AsNoTracking()
            .AnyAsync(r => r.ErepSupEmpNumber == empNumber, ct);
    }

    // PerformanceTrackerDao::isTrackerReviewer - tracker must not be deleted
    public Task<bool> IsTrackerReviewerAsync(int empNumber, CancellationToken ct = default)
    {
        return _db.PerformanceTrackerReviewers
            .AsNoTracking()
            .AnyAsync(r => r.ReviewerId == empNumber && r.PerformanceTracker.Status == TrackerNotDeleted, ct);
    }
}
