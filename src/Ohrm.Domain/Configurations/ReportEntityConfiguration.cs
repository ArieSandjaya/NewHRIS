using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class ReportEntityConfiguration : IEntityTypeConfiguration<Report>
{
    public void Configure(EntityTypeBuilder<Report> b)
    {
        b.ToTable("ohrm_report");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("report_id").ValueGeneratedOnAdd();
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(255);
        b.Property(x => x.UseFilterField).HasColumnName("use_filter_field");
        b.Property(x => x.Type).HasColumnName("type").HasMaxLength(255);
        b.Property(x => x.ReportGroupId).HasColumnName("report_group_id");
        b.HasOne(x => x.ReportGroup).WithMany().HasForeignKey(x => x.ReportGroupId).OnDelete(DeleteBehavior.NoAction);
    }
}
