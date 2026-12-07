using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class PayGradeEntityConfiguration : IEntityTypeConfiguration<PayGrade>
{
    public void Configure(EntityTypeBuilder<PayGrade> b)
    {
        b.ToTable("ohrm_pay_grade");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(60);
    }
}
