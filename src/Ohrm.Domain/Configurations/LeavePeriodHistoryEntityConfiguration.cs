using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class LeavePeriodHistoryEntityConfiguration : IEntityTypeConfiguration<LeavePeriodHistory>
{
    public void Configure(EntityTypeBuilder<LeavePeriodHistory> b)
    {
        b.ToTable("ohrm_leave_period_history");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.StartMonth).HasColumnName("leave_period_start_month");
        b.Property(x => x.StartDay).HasColumnName("leave_period_start_day");
        b.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("date");
    }
}
