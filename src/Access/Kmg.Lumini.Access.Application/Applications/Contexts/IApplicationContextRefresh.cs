namespace Kmg.Lumini.Access.Application.Applications.Contexts;

/// <summary>
/// Writes every application's context to the shared cache (spec Q-058). Run at start and then
/// periodically by Access.Infrastructure, which cannot see the internal implementation.
/// </summary>
public interface IApplicationContextRefresh
{
    /// <summary>Writes the context of every application, with no lifetime.</summary>
    Task RunAsync(CancellationToken cancellationToken);
}
