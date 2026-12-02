using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kmg.Lumini.LeadGenSearch.Infrastructure.Quota;

/// <summary>
/// How many requests all searches reserved to one source in one source month, keyed by the
/// month's first day (the <c>source_monthly_usage</c> table). Not an aggregate: mapped only so the
/// migration creates its table, written by <see cref="EfSearchQuota"/> in one statement and never
/// tracked.
/// </summary>
internal sealed class SourceMonthlyUsage
{
    public const string Table = "source_monthly_usage";

    public string Source { get; init; } = string.Empty;

    public DateOnly Month { get; init; }

    public int Requests { get; init; }
}

/// <summary>Write-side mapping for <see cref="SourceMonthlyUsage"/>; the column names are the upsert's.</summary>
internal sealed class SourceMonthlyUsageConfiguration
    : IEntityTypeConfiguration<SourceMonthlyUsage>, IWriteModelConfiguration
{
    public void Configure(EntityTypeBuilder<SourceMonthlyUsage> builder)
    {
        builder.ToTable(SourceMonthlyUsage.Table);

        builder.HasKey(usage => new { usage.Source, usage.Month });
        builder.Property(usage => usage.Source).HasColumnName("source");
        builder.Property(usage => usage.Month).HasColumnName("month");
        builder.Property(usage => usage.Requests).HasColumnName("requests");
    }
}
