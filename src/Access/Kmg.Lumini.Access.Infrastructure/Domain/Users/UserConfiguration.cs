using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kmg.Lumini.Access.Infrastructure.Domain.Users;

/// <summary>
/// Write-side mapping for the <see cref="User"/> aggregate. The aggregate owns its
/// identities, role assignments and memberships, each mapped as a collection. The owning
/// organization is a restricted foreign key so a user is never orphaned, matching how
/// a role behaves.
/// </summary>
internal sealed class UserConfiguration : IEntityTypeConfiguration<User>, IWriteModelConfiguration
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users");

        builder.HasKey(user => user.Id);

        builder.Property(user => user.Id)
            .HasConversion(id => id.Value, value => new UserId(value))
            .ValueGeneratedNever();

        builder.Property(user => user.FirstName)
            .HasMaxLength(User.NameMaxLength)
            .IsRequired();

        // Optional: some people have one name.
        builder.Property(user => user.LastName)
            .HasMaxLength(User.NameMaxLength);

        builder.Property(user => user.Email)
            .HasMaxLength(User.EmailMaxLength)
            .IsRequired();

        // The handle has to resolve to one person: the sign-in form takes an address and a
        // password and never asks which organization.
        builder.HasIndex(user => user.Email).IsUnique();

        // Null while the address has proven nothing, which is what every row that predates
        // invitations reads as.
        builder.Property(user => user.EmailVerifiedAt);

        builder.Ignore(user => user.HasLocalIdentity);

        // The user owns its identities via the user foreign key; deleting the user
        // removes them.
        builder.HasMany(user => user.Identities)
            .WithOne()
            .HasForeignKey(identity => identity.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(user => user.Identities)
            .HasField("_identities")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        // The user owns its role assignments the same way; deleting the user removes them.
        // The role side of each assignment is restricted — see UserRoleConfiguration.
        builder.HasMany(user => user.Roles)
            .WithOne()
            .HasForeignKey(assignment => assignment.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(user => user.Roles)
            .HasField("_roles")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        // And its memberships; the application and organization sides are restricted - see
        // UserMembershipConfiguration.
        builder.HasMany(user => user.Memberships)
            .WithOne()
            .HasForeignKey(membership => membership.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(user => user.Memberships)
            .HasField("_memberships")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        // Where the next sign-in starts. Holds nothing up: it cascades with the user, the
        // application and the organization - see UserActiveOrganizationConfiguration.
        builder.HasMany(user => user.LastActiveOrganizations)
            .WithOne()
            .HasForeignKey(active => active.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(user => user.LastActiveOrganizations)
            .HasField("_lastActiveOrganizations")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        // Optimistic concurrency. A membership change writes user_memberships only, so the
        // aggregate bumps this and the users row is updated WHERE version matches what was
        // read: a second writer from the same read updates no row and loses. xmin alone would
        // not move, because nothing else about the users row changes.
        builder.Property(user => user.Version)
            .IsConcurrencyToken();

        // Seed the administrator; their membership in the Platform at the root is seeded
        // with the memberships (UserMembershipConfiguration). Seeded rather than
        // created by a deployment step, because a step that must be remembered is one that
        // is eventually forgotten — and forgetting this one leaves an environment nobody can
        // administer. The password is not here: it arrives from configuration at first
        // start, with a forced change.
        builder.HasData(new
        {
            Id = User.PlatformAdministratorId,
            FirstName = User.PlatformAdministratorFirstName,
            LastName = User.PlatformAdministratorLastName,
            Email = User.PlatformAdministratorEmail,
            Version = 0
        });
    }
}
