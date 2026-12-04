using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class TimesheetEntityConfiguration : IEntityTypeConfiguration<Timesheet>
{
    public void Configure(EntityTypeBuilder<Timesheet> b)
    {
        b.ToTable("ohrm_timesheet");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("timesheet_id").ValueGeneratedOnAdd();
        b.Property(x => x.State).HasColumnName("state").HasMaxLength(255);
        b.Property(x => x.StartDate).HasColumnName("start_date").HasColumnType("date");
        b.Property(x => x.EndDate).HasColumnName("end_date").HasColumnType("date");
        b.Property(x => x.EmployeeId).HasColumnName("employee_id");
        b.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.NoAction);
    }
}
