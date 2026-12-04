using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class CustomerEntityConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> b)
    {
        b.ToTable("ohrm_customer");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("customer_id").ValueGeneratedOnAdd();
        b.Property(x => x.Deleted).HasColumnName("is_deleted");
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(100);
        b.Property(x => x.Description).HasColumnName("description").HasMaxLength(255);
    }
}
