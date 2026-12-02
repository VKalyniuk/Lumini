using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.LeadGenSearch.Application.Businesses.ReadModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kmg.Lumini.LeadGenSearch.Infrastructure.Database.Configurations;

/// <summary>Read-side mapping for <see cref="BusinessIdentityReadModel"/> (the <c>business_identities</c> table).</summary>
internal sealed class BusinessIdentityReadModelConfiguration
    : IEntityTypeConfiguration<BusinessIdentityReadModel>, IReadModelConfiguration
{
    public void Configure(EntityTypeBuilder<BusinessIdentityReadModel> builder)
    {
        builder.ToTable("business_identities");

        builder.HasKey(identity => identity.Id);
        builder.Property(identity => identity.Id).ValueGeneratedNever();
        builder.Property(identity => identity.Source).IsRequired();
        builder.Property(identity => identity.SourcePlaceId).IsRequired();
    }
}
