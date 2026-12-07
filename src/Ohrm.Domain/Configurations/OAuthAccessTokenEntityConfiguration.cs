using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class OAuthAccessTokenEntityConfiguration : IEntityTypeConfiguration<OAuthAccessToken>
{
    public void Configure(EntityTypeBuilder<OAuthAccessToken> b)
    {
        b.ToTable("ohrm_oauth2_access_token");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.AccessToken).HasColumnName("access_token").HasMaxLength(255);
        b.Property(x => x.ClientId).HasColumnName("client_id");
        b.Property(x => x.UserId).HasColumnName("user_id");
        b.Property(x => x.ExpiryDateTime).HasColumnName("expiry_date_time_utc");
        b.Property(x => x.Revoked).HasColumnName("revoked");
    }
}
