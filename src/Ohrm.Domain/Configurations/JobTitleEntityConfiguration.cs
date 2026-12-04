using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class JobTitleEntityConfiguration : IEntityTypeConfiguration<JobTitle>
{
    public void Configure(EntityTypeBuilder<JobTitle> b)
    {
        b.ToTable("ohrm_job_title");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.JobTitleName).HasColumnName("job_title").HasMaxLength(100);
        b.Property(x => x.JobDescription).HasColumnName("job_description").HasMaxLength(400);
        b.Property(x => x.Note).HasColumnName("note").HasMaxLength(400);
        b.Property(x => x.IsDeleted).HasColumnName("is_deleted");
    }
}
