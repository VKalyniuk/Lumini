using System.Reflection;
using Microsoft.EntityFrameworkCore;

namespace Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;

/// <summary>
/// Helpers for configuring a service's EF Core model from <c>OnModelCreating</c>.
/// Read and write mappings can share an assembly: each context applies only the
/// configurations tagged with its side's marker interface.
/// </summary>
public static class ModelBuilderExtensions
{
    /// <summary>
    /// Applies every <see cref="IEntityTypeConfiguration{TEntity}"/> in the assembly
    /// that is also marked <see cref="IWriteModelConfiguration"/>. Call from a
    /// <see cref="WriteDbContext"/>'s <c>OnModelCreating</c>.
    /// </summary>
    /// <param name="modelBuilder">The model builder from <c>OnModelCreating</c>.</param>
    /// <param name="configurationsAssembly">
    /// The assembly that holds the service's entity configurations (typically the
    /// service's Infrastructure assembly).
    /// </param>
    public static ModelBuilder ApplyWriteModelConfigurations(
        this ModelBuilder modelBuilder,
        Assembly configurationsAssembly)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(
            configurationsAssembly,
            type => typeof(IWriteModelConfiguration).IsAssignableFrom(type));
        return modelBuilder;
    }

    /// <summary>
    /// Applies every <see cref="IEntityTypeConfiguration{TEntity}"/> in the assembly
    /// that is also marked <see cref="IReadModelConfiguration"/>. Call from a
    /// <see cref="ReadDbContext"/>'s <c>OnModelCreating</c>.
    /// </summary>
    /// <param name="modelBuilder">The model builder from <c>OnModelCreating</c>.</param>
    /// <param name="configurationsAssembly">
    /// The assembly that holds the service's entity configurations (typically the
    /// service's Infrastructure assembly).
    /// </param>
    public static ModelBuilder ApplyReadModelConfigurations(
        this ModelBuilder modelBuilder,
        Assembly configurationsAssembly)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(
            configurationsAssembly,
            type => typeof(IReadModelConfiguration).IsAssignableFrom(type));
        return modelBuilder;
    }
}
