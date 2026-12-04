using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class OAuthAuthorizationCodeEntityConfiguration : IEntityTypeConfiguration<OAuthAuthorizationCode>
{
    public void Configure(EntityTypeBuilder<OAuthAuthorizationCode> b)
    {
        b.ToTable("ohrm_oauth2_authorization_code");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.AuthCode).HasColumnName("authorization_code").HasMaxLength(255);
        b.Property(x => x.ClientId).HasColumnName("client_id");
        b.Property(x => x.UserId).HasColumnName("user_id");
        b.Property(x => x.RedirectUri).HasColumnName("redirect_uri").HasMaxLength(2000);
        b.Property(x => x.ExpiryDateTime).HasColumnName("expiry_date_time_utc");
        b.Property(x => x.Revoked).HasColumnName("revoked");
    }
}
