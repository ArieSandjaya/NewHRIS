using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class LeaveEntityConfiguration : IEntityTypeConfiguration<Leave>
{
    public void Configure(EntityTypeBuilder<Leave> b)
    {
        b.ToTable("ohrm_leave");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.Date).HasColumnName("date").HasColumnType("date");
        b.Property(x => x.LengthHours).HasColumnName("length_hours").HasColumnType("decimal(6,2)");
        b.Property(x => x.LengthDays).HasColumnName("length_days").HasColumnType("decimal(6,4)");
        b.Property(x => x.Status).HasColumnName("status");
        b.Property(x => x.StartTime).HasColumnName("start_time");
        b.Property(x => x.EndTime).HasColumnName("end_time");
        b.Property(x => x.DurationType).HasColumnName("duration_type");
        b.Property(x => x.LeaveRequestId).HasColumnName("leave_request_id");
        b.Property(x => x.LeaveTypeId).HasColumnName("leave_type_id");
        b.Property(x => x.EmpNumber).HasColumnName("emp_number");
        b.HasOne(x => x.LeaveRequest).WithMany().HasForeignKey(x => x.LeaveRequestId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.LeaveType).WithMany().HasForeignKey(x => x.LeaveTypeId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmpNumber).OnDelete(DeleteBehavior.NoAction);
    }
}
