using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class EmpEmergencyContactEntityConfiguration : IEntityTypeConfiguration<EmpEmergencyContact>
{
    public void Configure(EntityTypeBuilder<EmpEmergencyContact> b)
    {
        b.ToTable("hs_hr_emp_emergency_contacts");
        b.HasKey(x => new { x.EmpNumber, x.SeqNo });
        b.Property(x => x.SeqNo).HasColumnName("eec_seqno").HasColumnType("decimal(2,0)").ValueGeneratedNever();
        b.Property(x => x.Name).HasColumnName("eec_name").HasMaxLength(100);
        b.Property(x => x.Relationship).HasColumnName("eec_relationship").HasMaxLength(100);
        b.Property(x => x.HomePhone).HasColumnName("eec_home_no").HasMaxLength(100);
        b.Property(x => x.MobilePhone).HasColumnName("eec_mobile_no").HasMaxLength(100);
        b.Property(x => x.OfficePhone).HasColumnName("eec_office_no").HasMaxLength(100);
        b.Property(x => x.EmpNumber).HasColumnName("emp_number");
        b.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmpNumber).OnDelete(DeleteBehavior.NoAction);
    }
}
