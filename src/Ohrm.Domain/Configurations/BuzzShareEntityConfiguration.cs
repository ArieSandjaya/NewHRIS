using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class BuzzShareEntityConfiguration : IEntityTypeConfiguration<BuzzShare>
{
    public void Configure(EntityTypeBuilder<BuzzShare> b)
    {
        b.ToTable("ohrm_buzz_share");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.NumOfLikes).HasColumnName("number_of_likes");
        b.Property(x => x.NumOfComments).HasColumnName("number_of_comments");
        b.Property(x => x.Type).HasColumnName("type");
        b.Property(x => x.Text).HasColumnName("text").HasColumnType("longtext");
        b.Property(x => x.CreatedAtUtc).HasColumnName("share_utc_time");
        b.Property(x => x.UpdatedAtUtc).HasColumnName("updated_utc_time");
        b.Property(x => x.PostId).HasColumnName("post_id");
        b.Property(x => x.EmployeeNumber).HasColumnName("employee_number");
        b.HasOne(x => x.Post).WithMany().HasForeignKey(x => x.PostId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmployeeNumber).OnDelete(DeleteBehavior.NoAction);
    }
}
