using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class TimesheetItemEntityConfiguration : IEntityTypeConfiguration<TimesheetItem>
{
    public void Configure(EntityTypeBuilder<TimesheetItem> b)
    {
        b.ToTable("ohrm_timesheet_item");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("timesheet_item_id").ValueGeneratedOnAdd();
        b.Property(x => x.Date).HasColumnName("date").HasColumnType("date");
        b.Property(x => x.Duration).HasColumnName("duration");
        b.Property(x => x.Comment).HasColumnName("comment").HasColumnType("longtext");
        b.Property(x => x.TimesheetId).HasColumnName("timesheet_id");
        b.Property(x => x.ProjectId).HasColumnName("project_id");
        b.Property(x => x.ActivityId).HasColumnName("activity_id");
        b.Property(x => x.EmployeeId).HasColumnName("employee_id");
        b.HasOne(x => x.Timesheet).WithMany().HasForeignKey(x => x.TimesheetId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.Project).WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.ProjectActivity).WithMany().HasForeignKey(x => x.ActivityId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.NoAction);
    }
}
