using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class EmployeeTerminationRecordEntityConfiguration : IEntityTypeConfiguration<EmployeeTerminationRecord>
{
    public void Configure(EntityTypeBuilder<EmployeeTerminationRecord> b)
    {
        b.ToTable("ohrm_emp_termination");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.Date).HasColumnName("termination_date").HasColumnType("date");
        b.Property(x => x.Note).HasColumnName("note").HasMaxLength(255);
        b.Property(x => x.ReasonId).HasColumnName("reason_id");
        b.Property(x => x.EmpNumber).HasColumnName("emp_number");
        b.HasOne(x => x.TerminationReason).WithMany().HasForeignKey(x => x.ReasonId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmpNumber).OnDelete(DeleteBehavior.NoAction);
    }
}
