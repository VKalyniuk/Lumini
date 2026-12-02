namespace Kmg.Lumini.BuildingBlocks.Sdk.Authorization;

/// <summary>
/// The Platform root organization, the top of the tree, as a contract can name it.
/// </summary>
/// <remarks>
/// No request names it today: the email templates, which once did (spec 026), act in the
/// caller's active organization since spec 027. It remains the organization a message without
/// an organization path stands at. The value equals Access's <c>Organization.RootId</c> and
/// Notifications' <c>EmailTemplateResolution.PlatformRootId</c>; they stay separate literals
/// because a Domain does not reference an Sdk, and unit tests pin them together.
/// </remarks>
public static class PlatformRoot
{
    /// <summary>The root organization's id.</summary>
    public static readonly Guid OrganizationId = new("00000000-0000-0000-0000-000000000001");
}
