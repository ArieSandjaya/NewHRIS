using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class BuzzCommentEntityConfiguration : IEntityTypeConfiguration<BuzzComment>
{
    public void Configure(EntityTypeBuilder<BuzzComment> b)
    {
        b.ToTable("ohrm_buzz_comment");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.NumOfLikes).HasColumnName("number_of_likes");
        b.Property(x => x.Text).HasColumnName("comment_text").HasColumnType("longtext");
        b.Property(x => x.CreatedAtUtc).HasColumnName("comment_utc_time");
        b.Property(x => x.UpdatedAtUtc).HasColumnName("updated_utc_time");
        b.Property(x => x.ShareId).HasColumnName("share_id");
        b.Property(x => x.EmployeeNumber).HasColumnName("employee_number");
        b.HasOne(x => x.Share).WithMany().HasForeignKey(x => x.ShareId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmployeeNumber).OnDelete(DeleteBehavior.NoAction);
    }
}
