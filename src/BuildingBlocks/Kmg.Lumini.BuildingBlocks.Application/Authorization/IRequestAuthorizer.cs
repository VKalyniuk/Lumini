namespace Kmg.Lumini.BuildingBlocks.Application.Authorization;

/// <summary>
/// Decides whether the current caller may have a request handled. Implemented per service,
/// because what a permission means is the service's own business; BuildingBlocks only knows
/// that something has to be asked before a handler runs.
/// </summary>
public interface IRequestAuthorizer
{
    /// <summary>
    /// Throws when the caller may not have <paramref name="request"/> handled, and returns
    /// otherwise.
    /// </summary>
    /// <remarks>
    /// Throwing rather than returning a verdict is deliberate: a caller that forgets to
    /// inspect a returned value has silently allowed the request, and this is the one place
    /// in the pipeline where that mistake is unrecoverable.
    /// </remarks>
    Task AuthorizeAsync(object request, CancellationToken cancellationToken = default);
}
