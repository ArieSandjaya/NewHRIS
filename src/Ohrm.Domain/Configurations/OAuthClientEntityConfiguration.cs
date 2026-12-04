using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class OAuthClientEntityConfiguration : IEntityTypeConfiguration<OAuthClient>
{
    public void Configure(EntityTypeBuilder<OAuthClient> b)
    {
        b.ToTable("ohrm_oauth2_client");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(255);
        b.Property(x => x.ClientId).HasColumnName("client_id").HasMaxLength(255);
        b.Property(x => x.ClientSecret).HasColumnName("client_secret").HasMaxLength(255);
        b.Property(x => x.RedirectUri).HasColumnName("redirect_uri").HasMaxLength(2000);
        b.Property(x => x.Confidential).HasColumnName("is_confidential");
        b.Property(x => x.Enabled).HasColumnName("enabled");
    }
}
