namespace Kmg.Lumini.Access.Domain.Users;

/// <summary>
/// One way a person proves who they are: the identity provider that vouched for them
/// (<see cref="Issuer"/>) and that provider's handle for them (<see cref="Subject"/>).
/// A user owns its identities; the pair is unique across all users, so one
/// (<see cref="Issuer"/>, <see cref="Subject"/>) never points at two people.
/// </summary>
/// <remarks>
/// A user holds a set of these rather than a single pair so that adding a second provider
/// later is a new row instead of a schema migration and an aggregate rewrite. Nothing in
/// the domain ever branches on which provider an identity came from — it only needs the
/// pair to be stable and unique — which is what keeps adding a provider a configuration
/// change rather than a code change.
/// </remarks>
public sealed class UserIdentity
{
    /// <summary>
    /// The issuer of identities this platform vouches for itself, rather than delegating to
    /// an external provider. A well-known name so that seeding and sign-in agree on it —
    /// nothing in the domain treats it differently from any other issuer.
    /// </summary>
    public const string LocalIssuer = "lumini:local";

    /// <summary>Maximum length of an issuer.</summary>
    public const int IssuerMaxLength = 200;

    /// <summary>
    /// Maximum length of a subject. 255 because that is the ceiling OpenID Connect puts on
    /// the <c>sub</c> claim, and a locally issued subject holds to the same contract.
    /// </summary>
    public const int SubjectMaxLength = 255;

    public UserId UserId { get; private set; }

    /// <summary>The identity provider, e.g. <c>lumini:local</c>.</summary>
    public string Issuer { get; private set; }

    /// <summary>
    /// The provider's identifier for the person. Opaque and stable: never an email address
    /// or a sign-in name, because those change while the person does not, and an identity
    /// that moves is an identity that silently detaches somebody from their account.
    /// </summary>
    public string Subject { get; private set; }

    private UserIdentity(UserId userId, string issuer, string subject)
    {
        UserId = userId;
        Issuer = issuer;
        Subject = subject;
    }

    // Required by EF Core to materialize the row before setting its state.
    private UserIdentity()
    {
        Issuer = null!;
        Subject = null!;
    }

    /// <summary>Whether this identity is the given issuer/subject pair, compared ordinally.</summary>
    /// <remarks>
    /// Ordinal and case-sensitive on purpose. Subjects are opaque provider-issued strings,
    /// and case-folding them would merge two distinct identities into one; which of the two
    /// people that lets in is not a question worth leaving to a comparison default.
    /// </remarks>
    internal bool Matches(string issuer, string subject) =>
        string.Equals(Issuer, issuer, StringComparison.Ordinal) &&
        string.Equals(Subject, subject, StringComparison.Ordinal);

    internal static UserIdentity Create(UserId userId, string issuer, string subject) =>
        new(userId, Normalize(issuer, nameof(issuer), IssuerMaxLength), Normalize(subject, nameof(subject), SubjectMaxLength));

    private static string Normalize(string value, string parameterName, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException($"User identity {parameterName} must not be empty.", parameterName);
        }

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            throw new ArgumentException(
                $"User identity {parameterName} must be at most {maxLength} characters.",
                parameterName);
        }

        return trimmed;
    }
}
