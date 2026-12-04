using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class EmpDirectDebitEntityConfiguration : IEntityTypeConfiguration<EmpDirectDebit>
{
    public void Configure(EntityTypeBuilder<EmpDirectDebit> b)
    {
        b.ToTable("hs_hr_emp_directdebit");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.RoutingNumber).HasColumnName("dd_routing_num");
        b.Property(x => x.Account).HasColumnName("dd_account").HasMaxLength(100);
        b.Property(x => x.Amount).HasColumnName("dd_amount").HasColumnType("decimal(11,2)");
        b.Property(x => x.AccountType).HasColumnName("dd_account_type").HasMaxLength(20);
        b.Property(x => x.TransactionType).HasColumnName("dd_transaction_type").HasMaxLength(20);
        b.Property(x => x.SalaryId).HasColumnName("salary_id");
        b.HasOne(x => x.Salary).WithMany().HasForeignKey(x => x.SalaryId).OnDelete(DeleteBehavior.Cascade);
    }
}
