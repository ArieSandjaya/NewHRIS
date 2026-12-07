using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class LeaveRequestEntityConfiguration : IEntityTypeConfiguration<LeaveRequest>
{
    public void Configure(EntityTypeBuilder<LeaveRequest> b)
    {
        b.ToTable("ohrm_leave_request");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.DateApplied).HasColumnName("date_applied").HasColumnType("date");
        b.Property(x => x.LeaveTypeId).HasColumnName("leave_type_id");
        b.Property(x => x.EmpNumber).HasColumnName("emp_number");
        b.HasOne(x => x.LeaveType).WithMany().HasForeignKey(x => x.LeaveTypeId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmpNumber).OnDelete(DeleteBehavior.NoAction);
    }
}
