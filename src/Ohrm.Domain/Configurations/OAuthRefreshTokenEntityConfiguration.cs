using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class OAuthRefreshTokenEntityConfiguration : IEntityTypeConfiguration<OAuthRefreshToken>
{
    public void Configure(EntityTypeBuilder<OAuthRefreshToken> b)
    {
        b.ToTable("ohrm_oauth2_refresh_token");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.RefreshToken).HasColumnName("refresh_token").HasMaxLength(255);
        b.Property(x => x.AccessToken).HasColumnName("access_token").HasMaxLength(255);
        b.Property(x => x.ExpiryDateTime).HasColumnName("expiry_date_time_utc");
        b.Property(x => x.Revoked).HasColumnName("revoked");
    }
}
