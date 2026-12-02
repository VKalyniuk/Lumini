namespace Kmg.Lumini.Access.Application.Roles.ReadModels;

/// <summary>
/// Read-side projection of a role row. Its access grants are a separate read model
/// (<see cref="RoleAccessReadModel"/>) joined on the read path.
/// </summary>
public sealed class RoleReadModel
{
    public Guid Id { get; init; }

    public Guid OrganizationId { get; init; }

    public string Name { get; init; } = string.Empty;
}
