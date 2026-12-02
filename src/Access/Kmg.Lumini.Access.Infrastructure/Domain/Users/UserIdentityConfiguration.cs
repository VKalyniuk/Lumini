using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.Access.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kmg.Lumini.Access.Infrastructure.Domain.Users;

/// <summary>
/// Write-side mapping for <see cref="UserIdentity"/>, the rows a user owns through
/// <see cref="User.Identities"/>. The unique index on (issuer, subject) is what makes one
/// identity resolve to exactly one user; the application layer checks first so a duplicate
/// is a business-rule failure rather than an opaque database error, and this index is the
/// safety net behind that check.
/// </summary>
internal sealed class UserIdentityConfiguration : IEntityTypeConfiguration<UserIdentity>, IWriteModelConfiguration
{
    public void Configure(EntityTypeBuilder<UserIdentity> builder)
    {
        builder.ToTable("user_identities");

        builder.HasKey(identity => new { identity.UserId, identity.Issuer, identity.Subject });

        builder.Property(identity => identity.UserId)
            .HasConversion(id => id.Value, value => new UserId(value))
            .HasColumnName("user_id");

        builder.Property(identity => identity.Issuer)
            .HasMaxLength(UserIdentity.IssuerMaxLength)
            .IsRequired();

        builder.Property(identity => identity.Subject)
            .HasMaxLength(UserIdentity.SubjectMaxLength)
            .IsRequired();

        builder.HasIndex(identity => new { identity.Issuer, identity.Subject })
            .IsUnique();

        builder.HasData(new
        {
            UserId = User.PlatformAdministratorId,
            Issuer = UserIdentity.LocalIssuer,
            Subject = User.PlatformAdministratorSubject
        });
    }
}
