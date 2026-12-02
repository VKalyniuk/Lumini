namespace Kmg.Lumini.BuildingBlocks.Api.Identity;

/// <summary>
/// What <see cref="HttpCallerIdentity"/> needs to know about the token this service validates:
/// its own audience. A token for another audience the bearer handler accepted counts only on an
/// endpoint declaring <see cref="AcceptsAudienceAttribute"/> for it.
/// </summary>
/// <param name="Audience">
/// This service's own audience; <c>null</c> when no caller authentication is composed, and
/// then no audience is checked - nothing authenticates a request in such a service anyway.
/// </param>
public sealed record CallerTokenValidation(string? Audience);
