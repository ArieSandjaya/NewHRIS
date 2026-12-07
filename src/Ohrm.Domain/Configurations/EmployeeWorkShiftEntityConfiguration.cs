using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class EmployeeWorkShiftEntityConfiguration : IEntityTypeConfiguration<EmployeeWorkShift>
{
    public void Configure(EntityTypeBuilder<EmployeeWorkShift> b)
    {
        b.ToTable("ohrm_employee_work_shift");
        b.HasKey(x => new { x.WorkShiftId, x.EmpNumber });
        b.Property(x => x.WorkShiftId).HasColumnName("work_shift_id");
        b.Property(x => x.EmpNumber).HasColumnName("emp_number");
        b.HasOne(x => x.WorkShift).WithMany().HasForeignKey(x => x.WorkShiftId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmpNumber).OnDelete(DeleteBehavior.NoAction);
    }
}
