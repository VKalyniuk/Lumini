using Kmg.Lumini.BuildingBlocks.Domain.Entities;
using Kmg.Lumini.Access.Domain.Organizations.Events;

namespace Kmg.Lumini.Access.Domain.Organizations;

/// <summary>
/// An organization in the Access service hierarchy: the aggregate root and
/// consistency boundary for a single node of the tree. Hierarchy is expressed with
/// a closure table — every node owns its ancestor paths (<see cref="Ancestors"/>),
/// so a node is created either as the single hardcoded <see cref="CreateRoot"/> or
/// as a child of an existing node via <see cref="CreateChild"/>.
/// </summary>
public sealed class Organization : AggregateRoot<OrganizationId>
{
    /// <summary>Maximum length of an organization's name.</summary>
    public const int NameMaxLength = 200;

    /// <summary>Level of the top (root) organization; levels start at 1.</summary>
    public const int RootLevel = 1;

    /// <summary>Name of the hardcoded top organization.</summary>
    public const string RootName = "Platform";

    /// <summary>Identity of the hardcoded top organization.</summary>
    /// <remarks>Contracts name it as <c>BuildingBlocks.Sdk</c>'s <c>PlatformRoot.OrganizationId</c>; a test pins the two together.</remarks>
    public static readonly OrganizationId RootId = new(new Guid("00000000-0000-0000-0000-000000000001"));

    /// <summary>Name of the seeded Quant Platform organization, a child of the root.</summary>
    /// <remarks>A seed value only: no runtime code reads it, and a rename of the record does not change it.</remarks>
    public const string QuantPlatformName = "Quant Platform";

    /// <summary>Identity of the seeded Quant Platform organization, a child of the root.</summary>
    public static readonly OrganizationId QuantPlatformId = new(new Guid("00000000-0000-0000-0000-000000000002"));

    /// <summary>Name of the seeded LeadGen Platform organization, a child of the root.</summary>
    /// <remarks>A seed value only: no runtime code reads it, and a rename of the record does not change it.</remarks>
    public const string LeadGenPlatformName = "LeadGen Platform";

    /// <summary>Identity of the seeded LeadGen Platform organization, a child of the root.</summary>
    public static readonly OrganizationId LeadGenPlatformId = new(new Guid("00000000-0000-0000-0000-000000000003"));

    private readonly List<OrganizationClosure> _ancestors = [];

    public string Name { get; private set; }

    /// <summary>Depth in the hierarchy, starting at <see cref="RootLevel"/> (1) for the root.</summary>
    public int Level { get; private set; }

    /// <summary>
    /// This organization's paths to each of its ancestors, plus itself at depth 0 —
    /// i.e. the closure rows whose descendant is this organization.
    /// </summary>
    public IReadOnlyCollection<OrganizationClosure> Ancestors => _ancestors.AsReadOnly();

    /// <summary>True when this is the top (root) organization.</summary>
    public bool IsRoot => Id == RootId;

    private Organization(OrganizationId id, string name, int level)
        : base(id)
    {
        Name = name;
        Level = level;
    }

    // Required by EF Core to materialize the aggregate before setting its state.
    private Organization()
    {
        Name = null!;
    }

    /// <summary>
    /// Creates the hardcoded top organization ("Platform", level 1) with only its
    /// self-reference closure row. There is exactly one root in the hierarchy.
    /// </summary>
    public static Organization CreateRoot()
    {
        var organization = new Organization(RootId, RootName, RootLevel);
        organization._ancestors.Add(OrganizationClosure.SelfReference(organization.Id));
        organization.RaiseDomainEvent(
            new OrganizationCreatedDomainEvent(organization.Id, organization.Name, organization.Level, ParentId: null));

        return organization;
    }

    /// <summary>
    /// Creates a child organization under <paramref name="parent"/>. The child's
    /// level is one below the parent's, and its closure rows are the parent's ancestor
    /// rows extended by one level plus the child's own self-reference — keeping the
    /// closure table consistent without touching any existing node.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parent"/> is null.</exception>
    /// <exception cref="ArgumentException">The name is empty or exceeds <see cref="NameMaxLength"/>.</exception>
    public static Organization CreateChild(Organization parent, string name)
    {
        ArgumentNullException.ThrowIfNull(parent);

        var normalized = NormalizeName(name);

        var child = new Organization(OrganizationId.New(), normalized, parent.Level + 1);
        child._ancestors.Add(OrganizationClosure.SelfReference(child.Id));
        foreach (var parentPath in parent._ancestors)
        {
            child._ancestors.Add(OrganizationClosure.Link(parentPath.AncestorId, child.Id, parentPath.Depth + 1));
        }

        child.RaiseDomainEvent(
            new OrganizationCreatedDomainEvent(child.Id, child.Name, child.Level, parent.Id));

        return child;
    }

    /// <summary>Renames the organization. A no-op when the name is unchanged.</summary>
    /// <exception cref="ArgumentException">The name is empty or exceeds <see cref="NameMaxLength"/>.</exception>
    public void Rename(string name)
    {
        var normalized = NormalizeName(name);
        if (normalized == Name)
        {
            return;
        }

        Name = normalized;
        RaiseDomainEvent(new OrganizationRenamedDomainEvent(Id, normalized));
    }

    /// <summary>
    /// Records that the organization is being deleted, so the deletion is published
    /// as a domain event within the same unit of work.
    /// </summary>
    public void MarkDeleted()
    {
        RaiseDomainEvent(new OrganizationDeletedDomainEvent(Id));
    }

    private static string NormalizeName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Organization name must not be empty.", nameof(name));
        }

        var trimmed = name.Trim();
        if (trimmed.Length > NameMaxLength)
        {
            throw new ArgumentException($"Organization name must be at most {NameMaxLength} characters.", nameof(name));
        }

        return trimmed;
    }
}
