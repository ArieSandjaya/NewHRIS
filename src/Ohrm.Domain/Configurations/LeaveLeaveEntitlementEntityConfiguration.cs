using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class LeaveLeaveEntitlementEntityConfiguration : IEntityTypeConfiguration<LeaveLeaveEntitlement>
{
    public void Configure(EntityTypeBuilder<LeaveLeaveEntitlement> b)
    {
        b.ToTable("ohrm_leave_leave_entitlement");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.LengthDays).HasColumnName("length_days").HasColumnType("decimal(6,4)");
        b.Property(x => x.LeaveId).HasColumnName("leave_id");
        b.Property(x => x.EntitlementId).HasColumnName("entitlement_id");
        b.HasOne(x => x.Leave).WithMany().HasForeignKey(x => x.LeaveId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.Entitlement).WithMany().HasForeignKey(x => x.EntitlementId).OnDelete(DeleteBehavior.NoAction);
    }
}
