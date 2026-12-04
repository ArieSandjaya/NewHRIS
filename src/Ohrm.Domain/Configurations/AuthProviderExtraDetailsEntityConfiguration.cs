using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class AuthProviderExtraDetailsEntityConfiguration : IEntityTypeConfiguration<AuthProviderExtraDetails>
{
    public void Configure(EntityTypeBuilder<AuthProviderExtraDetails> b)
    {
        b.ToTable("ohrm_auth_provider_extra_details");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.ClientId).HasColumnName("client_id").HasColumnType("longtext");
        b.Property(x => x.ClientSecret).HasColumnName("client_secret").HasMaxLength(512);
        b.Property(x => x.ProviderId).HasColumnName("provider_id");
        b.HasOne(x => x.OpenIdProvider).WithMany().HasForeignKey(x => x.ProviderId).OnDelete(DeleteBehavior.NoAction);
    }
}
