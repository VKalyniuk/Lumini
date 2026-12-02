using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.LeadGenSearch.Application.Searches.ReadModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kmg.Lumini.LeadGenSearch.Infrastructure.Database.Configurations;

/// <summary>Read-side mapping for <see cref="SearchReadModel"/> (the <c>searches</c> table).</summary>
internal sealed class SearchReadModelConfiguration
    : IEntityTypeConfiguration<SearchReadModel>, IReadModelConfiguration
{
    public void Configure(EntityTypeBuilder<SearchReadModel> builder)
    {
        builder.ToTable("searches");

        builder.HasKey(search => search.Id);
        builder.Property(search => search.Id).ValueGeneratedNever();
        builder.Property(search => search.OrganizationId).HasColumnName("organization_id");
        builder.Property(search => search.Query).IsRequired();
        builder.Property(search => search.Location).IsRequired();
        builder.Property(search => search.Status).HasConversion<int>();
        builder.Property(search => search.IncompleteReason).HasConversion<int>();
    }
}
