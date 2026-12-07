using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class BuzzLinkEntityConfiguration : IEntityTypeConfiguration<BuzzLink>
{
    public void Configure(EntityTypeBuilder<BuzzLink> b)
    {
        b.ToTable("ohrm_buzz_link");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.Link).HasColumnName("link").HasColumnType("longtext");
        b.Property(x => x.OriginalLink).HasColumnName("original_link").HasColumnType("longtext");
        b.Property(x => x.PostId).HasColumnName("post_id");
        b.HasOne(x => x.Post).WithMany().HasForeignKey(x => x.PostId).OnDelete(DeleteBehavior.NoAction);
    }
}
