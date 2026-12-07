using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class PerformanceTrackerEntityConfiguration : IEntityTypeConfiguration<PerformanceTracker>
{
    public void Configure(EntityTypeBuilder<PerformanceTracker> b)
    {
        b.ToTable("ohrm_performance_track");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.TrackerName).HasColumnName("tracker_name").HasMaxLength(200);
        b.Property(x => x.AddedDate).HasColumnName("added_date");
        b.Property(x => x.ModifiedDate).HasColumnName("modified_date");
        b.Property(x => x.Status).HasColumnName("status");
        b.Property(x => x.EmpNumber).HasColumnName("emp_number");
        b.Property(x => x.AddedBy).HasColumnName("added_by");
        b.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmpNumber).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.AddedByNav).WithMany().HasForeignKey(x => x.AddedBy).OnDelete(DeleteBehavior.NoAction);
    }
}
