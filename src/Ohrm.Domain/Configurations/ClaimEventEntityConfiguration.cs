using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class ClaimEventEntityConfiguration : IEntityTypeConfiguration<ClaimEvent>
{
    public void Configure(EntityTypeBuilder<ClaimEvent> b)
    {
        b.ToTable("ohrm_claim_event");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(100);
        b.Property(x => x.Description).HasColumnName("description").HasColumnType("longtext");
        b.Property(x => x.Status).HasColumnName("status");
        b.Property(x => x.IsDeleted).HasColumnName("is_deleted");
        b.Property(x => x.AddedBy).HasColumnName("added_by");
        b.HasOne(x => x.User).WithMany().HasForeignKey(x => x.AddedBy).OnDelete(DeleteBehavior.NoAction);
    }
}
