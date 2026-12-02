using System.Collections;
using System.Text;

namespace Kmg.Lumini.BuildingBlocks.Infrastructure.Messaging;

/// <summary>
/// Counts a message's retries from its <c>x-death</c> header: the <c>count</c> of the entry the
/// broker wrote each time the consumer's queue dead-lettered it with reason <c>rejected</c> - that
/// is, each time its handler threw.
/// </summary>
/// <remarks>
/// The broker maintains the header; the entries for other queues (the retry queue's expiries) and
/// other reasons do not count. Strings arrive from RabbitMQ.Client as UTF-8 bytes and numbers as
/// <see cref="long"/>, so both are read leniently.
/// </remarks>
internal static class DeliveryAttempts
{
    public const string DeathHeader = "x-death";

    public static int RetriesSoFar(IReadOnlyDictionary<string, object?>? headers, string queue)
    {
        if (headers is null || !headers.TryGetValue(DeathHeader, out var deaths) || deaths is not IEnumerable entries)
        {
            return 0;
        }

        foreach (var entry in entries)
        {
            if (entry is IDictionary<string, object> death
                && Text(death, "queue") == queue
                && Text(death, "reason") == "rejected"
                && death.TryGetValue("count", out var count))
            {
                return Convert.ToInt32(count);
            }
        }

        return 0;
    }

    private static string? Text(IDictionary<string, object> death, string key) =>
        death.TryGetValue(key, out var value)
            ? value switch
            {
                byte[] bytes => Encoding.UTF8.GetString(bytes),
                _ => value?.ToString(),
            }
            : null;
}
