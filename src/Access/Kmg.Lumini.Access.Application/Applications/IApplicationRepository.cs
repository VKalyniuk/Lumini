using Kmg.Lumini.BuildingBlocks.Application.Persistence;

namespace Kmg.Lumini.Access.Application.Applications;

/// <summary>Write-side repository for the <c>Application</c> aggregate.</summary>
/// <remarks>
/// The aggregate is fully qualified here because, in type-argument position, the bare
/// name <c>Application</c> binds to the <c>Kmg.Lumini.Access.Application</c> namespace
/// (an enclosing namespace outranks the project-wide alias). The alias still applies to
/// <c>ApplicationId</c>, whose only clash is with the <see cref="System.ApplicationId"/> type.
/// </remarks>
public interface IApplicationRepository
    : IRepository<Kmg.Lumini.Access.Domain.Applications.Application, ApplicationId>
{
    /// <summary>True when any application still belongs to the organization.</summary>
    /// <remarks>
    /// Asked before deleting an organization: the database refuses to orphan an
    /// application, so without this check the delete comes back as a concurrency conflict
    /// that names the wrong reason.
    /// </remarks>
    Task<bool> ExistsForOrganizationAsync(
        Kmg.Lumini.Access.Domain.Organizations.OrganizationId organizationId,
        CancellationToken cancellationToken = default);
}
