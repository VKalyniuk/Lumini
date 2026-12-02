using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.LeadGenSearch.Domain.Searches;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kmg.Lumini.LeadGenSearch.Infrastructure.Domain.Searches;

/// <summary>
/// Write-side mapping for the <see cref="Search"/> aggregate (the <c>searches</c> table). The
/// search owns its results, mapped as the <see cref="Search.Results"/> collection; deleting a
/// search removes them by database cascade.
/// </summary>
/// <remarks>
/// <c>organization_id</c> carries no foreign key: the organization is Access's, in another
/// service's schema. The index serves the list, newest first within one organization. No
/// concurrency token: a search is stored once and never changed (spec LG-005).
/// </remarks>
internal sealed class SearchConfiguration : IEntityTypeConfiguration<Search>, IWriteModelConfiguration
{
    public void Configure(EntityTypeBuilder<Search> builder)
    {
        builder.ToTable("searches");

        builder.HasKey(search => search.Id);

        builder.Property(search => search.Id)
            .HasConversion(id => id.Value, value => new SearchId(value))
            .ValueGeneratedNever();

        builder.Property(search => search.OrganizationId)
            .HasColumnName("organization_id");

        builder.Property(search => search.Query)
            .HasMaxLength(Search.InputMaxLength)
            .IsRequired();

        builder.Property(search => search.Location)
            .HasMaxLength(Search.InputMaxLength)
            .IsRequired();

        builder.Property(search => search.Status).HasConversion<int>();
        builder.Property(search => search.IncompleteReason).HasConversion<int>();

        builder.HasIndex(search => new { search.OrganizationId, search.StartedAt, search.Id })
            .IsDescending(false, true, false);

        builder.HasMany(search => search.Results)
            .WithOne()
            .HasForeignKey(result => result.SearchId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(search => search.Results)
            .HasField("_results")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
