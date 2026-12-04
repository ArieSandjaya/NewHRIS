using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class SelectedGroupFieldEntityConfiguration : IEntityTypeConfiguration<SelectedGroupField>
{
    public void Configure(EntityTypeBuilder<SelectedGroupField> b)
    {
        b.ToTable("ohrm_selected_group_field");
        b.HasKey(x => new { x.GroupFieldId, x.SummaryDisplayFieldId, x.ReportId });
        b.Property(x => x.GroupFieldId).HasColumnName("group_field_id");
        b.Property(x => x.SummaryDisplayFieldId).HasColumnName("summary_display_field_id");
        b.Property(x => x.ReportId).HasColumnName("report_id");
        b.HasOne(x => x.GroupField).WithMany().HasForeignKey(x => x.GroupFieldId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.SummaryDisplayField).WithMany().HasForeignKey(x => x.SummaryDisplayFieldId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.Report).WithMany().HasForeignKey(x => x.ReportId).OnDelete(DeleteBehavior.NoAction);
    }
}
