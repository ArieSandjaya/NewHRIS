using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class BuzzLikeOnCommentEntityConfiguration : IEntityTypeConfiguration<BuzzLikeOnComment>
{
    public void Configure(EntityTypeBuilder<BuzzLikeOnComment> b)
    {
        b.ToTable("ohrm_buzz_like_on_comment");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.LikedAtUtc).HasColumnName("like_utc_time");
        b.Property(x => x.CommentId).HasColumnName("comment_id");
        b.Property(x => x.EmployeeNumber).HasColumnName("employee_number");
        b.HasOne(x => x.Comment).WithMany().HasForeignKey(x => x.CommentId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmployeeNumber).OnDelete(DeleteBehavior.NoAction);
    }
}
