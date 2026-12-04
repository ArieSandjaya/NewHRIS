using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class RegistrationEventQueueEntityConfiguration : IEntityTypeConfiguration<RegistrationEventQueue>
{
    public void Configure(EntityTypeBuilder<RegistrationEventQueue> b)
    {
        b.ToTable("ohrm_registration_event_queue");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.EventType).HasColumnName("event_type");
        b.Property(x => x.Published).HasColumnName("published");
        b.Property(x => x.EventTime).HasColumnName("event_time");
        b.Property(x => x.PublishTime).HasColumnName("publish_time");
        b.Property(x => x.Data).HasColumnName("data").HasColumnType("longtext");
    }
}
