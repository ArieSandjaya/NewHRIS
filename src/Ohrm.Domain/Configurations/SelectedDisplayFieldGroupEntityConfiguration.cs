using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class SelectedDisplayFieldGroupEntityConfiguration : IEntityTypeConfiguration<SelectedDisplayFieldGroup>
{
    public void Configure(EntityTypeBuilder<SelectedDisplayFieldGroup> b)
    {
        b.ToTable("ohrm_selected_display_field_group");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.ReportId).HasColumnName("report_id");
        b.Property(x => x.DisplayFieldGroupId).HasColumnName("display_field_group_id");
        b.HasOne(x => x.Report).WithMany().HasForeignKey(x => x.ReportId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.DisplayFieldGroup).WithMany().HasForeignKey(x => x.DisplayFieldGroupId).OnDelete(DeleteBehavior.NoAction);
    }
}
