namespace Kmg.Lumini.Access.Application.Applications.ReadModels;

/// <summary>
/// Read-side projection of an application row. The type name is not stored; it is
/// resolved from the hardcoded catalog by <c>TypeId</c> on the read path.
/// </summary>
public sealed class ApplicationReadModel
{
    public Guid Id { get; init; }

    public Guid OrganizationId { get; init; }

    public Guid TypeId { get; init; }

    public string Name { get; init; } = string.Empty;

    public string Settings { get; init; } = string.Empty;
}
