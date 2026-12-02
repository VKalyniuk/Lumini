using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.Access.Application.Organizations.ReadModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kmg.Lumini.Access.Infrastructure.Database.Configurations;

/// <summary>Read-side mapping for <see cref="OrganizationClosureReadModel"/> (the <c>organization_closure</c> table).</summary>
internal sealed class OrganizationClosureReadModelConfiguration
    : IEntityTypeConfiguration<OrganizationClosureReadModel>, IReadModelConfiguration
{
    public void Configure(EntityTypeBuilder<OrganizationClosureReadModel> builder)
    {
        builder.ToTable("organization_closure");

        builder.HasKey(closure => new { closure.AncestorId, closure.DescendantId });
        builder.Property(closure => closure.Depth).IsRequired();
    }
}
