using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class WorkflowStateMachineEntityConfiguration : IEntityTypeConfiguration<WorkflowStateMachine>
{
    public void Configure(EntityTypeBuilder<WorkflowStateMachine> b)
    {
        b.ToTable("ohrm_workflow_state_machine");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.Workflow).HasColumnName("workflow").HasMaxLength(255);
        b.Property(x => x.State).HasColumnName("state").HasMaxLength(255);
        b.Property(x => x.Role).HasColumnName("role").HasMaxLength(255);
        b.Property(x => x.Action).HasColumnName("action").HasMaxLength(255);
        b.Property(x => x.ResultingState).HasColumnName("resulting_state").HasMaxLength(255);
        b.Property(x => x.RolesToNotify).HasColumnName("roles_to_notify").HasColumnType("longtext");
        b.Property(x => x.Priority).HasColumnName("priority");
    }
}
