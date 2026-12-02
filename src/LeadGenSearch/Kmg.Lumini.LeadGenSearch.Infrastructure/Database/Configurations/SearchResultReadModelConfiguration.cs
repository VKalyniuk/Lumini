using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.LeadGenSearch.Application.Searches.ReadModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kmg.Lumini.LeadGenSearch.Infrastructure.Database.Configurations;

/// <summary>Read-side mapping for <see cref="SearchResultReadModel"/> (the <c>search_results</c> table).</summary>
internal sealed class SearchResultReadModelConfiguration
    : IEntityTypeConfiguration<SearchResultReadModel>, IReadModelConfiguration
{
    public void Configure(EntityTypeBuilder<SearchResultReadModel> builder)
    {
        builder.ToTable("search_results");

        builder.HasKey(result => new { result.SearchId, result.Rank });
        builder.Property(result => result.Source).IsRequired();
        builder.Property(result => result.SourcePlaceId).IsRequired();
    }
}
