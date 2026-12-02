using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;

namespace Kmg.Lumini.Access.Sdk.Gate;

/// <summary>
/// The one rule both Access sources follow: anything but an answer is
/// <see cref="AuthorizationSourceUnavailableException"/> - a 500 for the caller, never a
/// refusal.
/// </summary>
internal static class AccessCall
{
    /// <summary>Calls Access, turning a call that never got an envelope back into the exception.</summary>
    public static async Task<Result<T>> RunAsync<T>(string what, Func<Task<Result<T>>> call)
    {
        try
        {
            return await call();
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            throw new AuthorizationSourceUnavailableException(
                $"Access could not be asked for {what}: {exception.Message}", exception);
        }
    }

    /// <summary>The answer, or the exception naming the status Access sent instead.</summary>
    public static T DataOf<T>(Result<T> result, string what) =>
        result is { IsSuccess: true, Data: { } data }
            ? data
            : throw new AuthorizationSourceUnavailableException(
                $"Access answered {(int)result.StatusCode} ({result.StatusCode}) when asked for {what}: {result.ExceptionMessage}");
}
