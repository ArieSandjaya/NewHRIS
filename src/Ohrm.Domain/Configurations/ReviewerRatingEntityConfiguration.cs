using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class ReviewerRatingEntityConfiguration : IEntityTypeConfiguration<ReviewerRating>
{
    public void Configure(EntityTypeBuilder<ReviewerRating> b)
    {
        b.ToTable("ohrm_reviewer_rating");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.Rating).HasColumnName("rating").HasColumnType("decimal(18,2)");
        b.Property(x => x.Comment).HasColumnName("comment").HasColumnType("longtext");
        b.Property(x => x.ReviewId).HasColumnName("review_id");
        b.Property(x => x.ReviewerId).HasColumnName("reviewer_id");
        b.Property(x => x.KpiId).HasColumnName("kpi_id");
        b.HasOne(x => x.PerformanceReview).WithMany().HasForeignKey(x => x.ReviewId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.Reviewer).WithMany().HasForeignKey(x => x.ReviewerId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.Kpi).WithMany().HasForeignKey(x => x.KpiId).OnDelete(DeleteBehavior.NoAction);
    }
}
