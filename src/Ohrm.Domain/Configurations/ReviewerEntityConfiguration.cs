using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class ReviewerEntityConfiguration : IEntityTypeConfiguration<Reviewer>
{
    public void Configure(EntityTypeBuilder<Reviewer> b)
    {
        b.ToTable("ohrm_reviewer");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.Status).HasColumnName("status");
        b.Property(x => x.CompletedDate).HasColumnName("completed_date");
        b.Property(x => x.Comment).HasColumnName("comment").HasColumnType("longtext");
        b.Property(x => x.ReviewerGroupId).HasColumnName("reviewer_group_id");
        b.Property(x => x.ReviewId).HasColumnName("review_id");
        b.Property(x => x.EmployeeNumber).HasColumnName("employee_number");
        b.HasOne(x => x.Group).WithMany().HasForeignKey(x => x.ReviewerGroupId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.Review).WithMany().HasForeignKey(x => x.ReviewId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmployeeNumber).OnDelete(DeleteBehavior.NoAction);
    }
}
