using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Queries;

namespace Kmg.Lumini.Access.Sdk.Applications.Queries;

/// <summary>
/// Whether an application exists, for the platform and leadgen services' startup check of
/// <c>Bff:ApplicationId</c>.
/// </summary>
/// <remarks>
/// For the platform and leadgen services only, and for no person: it declares nothing a person
/// could hold, so a person is refused, by silence. It is not <see cref="GetApplicationByIdQuery"/>,
/// because that one answers only within the caller's reach, and a service has none.
/// </remarks>
[AllowsService("platform")]
[AllowsService("leadgen")]
public class GetApplicationExistsQuery : IQuery<bool>
{
    public Guid Id { get; set; }
}
