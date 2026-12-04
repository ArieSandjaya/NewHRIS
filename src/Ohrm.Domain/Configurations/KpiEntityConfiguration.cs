using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class KpiEntityConfiguration : IEntityTypeConfiguration<Kpi>
{
    public void Configure(EntityTypeBuilder<Kpi> b)
    {
        b.ToTable("ohrm_kpi");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.Title).HasColumnName("kpi_indicators").HasMaxLength(255);
        b.Property(x => x.MinRating).HasColumnName("min_rating");
        b.Property(x => x.MaxRating).HasColumnName("max_rating");
        b.Property(x => x.DefaultKpi).HasColumnName("default_kpi");
        b.Property(x => x.DeletedAt).HasColumnName("deleted_at");
        b.Property(x => x.JobTitleCode).HasColumnName("job_title_code");
        b.HasOne(x => x.JobTitle).WithMany().HasForeignKey(x => x.JobTitleCode).OnDelete(DeleteBehavior.NoAction);
    }
}
