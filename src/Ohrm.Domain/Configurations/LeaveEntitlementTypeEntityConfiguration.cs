using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class LeaveEntitlementTypeEntityConfiguration : IEntityTypeConfiguration<LeaveEntitlementType>
{
    public void Configure(EntityTypeBuilder<LeaveEntitlementType> b)
    {
        b.ToTable("ohrm_leave_entitlement_type");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(50);
        b.Property(x => x.Editable).HasColumnName("is_editable");
    }
}
