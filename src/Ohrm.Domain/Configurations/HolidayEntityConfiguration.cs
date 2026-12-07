using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class HolidayEntityConfiguration : IEntityTypeConfiguration<Holiday>
{
    public void Configure(EntityTypeBuilder<Holiday> b)
    {
        b.ToTable("ohrm_holiday");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.Recurring).HasColumnName("recurring");
        b.Property(x => x.Name).HasColumnName("description").HasColumnType("longtext");
        b.Property(x => x.Date).HasColumnName("date").HasColumnType("date");
        b.Property(x => x.Length).HasColumnName("length");
        b.Property(x => x.OperationalCountryId).HasColumnName("operational_country_id");
        b.HasOne(x => x.OperationalCountry).WithMany().HasForeignKey(x => x.OperationalCountryId).OnDelete(DeleteBehavior.NoAction);
    }
}
