using System.Net;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Kmg.Lumini.BuildingBlocks.Api.Endpoints;

/// <summary>
/// Wraps every mediated endpoint's outcome in the <see cref="Result{T}"/> envelope.
/// </summary>
/// <remarks>
/// The envelope — not the HTTP status — carries the outcome: the response is always
/// 200 so Refit clients get a <see cref="Result{T}"/> back instead of throwing, and
/// <see cref="Result{T}.StatusCode"/> says what actually happened.
/// <para>
/// A failure is only as useful as the status it carries. Expected failures (the ones a
/// caller can act on) are mapped to a specific status and keep their message; anything
/// else is an unexpected fault, logged in full and reported as an opaque 500 so internal
/// details never reach the caller.
/// </para>
/// </remarks>
public class ResponseDecorator : IEndpointFilter
{
    public const string UnexpectedErrorMessage = "An unexpected error occurred.";
    public const string NotFoundMessage = "The requested resource was not found.";

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        try
        {
            var result = await next(context);

            // A handler returning null means there was nothing to return: a single-item
            // query whose id matched nothing. Commands return Unit, never null, so this
            // does not swallow a successful write.
            return result is null
                ? Result<object>.Failure(NotFoundMessage, HttpStatusCode.NotFound)
                : Result<object>.Success(result);
        }
        catch (Exception exception)
        {
            return Handle(exception, context);
        }
    }

    private static Result<object> Handle(Exception exception, EndpointFilterInvocationContext context)
    {
        var logger = context.HttpContext.RequestServices
            .GetRequiredService<ILogger<ResponseDecorator>>();

        var status = StatusFor(exception);

        if (status is null)
        {
            logger.LogError(exception, "Unhandled exception while processing {Path}", context.HttpContext.Request.Path);

            // Do not leak internal exception details to clients.
            return Result<object>.Failure(UnexpectedErrorMessage, HttpStatusCode.InternalServerError);
        }

        // An expected failure is not a fault: log it for traceability, but at a level
        // that does not page anyone.
        logger.LogInformation(
            "Request to {Path} rejected as {Status}: {Reason}",
            context.HttpContext.Request.Path,
            status,
            exception.Message);

        return Result<object>.Failure(exception.Message, status.Value);
    }

    /// <summary>
    /// The status for an expected failure, or <see langword="null"/> when the exception
    /// is an unexpected fault. Deliberately matches on our own exception types only:
    /// framework types like <see cref="InvalidOperationException"/> are also thrown from
    /// deep inside EF Core, and surfacing those messages would leak internals and dress
    /// a real bug up as a client error.
    /// </summary>
    private static HttpStatusCode? StatusFor(Exception exception) => exception switch
    {
        NotAuthenticatedException => HttpStatusCode.Unauthorized,
        ForbiddenException => HttpStatusCode.Forbidden,
        NotFoundException => HttpStatusCode.NotFound,
        BusinessRuleException => HttpStatusCode.Conflict,
        // A lost optimistic-concurrency race: nothing is wrong with the request, it only has
        // to be made again against what is there now.
        ConcurrencyConflictException => HttpStatusCode.Conflict,
        // The domain guards its invariants with ArgumentException (empty name, too long,
        // malformed settings JSON). That is bad input, not a fault.
        ArgumentException => HttpStatusCode.BadRequest,
        _ => null
    };
}
