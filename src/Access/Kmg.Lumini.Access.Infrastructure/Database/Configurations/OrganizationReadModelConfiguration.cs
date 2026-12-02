using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.Access.Application.Organizations.ReadModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kmg.Lumini.Access.Infrastructure.Database.Configurations;

/// <summary>Read-side mapping for <see cref="OrganizationReadModel"/> (the <c>organizations</c> table).</summary>
internal sealed class OrganizationReadModelConfiguration
    : IEntityTypeConfiguration<OrganizationReadModel>, IReadModelConfiguration
{
    public void Configure(EntityTypeBuilder<OrganizationReadModel> builder)
    {
        builder.ToTable("organizations");

        builder.HasKey(organization => organization.Id);
        builder.Property(organization => organization.Id).ValueGeneratedNever();
        builder.Property(organization => organization.Name).IsRequired();
        builder.Property(organization => organization.Level).IsRequired();
    }
}
