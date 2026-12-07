using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class EmployeeSalaryEntityConfiguration : IEntityTypeConfiguration<EmployeeSalary>
{
    public void Configure(EntityTypeBuilder<EmployeeSalary> b)
    {
        b.ToTable("hs_hr_emp_basicsalary");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.Amount).HasColumnName("ebsal_basic_salary").HasMaxLength(512);
        b.Property(x => x.SalaryName).HasColumnName("salary_component").HasMaxLength(100);
        b.Property(x => x.Comment).HasColumnName("comments").HasMaxLength(255);
        b.Property(x => x.EmpNumber).HasColumnName("emp_number");
        b.Property(x => x.SalGrdCode).HasColumnName("sal_grd_code");
        b.Property(x => x.CurrencyId).HasColumnName("currency_id");
        b.Property(x => x.PayperiodCode).HasColumnName("payperiod_code");
        b.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmpNumber).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.PayGrade).WithMany().HasForeignKey(x => x.SalGrdCode).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.CurrencyType).WithMany().HasForeignKey(x => x.CurrencyId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.PayPeriod).WithMany().HasForeignKey(x => x.PayperiodCode).OnDelete(DeleteBehavior.NoAction);
    }
}
