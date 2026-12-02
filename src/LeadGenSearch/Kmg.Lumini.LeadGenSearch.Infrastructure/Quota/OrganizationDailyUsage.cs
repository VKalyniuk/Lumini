using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kmg.Lumini.LeadGenSearch.Infrastructure.Quota;

/// <summary>
/// How many searches one organization reserved on one UTC day (the <c>organization_daily_usage</c>
/// table). Not an aggregate: mapped only so the migration creates its table, written by
/// <see cref="EfSearchQuota"/> in one statement and never tracked.
/// </summary>
internal sealed class OrganizationDailyUsage
{
    public const string Table = "organization_daily_usage";

    public Guid OrganizationId { get; init; }

    public DateOnly Day { get; init; }

    public int Searches { get; init; }
}

/// <summary>Write-side mapping for <see cref="OrganizationDailyUsage"/>; the column names are the upsert's.</summary>
internal sealed class OrganizationDailyUsageConfiguration
    : IEntityTypeConfiguration<OrganizationDailyUsage>, IWriteModelConfiguration
{
    public void Configure(EntityTypeBuilder<OrganizationDailyUsage> builder)
    {
        builder.ToTable(OrganizationDailyUsage.Table);

        builder.HasKey(usage => new { usage.OrganizationId, usage.Day });
        builder.Property(usage => usage.OrganizationId).HasColumnName("organization_id");
        builder.Property(usage => usage.Day).HasColumnName("day");
        builder.Property(usage => usage.Searches).HasColumnName("searches");
    }
}
