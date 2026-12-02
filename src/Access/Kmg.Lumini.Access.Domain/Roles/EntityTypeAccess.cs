using Kmg.Lumini.BuildingBlocks.Domain.ValueObjects;

namespace Kmg.Lumini.Access.Domain.Roles;

/// <summary>
/// A kind of entity that access can be granted over. Entity-type accesses are a
/// fixed, hardcoded catalog (not stored in a table): the set of protected resource
/// types the platform knows about. A <see cref="RoleAccess"/> references one entity
/// type; the type's stable integer <see cref="Id"/> is what gets persisted.
/// </summary>
/// <remarks>
/// Extend this catalog to add a new entity type in the future (assign the next free
/// id and add it to <see cref="All"/>); existing data and grants are unaffected.
/// </remarks>
public sealed class EntityTypeAccess : ValueObject
{
    /// <summary>Access over organizations.</summary>
    public static readonly EntityTypeAccess Organization = new(1, "Organization");

    /// <summary>Access over users.</summary>
    public static readonly EntityTypeAccess User = new(2, "User");

    /// <summary>Access over applications.</summary>
    public static readonly EntityTypeAccess Application = new(3, "Application");

    /// <summary>Access over roles.</summary>
    public static readonly EntityTypeAccess Role = new(4, "Role");

    /// <summary>Access over subscriptions, which the Customer service owns.</summary>
    public static readonly EntityTypeAccess Subscription = new(5, "Subscription");

    /// <summary>
    /// Access over the email templates, which the Notifications service owns. An override
    /// belongs to one organization and is reached at the active organization by the ordinary rule.
    /// </summary>
    public static readonly EntityTypeAccess EmailTemplate = new(6, "EmailTemplate");

    /// <summary>Access over LeadGen searches, which the LeadGenSearch service owns.</summary>
    public static readonly EntityTypeAccess Search = new(7, "Search");

    /// <summary>Access over LeadGen leads, which the LeadGenSearch service owns.</summary>
    public static readonly EntityTypeAccess Lead = new(8, "Lead");

    /// <summary>Every known entity type. Extend this catalog to add a new type.</summary>
    public static readonly IReadOnlyCollection<EntityTypeAccess> All = [Organization, User, Application, Role, Subscription, EmailTemplate, Search, Lead];

    /// <summary>
    /// The entity types Quant owns, which the seeded Quant Admin role holds at Write.
    /// Every entry is also in <see cref="All"/>. Empty until Quant adds its first type.
    /// </summary>
    public static readonly IReadOnlyCollection<EntityTypeAccess> QuantTypes = [];

    /// <summary>
    /// The entity types LeadGen owns, which the seeded LeadGen Admin role holds at Write.
    /// Every entry is also in <see cref="All"/>.
    /// </summary>
    public static readonly IReadOnlyCollection<EntityTypeAccess> LeadGenTypes = [Search, Lead];

    public int Id { get; }

    public string Name { get; }

    private EntityTypeAccess(int id, string name)
    {
        Id = id;
        Name = name;
    }

    /// <summary>Resolves an entity type by its id, or null when the id is not a known type.</summary>
    public static EntityTypeAccess? FromId(int id) => All.FirstOrDefault(entityType => entityType.Id == id);

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Id;
    }

    public override string ToString() => Name;
}
