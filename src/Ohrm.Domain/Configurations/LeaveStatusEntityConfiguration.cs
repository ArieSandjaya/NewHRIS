using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class LeaveStatusEntityConfiguration : IEntityTypeConfiguration<LeaveStatus>
{
    public void Configure(EntityTypeBuilder<LeaveStatus> b)
    {
        b.ToTable("ohrm_leave_status");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.Status).HasColumnName("status");
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(100);
    }
}
