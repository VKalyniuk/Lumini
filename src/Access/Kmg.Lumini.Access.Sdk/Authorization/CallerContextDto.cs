namespace Kmg.Lumini.Access.Sdk.Authorization;

/// <summary>
/// Who the caller is in the application their token names, as another service's gate needs it
/// on a cache miss: their user, their membership's organization there, and the grants of the
/// roles they hold there. Facts, never a verdict - the asking service decides.
/// </summary>
/// <param name="UserId">The user the caller's identity maps to.</param>
/// <param name="ApplicationId">The application the context is for; <c>null</c> when the token names none.</param>
/// <param name="MembershipOrganizationId">The membership's organization; <c>null</c> with no membership there.</param>
/// <param name="Grants">Every grant of every role held there, unmerged.</param>
public record CallerContextDto(
    Guid UserId,
    Guid? ApplicationId,
    Guid? MembershipOrganizationId,
    IReadOnlyList<GrantDto> Grants);
