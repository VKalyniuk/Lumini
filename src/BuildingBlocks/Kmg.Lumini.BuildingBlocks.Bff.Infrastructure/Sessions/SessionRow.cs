using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kmg.Lumini.BuildingBlocks.Bff.Infrastructure.Sessions;

/// <summary>The stored shape of a <see cref="Session"/>.</summary>
/// <remarks>
/// Separate from the record the rest of the BFF passes around so the mapping can change -
/// another column, a different store - without the sign-in code being rewritten.
/// </remarks>
internal sealed class SessionRow
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public Guid ApplicationId { get; set; }

    public string Issuer { get; set; } = string.Empty;

    public string Subject { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset IdleExpiresAt { get; set; }

    public DateTimeOffset AbsoluteExpiresAt { get; set; }

    public bool MustChangePassword { get; set; }

    /// <summary>
    /// Where the session stands. No foreign key: the <c>bff</c> schema references nothing in
    /// <c>access</c>, and an organization deleted since simply falls back to the caller's
    /// membership.
    /// </summary>
    public Guid? ActiveOrganizationId { get; set; }

    /// <summary>
    /// SHA-256 of the token the browser holds. The token itself is never stored, so a read of
    /// this table yields nothing that can be presented as a session. Not on <see cref="Session"/>:
    /// it is how a row is found, not something the rest of the BFF has any use for.
    /// </summary>
    public byte[] TokenHash { get; set; } = [];

    public Session ToSession() =>
        new(
            Id,
            UserId,
            ApplicationId,
            Issuer,
            Subject,
            CreatedAt,
            IdleExpiresAt,
            AbsoluteExpiresAt,
            MustChangePassword,
            ActiveOrganizationId);

    public static SessionRow From(Session session, byte[] tokenHash) => new()
    {
        TokenHash = tokenHash,
        Id = session.Id,
        UserId = session.UserId,
        ApplicationId = session.ApplicationId,
        Issuer = session.Issuer,
        Subject = session.Subject,
        CreatedAt = session.CreatedAt,
        IdleExpiresAt = session.IdleExpiresAt,
        AbsoluteExpiresAt = session.AbsoluteExpiresAt,
        MustChangePassword = session.MustChangePassword,
        ActiveOrganizationId = session.ActiveOrganizationId
    };
}

internal sealed class SessionRowConfiguration : IEntityTypeConfiguration<SessionRow>
{
    /// <summary>Maximum length of an issuer, matching what the Access service accepts.</summary>
    public const int IssuerMaxLength = 200;

    /// <summary>Maximum length of a subject: the ceiling OpenID Connect puts on <c>sub</c>.</summary>
    public const int SubjectMaxLength = 255;

    public void Configure(EntityTypeBuilder<SessionRow> builder)
    {
        builder.ToTable("sessions");

        builder.HasKey(session => session.Id);
        builder.Property(session => session.Id).ValueGeneratedNever();

        builder.Property(session => session.Issuer).HasMaxLength(IssuerMaxLength).IsRequired();
        builder.Property(session => session.Subject).HasMaxLength(SubjectMaxLength).IsRequired();

        // Revocation searches by person, in every application at once, which is the whole
        // reason this store is shared rather than one per BFF.
        builder.HasIndex(session => session.UserId);

        // How every request finds its session. Unique because two sessions answering to one
        // token would be one person signed in as another.
        builder.Property(session => session.TokenHash).IsRequired();
        builder.HasIndex(session => session.TokenHash).IsUnique();

        // Expired rows are removed as they are met; this is what makes a sweep cheap.
        builder.HasIndex(session => session.AbsoluteExpiresAt);
    }
}
