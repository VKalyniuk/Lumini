using Kmg.Lumini.BuildingBlocks.Application.Caching;
using Kmg.Lumini.BuildingBlocks.Application.Commands;
using Kmg.Lumini.BuildingBlocks.Application.Queries;
using Kmg.Lumini.BuildingBlocks.Domain.Authorization;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Application.Users;
using Kmg.Lumini.Access.Domain.Users;
using Kmg.Lumini.Access.Sdk.Credentials;
using Kmg.Lumini.Access.Sdk.Credentials.Commands;

namespace Kmg.Lumini.Access.Application.Credentials;

/// <summary>
/// Checks an address and a password and answers with the caller's seam key, or <c>null</c>.
/// </summary>
/// <remarks>
/// Every failure looks and costs the same. An unknown address, a user with no local
/// credential, a wrong password and a throttled address all return <c>null</c> after a hash
/// verification has actually been performed - against the hasher's dummy hash where there is
/// no real one - because returning early would let response time enumerate who has an
/// account.
///
/// The handler answers rather than throws: a refusal is the expected outcome of a sign-in
/// attempt, not a fault, and a thrown exception would also roll back the attempt it needs to
/// have counted.
///
/// Membership is checked only after the password has verified, so refusing a non-member
/// costs what a successful sign-in costs and tells somebody without the password nothing. A
/// correct password clears the throttle and re-hashes a stale hash, member or not.
/// </remarks>
internal sealed class Verify(
    IReadDb db,
    ILocalCredentialRepository credentials,
    IPasswordHasher hasher,
    ICacheService cache) : ICommandHandler<VerifyCredentialCommand, VerifiedCallerDto?>
{
    public async Task<VerifiedCallerDto?> Handle(
        VerifyCredentialCommand request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            return Refuse(request.Password);
        }

        // Normalized by the domain's own rule, so a lookup and a write agree on what the
        // stored form of an address is.
        var email = User.NormalizeEmail(request.Email);
        var throttleKey = SignInThrottle.KeyFor(email);

        var failures = await FailuresAsync(throttleKey, cancellationToken);
        if (failures >= SignInThrottle.MaxFailedAttempts)
        {
            // Answered like a wrong password on purpose: a distinguishable "too many
            // attempts" would tell a caller which addresses are worth attacking.
            return Refuse(request.Password);
        }

        var found = await FindLocalUserAsync(email, cancellationToken);
        if (found is null)
        {
            await CountFailureAsync(throttleKey, failures, cancellationToken);
            return Refuse(request.Password);
        }

        var credential = await credentials.GetByIdAsync(new UserId(found.UserId), cancellationToken);
        if (credential is null)
        {
            await CountFailureAsync(throttleKey, failures, cancellationToken);
            return Refuse(request.Password);
        }

        var verification = hasher.Verify(credential.PasswordHash, request.Password);
        if (verification == PasswordVerification.Failed)
        {
            await CountFailureAsync(throttleKey, failures, cancellationToken);
            return null;
        }

        if (verification == PasswordVerification.SucceededNeedsRehash)
        {
            // The same password at current parameters. Raising the cost later therefore
            // upgrades accounts as their owners sign in, with nobody having to be asked.
            credential.Rehash(hasher.Hash(request.Password));
        }

        await cache.RemoveAsync(throttleKey, cancellationToken);

        return new VerifiedCallerDto(
            found.UserId,
            found.Issuer,
            found.Subject,
            credential.MustChangePassword,
            await StartingOrganizationAsync(found.UserId, request.ApplicationId, cancellationToken));
    }

    // Where the session starts: the organization last switched to while it is still within
    // reach, otherwise the membership's own, otherwise nowhere - no membership here.
    private async Task<Guid?> StartingOrganizationAsync(
        Guid userId,
        Guid applicationId,
        CancellationToken cancellationToken)
    {
        var memberships = await db.UserMemberships
            .Where(membership => membership.UserId == userId && membership.ApplicationId == applicationId)
            .Select(membership => membership.OrganizationId)
            .ToPaginatedListAsync(skip: 0, take: 1, cancellationToken);

        if (memberships.Items.Count == 0)
        {
            return null;
        }

        var remembered = await db.UserLastActiveOrganizations
            .Where(active => active.UserId == userId && active.ApplicationId == applicationId)
            .Select(active => active.OrganizationId)
            .ToPaginatedListAsync(skip: 0, take: 1, cancellationToken);

        Guid? requested = remembered.Items.Count == 0 ? null : remembered.Items[0];

        IReadOnlyCollection<Guid> requestedAncestry = [];
        if (requested is { } asked)
        {
            var ancestry = await db.OrganizationClosures
                .Where(closure => closure.DescendantId == asked)
                .Select(closure => closure.AncestorId)
                .ToPaginatedListAsync(skip: 0, take: int.MaxValue, cancellationToken);

            requestedAncestry = ancestry.Items;
        }

        return ActiveOrganization.Resolve(memberships.Items[0], requested, requestedAncestry);
    }

    // Verifies against a hash of a password nobody knows, so that having no credential to
    // check costs what checking one costs.
    private VerifiedCallerDto? Refuse(string password)
    {
        hasher.Verify(hasher.DummyHash, password ?? string.Empty);

        return null;
    }

    private async Task<int> FailuresAsync(string key, CancellationToken cancellationToken) =>
        await cache.GetAsync<int?>(key, cancellationToken) ?? 0;

    private Task CountFailureAsync(string key, int failures, CancellationToken cancellationToken) =>
        cache.SetAsync(key, failures + 1, SignInThrottle.Window, cancellationToken);

    // The seam needs (issuer, subject), which lives on the identity rather than on the user:
    // a person given a password always has a local identity, which is what
    // User.EnsureLocalIdentity guarantees wherever a password is set.
    private async Task<LocalUser?> FindLocalUserAsync(string email, CancellationToken cancellationToken)
    {
        var page = await db.Users
            .Where(user => user.Email == email)
            .SelectMany(user => db.UserIdentities
                .Where(identity => identity.UserId == user.Id && identity.Issuer == UserIdentity.LocalIssuer)
                .Select(identity => new LocalUser(user.Id, identity.Issuer, identity.Subject)))
            .ToPaginatedListAsync(skip: 0, take: 1, cancellationToken);

        return page.Items.FirstOrDefault();
    }

    private sealed record LocalUser(Guid UserId, string Issuer, string Subject);
}
