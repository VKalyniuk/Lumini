using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.Notifications.Domain.Emails;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kmg.Lumini.Notifications.Infrastructure.Domain.Emails;

/// <summary>
/// Write-side mapping for the <see cref="EmailDelivery"/> aggregate (the <c>email_deliveries</c>
/// table).
/// </summary>
/// <remarks>
/// The status is stored by name, so a row read by hand says what it is. The index on
/// (<c>status</c>, <c>next_attempt_at</c>) serves the relay's claim of the next due delivery.
/// </remarks>
internal sealed class EmailDeliveryConfiguration : IEntityTypeConfiguration<EmailDelivery>, IWriteModelConfiguration
{
    public const string Table = "email_deliveries";

    public void Configure(EntityTypeBuilder<EmailDelivery> builder)
    {
        builder.ToTable(Table);

        builder.HasKey(delivery => delivery.Id);

        builder.Property(delivery => delivery.Id)
            .HasConversion(id => id.Value, value => new EmailDeliveryId(value))
            .ValueGeneratedNever();

        // RFC 5321 caps a forward path at 256 characters.
        builder.Property(delivery => delivery.Recipient)
            .HasMaxLength(256)
            .IsRequired();

        builder.Property(delivery => delivery.Subject)
            .HasMaxLength(1000);

        builder.Property(delivery => delivery.Status)
            .HasConversion<string>()
            .HasMaxLength(16)
            .IsRequired();

        builder.Property(delivery => delivery.LastError)
            .HasMaxLength(2000);

        builder.HasIndex(delivery => new { delivery.Status, delivery.NextAttemptAt });
    }
}
