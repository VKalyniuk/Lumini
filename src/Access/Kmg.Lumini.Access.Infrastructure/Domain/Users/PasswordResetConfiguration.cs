using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.Access.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kmg.Lumini.Access.Infrastructure.Domain.Users;

/// <summary>
/// Write-side mapping for the <see cref="PasswordReset"/> aggregate: one row per user at most,
/// keyed by the user's own id, found by the hash of the token its link carries.
/// </summary>
internal sealed class PasswordResetConfiguration : IEntityTypeConfiguration<PasswordReset>, IWriteModelConfiguration
{
    public void Configure(EntityTypeBuilder<PasswordReset> builder)
    {
        builder.ToTable("password_resets");

        // The key is the user's id, which makes "a new link replaces the old" a property of
        // the schema: there is nowhere for a second one to go.
        builder.HasKey(reset => reset.Id);

        builder.Property(reset => reset.Id)
            .HasConversion(id => id.Value, value => new UserId(value))
            .HasColumnName("user_id")
            .ValueGeneratedNever();

        // The concurrency token: a reissue changes it, so a completion that read the old link
        // fails at commit instead of succeeding with a link that was just replaced, and two
        // completions of one link cannot both remove the row.
        builder.Property(reset => reset.TokenHash)
            .HasMaxLength(PasswordReset.TokenHashMaxLength)
            .IsRequired()
            .IsConcurrencyToken();

        builder.HasIndex(reset => reset.TokenHash).IsUnique();

        builder.Property(reset => reset.Email)
            .HasMaxLength(User.EmailMaxLength)
            .IsRequired();

        builder.Property(reset => reset.IssuedAt).IsRequired();
        builder.Property(reset => reset.ExpiresAt).IsRequired();

        // Deleting the user removes the reset: a link to an account that is gone has nothing
        // to open.
        builder.HasOne<User>()
            .WithOne()
            .HasForeignKey<PasswordReset>(reset => reset.Id)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
