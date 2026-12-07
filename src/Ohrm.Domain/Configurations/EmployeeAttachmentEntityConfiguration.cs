using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class EmployeeAttachmentEntityConfiguration : IEntityTypeConfiguration<EmployeeAttachment>
{
    public void Configure(EntityTypeBuilder<EmployeeAttachment> b)
    {
        b.ToTable("hs_hr_emp_attachment");
        b.HasKey(x => new { x.EmpNumber, x.AttachId });
        b.Property(x => x.AttachId).HasColumnName("eattach_id").ValueGeneratedNever();
        b.Property(x => x.Description).HasColumnName("eattach_desc").HasMaxLength(200);
        b.Property(x => x.Filename).HasColumnName("eattach_filename").HasMaxLength(100);
        b.Property(x => x.Size).HasColumnName("eattach_size");
        b.Property(x => x.Attachment).HasColumnName("eattach_attachment").HasColumnType("longblob");
        b.Property(x => x.FileType).HasColumnName("eattach_type").HasMaxLength(200);
        b.Property(x => x.Screen).HasColumnName("screen").HasMaxLength(100);
        b.Property(x => x.AttachedBy).HasColumnName("attached_by");
        b.Property(x => x.AttachedByName).HasColumnName("attached_by_name").HasMaxLength(200);
        b.Property(x => x.AttachedTime).HasColumnName("attached_time");
        b.Property(x => x.EmpNumber).HasColumnName("emp_number");
        b.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmpNumber).OnDelete(DeleteBehavior.NoAction);
    }
}
