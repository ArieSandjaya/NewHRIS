using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class TimesheetActionLogEntityConfiguration : IEntityTypeConfiguration<TimesheetActionLog>
{
    public void Configure(EntityTypeBuilder<TimesheetActionLog> b)
    {
        b.ToTable("ohrm_timesheet_action_log");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("timesheet_action_log_id").ValueGeneratedOnAdd();
        b.Property(x => x.Action).HasColumnName("action").HasMaxLength(255);
        b.Property(x => x.Comment).HasColumnName("comment").HasMaxLength(255);
        b.Property(x => x.Date).HasColumnName("date_time").HasColumnType("date");
        b.Property(x => x.PerformedBy).HasColumnName("performed_by");
        b.Property(x => x.TimesheetId).HasColumnName("timesheet_id");
        b.HasOne(x => x.PerformedUser).WithMany().HasForeignKey(x => x.PerformedBy).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.Timesheet).WithMany().HasForeignKey(x => x.TimesheetId).OnDelete(DeleteBehavior.NoAction);
    }
}
