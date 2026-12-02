using System.Reflection;
using Kmg.Lumini.BuildingBlocks.Application.Identity;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;

namespace Kmg.Lumini.BuildingBlocks.Application.Authorization;

/// <summary>
/// The platform's permission policy: work out what the caller effectively holds, where the
/// target sits in the organization tree, and refuse anything the first does not reach.
/// </summary>
/// <remarks>
/// The same in every service. What differs is what a service supplies: where its users and
/// grants come from (<see cref="IUserContextSource"/>), where its organization tree comes
/// from (<see cref="IOrganizationAncestrySource"/>), and which organizations its targets
/// belong to (<see cref="ITargetOrganizations"/>).
/// <para>
/// A service calling on its own behalf is decided first and apart: by name, from
/// <see cref="AllowsServiceAttribute"/>, and from nothing about a person.
/// </para>
/// </remarks>
public sealed class RequestAuthorizer(
    ICallerIdentity callerIdentity,
    ICallerContext callerContext,
    IOrganizationAncestry ancestry,
    ITargetOrganizations targets) : IRequestAuthorizer
{
    public async Task AuthorizeAsync(object request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var type = request.GetType();
        var admitted = type.GetCustomAttributes<AllowsServiceAttribute>()
            .Select(attribute => attribute.Service)
            .ToList();

        // A service is admitted by name and by nothing else: no user context, no membership, no
        // grant - it holds none. Decided before the open contracts below, which are open to any
        // person, and a service is not one.
        if (callerIdentity.Service is { } service)
        {
            if (!admitted.Contains(service.Name, StringComparer.Ordinal))
            {
                throw new ForbiddenException($"'{type.Name}' does not admit the service '{service.Name}'.");
            }

            return;
        }

        // Silence is refusal. A contract that declares nothing is one nobody decided about,
        // and the safe reading of an undecided rule is no.
        if (type.GetCustomAttribute<NoPermissionRequiredAttribute>() is not null)
        {
            return;
        }

        var requirement = type.GetCustomAttribute<RequiresPermissionAttribute>();
        if (requirement is null)
        {
            // A request only services may make. Who you are comes before what you may do: with
            // nobody behind the request - no token, an expired one, an issuer nobody trusts - the
            // answer is 401, so a service with a wrong key sees an authentication failure rather
            // than a missing permission. A person is known, and simply not admitted.
            if (admitted.Count > 0 && callerIdentity.Current is null)
            {
                throw new NotAuthenticatedException("The request carries no identity.");
            }

            throw new ForbiddenException(
                $"'{type.Name}' declares no permission requirement, so it is refused.");
        }

        // Entering an application is being a member of it. Checked here rather than in the
        // context, because only the gate knows the request is gated: the open contracts above -
        // the current user, the credential commands - must still answer, so the client can
        // tell the person why they are shut out.
        if (await callerContext.ActiveOrganizationAsync(cancellationToken) is not { } active)
        {
            throw new ForbiddenException("The caller has no membership in this application.");
        }

        var permissions = await callerContext.PermissionsAsync(cancellationToken);
        var entityTypeId = (int)requirement.EntityType;

        IReadOnlyCollection<IReadOnlyCollection<Guid>> ancestries = request switch
        {
            // A target may belong to several organizations - a user is wherever any of their
            // memberships is, in any application - and passing through one is enough. The
            // handlers that touch a particular membership check it again.
            IScopedRequest scoped => await AncestriesOfAsync(
                await targets.ResolveAsync(entityTypeId, scoped.TargetId, cancellationToken),
                cancellationToken),

            // A create that names no organization lands in the active one, so that is what it
            // is gated on. The handler resolves null from the same per-request context.
            IOrganizationScopedRequest creating =>
                [await ancestry.AncestryOfAsync(creating.TargetOrganizationId ?? active, cancellationToken)],

            // No target: the request acts on no particular thing, so only the level is
            // gated. Confining which rows it returns is the query's own job.
            _ => [permissions.OwnScope]
        };

        var access = AccessTypeMap.ToDomain(requirement.Access);
        if (!ancestries.Any(organizationAncestry => permissions.Allows(entityTypeId, access, organizationAncestry)))
        {
            // Names the permission, never whether the target exists: a refusal that leaks
            // existence answers the question it refused.
            throw new ForbiddenException(
                $"{requirement.Access} access over {requirement.EntityType} is required.");
        }
    }

    private async Task<IReadOnlyCollection<IReadOnlyCollection<Guid>>> AncestriesOfAsync(
        IReadOnlyCollection<Guid> organizations,
        CancellationToken cancellationToken)
    {
        var ancestries = new List<IReadOnlyCollection<Guid>>();
        foreach (var organizationId in organizations.Distinct())
        {
            ancestries.Add(await ancestry.AncestryOfAsync(organizationId, cancellationToken));
        }

        return ancestries;
    }
}
