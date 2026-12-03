namespace Ohrm.Core.Authorization;

/// <summary>Facts about an employee that grant additional (computed) roles. Implemented over EF in <see cref="EfRoleFacts"/>.</summary>
public interface IRoleFacts
{
    /// <summary>Admin of at least one non-deleted project.</summary>
    Task<bool> IsProjectAdminAsync(int empNumber, CancellationToken ct = default);

    /// <summary>Hiring manager of at least one vacancy (any status).</summary>
    Task<bool> IsHiringManagerAsync(int empNumber, CancellationToken ct = default);

    /// <summary>Interviewer of at least one interview that belongs to a candidate vacancy.</summary>
    Task<bool> IsInterviewerAsync(int empNumber, CancellationToken ct = default);

    /// <summary>Supervisor of at least one employee (any row in <c>hs_hr_emp_reportto</c>).</summary>
    Task<bool> IsSupervisorAsync(int empNumber, CancellationToken ct = default);

    /// <summary>Reviewer of at least one non-deleted performance tracker.</summary>
    Task<bool> IsTrackerReviewerAsync(int empNumber, CancellationToken ct = default);
}

/// <summary>
/// Computes the full role set of a user (BasicUserRoleManager::computeUserRoles). The order is the PHP order:
/// base role, ESS, ProjectAdmin, HiringManager, Interviewer, Supervisor, Reviewer. Permissions of all roles are OR-ed.
/// </summary>
public sealed class RoleResolver
{
    private readonly IRoleFacts _facts;

    public RoleResolver(IRoleFacts facts)
    {
        _facts = facts;
    }

    public async Task<IReadOnlyList<string>> ComputeRoleNamesAsync(string baseRoleName, int? empNumber, CancellationToken ct = default)
    {
        var roles = new List<string> { baseRoleName };

        // PHP: `if (!empty($empNumber))` - both null and 0 mean "no employee".
        if (empNumber is null || empNumber.Value == 0)
        {
            return roles;
        }

        var emp = empNumber.Value;
        if (baseRoleName != RoleNames.Ess)
        {
            roles.Add(RoleNames.Ess);
        }
        if (await _facts.IsProjectAdminAsync(emp, ct))
        {
            roles.Add(RoleNames.ProjectAdmin);
        }
        if (await _facts.IsHiringManagerAsync(emp, ct))
        {
            roles.Add(RoleNames.HiringManager);
        }
        if (await _facts.IsInterviewerAsync(emp, ct))
        {
            roles.Add(RoleNames.Interviewer);
        }
        if (await _facts.IsSupervisorAsync(emp, ct))
        {
            roles.Add(RoleNames.Supervisor);
        }
        if (await _facts.IsTrackerReviewerAsync(emp, ct))
        {
            roles.Add(RoleNames.Reviewer);
        }
        return roles;
    }
}
