using MediatR;

namespace Kmg.Lumini.BuildingBlocks.Application.Authorization;

/// <summary>
/// Asks <see cref="IRequestAuthorizer"/> before any handler runs. Registered ahead of the
/// unit-of-work behaviour, so a refused command never opens a transaction.
/// </summary>
/// <remarks>
/// Being a pipeline behaviour rather than endpoint metadata is what keeps a refusal inside
/// the <c>Result</c> envelope: ASP.NET's own authorization short-circuits before the
/// endpoint filter that builds it, and a 401 with no envelope is the one failure shape the
/// SDK cannot read like the others. It also means every caller of a handler is checked, not
/// only the ones arriving over HTTP.
/// </remarks>
public sealed class AuthorizationBehavior<TRequest, TResponse>(IRequestAuthorizer authorizer)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        await authorizer.AuthorizeAsync(request, cancellationToken);

        return await next(cancellationToken);
    }
}
