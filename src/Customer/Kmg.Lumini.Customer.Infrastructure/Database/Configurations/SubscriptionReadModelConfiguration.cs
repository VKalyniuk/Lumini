using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.Customer.Application.Subscriptions.ReadModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kmg.Lumini.Customer.Infrastructure.Database.Configurations;

/// <summary>Read-side mapping for <see cref="SubscriptionReadModel"/> (the <c>subscriptions</c> table).</summary>
internal sealed class SubscriptionReadModelConfiguration
    : IEntityTypeConfiguration<SubscriptionReadModel>, IReadModelConfiguration
{
    public void Configure(EntityTypeBuilder<SubscriptionReadModel> builder)
    {
        builder.ToTable("subscriptions");

        builder.HasKey(subscription => subscription.Id);
        builder.Property(subscription => subscription.Id).ValueGeneratedNever();
        builder.Property(subscription => subscription.Name).IsRequired();
    }
}
