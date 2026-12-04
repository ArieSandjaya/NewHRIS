using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class DisplayFieldGroupEntityConfiguration : IEntityTypeConfiguration<DisplayFieldGroup>
{
    public void Configure(EntityTypeBuilder<DisplayFieldGroup> b)
    {
        b.ToTable("ohrm_display_field_group");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(255);
        b.Property(x => x.IsList).HasColumnName("is_list");
        b.Property(x => x.ReportGroupId).HasColumnName("report_group_id");
        b.HasOne(x => x.ReportGroup).WithMany().HasForeignKey(x => x.ReportGroupId).OnDelete(DeleteBehavior.NoAction);
    }
}
