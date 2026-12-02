using Kmg.Lumini.BuildingBlocks.Sdk.Messaging;

namespace Kmg.Lumini.Access.Sdk.Messages;

/// <summary>
/// Access deleted an organization. Published once the deletion commits, so a consumer can let go of
/// what it holds for that organization.
/// </summary>
/// <param name="OrganizationId">The organization that no longer exists.</param>
public sealed record OrganizationDeletedMessage(Guid OrganizationId) : IIntegrationMessage;
