using Microsoft.EntityFrameworkCore;

namespace Kmg.Lumini.BuildingBlocks.Infrastructure.Messaging.Persistence;

/// <summary>
/// Maps the bus's tables into a service's write model. Applied explicitly from the write context's
/// <c>OnModelCreating</c>, because <c>ApplyWriteModelConfigurations</c> scans only the service's own
/// assembly. The tables land in the context's default schema - the service's own.
/// </summary>
public static class MessagingModelBuilderExtensions
{
    /// <summary>Maps <c>outbox_messages</c>, for a service that publishes.</summary>
    public static ModelBuilder ApplyOutbox(this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<OutboxMessage>(builder =>
        {
            builder.ToTable("outbox_messages");
            builder.HasKey(message => message.Id);
            builder.Property(message => message.Id).ValueGeneratedNever();
            builder.Property(message => message.Type).HasMaxLength(200).IsRequired();
            builder.Property(message => message.Payload).HasColumnType("jsonb").IsRequired();

            // The relay's question: pending rows, oldest first.
            builder.HasIndex(message => new { message.SentAt, message.OccurredAt });
        });

        return modelBuilder;
    }

    /// <summary>Maps <c>inbox_messages</c>, for a service that consumes.</summary>
    public static ModelBuilder ApplyInbox(this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<InboxMessage>(builder =>
        {
            builder.ToTable("inbox_messages");
            builder.HasKey(message => new { message.MessageId, message.Handler });
            builder.Property(message => message.Handler).HasMaxLength(500);

            // The cleanup's question: records older than the retention.
            builder.HasIndex(message => message.HandledAt);
        });

        return modelBuilder;
    }
}
