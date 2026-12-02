using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.Access.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kmg.Lumini.Access.Infrastructure.Domain.Users;

/// <summary>
/// Write-side mapping for the <see cref="Invitation"/> aggregate: one row per user at most,
/// keyed by the user's own id, found by the hash of the token its link carries.
/// </summary>
internal sealed class InvitationConfiguration : IEntityTypeConfiguration<Invitation>, IWriteModelConfiguration
{
    public void Configure(EntityTypeBuilder<Invitation> builder)
    {
        builder.ToTable("invitations");

        // The key is the user's id, which makes "a new link replaces the old" a property of
        // the schema: there is nowhere for a second one to go.
        builder.HasKey(invitation => invitation.Id);

        builder.Property(invitation => invitation.Id)
            .HasConversion(id => id.Value, value => new UserId(value))
            .HasColumnName("user_id")
            .ValueGeneratedNever();

        // The concurrency token: a reissue changes it, so an accept that read the old link
        // fails at commit instead of succeeding with a link that was just replaced, and two
        // accepts of one link cannot both remove the row.
        builder.Property(invitation => invitation.TokenHash)
            .HasMaxLength(Invitation.TokenHashMaxLength)
            .IsRequired()
            .IsConcurrencyToken();

        builder.HasIndex(invitation => invitation.TokenHash).IsUnique();

        builder.Property(invitation => invitation.Email)
            .HasMaxLength(User.EmailMaxLength)
            .IsRequired();

        builder.Property(invitation => invitation.IssuedAt).IsRequired();
        builder.Property(invitation => invitation.ExpiresAt).IsRequired();

        // Deleting the user removes the invitation: a link to an account that is gone has
        // nothing to open.
        builder.HasOne<User>()
            .WithOne()
            .HasForeignKey<Invitation>(invitation => invitation.Id)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
