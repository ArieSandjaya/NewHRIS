using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class SummaryDisplayFieldEntityConfiguration : IEntityTypeConfiguration<SummaryDisplayField>
{
    public void Configure(EntityTypeBuilder<SummaryDisplayField> b)
    {
        b.ToTable("ohrm_summary_display_field");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("summary_display_field_id").ValueGeneratedOnAdd();
        b.Property(x => x.Function).HasColumnName("function").HasMaxLength(1000);
        b.Property(x => x.Label).HasColumnName("label").HasMaxLength(255);
        b.Property(x => x.FieldAlias).HasColumnName("field_alias").HasMaxLength(255);
        b.Property(x => x.Sortable).HasColumnName("is_sortable").HasMaxLength(10);
        b.Property(x => x.SortOrder).HasColumnName("sort_order").HasMaxLength(255);
        b.Property(x => x.SortField).HasColumnName("sort_field").HasMaxLength(255);
        b.Property(x => x.ElementType).HasColumnName("element_type").HasMaxLength(255);
        b.Property(x => x.ElementProperty).HasColumnName("element_property").HasMaxLength(1000);
        b.Property(x => x.Width).HasColumnName("width").HasMaxLength(255);
        b.Property(x => x.Exportable).HasColumnName("is_exportable").HasMaxLength(10);
        b.Property(x => x.TextAlignmentStyle).HasColumnName("text_alignment_style").HasMaxLength(20);
        b.Property(x => x.IsValueList).HasColumnName("is_value_list");
        b.Property(x => x.DefaultValue).HasColumnName("default_value").HasMaxLength(255);
        b.Property(x => x.DisplayFieldGroupId).HasColumnName("display_field_group_id");
        b.HasOne(x => x.DisplayFieldGroup).WithMany().HasForeignKey(x => x.DisplayFieldGroupId).OnDelete(DeleteBehavior.NoAction);
    }
}
