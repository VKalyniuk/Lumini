using Kmg.Lumini.BuildingBlocks.Domain.Events;

namespace Kmg.Lumini.Access.Domain.Organizations.Events;

/// <summary>
/// Raised when an <see cref="Organization"/> is created. <see cref="ParentId"/> is
/// null for the root organization and the parent's id for every other node.
/// </summary>
public sealed record OrganizationCreatedDomainEvent(
    OrganizationId OrganizationId,
    string Name,
    int Level,
    OrganizationId? ParentId) : IDomainEvent;
