namespace Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;

/// <summary>
/// Marks an <c>IEntityTypeConfiguration&lt;T&gt;</c> as belonging to the <b>write
/// model</b>. The write context applies only these (via
/// <see cref="ModelBuilderExtensions.ApplyWriteModelConfigurations"/>), so write
/// and read mappings can live in the same assembly without bleeding into each
/// other.
/// </summary>
/// <remarks>
/// Implement alongside the EF configuration:
/// <code>
/// internal sealed class CustomerConfiguration
///     : IEntityTypeConfiguration&lt;Customer&gt;, IWriteModelConfiguration { /* ... */ }
/// </code>
/// </remarks>
public interface IWriteModelConfiguration;

/// <summary>
/// Marks an <c>IEntityTypeConfiguration&lt;T&gt;</c> as belonging to the <b>read
/// model</b>. The read context applies only these (via
/// <see cref="ModelBuilderExtensions.ApplyReadModelConfigurations"/>) — typically
/// projections / keyless query types mapped to views or read tables.
/// </summary>
public interface IReadModelConfiguration;
