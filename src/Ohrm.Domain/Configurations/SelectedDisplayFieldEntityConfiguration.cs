using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class SelectedDisplayFieldEntityConfiguration : IEntityTypeConfiguration<SelectedDisplayField>
{
    public void Configure(EntityTypeBuilder<SelectedDisplayField> b)
    {
        b.ToTable("ohrm_selected_display_field");
        b.HasKey(x => new { x.Id, x.DisplayFieldId, x.ReportId });
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        b.Property(x => x.DisplayFieldId).HasColumnName("display_field_id");
        b.Property(x => x.ReportId).HasColumnName("report_id");
        b.HasOne(x => x.DisplayField).WithMany().HasForeignKey(x => x.DisplayFieldId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.Report).WithMany().HasForeignKey(x => x.ReportId).OnDelete(DeleteBehavior.NoAction);
    }
}
