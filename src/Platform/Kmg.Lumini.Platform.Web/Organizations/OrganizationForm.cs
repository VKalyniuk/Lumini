using Kmg.Lumini.Access.Sdk.Organizations;
using Kmg.Lumini.Access.Sdk.Organizations.Commands;

namespace Kmg.Lumini.Platform.Web.Organizations;

/// <summary>
/// The organization page's fields as typed, and what is sent from them. Kept in plain C# so
/// the trimming, the required name and the reading of <c>?parent</c> are tested without
/// rendering.
/// </summary>
public sealed class OrganizationForm
{
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// The organization a create goes under, or <c>null</c> for the caller's active
    /// organization. Never changed on an edit: an organization does not move.
    /// </summary>
    public Guid? ParentId { get; private init; }

    /// <summary>
    /// Whether the create page was given a <c>?parent</c> that is not an id. The page shows that
    /// as a parent it could not read, the same as one that does not exist.
    /// </summary>
    public bool HasUnreadableParent { get; private init; }

    /// <summary>The edit page's starting point: the organization as it is now.</summary>
    public static OrganizationForm FromOrganization(OrganizationDto organization) => new()
    {
        Name = organization.Name,
        ParentId = organization.ParentId
    };

    /// <summary>
    /// The create page's starting point, from its <c>?parent</c> value: none means under the
    /// active organization, an id means under that organization.
    /// </summary>
    /// <remarks>
    /// Read from a string because Blazor throws on a query value it cannot bind to a
    /// <see cref="Guid"/>, which would replace the page with the error UI.
    /// </remarks>
    public static OrganizationForm ForNewChild(string? parent)
    {
        if (string.IsNullOrWhiteSpace(parent))
        {
            return new OrganizationForm();
        }

        return Guid.TryParse(parent, out var parentId)
            ? new OrganizationForm { ParentId = parentId }
            : new OrganizationForm { HasUnreadableParent = true };
    }

    /// <summary>Whether Save can be pressed: a name.</summary>
    public bool CanSave() => !string.IsNullOrWhiteSpace(Name);

    // With no parent, the organization is created under the one the caller stands in.
    public CreateOrganizationCommand ToCreateCommand() => new()
    {
        ParentId = ParentId,
        Name = Name.Trim()
    };

    public UpdateOrganizationCommand ToUpdateCommand(Guid id) => new()
    {
        Id = id,
        Name = Name.Trim()
    };
}
