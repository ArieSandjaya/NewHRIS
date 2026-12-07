using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class OpenIdProviderEntityConfiguration : IEntityTypeConfiguration<OpenIdProvider>
{
    public void Configure(EntityTypeBuilder<OpenIdProvider> b)
    {
        b.ToTable("ohrm_openid_provider");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.ProviderName).HasColumnName("provider_name").HasMaxLength(40);
        b.Property(x => x.ProviderUrl).HasColumnName("provider_url").HasMaxLength(2000);
        b.Property(x => x.Status).HasColumnName("status");
        b.Property(x => x.RequireVerifiedEmail).HasColumnName("require_verified_email");
        b.Property(x => x.RequireMatchingSubject).HasColumnName("require_matching_subject");
    }
}
