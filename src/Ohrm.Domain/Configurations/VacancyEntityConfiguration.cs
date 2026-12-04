using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class VacancyEntityConfiguration : IEntityTypeConfiguration<Vacancy>
{
    public void Configure(EntityTypeBuilder<Vacancy> b)
    {
        b.ToTable("ohrm_job_vacancy");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(100);
        b.Property(x => x.Description).HasColumnName("description").HasColumnType("longtext");
        b.Property(x => x.NumOfPositions).HasColumnName("no_of_positions");
        b.Property(x => x.Status).HasColumnName("status");
        b.Property(x => x.IsPublished).HasColumnName("published_in_feed");
        b.Property(x => x.DefinedTime).HasColumnName("defined_time");
        b.Property(x => x.UpdatedTime).HasColumnName("updated_time");
        b.Property(x => x.JobTitleCode).HasColumnName("job_title_code");
        b.Property(x => x.HiringManagerId).HasColumnName("hiring_manager_id");
        b.HasOne(x => x.JobTitle).WithMany().HasForeignKey(x => x.JobTitleCode).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.HiringManager).WithMany().HasForeignKey(x => x.HiringManagerId).OnDelete(DeleteBehavior.NoAction);
    }
}
