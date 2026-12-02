using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.Access.Application.Users.ReadModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kmg.Lumini.Access.Infrastructure.Database.Configurations;

/// <summary>Read-side mapping for <see cref="UserIdentityReadModel"/> (the <c>user_identities</c> table).</summary>
internal sealed class UserIdentityReadModelConfiguration
    : IEntityTypeConfiguration<UserIdentityReadModel>, IReadModelConfiguration
{
    public void Configure(EntityTypeBuilder<UserIdentityReadModel> builder)
    {
        builder.ToTable("user_identities");

        builder.HasKey(identity => new { identity.UserId, identity.Issuer, identity.Subject });
    }
}
