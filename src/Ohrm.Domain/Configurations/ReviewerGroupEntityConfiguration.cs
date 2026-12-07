using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class ReviewerGroupEntityConfiguration : IEntityTypeConfiguration<ReviewerGroup>
{
    public void Configure(EntityTypeBuilder<ReviewerGroup> b)
    {
        b.ToTable("ohrm_reviewer_group");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(50);
        b.Property(x => x.Piority).HasColumnName("piority");
    }
}
