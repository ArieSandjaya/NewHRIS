using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class GroupFieldEntityConfiguration : IEntityTypeConfiguration<GroupField>
{
    public void Configure(EntityTypeBuilder<GroupField> b)
    {
        b.ToTable("ohrm_group_field");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("group_field_id").ValueGeneratedOnAdd();
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(255);
        b.Property(x => x.GroupByClause).HasColumnName("group_by_clause").HasColumnType("longtext");
        b.Property(x => x.GroupFieldWidget).HasColumnName("group_field_widget").HasMaxLength(255);
    }
}
