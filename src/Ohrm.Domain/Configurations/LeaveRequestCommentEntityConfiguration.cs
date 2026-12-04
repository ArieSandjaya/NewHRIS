using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class LeaveRequestCommentEntityConfiguration : IEntityTypeConfiguration<LeaveRequestComment>
{
    public void Configure(EntityTypeBuilder<LeaveRequestComment> b)
    {
        b.ToTable("ohrm_leave_request_comment");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.CreatedAt).HasColumnName("created");
        b.Property(x => x.Comment).HasColumnName("comments").HasMaxLength(255);
        b.Property(x => x.LeaveRequestId).HasColumnName("leave_request_id");
        b.Property(x => x.CreatedById).HasColumnName("created_by_id");
        b.Property(x => x.CreatedByEmpNumber).HasColumnName("created_by_emp_number");
        b.HasOne(x => x.LeaveRequest).WithMany().HasForeignKey(x => x.LeaveRequestId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.CreatedBy).WithMany().HasForeignKey(x => x.CreatedById).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.CreatedByEmployee).WithMany().HasForeignKey(x => x.CreatedByEmpNumber).OnDelete(DeleteBehavior.NoAction);
    }
}
