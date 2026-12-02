using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.LeadGenSearch.Domain.Businesses;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kmg.Lumini.LeadGenSearch.Infrastructure.Domain.Businesses;

/// <summary>
/// Write-side mapping for the <see cref="BusinessIdentity"/> aggregate (the
/// <c>business_identities</c> table): an internal id and the source and place id it stands for,
/// never the place's content (spec LG-008, rules 1 and 6).
/// </summary>
/// <remarks>
/// The unique key on the pair makes one identity per place: of two commands creating the same
/// identity at once, the database fails the second commit. No concurrency token: an identity is
/// stored once and never changed.
/// </remarks>
internal sealed class BusinessIdentityConfiguration
    : IEntityTypeConfiguration<BusinessIdentity>, IWriteModelConfiguration
{
    public void Configure(EntityTypeBuilder<BusinessIdentity> builder)
    {
        builder.ToTable("business_identities");

        builder.HasKey(identity => identity.Id);

        builder.Property(identity => identity.Id)
            .HasConversion(id => id.Value, value => new BusinessId(value))
            .ValueGeneratedNever();

        builder.Property(identity => identity.Source).IsRequired();
        builder.Property(identity => identity.SourcePlaceId).IsRequired();

        builder.HasIndex(identity => new { identity.Source, identity.SourcePlaceId }).IsUnique();
    }
}
