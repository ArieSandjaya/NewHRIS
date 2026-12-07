using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class EmpContractEntityConfiguration : IEntityTypeConfiguration<EmpContract>
{
    public void Configure(EntityTypeBuilder<EmpContract> b)
    {
        b.ToTable("hs_hr_emp_contract_extend");
        b.HasKey(x => new { x.EmpNumber, x.ContractId });
        b.Property(x => x.ContractId).HasColumnName("econ_extend_id").HasColumnType("decimal(10,0)").ValueGeneratedNever();
        b.Property(x => x.StartDate).HasColumnName("econ_extend_start_date");
        b.Property(x => x.EndDate).HasColumnName("econ_extend_end_date");
        b.Property(x => x.EmpNumber).HasColumnName("emp_number");
        b.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmpNumber).OnDelete(DeleteBehavior.NoAction);
    }
}
