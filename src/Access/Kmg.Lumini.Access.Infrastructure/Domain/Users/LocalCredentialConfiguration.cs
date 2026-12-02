using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.Access.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kmg.Lumini.Access.Infrastructure.Domain.Users;

/// <summary>
/// Write-side mapping for the <see cref="LocalCredential"/> aggregate: one row per user at
/// most, keyed by the user's own id, and removed with the user it belongs to.
/// </summary>
internal sealed class LocalCredentialConfiguration
    : IEntityTypeConfiguration<LocalCredential>, IWriteModelConfiguration
{
    public void Configure(EntityTypeBuilder<LocalCredential> builder)
    {
        builder.ToTable("local_credentials");

        // The key is the user's id, which is what makes "at most one credential per user" a
        // property of the schema rather than of a handler that remembers to check.
        builder.HasKey(credential => credential.Id);

        builder.Property(credential => credential.Id)
            .HasConversion(id => id.Value, value => new UserId(value))
            .HasColumnName("user_id")
            .ValueGeneratedNever();

        builder.Property(credential => credential.PasswordHash)
            .HasMaxLength(LocalCredential.PasswordHashMaxLength)
            .IsRequired();

        builder.Property(credential => credential.MustChangePassword)
            .IsRequired();

        builder.Ignore(credential => credential.HasUsablePassword);

        // Deleting the user removes the credential: a secret outliving the account it
        // belongs to is not a state worth being able to reach.
        builder.HasOne<User>()
            .WithOne()
            .HasForeignKey<LocalCredential>(credential => credential.Id)
            .OnDelete(DeleteBehavior.Cascade);

        // The seeded administrator gets a row with no usable hash and a forced change, so
        // the first password from configuration has somewhere to land and cannot be the
        // account's permanent one. Seeded for the same reason the user row is: a deployment
        // step that has to be remembered is one that is eventually forgotten.
        builder.HasData(new
        {
            Id = User.PlatformAdministratorId,
            PasswordHash = LocalCredential.NoUsableHash,
            MustChangePassword = true
        });
    }
}
