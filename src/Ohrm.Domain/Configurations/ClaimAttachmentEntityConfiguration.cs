using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class ClaimAttachmentEntityConfiguration : IEntityTypeConfiguration<ClaimAttachment>
{
    public void Configure(EntityTypeBuilder<ClaimAttachment> b)
    {
        b.ToTable("ohrm_claim_attachment");
        b.HasKey(x => new { x.RequestId, x.AttachId });
        b.Property(x => x.RequestId).HasColumnName("request_id").ValueGeneratedNever();
        b.Property(x => x.AttachId).HasColumnName("eattach_id").ValueGeneratedNever();
        b.Property(x => x.Size).HasColumnName("eattach_size");
        b.Property(x => x.Description).HasColumnName("eattach_desc").HasMaxLength(1000);
        b.Property(x => x.Filename).HasColumnName("eattach_filename").HasMaxLength(1000);
        b.Property(x => x.Attachment).HasColumnName("eattach_attachment").HasColumnType("longblob");
        b.Property(x => x.FileType).HasColumnName("eattach_type").HasMaxLength(200);
        b.Property(x => x.AttachedDate).HasColumnName("attached_time");
        b.Property(x => x.AttachedBy).HasColumnName("attached_by");
        b.HasOne(x => x.User).WithMany().HasForeignKey(x => x.AttachedBy).OnDelete(DeleteBehavior.NoAction);
    }
}
