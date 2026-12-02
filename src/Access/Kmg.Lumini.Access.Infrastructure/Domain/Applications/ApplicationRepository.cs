using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.Access.Application.Applications;
using Kmg.Lumini.Access.Domain.Organizations;
using Microsoft.EntityFrameworkCore;

namespace Kmg.Lumini.Access.Infrastructure.Domain.Applications;

/// <summary>EF Core write-side repository for the <c>Application</c> aggregate.</summary>
internal sealed class ApplicationRepository(AccessWriteDbContext context)
    : Repository<AccessWriteDbContext, Kmg.Lumini.Access.Domain.Applications.Application, ApplicationId>(context),
      IApplicationRepository
{
    public Task<bool> ExistsForOrganizationAsync(
        OrganizationId organizationId,
        CancellationToken cancellationToken = default) =>
        Set.AnyAsync(application => application.OrganizationId == organizationId, cancellationToken);
}
