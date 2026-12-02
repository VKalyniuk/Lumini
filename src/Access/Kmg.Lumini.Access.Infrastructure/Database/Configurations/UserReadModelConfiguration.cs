using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.Access.Application.Users.ReadModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kmg.Lumini.Access.Infrastructure.Database.Configurations;

/// <summary>Read-side mapping for <see cref="UserReadModel"/> (the <c>users</c> table).</summary>
internal sealed class UserReadModelConfiguration : IEntityTypeConfiguration<UserReadModel>, IReadModelConfiguration
{
    public void Configure(EntityTypeBuilder<UserReadModel> builder)
    {
        builder.ToTable("users");

        builder.HasKey(user => user.Id);
        builder.Property(user => user.Id).ValueGeneratedNever();
        builder.Property(user => user.FirstName).IsRequired();
        builder.Property(user => user.LastName);
        builder.Property(user => user.Email).IsRequired();
        builder.Property(user => user.EmailVerifiedAt);
    }
}
