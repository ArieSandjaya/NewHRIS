using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class ClaimRequestEntityConfiguration : IEntityTypeConfiguration<ClaimRequest>
{
    public void Configure(EntityTypeBuilder<ClaimRequest> b)
    {
        b.ToTable("ohrm_claim_request");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.ReferenceId).HasColumnName("reference_id").HasMaxLength(255);
        b.Property(x => x.Description).HasColumnName("description").HasMaxLength(1000);
        b.Property(x => x.IsDeleted).HasColumnName("is_deleted");
        b.Property(x => x.Status).HasColumnName("status").HasMaxLength(255);
        b.Property(x => x.CreatedDate).HasColumnName("created_date");
        b.Property(x => x.SubmittedDate).HasColumnName("submitted_date");
        b.Property(x => x.EmpNumber).HasColumnName("emp_number");
        b.Property(x => x.AddedBy).HasColumnName("added_by");
        b.Property(x => x.EventTypeId).HasColumnName("event_type_id");
        b.Property(x => x.CurrencyId).HasColumnName("currency_id");
        b.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmpNumber).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.User).WithMany().HasForeignKey(x => x.AddedBy).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.ClaimEvent).WithMany().HasForeignKey(x => x.EventTypeId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.CurrencyType).WithMany().HasForeignKey(x => x.CurrencyId).OnDelete(DeleteBehavior.NoAction);
    }
}
