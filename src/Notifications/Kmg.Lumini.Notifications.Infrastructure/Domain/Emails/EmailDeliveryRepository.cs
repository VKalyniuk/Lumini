using Kmg.Lumini.Notifications.Application.Emails;
using Kmg.Lumini.Notifications.Domain.Emails;

namespace Kmg.Lumini.Notifications.Infrastructure.Domain.Emails;

/// <summary>
/// EF Core write-side repository for <see cref="EmailDelivery"/>: adds to the unit of work in
/// progress, which commits it with the handler's inbox record.
/// </summary>
internal sealed class EmailDeliveryRepository(NotificationsWriteDbContext context) : IEmailDeliveryRepository
{
    public void Add(EmailDelivery delivery) => context.EmailDeliveries.Add(delivery);
}
