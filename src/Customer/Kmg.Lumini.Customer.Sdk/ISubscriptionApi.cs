using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.BuildingBlocks.Sdk.HttpClient;
using Kmg.Lumini.BuildingBlocks.Sdk.Models;
using Kmg.Lumini.Customer.Sdk.Subscriptions;
using Kmg.Lumini.Customer.Sdk.Subscriptions.Commands;
using Kmg.Lumini.Customer.Sdk.Subscriptions.Queries;
using Refit;

namespace Kmg.Lumini.Customer.Sdk;

[RestResource(SubscriptionEndpoints.Resource)]
public interface ISubscriptionApi : ICustomerApi
{
    [Get(SubscriptionEndpoints.GetList)]
    Task<Result<PaginatedList<SubscriptionDto>>> GetListAsync([Query] GetSubscriptionsQuery query, CancellationToken cancellationToken = default);

    [Get(SubscriptionEndpoints.GetById)]
    Task<Result<SubscriptionDto?>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    [Post(SubscriptionEndpoints.Create)]
    Task<Result<Guid>> CreateAsync([Body] CreateSubscriptionCommand command, CancellationToken cancellationToken = default);

    [Put(SubscriptionEndpoints.Update)]
    Task<Result> UpdateAsync(Guid id, [Body] UpdateSubscriptionCommand command, CancellationToken cancellationToken = default);

    [Delete(SubscriptionEndpoints.Delete)]
    Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public static class SubscriptionEndpoints
{
    public const string Resource = "subscriptions";

    public const string GetList = "";

    public const string GetById = "/{id}";

    public const string Create = "";

    public const string Update = "/{id}";

    public const string Delete = "/{id}";
}
