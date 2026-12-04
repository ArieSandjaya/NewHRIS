using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class LeaveEntitlementEntityConfiguration : IEntityTypeConfiguration<LeaveEntitlement>
{
    public void Configure(EntityTypeBuilder<LeaveEntitlement> b)
    {
        b.ToTable("ohrm_leave_entitlement");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.NoOfDays).HasColumnName("no_of_days").HasColumnType("decimal(19,15)");
        b.Property(x => x.DaysUsed).HasColumnName("days_used").HasColumnType("decimal(8,4)");
        b.Property(x => x.FromDate).HasColumnName("from_date");
        b.Property(x => x.ToDate).HasColumnName("to_date");
        b.Property(x => x.CreditedDate).HasColumnName("credited_date");
        b.Property(x => x.Note).HasColumnName("note").HasMaxLength(255);
        b.Property(x => x.Deleted).HasColumnName("deleted");
        b.Property(x => x.EmpNumber).HasColumnName("emp_number");
        b.Property(x => x.LeaveTypeId).HasColumnName("leave_type_id");
        b.Property(x => x.EntitlementType).HasColumnName("entitlement_type");
        b.Property(x => x.CreatedById).HasColumnName("created_by_id");
        b.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmpNumber).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.LeaveType).WithMany().HasForeignKey(x => x.LeaveTypeId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.EntitlementTypeNav).WithMany().HasForeignKey(x => x.EntitlementType).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.CreatedBy).WithMany().HasForeignKey(x => x.CreatedById).OnDelete(DeleteBehavior.NoAction);
    }
}
