using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class JobSpecificationAttachmentEntityConfiguration : IEntityTypeConfiguration<JobSpecificationAttachment>
{
    public void Configure(EntityTypeBuilder<JobSpecificationAttachment> b)
    {
        b.ToTable("ohrm_job_specification_attachment");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.FileName).HasColumnName("file_name").HasMaxLength(200);
        b.Property(x => x.FileType).HasColumnName("file_type").HasMaxLength(200);
        b.Property(x => x.FileSize).HasColumnName("file_size");
        b.Property(x => x.FileContent).HasColumnName("file_content").HasColumnType("longblob");
        b.Property(x => x.JobTitleId).HasColumnName("job_title_id");
        b.HasOne(x => x.JobTitle).WithMany().HasForeignKey(x => x.JobTitleId).OnDelete(DeleteBehavior.NoAction);
    }
}
