namespace Kmg.Lumini.BuildingBlocks.Sdk.Authorization;

/// <summary>
/// A request that names the organization it acts in, and the authorizer takes that
/// directly. A create names the organization the new thing will belong to; a request that
/// names none (<c>null</c>) acts in the caller's active organization, as the email template
/// requests do (spec 027).
/// </summary>
/// <remarks>
/// Separate from <see cref="IScopedRequest"/> because that one's id is an entity of the
/// type the permission attribute names. Reusing it for a create would have the id looked up
/// as an entity of the wrong kind, find nothing, and refuse — closed, but for a reason
/// nobody could act on. Implement the property explicitly, so it is not serialized into the
/// request.
/// </remarks>
public interface IOrganizationScopedRequest
{
    /// <summary>
    /// The organization the request acts in, or <c>null</c> for the caller's active
    /// organization - the default a create falls back to when it names none.
    /// </summary>
    Guid? TargetOrganizationId { get; }
}
