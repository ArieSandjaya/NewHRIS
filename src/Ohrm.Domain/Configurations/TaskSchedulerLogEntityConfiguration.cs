using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class TaskSchedulerLogEntityConfiguration : IEntityTypeConfiguration<TaskSchedulerLog>
{
    public void Configure(EntityTypeBuilder<TaskSchedulerLog> b)
    {
        b.ToTable("ohrm_task_scheduler_log");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.StartedAt).HasColumnName("started_at");
        b.Property(x => x.FinishedAt).HasColumnName("finished_at");
        b.Property(x => x.Command).HasColumnName("command").HasMaxLength(255);
        b.Property(x => x.Input).HasColumnName("input").HasColumnType("longtext");
        b.Property(x => x.Status).HasColumnName("status");
    }
}
