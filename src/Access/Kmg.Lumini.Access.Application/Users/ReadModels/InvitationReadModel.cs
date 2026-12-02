namespace Kmg.Lumini.Access.Application.Users.ReadModels;

/// <summary>
/// Read-side projection of an invitation row: whose it is and until when its link works. The
/// token hash is deliberately absent - nothing on the read path has any business with it.
/// </summary>
public sealed class InvitationReadModel
{
    public Guid UserId { get; init; }

    public DateTimeOffset ExpiresAt { get; init; }
}
