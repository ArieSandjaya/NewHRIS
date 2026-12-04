using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class VacancyAttachmentEntityConfiguration : IEntityTypeConfiguration<VacancyAttachment>
{
    public void Configure(EntityTypeBuilder<VacancyAttachment> b)
    {
        b.ToTable("ohrm_job_vacancy_attachment");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.FileName).HasColumnName("file_name").HasMaxLength(200);
        b.Property(x => x.FileType).HasColumnName("file_type").HasMaxLength(200);
        b.Property(x => x.FileSize).HasColumnName("file_size");
        b.Property(x => x.FileContent).HasColumnName("file_content").HasColumnType("longblob");
        b.Property(x => x.AttachmentType).HasColumnName("attachment_type");
        b.Property(x => x.Comment).HasColumnName("comment").HasMaxLength(255);
        b.Property(x => x.VacancyId).HasColumnName("vacancy_id");
        b.HasOne(x => x.Vacancy).WithMany().HasForeignKey(x => x.VacancyId).OnDelete(DeleteBehavior.NoAction);
    }
}
