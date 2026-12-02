using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.LeadGenSearch.Domain.Businesses;
using Kmg.Lumini.LeadGenSearch.Domain.Leads;
using Kmg.Lumini.LeadGenSearch.Domain.Searches;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kmg.Lumini.LeadGenSearch.Infrastructure.Domain.Leads;

/// <summary>
/// Write-side mapping for the <see cref="Lead"/> aggregate (the <c>leads</c> table): a reference
/// to a business identity and the organization's triage, never provider content (spec LG-008,
/// rules 1, 6 and 8).
/// </summary>
/// <remarks>
/// The unique key makes one lead per organization and business: of two commands saving the same
/// one at once, the database fails the second commit. The business identity and the source
/// search are this service's own, so both are foreign keys that restrict deletion: a lead goes
/// before what it references. <c>organization_id</c> carries no foreign key: the organization is
/// Access's. The index serves the list, newest first within one organization. No concurrency
/// token: triage is decided from the lead's own row.
/// </remarks>
internal sealed class LeadConfiguration : IEntityTypeConfiguration<Lead>, IWriteModelConfiguration
{
    public void Configure(EntityTypeBuilder<Lead> builder)
    {
        builder.ToTable("leads");

        builder.HasKey(lead => lead.Id);

        builder.Property(lead => lead.Id)
            .HasConversion(id => id.Value, value => new LeadId(value))
            .ValueGeneratedNever();

        builder.Property(lead => lead.OrganizationId)
            .HasColumnName("organization_id");

        builder.Property(lead => lead.BusinessId)
            .HasConversion(id => id.Value, value => new BusinessId(value));

        builder.Property(lead => lead.SourceSearchId)
            .HasConversion(id => id.Value, value => new SearchId(value));

        builder.Property(lead => lead.Status).HasConversion<int>();
        builder.Property(lead => lead.Note).HasMaxLength(Lead.NoteMaxLength);

        builder.HasIndex(lead => new { lead.OrganizationId, lead.BusinessId }).IsUnique();

        builder.HasIndex(lead => new { lead.OrganizationId, lead.CreatedAt, lead.Id })
            .IsDescending(false, true, false);

        builder.HasOne<BusinessIdentity>()
            .WithMany()
            .HasForeignKey(lead => lead.BusinessId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Search>()
            .WithMany()
            .HasForeignKey(lead => lead.SourceSearchId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
