using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class LeaveCommentEntityConfiguration : IEntityTypeConfiguration<LeaveComment>
{
    public void Configure(EntityTypeBuilder<LeaveComment> b)
    {
        b.ToTable("ohrm_leave_comment");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.CreatedAt).HasColumnName("created");
        b.Property(x => x.Comment).HasColumnName("comments").HasMaxLength(255);
        b.Property(x => x.LeaveId).HasColumnName("leave_id");
        b.Property(x => x.CreatedById).HasColumnName("created_by_id");
        b.Property(x => x.CreatedByEmpNumber).HasColumnName("created_by_emp_number");
        b.HasOne(x => x.Leave).WithMany().HasForeignKey(x => x.LeaveId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.CreatedBy).WithMany().HasForeignKey(x => x.CreatedById).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.CreatedByEmployee).WithMany().HasForeignKey(x => x.CreatedByEmpNumber).OnDelete(DeleteBehavior.NoAction);
    }
}
