using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_user_auth_provider</c> (Authentication module).</summary>
public class UserAuthProvider
{
    public int Id { get; set; }
    public int Type { get; set; }
    public string? LdapUserHash { get; set; }
    public string? LdapUserDN { get; set; }
    public string? LdapUserUniqueId { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = null!;
}
