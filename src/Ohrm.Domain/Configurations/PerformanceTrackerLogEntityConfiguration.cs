using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class PerformanceTrackerLogEntityConfiguration : IEntityTypeConfiguration<PerformanceTrackerLog>
{
    public void Configure(EntityTypeBuilder<PerformanceTrackerLog> b)
    {
        b.ToTable("ohrm_performance_tracker_log");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.Log).HasColumnName("log").HasMaxLength(150);
        b.Property(x => x.Comment).HasColumnName("comment").HasMaxLength(3000);
        b.Property(x => x.Status).HasColumnName("status");
        b.Property(x => x.Achievement).HasColumnName("achievement").HasMaxLength(45);
        b.Property(x => x.AddedDate).HasColumnName("added_date");
        b.Property(x => x.ModifiedDate).HasColumnName("modified_date");
        b.Property(x => x.PerformanceTrackId).HasColumnName("performance_track_id");
        b.Property(x => x.ReviewerId).HasColumnName("reviewer_id");
        b.Property(x => x.UserId).HasColumnName("user_id");
        b.HasOne(x => x.PerformanceTracker).WithMany().HasForeignKey(x => x.PerformanceTrackId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.ReviewerId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.NoAction);
    }
}
