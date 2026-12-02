using DomainAccessType = Kmg.Lumini.BuildingBlocks.Domain.Authorization.AccessType;
using SdkAccessType = Kmg.Lumini.BuildingBlocks.Sdk.Authorization.AccessType;

namespace Kmg.Lumini.BuildingBlocks.Application.Authorization;

/// <summary>
/// Maps between the contract <see cref="SdkAccessType"/> (carried by commands and DTOs)
/// and the <see cref="DomainAccessType"/> the domain model uses. Kept explicit so the
/// two enums can never drift into a silent mismatch.
/// </summary>
public static class AccessTypeMap
{
    public static DomainAccessType ToDomain(SdkAccessType access) => access switch
    {
        SdkAccessType.Read => DomainAccessType.Read,
        SdkAccessType.Write => DomainAccessType.Write,
        _ => throw new ArgumentOutOfRangeException(nameof(access), access, "Unknown access type."),
    };

    public static SdkAccessType ToContract(DomainAccessType access) => access switch
    {
        DomainAccessType.Read => SdkAccessType.Read,
        DomainAccessType.Write => SdkAccessType.Write,
        _ => throw new ArgumentOutOfRangeException(nameof(access), access, "Unknown access type."),
    };
}
