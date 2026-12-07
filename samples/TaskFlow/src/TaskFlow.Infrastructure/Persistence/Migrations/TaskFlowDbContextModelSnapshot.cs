using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using TaskFlow.Application.Abstractions;
using TaskFlow.Domain;
using TaskFlow.Infrastructure.Persistence;

#nullable disable

namespace TaskFlow.Infrastructure.Persistence.Migrations;

[DbContext(typeof(TaskFlowDbContext))]
partial class TaskFlowDbContextModelSnapshot : ModelSnapshot
{
    protected override void BuildModel(ModelBuilder modelBuilder)
    {
        modelBuilder.HasAnnotation("ProductVersion", "8.0.34");

        modelBuilder.Entity<TaskItem>(entity =>
        {
            entity.Property<Guid>("Id")
                .HasColumnType("uuid")
                .HasColumnName("id");

            entity.Property<DateTimeOffset>("CreatedAt")
                .HasColumnType("timestamp with time zone")
                .HasColumnName("created_at");

            entity.Property<DateTimeOffset?>("CompletedAt")
                .HasColumnType("timestamp with time zone")
                .HasColumnName("completed_at");

            entity.Property<bool>("IsCompleted")
                .HasColumnType("boolean")
                .HasColumnName("is_completed");

            entity.Property<string>("Title")
                .IsRequired()
                .HasMaxLength(120)
                .HasColumnType("character varying(120)")
                .HasColumnName("title");

            entity.HasKey("Id").HasName("pk_tasks");
            entity.HasIndex("CreatedAt").HasDatabaseName("ix_tasks_created_at");
            entity.ToTable("tasks");
        });

        modelBuilder.Entity<OutboxMessage>(entity =>
        {
            entity.Property<Guid>("Id")
                .HasColumnType("uuid")
                .HasColumnName("id");

            entity.Property<string>("EventType")
                .IsRequired()
                .HasMaxLength(200)
                .HasColumnType("character varying(200)")
                .HasColumnName("event_type");

            entity.Property<DateTimeOffset>("OccurredAt")
                .HasColumnType("timestamp with time zone")
                .HasColumnName("occurred_at");

            entity.Property<string>("Payload")
                .IsRequired()
                .HasColumnType("text")
                .HasColumnName("payload");

            entity.Property<DateTimeOffset?>("ProcessedAt")
                .HasColumnType("timestamp with time zone")
                .HasColumnName("processed_at");

            entity.HasKey("Id").HasName("pk_outbox_messages");
            entity.HasIndex("ProcessedAt").HasDatabaseName("ix_outbox_messages_processed_at");
            entity.ToTable("outbox_messages");
        });
    }
}
