namespace Ohrm.Core.Authorization;

/// <summary>Role names as stored in <c>ohrm_user_role.name</c> (the 7 predefined roles).</summary>
public static class RoleNames
{
    public const string Admin = "Admin";
    public const string Ess = "ESS";
    public const string Supervisor = "Supervisor";
    public const string ProjectAdmin = "ProjectAdmin";
    public const string Interviewer = "Interviewer";
    public const string HiringManager = "HiringManager";
    public const string Reviewer = "Reviewer";
}

/// <summary>One row of permission flags (NULL flags in the database are treated as false, like the PHP entities).</summary>
public sealed record PermissionFlags(bool Read, bool Create, bool Update, bool Delete);

/// <summary>Read access to the authorization tables. Kept behind an interface so the rules can be tested without a database.</summary>
public interface IPermissionStore
{
    /// <summary>Rows of <c>ohrm_user_role_screen</c> for (module, action url) restricted to the given role names.</summary>
    Task<IReadOnlyList<PermissionFlags>> GetScreenPermissionRowsAsync(string module, string actionUrl, IReadOnlyCollection<string> roleNames, CancellationToken ct = default);

    /// <summary>Whether a screen is registered in <c>ohrm_screen</c> (regardless of roles).</summary>
    Task<bool> ScreenExistsAsync(string module, string actionUrl, CancellationToken ct = default);

    /// <summary>
    /// Rows of <c>ohrm_user_role_data_group</c> for the data group(s) attached to the API in <c>ohrm_api_permission</c>.
    /// Both <c>self</c> variants are returned (the API gate ignores <c>self</c>).
    /// </summary>
    Task<IReadOnlyList<PermissionFlags>> GetApiPermissionRowsAsync(string apiName, IReadOnlyCollection<string> roleNames, CancellationToken ct = default);

    /// <summary>Rows of <c>ohrm_user_role_data_group</c> for the named data groups, restricted to roles and one <c>self</c> value.</summary>
    Task<IReadOnlyList<PermissionFlags>> GetDataGroupPermissionRowsAsync(IReadOnlyCollection<string> dataGroups, IReadOnlyCollection<string> roleNames, bool self, CancellationToken ct = default);
}
