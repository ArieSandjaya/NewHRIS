using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class EmployeeEventEntityConfiguration : IEntityTypeConfiguration<EmployeeEvent>
{
    public void Configure(EntityTypeBuilder<EmployeeEvent> b)
    {
        b.ToTable("ohrm_employee_event");
        b.HasKey(x => x.EventId);
        b.Property(x => x.EventId).HasColumnName("event_id").ValueGeneratedOnAdd();
        b.Property(x => x.EmpNumber).HasColumnName("employee_id");
        b.Property(x => x.Type).HasColumnName("type").HasMaxLength(45);
        b.Property(x => x.Event).HasColumnName("event").HasMaxLength(45);
        b.Property(x => x.Note).HasColumnName("note").HasMaxLength(150);
        b.Property(x => x.CreatedDate).HasColumnName("created_date");
        b.Property(x => x.CreatedBy).HasColumnName("created_by").HasMaxLength(45);
    }
}
