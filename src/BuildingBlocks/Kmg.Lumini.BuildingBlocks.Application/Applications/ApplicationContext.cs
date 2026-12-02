namespace Kmg.Lumini.BuildingBlocks.Application.Applications;

/// <summary>
/// An application as its own frontend needs it: its id and its settings, the opaque JSON
/// document Access stores (spec Q-058). Written to the shared cache by Access, the owner of
/// applications, under <see cref="ApplicationCacheKeys.Context"/>, and read there by the
/// application's frontend, which never asks Access.
/// </summary>
/// <remarks>
/// The whole <paramref name="Settings"/> document becomes readable by the frontend, so an
/// application's settings never hold a secret.
/// </remarks>
public sealed record ApplicationContext(Guid ApplicationId, string Settings);
