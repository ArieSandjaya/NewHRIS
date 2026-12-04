using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class BuzzPostEntityConfiguration : IEntityTypeConfiguration<BuzzPost>
{
    public void Configure(EntityTypeBuilder<BuzzPost> b)
    {
        b.ToTable("ohrm_buzz_post");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.Text).HasColumnName("text").HasColumnType("longtext");
        b.Property(x => x.CreatedAtUtc).HasColumnName("post_utc_time");
        b.Property(x => x.UpdatedAtUtc).HasColumnName("updated_utc_time");
        b.Property(x => x.EmployeeNumber).HasColumnName("employee_number");
        b.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmployeeNumber).OnDelete(DeleteBehavior.NoAction);
    }
}
