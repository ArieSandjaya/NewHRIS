using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class EmployeeSubscriptionEntityConfiguration : IEntityTypeConfiguration<EmployeeSubscription>
{
    public void Configure(EntityTypeBuilder<EmployeeSubscription> b)
    {
        b.ToTable("ohrm_employee_subscription");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.EmployeeId).HasColumnName("employee_id");
        b.Property(x => x.Status).HasColumnName("status");
        b.Property(x => x.CreatedAt).HasColumnName("created_at");
    }
}
