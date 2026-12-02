using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;

/// <summary>
/// Base <see cref="IDesignTimeDbContextFactory{TContext}"/> so the EF Core tools
/// (<c>dotnet ef migrations</c>) can build a context without starting the host.
/// The connection string is taken from the <c>ConnectionStrings__&lt;name&gt;</c>
/// environment variable when present, otherwise a local default — enough for
/// scaffolding migrations (which do not open a connection).
/// </summary>
/// <remarks>
/// Derive one per migratable context — normally only the write context owns
/// migrations:
/// <code>
/// public sealed class AccessWriteDbContextFactory
///     : DesignTimeDbContextFactoryBase&lt;AccessWriteDbContext&gt;
/// {
///     protected override string ConnectionName =&gt; "customerdb";
///     protected override AccessWriteDbContext Create(DbContextOptions&lt;AccessWriteDbContext&gt; options)
///         =&gt; new(options);
/// }
/// </code>
/// </remarks>
/// <typeparam name="TContext">The context the tools should construct.</typeparam>
public abstract class DesignTimeDbContextFactoryBase<TContext> : IDesignTimeDbContextFactory<TContext>
    where TContext : DbContext
{
    /// <summary>The connection-string name to read at design time.</summary>
    protected abstract string ConnectionName { get; }

    /// <summary>Connection string used when none is configured (local tooling only).</summary>
    protected virtual string FallbackConnectionString =>
        "Host=localhost;Port=5432;Database=lumini;Username=postgres;Password=postgres";

    /// <summary>Constructs the context from the built options.</summary>
    protected abstract TContext Create(DbContextOptions<TContext> options);

    public TContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable($"ConnectionStrings__{ConnectionName}")
            ?? FallbackConnectionString;

        var options = new DbContextOptionsBuilder<TContext>()
            .UseNpgsql(connectionString, npgsql => npgsql.MigrationsAssembly(typeof(TContext).Assembly.FullName))
            .UseSnakeCaseNamingConvention()
            .Options;

        return Create(options);
    }
}
