using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class PerformanceTrackerReviewerEntityConfiguration : IEntityTypeConfiguration<PerformanceTrackerReviewer>
{
    public void Configure(EntityTypeBuilder<PerformanceTrackerReviewer> b)
    {
        b.ToTable("ohrm_performance_tracker_reviewer");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.AddedDate).HasColumnName("added_date");
        b.Property(x => x.Status).HasColumnName("status");
        b.Property(x => x.PerformanceTrackId).HasColumnName("performance_track_id");
        b.Property(x => x.ReviewerId).HasColumnName("reviewer_id");
        b.HasOne(x => x.PerformanceTracker).WithMany().HasForeignKey(x => x.PerformanceTrackId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.Reviewer).WithMany().HasForeignKey(x => x.ReviewerId).OnDelete(DeleteBehavior.NoAction);
    }
}
