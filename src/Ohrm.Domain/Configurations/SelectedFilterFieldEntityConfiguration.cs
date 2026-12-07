using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class SelectedFilterFieldEntityConfiguration : IEntityTypeConfiguration<SelectedFilterField>
{
    public void Configure(EntityTypeBuilder<SelectedFilterField> b)
    {
        b.ToTable("ohrm_selected_filter_field");
        b.HasKey(x => new { x.ReportId, x.FilterFieldId });
        b.Property(x => x.FilterFieldOrder).HasColumnName("filter_field_order");
        b.Property(x => x.X).HasColumnName("value1").HasMaxLength(255);
        b.Property(x => x.Y).HasColumnName("value2").HasMaxLength(255);
        b.Property(x => x.Operator).HasColumnName("where_condition").HasMaxLength(255);
        b.Property(x => x.Type).HasColumnName("type").HasMaxLength(255);
        b.Property(x => x.ReportId).HasColumnName("report_id");
        b.Property(x => x.FilterFieldId).HasColumnName("filter_field_id");
        b.HasOne(x => x.Report).WithMany().HasForeignKey(x => x.ReportId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.FilterField).WithMany().HasForeignKey(x => x.FilterFieldId).OnDelete(DeleteBehavior.NoAction);
    }
}
