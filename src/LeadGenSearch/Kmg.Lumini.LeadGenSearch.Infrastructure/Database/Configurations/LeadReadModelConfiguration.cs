using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.LeadGenSearch.Application.Leads.ReadModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kmg.Lumini.LeadGenSearch.Infrastructure.Database.Configurations;

/// <summary>Read-side mapping for <see cref="LeadReadModel"/> (the <c>leads</c> table).</summary>
internal sealed class LeadReadModelConfiguration
    : IEntityTypeConfiguration<LeadReadModel>, IReadModelConfiguration
{
    public void Configure(EntityTypeBuilder<LeadReadModel> builder)
    {
        builder.ToTable("leads");

        builder.HasKey(lead => lead.Id);
        builder.Property(lead => lead.Id).ValueGeneratedNever();
        builder.Property(lead => lead.OrganizationId).HasColumnName("organization_id");
        builder.Property(lead => lead.Status).HasConversion<int>();
    }
}
