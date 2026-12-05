using Ohrm.Core.Authentication;

namespace Ohrm.Core.Authorization;

/// <summary>The signed-in user together with the full (computed) role set of the request.</summary>
public sealed record Actor(AuthUser User, IReadOnlyList<string> Roles)
{
    public int? OwnEmpNumber => User.EmpNumber is > 0 ? User.EmpNumber : null;

    public bool IsSelf(int empNumber) => OwnEmpNumber == empNumber;
}
