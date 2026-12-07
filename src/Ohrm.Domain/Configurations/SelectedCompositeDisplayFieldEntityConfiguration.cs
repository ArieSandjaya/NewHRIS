using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class SelectedCompositeDisplayFieldEntityConfiguration : IEntityTypeConfiguration<SelectedCompositeDisplayField>
{
    public void Configure(EntityTypeBuilder<SelectedCompositeDisplayField> b)
    {
        b.ToTable("ohrm_selected_composite_display_field");
        b.HasKey(x => new { x.Id, x.CompositeDisplayFieldId, x.ReportId });
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        b.Property(x => x.CompositeDisplayFieldId).HasColumnName("composite_display_field_id");
        b.Property(x => x.ReportId).HasColumnName("report_id");
        b.HasOne(x => x.CompositeDisplayField).WithMany().HasForeignKey(x => x.CompositeDisplayFieldId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.Report).WithMany().HasForeignKey(x => x.ReportId).OnDelete(DeleteBehavior.NoAction);
    }
}
