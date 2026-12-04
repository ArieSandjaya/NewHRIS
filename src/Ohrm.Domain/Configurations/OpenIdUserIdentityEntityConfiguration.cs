using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class OpenIdUserIdentityEntityConfiguration : IEntityTypeConfiguration<OpenIdUserIdentity>
{
    public void Configure(EntityTypeBuilder<OpenIdUserIdentity> b)
    {
        b.ToTable("ohrm_openid_user_identity");
        b.HasKey(x => new { x.UserId, x.ProviderId });
        b.Property(x => x.UserIdentity).HasColumnName("user_identity").HasMaxLength(255);
        b.Property(x => x.UserId).HasColumnName("user_id");
        b.Property(x => x.ProviderId).HasColumnName("provider_id");
        b.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.OpenIdProvider).WithMany().HasForeignKey(x => x.ProviderId).OnDelete(DeleteBehavior.NoAction);
    }
}
