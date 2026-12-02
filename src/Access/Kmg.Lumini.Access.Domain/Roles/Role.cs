using Kmg.Lumini.BuildingBlocks.Domain.Authorization;
using Kmg.Lumini.BuildingBlocks.Domain.Entities;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Domain.Roles.Events;

namespace Kmg.Lumini.Access.Domain.Roles;

/// <summary>
/// A role in the Access service: the aggregate root and consistency boundary for a
/// single named set of permissions. A role is always created within exactly one
/// <see cref="Organization"/> (referenced by id) and carries a set of
/// <see cref="RoleAccess"/> grants — one access level (<see cref="AccessType"/>) per
/// <see cref="EntityTypeAccess"/>. Roles are administrative containers: they group
/// grants for assignment; they do not themselves reference users.
/// </summary>
public sealed class Role : AggregateRoot<RoleId>
{
    /// <summary>Maximum length of a role's name.</summary>
    public const int NameMaxLength = 200;

    /// <summary>Name of the seeded administrator role in the Platform (root) organization.</summary>
    public const string PlatformAdminName = "Platform Admin";

    /// <summary>Identity of the seeded Platform Admin role.</summary>
    public static readonly RoleId PlatformAdminId = new(new Guid("b1000000-0000-0000-0000-000000000001"));

    /// <summary>Name of the seeded administrator role in the Quant Platform organization.</summary>
    /// <remarks>A seed value only: no runtime code reads it, and a rename of the record does not change it.</remarks>
    public const string QuantAdminName = "Quant Admin";

    /// <summary>Identity of the seeded Quant Admin role.</summary>
    public static readonly RoleId QuantAdminId = new(new Guid("b1000000-0000-0000-0000-000000000002"));

    /// <summary>Name of the seeded administrator role in the LeadGen Platform organization.</summary>
    /// <remarks>A seed value only: no runtime code reads it, and a rename of the record does not change it.</remarks>
    public const string LeadGenAdminName = "LeadGen Admin";

    /// <summary>Identity of the seeded LeadGen Admin role.</summary>
    public static readonly RoleId LeadGenAdminId = new(new Guid("b1000000-0000-0000-0000-000000000003"));

    private readonly List<RoleAccess> _accesses = [];

    /// <summary>The organization this role belongs to.</summary>
    public OrganizationId OrganizationId { get; private set; }

    public string Name { get; private set; }

    /// <summary>The role's access grants — at most one per entity type.</summary>
    public IReadOnlyCollection<RoleAccess> Accesses => _accesses.AsReadOnly();

    private Role(RoleId id, OrganizationId organizationId, string name)
        : base(id)
    {
        OrganizationId = organizationId;
        Name = name;
    }

    // Required by EF Core to materialize the aggregate before setting its state.
    private Role()
    {
        Name = null!;
    }

    /// <summary>
    /// Creates a role in the given organization. A role can only exist within an
    /// organization, so the owning <paramref name="organizationId"/> is required. The
    /// role starts with no grants; add them with <see cref="GrantAccess"/>.
    /// </summary>
    /// <exception cref="ArgumentException">The name is empty or exceeds <see cref="NameMaxLength"/>.</exception>
    public static Role Create(OrganizationId organizationId, string name)
    {
        var normalized = NormalizeName(name);

        var role = new Role(RoleId.New(), organizationId, normalized);
        role.RaiseDomainEvent(new RoleCreatedDomainEvent(role.Id, organizationId, normalized));

        return role;
    }

    /// <summary>
    /// Grants the role an access level over an entity type. Because access levels form
    /// a ladder (<see cref="AccessType.Write"/> implies <see cref="AccessType.Read"/>),
    /// a role holds a single grant per entity type: granting when a grant already
    /// exists replaces its level. A no-op when the level is unchanged.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="entityType"/> is null.</exception>
    public void GrantAccess(EntityTypeAccess entityType, AccessType access)
    {
        ArgumentNullException.ThrowIfNull(entityType);

        var existing = _accesses.FirstOrDefault(grant => grant.EntityTypeAccessId == entityType.Id);
        if (existing is not null)
        {
            if (existing.Access == access)
            {
                return;
            }

            existing.ChangeAccess(access);
        }
        else
        {
            _accesses.Add(RoleAccess.Grant(Id, entityType, access));
        }

        RaiseDomainEvent(new RoleAccessGrantedDomainEvent(Id, entityType.Id, access));
    }

    /// <summary>
    /// Revokes the role's access over an entity type. A no-op when the role holds no
    /// grant for that entity type.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="entityType"/> is null.</exception>
    public void RevokeAccess(EntityTypeAccess entityType)
    {
        ArgumentNullException.ThrowIfNull(entityType);

        var existing = _accesses.FirstOrDefault(grant => grant.EntityTypeAccessId == entityType.Id);
        if (existing is null)
        {
            return;
        }

        _accesses.Remove(existing);
        RaiseDomainEvent(new RoleAccessRevokedDomainEvent(Id, entityType.Id));
    }

    /// <summary>Renames the role. A no-op when the name is unchanged.</summary>
    /// <exception cref="ArgumentException">The name is empty or exceeds <see cref="NameMaxLength"/>.</exception>
    public void Rename(string name)
    {
        var normalized = NormalizeName(name);
        if (normalized == Name)
        {
            return;
        }

        Name = normalized;
        RaiseDomainEvent(new RoleRenamedDomainEvent(Id, normalized));
    }

    /// <summary>
    /// Records that the role is being deleted, so the deletion is published as a domain
    /// event within the same unit of work.
    /// </summary>
    public void MarkDeleted()
    {
        RaiseDomainEvent(new RoleDeletedDomainEvent(Id));
    }

    private static string NormalizeName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Role name must not be empty.", nameof(name));
        }

        var trimmed = name.Trim();
        if (trimmed.Length > NameMaxLength)
        {
            throw new ArgumentException($"Role name must be at most {NameMaxLength} characters.", nameof(name));
        }

        return trimmed;
    }
}
