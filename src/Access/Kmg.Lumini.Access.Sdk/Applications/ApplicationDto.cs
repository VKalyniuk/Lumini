namespace Kmg.Lumini.Access.Sdk.Applications;

/// <summary>
/// An application installed in an organization. <paramref name="Settings"/> is an
/// opaque JSON document whose shape depends on the application type.
/// </summary>
public record ApplicationDto(
    Guid Id,
    Guid OrganizationId,
    Guid TypeId,
    string TypeName,
    string Name,
    string Settings);
