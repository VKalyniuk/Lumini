using Kmg.Lumini.BuildingBlocks.Sdk.HttpClient;

namespace Kmg.Lumini.Customer.Sdk;

/// <summary>
/// Marker every Customer resource interface derives from, so <c>AddCustomerSdk</c> registers
/// them all.
/// </summary>
[ServiceAudience("customer")]
public interface ICustomerApi : IKmgHttpClient;
