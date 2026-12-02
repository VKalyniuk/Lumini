using Kmg.Lumini.BuildingBlocks.Api.DataBinder;
using Kmg.Lumini.BuildingBlocks.Sdk.Commands;
using Kmg.Lumini.BuildingBlocks.Sdk.Queries;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Kmg.Lumini.BuildingBlocks.Api.Endpoints;

public static class EndpointExtensions
{
    public static RouteHandlerBuilder MediateGet<TQuery>(this RouteGroupBuilder builder, string pattern)
        where TQuery : class, IBaseQuery, new()
    {
        return Handle<TQuery>(builder.MapGet, pattern);
    }

    public static RouteHandlerBuilder MediatePost<TCommand>(this RouteGroupBuilder builder, string pattern)
        where TCommand : class, IBaseCommand, new()
    {
        return HandleRequestModel<TCommand>(builder.MapPost, pattern);
    }

    public static RouteHandlerBuilder MediatePut<TCommand>(this RouteGroupBuilder builder, string pattern)
        where TCommand : class, IBaseCommand, new()
    {
        return HandleRequestModel<TCommand>(builder.MapPut, pattern);
    }

    public static RouteHandlerBuilder MediateDelete<TCommand>(this RouteGroupBuilder builder, string pattern)
        where TCommand : class, IBaseCommand, new()
    {
        return Handle<TCommand>(builder.MapDelete, pattern);
    }

    private delegate RouteHandlerBuilder MapDelegate(string pattern, Delegate @delegate);

    private static RouteHandlerBuilder HandleRequestModel<TRequest>(MapDelegate mapper, string pattern)
        where TRequest : class, new()
    {
        var handler = async (
                IDataBinder dataBinder,
                IMediator mediator,
                CancellationToken cancellationToken,
                TRequest requestModel) =>
        {
            var request = await dataBinder.Bind<TRequest>(requestModel);
            return await mediator.Send(request, cancellationToken);
        };

        return mapper(pattern, handler)
            .AddEndpointFilter<ResponseDecorator>();
            //.WithOpenApiConfiguration<RouteHandlerBuilder, TRequest>(pattern);
    }

    private static RouteHandlerBuilder Handle<TRequest>(MapDelegate mapper, string pattern)
        where TRequest : class, new()
    {
        var handler = async (
                IDataBinder dataBinder,
                IMediator mediator,
                CancellationToken cancellationToken) =>
        {
            var request = await dataBinder.Bind<TRequest>(new TRequest());
            return await mediator.Send(request, cancellationToken);
        };

        return mapper(pattern, handler)
            .AddEndpointFilter<ResponseDecorator>();
            //.WithOpenApiConfiguration<RouteHandlerBuilder, TRequest>(pattern, configureAllProperties: true);
    }
}
