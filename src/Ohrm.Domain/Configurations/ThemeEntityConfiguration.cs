using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class ThemeEntityConfiguration : IEntityTypeConfiguration<Theme>
{
    public void Configure(EntityTypeBuilder<Theme> b)
    {
        b.ToTable("ohrm_theme");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("theme_id").ValueGeneratedOnAdd();
        b.Property(x => x.Name).HasColumnName("theme_name").HasMaxLength(100);
        b.Property(x => x.Variables).HasColumnName("variables").HasColumnType("longtext");
        b.Property(x => x.ClientLogo).HasColumnName("client_logo").HasColumnType("longblob");
        b.Property(x => x.ClientLogoFilename).HasColumnName("client_logo_filename").HasMaxLength(100);
        b.Property(x => x.ClientLogoFileType).HasColumnName("client_logo_file_type").HasMaxLength(100);
        b.Property(x => x.ClientLogoFileSize).HasColumnName("client_logo_file_size");
        b.Property(x => x.ClientBanner).HasColumnName("client_banner").HasColumnType("longblob");
        b.Property(x => x.ClientBannerFilename).HasColumnName("client_banner_filename").HasMaxLength(100);
        b.Property(x => x.ClientBannerFileType).HasColumnName("client_banner_file_type").HasMaxLength(100);
        b.Property(x => x.ClientBannerFileSize).HasColumnName("client_banner_file_size");
        b.Property(x => x.LoginBanner).HasColumnName("login_banner").HasColumnType("longblob");
        b.Property(x => x.LoginBannerFilename).HasColumnName("login_banner_filename").HasMaxLength(100);
        b.Property(x => x.LoginBannerFileType).HasColumnName("login_banner_file_type").HasMaxLength(100);
        b.Property(x => x.LoginBannerFileSize).HasColumnName("login_banner_file_size");
        b.Property(x => x.ShowSocialMediaIcons).HasColumnName("show_social_media_icons");
    }
}
