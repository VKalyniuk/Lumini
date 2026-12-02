using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.Customer.Domain.Subscriptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kmg.Lumini.Customer.Infrastructure.Domain.Subscriptions;

/// <summary>
/// Write-side mapping for the <see cref="Subscription"/> aggregate (the <c>subscriptions</c>
/// table).
/// </summary>
/// <remarks>
/// <c>organization_id</c> is indexed and carries no foreign key: the organization is Access's,
/// in another service's schema, which this one never reaches into. The gate checks it when a
/// subscription is created; nothing re-checks it afterwards (spec 015).
/// </remarks>
internal sealed class SubscriptionConfiguration : IEntityTypeConfiguration<Subscription>, IWriteModelConfiguration
{
    public void Configure(EntityTypeBuilder<Subscription> builder)
    {
        builder.ToTable("subscriptions");

        builder.HasKey(subscription => subscription.Id);

        builder.Property(subscription => subscription.Id)
            .HasConversion(id => id.Value, value => new SubscriptionId(value))
            .ValueGeneratedNever();

        builder.Property(subscription => subscription.OrganizationId)
            .HasColumnName("organization_id");

        builder.Property(subscription => subscription.Name)
            .HasMaxLength(Subscription.NameMaxLength)
            .IsRequired();

        builder.HasIndex(subscription => subscription.OrganizationId);
    }
}
