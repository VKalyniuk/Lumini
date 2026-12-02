namespace Kmg.Lumini.BuildingBlocks.Domain.Exceptions;

/// <summary>
/// The operation referenced something that does not exist — an aggregate, or an entry in
/// a hardcoded catalog. Expected: the caller sent an id that is not there, the service is
/// not broken.
/// </summary>
/// <remarks>
/// Only exceptions declared in this namespace have their message returned to the caller
/// (see <c>ResponseDecorator</c>); everything else is reported as an opaque server error.
/// So the message must describe the request, never internal state.
/// </remarks>
public sealed class NotFoundException(string message) : Exception(message);
