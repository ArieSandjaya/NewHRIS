using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class FilterFieldEntityConfiguration : IEntityTypeConfiguration<FilterField>
{
    public void Configure(EntityTypeBuilder<FilterField> b)
    {
        b.ToTable("ohrm_filter_field");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("filter_field_id").ValueGeneratedOnAdd();
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(255);
        b.Property(x => x.WhereClausePart).HasColumnName("where_clause_part").HasColumnType("longtext");
        b.Property(x => x.FilterFieldWidget).HasColumnName("filter_field_widget").HasMaxLength(255);
        b.Property(x => x.ConditionNo).HasColumnName("condition_no");
        b.Property(x => x.Required).HasColumnName("required").HasMaxLength(10);
        b.Property(x => x.ClassName).HasColumnName("class_name").HasMaxLength(255);
        b.Property(x => x.ReportGroupId).HasColumnName("report_group_id");
        b.HasOne(x => x.ReportGroup).WithMany().HasForeignKey(x => x.ReportGroupId).OnDelete(DeleteBehavior.NoAction);
    }
}
