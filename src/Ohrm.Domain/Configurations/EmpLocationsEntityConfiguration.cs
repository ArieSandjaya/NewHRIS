using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class EmpLocationsEntityConfiguration : IEntityTypeConfiguration<EmpLocations>
{
    public void Configure(EntityTypeBuilder<EmpLocations> b)
    {
        b.ToTable("hs_hr_emp_locations");
        b.HasKey(x => new { x.EmpNumber, x.LocationId });
        b.Property(x => x.EmpNumber).HasColumnName("emp_number");
        b.Property(x => x.LocationId).HasColumnName("location_id");
        b.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmpNumber).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.Location).WithMany().HasForeignKey(x => x.LocationId).OnDelete(DeleteBehavior.NoAction);
    }
}
