using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.Access.Sdk.Roles;
using Kmg.Lumini.Access.Sdk.Roles.Commands;

namespace Kmg.Lumini.Platform.Web.Roles;

/// <summary>
/// The role page's fields as typed, and what is sent from them: a name, and a level per
/// entity type of the catalog. Kept in plain C# so the trimming and the grants sent are
/// tested without rendering.
/// </summary>
public sealed class RoleForm
{
    /// <summary>The level of an entity type the role grants nothing over.</summary>
    public const int None = 0;

    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// The level chosen per entity type id: <see cref="None"/>, or an <see cref="AccessType"/>
    /// as its number, which is what a select binds to.
    /// </summary>
    public Dictionary<int, int> Levels { get; } = new();

    /// <summary>The create page's starting point: no name, and nothing granted.</summary>
    public static RoleForm New(IEnumerable<EntityTypeAccessDto> catalog)
    {
        var form = new RoleForm();
        foreach (var entityType in catalog)
        {
            form.Levels[entityType.Id] = None;
        }

        return form;
    }

    /// <summary>The edit page's starting point: the role's name and the level of every catalog type.</summary>
    public static RoleForm FromRole(RoleDto role, IEnumerable<EntityTypeAccessDto> catalog)
    {
        var form = New(catalog);
        form.Name = role.Name;
        foreach (var access in role.Accesses)
        {
            form.Levels[access.EntityTypeAccessId] = (int)access.Access;
        }

        return form;
    }

    /// <summary>Whether Save can be pressed: a name.</summary>
    public bool CanSave() => !string.IsNullOrWhiteSpace(Name);

    // It names no organization: the role is created where the caller stands.
    public CreateRoleCommand ToCreateCommand() => new()
    {
        OrganizationId = null,
        Name = Name.Trim(),
        Accesses = Grants()
    };

    // The update reconciles to exactly these grants, so a type left at None is revoked.
    public UpdateRoleCommand ToUpdateCommand(Guid id) => new()
    {
        Id = id,
        Name = Name.Trim(),
        Accesses = Grants()
    };

    private List<RoleAccessInput> Grants() =>
        Levels
            .Where(level => level.Value != None)
            .Select(level => new RoleAccessInput { EntityTypeAccessId = level.Key, Access = (AccessType)level.Value })
            .ToList();
}
