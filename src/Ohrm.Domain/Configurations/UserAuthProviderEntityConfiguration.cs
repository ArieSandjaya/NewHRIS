using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class UserAuthProviderEntityConfiguration : IEntityTypeConfiguration<UserAuthProvider>
{
    public void Configure(EntityTypeBuilder<UserAuthProvider> b)
    {
        b.ToTable("ohrm_user_auth_provider");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.Type).HasColumnName("provider_type");
        b.Property(x => x.LdapUserHash).HasColumnName("ldap_user_hash").HasMaxLength(255);
        b.Property(x => x.LdapUserDN).HasColumnName("ldap_user_dn").HasMaxLength(255);
        b.Property(x => x.LdapUserUniqueId).HasColumnName("ldap_user_unique_id").HasMaxLength(255);
        b.Property(x => x.UserId).HasColumnName("user_id");
        b.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.NoAction);
    }
}
