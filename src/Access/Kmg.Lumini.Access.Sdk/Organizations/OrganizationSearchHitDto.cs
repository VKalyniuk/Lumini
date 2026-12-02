namespace Kmg.Lumini.Access.Sdk.Organizations;

/// <summary>
/// An organization within the caller's reach whose name matched a search.
/// </summary>
/// <param name="Path">
/// The names of its reached ancestors, top-down, excluding itself - so two organizations with one
/// name can be told apart. Empty for a root of reach; never names an organization outside it.
/// </param>
public record OrganizationSearchHitDto(Guid Id, string Name, int Level, IReadOnlyList<string> Path);
