namespace Kmg.Lumini.BuildingBlocks.Infrastructure.Identity;

/// <summary>
/// What a service needs to mint a caller token for itself: its name and the key every service
/// validates against. The same <c>CallerToken</c> section the BFF and the receiving services read.
/// </summary>
public sealed class ServiceTokenOptions
{
    public const string Section = "CallerToken";

    /// <summary>The name this service mints under, carried as <c>svc</c>: <c>platform</c>, <c>access</c>.</summary>
    public string ServiceName { get; set; } = string.Empty;

    public string SigningKey { get; set; } = string.Empty;

    /// <summary>
    /// How long a minted token is good for. Short, as the BFF's: one is minted per call, so there
    /// is nothing cached to go stale.
    /// </summary>
    public TimeSpan Lifetime { get; set; } = TimeSpan.FromMinutes(2);
}
