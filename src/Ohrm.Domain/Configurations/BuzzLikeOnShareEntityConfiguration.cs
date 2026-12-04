using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class BuzzLikeOnShareEntityConfiguration : IEntityTypeConfiguration<BuzzLikeOnShare>
{
    public void Configure(EntityTypeBuilder<BuzzLikeOnShare> b)
    {
        b.ToTable("ohrm_buzz_like_on_share");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.LikedAtUtc).HasColumnName("like_utc_time");
        b.Property(x => x.ShareId).HasColumnName("share_id");
        b.Property(x => x.EmployeeNumber).HasColumnName("employee_number");
        b.HasOne(x => x.Share).WithMany().HasForeignKey(x => x.ShareId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmployeeNumber).OnDelete(DeleteBehavior.NoAction);
    }
}
