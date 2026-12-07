using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class CandidateAttachmentEntityConfiguration : IEntityTypeConfiguration<CandidateAttachment>
{
    public void Configure(EntityTypeBuilder<CandidateAttachment> b)
    {
        b.ToTable("ohrm_job_candidate_attachment");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.FileName).HasColumnName("file_name").HasMaxLength(200);
        b.Property(x => x.FileType).HasColumnName("file_type").HasMaxLength(200);
        b.Property(x => x.FileSize).HasColumnName("file_size");
        b.Property(x => x.FileContent).HasColumnName("file_content").HasColumnType("longblob");
        b.Property(x => x.AttachmentType).HasColumnName("attachment_type");
        b.Property(x => x.CandidateId).HasColumnName("candidate_id");
        b.HasOne(x => x.Candidate).WithMany().HasForeignKey(x => x.CandidateId).OnDelete(DeleteBehavior.NoAction);
    }
}
