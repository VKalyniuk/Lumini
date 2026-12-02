using Kmg.Lumini.BuildingBlocks.Application.Commands;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Domain.Applications;
using Kmg.Lumini.Access.Sdk.Applications.Commands;

namespace Kmg.Lumini.Access.Application.Applications;

/// <summary>Updates an application's name and settings; the pipeline commits the change.</summary>
internal sealed class Update(IApplicationRepository applications) : ICommandHandler<UpdateApplicationCommand>
{
    public async Task Handle(UpdateApplicationCommand request, CancellationToken cancellationToken)
    {
        var id = new ApplicationId(request.Id);
        var application = await applications.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Application '{request.Id}' was not found.");

        application.Rename(request.Name);
        application.ChangeSettings(request.Settings);
    }
}
