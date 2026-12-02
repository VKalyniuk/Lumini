using Kmg.Lumini.BuildingBlocks.Api.Endpoints;
using Kmg.Lumini.Customer.Sdk;
using Kmg.Lumini.Customer.Sdk.Subscriptions.Commands;
using Kmg.Lumini.Customer.Sdk.Subscriptions.Queries;

namespace Kmg.Lumini.Customer.Api.Endpoints;

internal class Subscriptions : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder builder)
    {
        var group = builder.MapGroup($"/api/{SubscriptionEndpoints.Resource}");

        group.MediateGet<GetSubscriptionsQuery>(SubscriptionEndpoints.GetList);
        group.MediateGet<GetSubscriptionByIdQuery>(SubscriptionEndpoints.GetById);
        group.MediatePost<CreateSubscriptionCommand>(SubscriptionEndpoints.Create);
        group.MediatePut<UpdateSubscriptionCommand>(SubscriptionEndpoints.Update);
        group.MediateDelete<DeleteSubscriptionCommand>(SubscriptionEndpoints.Delete);
    }
}
