using Kmg.Lumini.BuildingBlocks.Application.Persistence;
using Kmg.Lumini.Access.Domain.Roles;

namespace Kmg.Lumini.Access.Application.Roles;

/// <summary>Write-side repository for the <see cref="Role"/> aggregate.</summary>
/// <remarks>
/// The implementation loads a role together with its access grants so the aggregate is
/// fully materialized before it is mutated.
/// </remarks>
public interface IRoleRepository : IRepository<Role, RoleId>;
