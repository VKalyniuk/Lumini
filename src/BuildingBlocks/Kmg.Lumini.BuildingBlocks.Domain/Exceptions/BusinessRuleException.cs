namespace Kmg.Lumini.BuildingBlocks.Domain.Exceptions;

/// <summary>
/// The request was understood and everything it references exists, but a domain rule
/// refuses it — e.g. deleting an organization that still has children. Expected, and
/// the caller can act on it, so the message is returned as-is.
/// </summary>
/// <remarks>
/// Only exceptions declared in this namespace have their message returned to the caller
/// (see <c>ResponseDecorator</c>); everything else is reported as an opaque server error.
/// So the message must describe the rule, never internal state.
/// </remarks>
public sealed class BusinessRuleException(string message) : Exception(message);
