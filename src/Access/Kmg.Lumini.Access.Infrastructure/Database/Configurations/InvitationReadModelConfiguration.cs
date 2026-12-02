using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.Access.Application.Users.ReadModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kmg.Lumini.Access.Infrastructure.Database.Configurations;

/// <summary>Read-side mapping for <see cref="InvitationReadModel"/> (the <c>invitations</c> table).</summary>
internal sealed class InvitationReadModelConfiguration : IEntityTypeConfiguration<InvitationReadModel>, IReadModelConfiguration
{
    public void Configure(EntityTypeBuilder<InvitationReadModel> builder)
    {
        builder.ToTable("invitations");

        builder.HasKey(invitation => invitation.UserId);
        builder.Property(invitation => invitation.ExpiresAt).IsRequired();
    }
}
