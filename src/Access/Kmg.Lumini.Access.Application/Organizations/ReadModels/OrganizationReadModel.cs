namespace Kmg.Lumini.Access.Application.Organizations.ReadModels;

/// <summary>
/// Read-side projection of an organization row, queried on the read path and
/// projected into read DTOs. Kept free of domain behavior; the EF mapping lives in
/// Infrastructure.
/// </summary>
public sealed class OrganizationReadModel
{
    public Guid Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public int Level { get; init; }
}
