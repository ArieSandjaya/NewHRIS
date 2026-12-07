using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class WorkWeekEntityConfiguration : IEntityTypeConfiguration<WorkWeek>
{
    public void Configure(EntityTypeBuilder<WorkWeek> b)
    {
        b.ToTable("ohrm_work_week");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.Monday).HasColumnName("mon");
        b.Property(x => x.Tuesday).HasColumnName("tue");
        b.Property(x => x.Wednesday).HasColumnName("wed");
        b.Property(x => x.Thursday).HasColumnName("thu");
        b.Property(x => x.Friday).HasColumnName("fri");
        b.Property(x => x.Saturday).HasColumnName("sat");
        b.Property(x => x.Sunday).HasColumnName("sun");
        b.Property(x => x.OperationalCountryId).HasColumnName("operational_country_id");
        b.HasOne(x => x.OperationalCountry).WithMany().HasForeignKey(x => x.OperationalCountryId).OnDelete(DeleteBehavior.NoAction);
    }
}
