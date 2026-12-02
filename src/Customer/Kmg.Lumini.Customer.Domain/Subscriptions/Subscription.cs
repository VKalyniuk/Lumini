using Kmg.Lumini.BuildingBlocks.Domain.Entities;
using Kmg.Lumini.Customer.Domain.Subscriptions.Events;

namespace Kmg.Lumini.Customer.Domain.Subscriptions;

/// <summary>
/// A subscription: the aggregate root and consistency boundary for one subscription, which
/// belongs to exactly one organization for its whole life.
/// </summary>
/// <remarks>
/// The organization is the Access service's, so it is held by value as a plain
/// <see cref="Guid"/>: Customer owns no organization type and no table to point a foreign key
/// at. Whether it exists, and whether the caller reaches it, is decided by the permission gate
/// when the subscription is created (spec 015).
/// </remarks>
public sealed class Subscription : AggregateRoot<SubscriptionId>
{
    /// <summary>Maximum length of a subscription's name.</summary>
    public const int NameMaxLength = 200;

    /// <summary>The Access organization this subscription belongs to. Never changes.</summary>
    public Guid OrganizationId { get; private set; }

    public string Name { get; private set; }

    private Subscription(SubscriptionId id, Guid organizationId, string name)
        : base(id)
    {
        OrganizationId = organizationId;
        Name = name;
    }

    // Required by EF Core to materialize the aggregate before setting its state.
    private Subscription()
    {
        Name = null!;
    }

    /// <summary>Creates a subscription in the given organization.</summary>
    /// <exception cref="ArgumentException">
    /// The organization id is empty, or the name is empty or longer than <see cref="NameMaxLength"/>.
    /// </exception>
    public static Subscription Create(Guid organizationId, string name)
    {
        if (organizationId == Guid.Empty)
        {
            throw new ArgumentException("A subscription must belong to an organization.", nameof(organizationId));
        }

        var normalizedName = NormalizeName(name);

        var subscription = new Subscription(SubscriptionId.New(), organizationId, normalizedName);
        subscription.RaiseDomainEvent(
            new SubscriptionCreatedDomainEvent(subscription.Id, organizationId, normalizedName));

        return subscription;
    }

    /// <summary>Renames the subscription. A no-op when the trimmed name is unchanged.</summary>
    /// <exception cref="ArgumentException">The name is empty or longer than <see cref="NameMaxLength"/>.</exception>
    public void Rename(string name)
    {
        var normalized = NormalizeName(name);
        if (normalized == Name)
        {
            return;
        }

        var previous = Name;
        Name = normalized;
        RaiseDomainEvent(new SubscriptionRenamedDomainEvent(Id, previous, normalized));
    }

    /// <summary>
    /// Records that the subscription is being deleted, so the deletion is published as a domain
    /// event within the same unit of work.
    /// </summary>
    public void MarkDeleted()
    {
        RaiseDomainEvent(new SubscriptionDeletedDomainEvent(Id, OrganizationId));
    }

    private static string NormalizeName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Subscription name must not be empty.", nameof(name));
        }

        var trimmed = name.Trim();
        if (trimmed.Length > NameMaxLength)
        {
            throw new ArgumentException($"Subscription name must be at most {NameMaxLength} characters.", nameof(name));
        }

        return trimmed;
    }
}
