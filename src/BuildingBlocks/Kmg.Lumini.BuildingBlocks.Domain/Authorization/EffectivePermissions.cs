namespace Kmg.Lumini.BuildingBlocks.Domain.Authorization;

/// <summary>
/// What a caller may do, worked out from the grants they hold. A permission has two parts
/// that do not interact: <em>what</em> — an access level per entity type, unioned over the
/// caller's roles — and <em>where</em> — the organization of the membership those roles
/// are assigned on, whose subtree they reach.
/// </summary>
/// <remarks>
/// <para>
/// The two parts stay separate because a caller's rights apply at one organization - their
/// membership in the application the request is for - whichever organization each role was
/// defined in, so every grant shares one <see cref="Scope"/>. Where the role was defined decides
/// only whether it counts at all, and that is settled before the grants get here. Were the
/// scope ever to vary by role, this type would have to carry a scope per grant rather than one
/// for all of them.
/// </para>
/// <para>
/// Works on primitive ids so that every service can authorize with it: entity types are
/// their catalog ids, organizations their ids. It knows no catalog, so it does not filter
/// grants for entity types nobody knows - whoever builds it from stored rows does that first.
/// </para>
/// <para>
/// Pure by construction: it is handed the grants and the target's ancestry and returns a
/// verdict. Loading either is the application layer's job, which is what keeps the rule
/// testable without a database.
/// </para>
/// </remarks>
public sealed class EffectivePermissions
{
    private readonly Dictionary<int, AccessType> _grants;

    private EffectivePermissions(Guid? scope, Dictionary<int, AccessType> grants)
    {
        Scope = scope;
        _grants = grants;
    }

    /// <summary>
    /// Somebody who stands nowhere: no scope and no grants. Allows nothing and covers
    /// nothing, not even an empty set of grants - with nowhere to act, there is nothing
    /// to be entitled to.
    /// </summary>
    public static EffectivePermissions None { get; } = new(null, []);

    /// <summary>
    /// The organization the caller's rights apply at: their membership's. A grant reaches this
    /// organization and everything below it. <c>null</c> for <see cref="None"/>.
    /// </summary>
    public Guid? Scope { get; }

    /// <summary>
    /// The scope as an ancestry of its own, for a request that names no target and is
    /// judged where the caller stands: the scope alone, or nothing when there is none -
    /// which no scope passes.
    /// </summary>
    public IReadOnlyCollection<Guid> OwnScope => Scope is { } scope ? [scope] : [];

    /// <summary>
    /// The highest level the caller holds for each entity type they can touch at all, keyed
    /// by entity-type id.
    /// </summary>
    public IReadOnlyDictionary<int, AccessType> Grants => _grants;

    /// <summary>
    /// Works out the effective permissions of somebody in <paramref name="scope"/> holding
    /// <paramref name="grants"/>. Where two grants name the same entity type, the higher
    /// level wins. One implementation of the ladder serves every caller; two would
    /// eventually disagree, and the one that disagreed quietly would be the one deciding
    /// what a caller may do.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="grants"/> is null.</exception>
    public static EffectivePermissions From(
        Guid scope,
        IEnumerable<(int EntityTypeId, AccessType Access)> grants)
    {
        ArgumentNullException.ThrowIfNull(grants);

        var effective = new Dictionary<int, AccessType>();

        foreach (var (entityTypeId, access) in grants)
        {
            if (!effective.TryGetValue(entityTypeId, out var held) || access > held)
            {
                effective[entityTypeId] = access;
            }
        }

        return new EffectivePermissions(scope, effective);
    }

    /// <summary>
    /// Whether every one of <paramref name="grants"/> is something the caller already holds
    /// at that level or higher. What stops somebody handing out more access than they have.
    /// </summary>
    /// <remarks>
    /// A grant naming an entity type the caller does not hold is <b>not</b> covered, and that
    /// includes one nobody knows: it was never held, because the grants were filtered before
    /// they got here. What cannot be compared cannot be approved.
    /// <para>
    /// Says nothing about <em>where</em>. The scope is settled separately by
    /// <see cref="Allows"/> on the organization the role belongs to; this answers only
    /// whether the caller is entitled to the levels being handed out.
    /// </para>
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="grants"/> is null.</exception>
    public bool Covers(IEnumerable<(int EntityTypeId, AccessType Access)> grants)
    {
        ArgumentNullException.ThrowIfNull(grants);

        // Keyed on the missing scope, not on an empty list: somebody who stands somewhere
        // still covers a role with no grants at all.
        if (Scope is null)
        {
            return false;
        }

        foreach (var (entityTypeId, access) in grants)
        {
            if (!_grants.TryGetValue(entityTypeId, out var held) || held < access)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Whether the caller may act at <paramref name="required"/> level on an entity of
    /// <paramref name="entityTypeId"/> that belongs to an organization whose ancestry is
    /// <paramref name="targetAncestry"/>.
    /// </summary>
    /// <param name="entityTypeId">The catalog id of the target's entity type.</param>
    /// <param name="required">The level the request needs.</param>
    /// <param name="targetAncestry">
    /// The target organization and every organization above it, as the closure table stores
    /// them — the self row at depth 0 is why the target's own organization counts as within
    /// its own scope.
    /// </param>
    /// <exception cref="ArgumentNullException"><paramref name="targetAncestry"/> is null.</exception>
    public bool Allows(int entityTypeId, AccessType required, IReadOnlyCollection<Guid> targetAncestry)
    {
        ArgumentNullException.ThrowIfNull(targetAncestry);

        // Where: the caller's organization has to sit on the target's path to the root.
        // Anything else is a different branch of the tree.
        if (Scope is not { } scope || !targetAncestry.Contains(scope))
        {
            return false;
        }

        // What: levels are a ladder, so holding a higher one satisfies a lower requirement.
        // Write implies Read; nothing implies Write.
        return _grants.TryGetValue(entityTypeId, out var held) && held >= required;
    }
}
