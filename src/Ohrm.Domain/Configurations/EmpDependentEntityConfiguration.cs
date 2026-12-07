using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class EmpDependentEntityConfiguration : IEntityTypeConfiguration<EmpDependent>
{
    public void Configure(EntityTypeBuilder<EmpDependent> b)
    {
        b.ToTable("hs_hr_emp_dependents");
        b.HasKey(x => new { x.EmpNumber, x.SeqNo });
        b.Property(x => x.SeqNo).HasColumnName("ed_seqno").HasColumnType("decimal(2,0)").ValueGeneratedNever();
        b.Property(x => x.Name).HasColumnName("ed_name").HasMaxLength(100);
        b.Property(x => x.RelationshipType).HasColumnName("ed_relationship_type").HasMaxLength(255);
        b.Property(x => x.Relationship).HasColumnName("ed_relationship").HasMaxLength(100);
        b.Property(x => x.DateOfBirth).HasColumnName("ed_date_of_birth").HasColumnType("date");
        b.Property(x => x.EmpNumber).HasColumnName("emp_number");
        b.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmpNumber).OnDelete(DeleteBehavior.NoAction);
    }
}
