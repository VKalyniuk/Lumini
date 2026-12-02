using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.Access.Application.Applications.ReadModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kmg.Lumini.Access.Infrastructure.Database.Configurations;

/// <summary>Read-side mapping for <see cref="ApplicationReadModel"/> (the <c>applications</c> table).</summary>
internal sealed class ApplicationReadModelConfiguration
    : IEntityTypeConfiguration<ApplicationReadModel>, IReadModelConfiguration
{
    public void Configure(EntityTypeBuilder<ApplicationReadModel> builder)
    {
        builder.ToTable("applications");

        builder.HasKey(application => application.Id);
        builder.Property(application => application.Id).ValueGeneratedNever();
        builder.Property(application => application.Name).IsRequired();
        builder.Property(application => application.Settings).HasColumnType("jsonb").IsRequired();
    }
}
