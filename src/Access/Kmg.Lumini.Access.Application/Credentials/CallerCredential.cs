using Kmg.Lumini.BuildingBlocks.Application.Identity;
using Kmg.Lumini.BuildingBlocks.Application.Queries;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Application.Users;
using Kmg.Lumini.Access.Domain.Users;

namespace Kmg.Lumini.Access.Application.Credentials;

/// <summary>
/// Resolves "the caller's own credential" for the two commands that act on nobody else:
/// changing a password and changing an address.
/// </summary>
/// <remarks>
/// Both are <c>[NoPermissionRequired]</c>, so this is what stands in for authorization: the
/// caller is whoever the request's identity resolves to, and the only row they can touch is
/// their own. There is no parameter naming a user, which is what makes acting on somebody
/// else impossible rather than merely refused.
/// </remarks>
internal sealed class CallerCredential(ICallerIdentity callerIdentity, IReadDb db)
{
    /// <summary>
    /// The calling user's id.
    /// </summary>
    /// <exception cref="NotAuthenticatedException">The request carries no usable identity.</exception>
    /// <exception cref="NotFoundException">
    /// The identity is authenticated and belongs to no user - a token minted for somebody
    /// who has since been removed.
    /// </exception>
    public async Task<UserId> IdAsync(CancellationToken cancellationToken)
    {
        var caller = callerIdentity.Current
            ?? throw new NotAuthenticatedException("The request carries no identity.");

        var identities = await db.UserIdentities
            .Where(identity => identity.Issuer == caller.Issuer && identity.Subject == caller.Subject)
            .Select(identity => identity.UserId)
            .ToPaginatedListAsync(skip: 0, take: 1, cancellationToken);

        var userId = identities.Items.Count > 0
            ? identities.Items[0]
            : throw new NotFoundException(
                $"Identity '{caller.Subject}' from '{caller.Issuer}' is authenticated but belongs to no user.");

        return new UserId(userId);
    }
}
