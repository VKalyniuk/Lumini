namespace Kmg.Lumini.BuildingBlocks.Domain.Exceptions;

/// <summary>
/// The request carries no identity the service can use, so it cannot be told who is
/// asking. Reported as <c>401</c>.
/// </summary>
/// <remarks>
/// Deliberately distinct from a refusal to act on behalf of somebody the service *can*
/// identify, which is a <c>403</c>. One says "say who you are", the other says "you may
/// not"; a client that cannot tell them apart cannot know whether signing in again would
/// help.
/// </remarks>
public sealed class NotAuthenticatedException(string message) : Exception(message);
