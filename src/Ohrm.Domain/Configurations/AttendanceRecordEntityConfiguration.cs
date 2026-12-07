using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class AttendanceRecordEntityConfiguration : IEntityTypeConfiguration<AttendanceRecord>
{
    public void Configure(EntityTypeBuilder<AttendanceRecord> b)
    {
        b.ToTable("ohrm_attendance_record");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.PunchInUtcTime).HasColumnName("punch_in_utc_time");
        b.Property(x => x.PunchInNote).HasColumnName("punch_in_note").HasMaxLength(255);
        b.Property(x => x.PunchInTimeOffset).HasColumnName("punch_in_time_offset").HasMaxLength(255);
        b.Property(x => x.PunchInTimezoneName).HasColumnName("punch_in_timezone_name").HasMaxLength(100);
        b.Property(x => x.PunchInUserTime).HasColumnName("punch_in_user_time");
        b.Property(x => x.PunchOutUtcTime).HasColumnName("punch_out_utc_time");
        b.Property(x => x.PunchOutNote).HasColumnName("punch_out_note").HasMaxLength(255);
        b.Property(x => x.PunchOutTimeOffset).HasColumnName("punch_out_time_offset").HasMaxLength(255);
        b.Property(x => x.PunchOutTimezoneName).HasColumnName("punch_out_timezone_name").HasMaxLength(100);
        b.Property(x => x.PunchOutUserTime).HasColumnName("punch_out_user_time");
        b.Property(x => x.State).HasColumnName("state").HasMaxLength(255);
        b.Property(x => x.EmployeeId).HasColumnName("employee_id");
        b.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.NoAction);
    }
}
