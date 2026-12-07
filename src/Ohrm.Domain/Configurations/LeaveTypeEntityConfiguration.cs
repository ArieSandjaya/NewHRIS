using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class LeaveTypeEntityConfiguration : IEntityTypeConfiguration<LeaveType>
{
    public void Configure(EntityTypeBuilder<LeaveType> b)
    {
        b.ToTable("ohrm_leave_type");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(50);
        b.Property(x => x.Situational).HasColumnName("exclude_in_reports_if_no_entitlement");
        b.Property(x => x.Deleted).HasColumnName("deleted");
        b.Property(x => x.OperationalCountryId).HasColumnName("operational_country_id");
        b.HasOne(x => x.OperationalCountry).WithMany().HasForeignKey(x => x.OperationalCountryId).OnDelete(DeleteBehavior.NoAction);
    }
}
