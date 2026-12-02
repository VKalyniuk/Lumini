using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.Access.Application.Applications.ReadModels;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Application.Organizations.ReadModels;
using Kmg.Lumini.Access.Application.Roles.ReadModels;
using Kmg.Lumini.Access.Application.Users.ReadModels;
using Microsoft.EntityFrameworkCore;

namespace Kmg.Lumini.Access.Infrastructure.Database;

/// <summary>
/// Read-side (query) DbContext for the Access service: no tracking, never writes.
/// Implements <see cref="IReadDb"/> so query handlers compose its read models as
/// <see cref="IQueryable{T}"/>; read-side <c>IEntityTypeConfiguration</c>s (marked
/// <see cref="IReadModelConfiguration"/>) in this assembly are applied automatically.
/// </summary>
public sealed class AccessReadDbContext(DbContextOptions<AccessReadDbContext> options)
    : ReadDbContext(options), IReadDb
{
    public IQueryable<UserReadModel> Users => Set<UserReadModel>();

    public IQueryable<UserIdentityReadModel> UserIdentities => Set<UserIdentityReadModel>();

    public IQueryable<UserRoleReadModel> UserRoles => Set<UserRoleReadModel>();

    public IQueryable<UserMembershipReadModel> UserMemberships => Set<UserMembershipReadModel>();

    public IQueryable<UserActiveOrganizationReadModel> UserLastActiveOrganizations => Set<UserActiveOrganizationReadModel>();

    public IQueryable<InvitationReadModel> Invitations => Set<InvitationReadModel>();

    public IQueryable<OrganizationReadModel> Organizations => Set<OrganizationReadModel>();

    public IQueryable<OrganizationClosureReadModel> OrganizationClosures => Set<OrganizationClosureReadModel>();

    public IQueryable<ApplicationReadModel> Applications => Set<ApplicationReadModel>();

    public IQueryable<RoleReadModel> Roles => Set<RoleReadModel>();

    public IQueryable<RoleAccessReadModel> RoleAccesses => Set<RoleAccessReadModel>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(AccessSchema.Name);
        modelBuilder.ApplyReadModelConfigurations(typeof(AccessReadDbContext).Assembly);
    }
}
