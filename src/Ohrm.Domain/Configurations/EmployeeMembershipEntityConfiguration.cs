using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class EmployeeMembershipEntityConfiguration : IEntityTypeConfiguration<EmployeeMembership>
{
    public void Configure(EntityTypeBuilder<EmployeeMembership> b)
    {
        b.ToTable("hs_hr_emp_member_detail");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.SubscriptionFee).HasColumnName("ememb_subscript_amount").HasColumnType("decimal(15,2)");
        b.Property(x => x.SubscriptionPaidBy).HasColumnName("ememb_subscript_ownership").HasMaxLength(20);
        b.Property(x => x.SubscriptionCurrency).HasColumnName("ememb_subs_currency").HasMaxLength(20);
        b.Property(x => x.SubscriptionCommenceDate).HasColumnName("ememb_commence_date").HasColumnType("date");
        b.Property(x => x.SubscriptionRenewalDate).HasColumnName("ememb_renewal_date").HasColumnType("date");
        b.Property(x => x.EmpNumber).HasColumnName("emp_number");
        b.Property(x => x.MembshipCode).HasColumnName("membship_code");
        b.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmpNumber).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.Membership).WithMany().HasForeignKey(x => x.MembshipCode).OnDelete(DeleteBehavior.NoAction);
    }
}
