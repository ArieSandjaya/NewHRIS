using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class BuzzPhotoEntityConfiguration : IEntityTypeConfiguration<BuzzPhoto>
{
    public void Configure(EntityTypeBuilder<BuzzPhoto> b)
    {
        b.ToTable("ohrm_buzz_photo");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.Photo).HasColumnName("photo").HasColumnType("longblob");
        b.Property(x => x.Filename).HasColumnName("filename").HasMaxLength(100);
        b.Property(x => x.FileType).HasColumnName("file_type").HasMaxLength(50);
        b.Property(x => x.Size).HasColumnName("size").HasMaxLength(20);
        b.Property(x => x.Width).HasColumnName("width").HasMaxLength(20);
        b.Property(x => x.Height).HasColumnName("height").HasMaxLength(20);
        b.Property(x => x.PostId).HasColumnName("post_id");
        b.HasOne(x => x.Post).WithMany().HasForeignKey(x => x.PostId).OnDelete(DeleteBehavior.NoAction);
    }
}
