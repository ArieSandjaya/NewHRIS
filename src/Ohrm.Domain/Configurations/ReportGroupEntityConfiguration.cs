using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class ReportGroupEntityConfiguration : IEntityTypeConfiguration<ReportGroup>
{
    public void Configure(EntityTypeBuilder<ReportGroup> b)
    {
        b.ToTable("ohrm_report_group");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("report_group_id").ValueGeneratedOnAdd();
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(255);
        b.Property(x => x.CoreSql).HasColumnName("core_sql").HasColumnType("longtext");
    }
}
