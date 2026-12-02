using Kmg.Lumini.Customer.Application.Subscriptions.ReadModels;

namespace Kmg.Lumini.Customer.Application.Database;

/// <summary>
/// Read-side query surface for the Customer service. Implemented by the read DbContext in
/// Infrastructure; exposes read models as <see cref="IQueryable{T}"/> so query handlers compose
/// and paginate them without depending on a concrete DbContext.
/// </summary>
public interface IReadDb
{
    IQueryable<SubscriptionReadModel> Subscriptions { get; }
}
