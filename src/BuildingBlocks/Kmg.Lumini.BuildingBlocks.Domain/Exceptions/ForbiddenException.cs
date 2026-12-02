namespace Kmg.Lumini.BuildingBlocks.Domain.Exceptions;

/// <summary>
/// The service knows who is asking and will not do it for them. Reported as <c>403</c>.
/// </summary>
/// <remarks>
/// Distinct from <see cref="NotAuthenticatedException"/>, which means the service does not
/// know who is asking at all. The message names the permission that was missing and never
/// whether the thing acted on exists, because a refusal that leaks existence is a way of
/// answering the question it refused.
/// </remarks>
public sealed class ForbiddenException(string message) : Exception(message);
