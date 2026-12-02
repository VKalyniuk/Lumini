namespace Kmg.Lumini.Access.Application.Users.ReadModels;

/// <summary>
/// Read-side projection of one way a user can prove who they are. This is what resolves an
/// incoming caller to a user: a lookup on (<see cref="Issuer"/>, <see cref="Subject"/>),
/// which is a join rather than a column on the user precisely so one person can hold
/// identities from several providers.
/// </summary>
public sealed class UserIdentityReadModel
{
    public Guid UserId { get; init; }

    public string Issuer { get; init; } = string.Empty;

    public string Subject { get; init; } = string.Empty;
}
