using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.LeadGenSearch.Domain.Searches;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kmg.Lumini.LeadGenSearch.Infrastructure.Domain.Searches;

/// <summary>
/// Write-side mapping for <see cref="SearchResult"/> (the <c>search_results</c> table): a place id
/// per rank, never the place's content (LG-DEC-09).
/// </summary>
internal sealed class SearchResultConfiguration : IEntityTypeConfiguration<SearchResult>, IWriteModelConfiguration
{
    public void Configure(EntityTypeBuilder<SearchResult> builder)
    {
        builder.ToTable("search_results");

        builder.HasKey(result => new { result.SearchId, result.Rank });

        builder.Property(result => result.SearchId)
            .HasConversion(id => id.Value, value => new SearchId(value));

        builder.Property(result => result.Rank).ValueGeneratedNever();
        builder.Property(result => result.Source).IsRequired();
        builder.Property(result => result.SourcePlaceId).IsRequired();
    }
}
