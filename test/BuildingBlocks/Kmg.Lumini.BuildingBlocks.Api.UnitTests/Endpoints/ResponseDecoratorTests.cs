using System.Net;
using Kmg.Lumini.BuildingBlocks.Api.Endpoints;
using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Kmg.Lumini.BuildingBlocks.Api.UnitTests.Endpoints;

// Every mediated endpoint's outcome passes through this filter, so the mapping below is
// the whole API's error contract: an expected failure keeps its message and gets a status
// the caller can branch on, an unexpected one is reported opaquely.
public class ResponseDecoratorTests
{
    private static EndpointFilterInvocationContext Context()
    {
        var services = new ServiceCollection();
        services.AddSingleton(typeof(Microsoft.Extensions.Logging.ILogger<>), typeof(NullLogger<>));

        var httpContext = new DefaultHttpContext { RequestServices = services.BuildServiceProvider() };
        httpContext.Request.Path = "/api/things/1";

        return EndpointFilterInvocationContext.Create(httpContext);
    }

    private static async Task<Result<object>> Invoke(EndpointFilterDelegate next) =>
        (Result<object>)(await new ResponseDecorator().InvokeAsync(Context(), next))!;

    private static EndpointFilterDelegate Returns(object? value) => _ => ValueTask.FromResult(value);

    private static EndpointFilterDelegate Throws(Exception exception) => _ => throw exception;

    [Fact]
    public async Task InvokeAsync_WhenHandlerReturnsValue_WrapsItAsSuccess()
    {
        var payload = new { Id = 1 };

        var result = await Invoke(Returns(payload));

        result.IsSuccess.ShouldBeTrue();
        result.Data.ShouldBeSameAs(payload);
        result.StatusCode.ShouldBe(HttpStatusCode.OK);
        result.ExceptionMessage.ShouldBeNull();
    }

    // What the decorator writes is read back by a typed Refit client as the request's own
    // Result<T>. A create is Result<Guid>, and a refusal carries no Guid: if the envelope
    // said "data": null, reading it would throw and the caller would see a fault, not a 409.
    [Fact]
    public async Task InvokeAsync_WhenACommandReturningAGuidFails_ReadsBackAsAResultOfGuidWithItsStatus()
    {
        var web = new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web);
        var refused = await Invoke(Throws(new BusinessRuleException("Email 'dana@example.com' is already registered to a user.")));

        var wire = System.Text.Json.JsonSerializer.Serialize(refused, web);
        var read = System.Text.Json.JsonSerializer.Deserialize<Result<Guid>>(wire, web);

        read.ShouldNotBeNull();
        read.IsFailure.ShouldBeTrue();
        read.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        read.ExceptionMessage.ShouldBe("Email 'dana@example.com' is already registered to a user.");
    }

    [Fact]
    public async Task InvokeAsync_WhenHandlerReturnsNull_ReportsNotFound()
    {
        // A single-item query whose id matched nothing. Previously this came back as
        // success with a null payload, so "missing" looked exactly like "found nothing".
        var result = await Invoke(Returns(null));

        result.IsFailure.ShouldBeTrue();
        result.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        result.ExceptionMessage.ShouldBe(ResponseDecorator.NotFoundMessage);
    }

    [Fact]
    public async Task InvokeAsync_WhenCommandReturnsUnit_IsStillSuccess()
    {
        // Commands return MediatR's Unit, never null — a write must not be read as 404.
        var result = await Invoke(Returns(MediatR.Unit.Value));

        result.IsSuccess.ShouldBeTrue();
        result.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task InvokeAsync_WhenNotFoundExceptionThrown_ReportsNotFoundWithItsMessage()
    {
        var result = await Invoke(Throws(new NotFoundException("Organization 'x' was not found.")));

        result.IsFailure.ShouldBeTrue();
        result.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        result.ExceptionMessage.ShouldBe("Organization 'x' was not found.");
    }

    [Fact]
    public async Task InvokeAsync_WhenBusinessRuleExceptionThrown_ReportsConflictWithItsMessage()
    {
        var result = await Invoke(Throws(new BusinessRuleException("The root organization cannot be deleted.")));

        result.IsFailure.ShouldBeTrue();
        result.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        result.ExceptionMessage.ShouldBe("The root organization cannot be deleted.");
    }

    [Fact]
    public async Task InvokeAsync_WhenConcurrencyConflictExceptionThrown_ReportsConflictWithItsMessage()
    {
        var result = await Invoke(Throws(new ConcurrencyConflictException(new InvalidOperationException("row version"))));

        result.IsFailure.ShouldBeTrue();
        result.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        result.ExceptionMessage.ShouldBe(ConcurrencyConflictException.DefaultMessage);
    }

    [Fact]
    public async Task InvokeAsync_WhenArgumentExceptionThrown_ReportsBadRequestWithItsMessage()
    {
        // The domain guards its invariants with ArgumentException.
        var exception = new ArgumentException("Organization name must not be empty.", "name");

        var result = await Invoke(Throws(exception));

        result.IsFailure.ShouldBeTrue();
        result.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        result.ExceptionMessage.ShouldBe(exception.Message);
    }

    [Fact]
    public async Task InvokeAsync_WhenUnexpectedExceptionThrown_ReportsOpaqueServerError()
    {
        // EF Core throws InvalidOperationException from deep inside its change tracker.
        // Surfacing that message would leak internals and dress a bug up as a client error.
        var result = await Invoke(Throws(new InvalidOperationException(
            "The association between entity types has been severed ...")));

        result.IsFailure.ShouldBeTrue();
        result.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
        result.ExceptionMessage.ShouldBe(ResponseDecorator.UnexpectedErrorMessage);
    }

    [Fact]
    public async Task ResponseDecorator_AuthorizationSourceUnavailable_Answers500()
    {
        // A service that cannot get the facts from the owner of the authorization data has
        // failed; it has not refused. A 401 or 403 here would make a misconfigured audience look
        // like a working fail-closed system.
        var result = await Invoke(Throws(new AuthorizationSourceUnavailableException("Access answered 401.")));

        result.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
        result.ExceptionMessage.ShouldBe(ResponseDecorator.UnexpectedErrorMessage);
    }

    [Fact]
    public async Task InvokeAsync_WhenUnexpectedExceptionThrown_DoesNotLeakTheOriginalMessage()
    {
        const string secret = "Host=db;Password=hunter2";

        var result = await Invoke(Throws(new Exception(secret)));

        result.ExceptionMessage.ShouldNotBeNull().ShouldNotContain("hunter2");
    }

    [Fact]
    public async Task InvokeAsync_WhenTheRequestCarriesNoIdentity_ReportsUnauthorized()
    {
        // 401, not the 403 an identified caller gets for lacking a grant. A client that
        // cannot tell them apart cannot know whether signing in again would help.
        var result = await Invoke(Throws(new NotAuthenticatedException("The request carries no identity.")));

        result.IsFailure.ShouldBeTrue();
        result.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        result.ExceptionMessage.ShouldBe("The request carries no identity.");
    }

    [Fact]
    public async Task InvokeAsync_WhenTheCallerLacksAPermission_ReportsForbidden()
    {
        // 403 rather than 401: the service knows who this is and still will not do it.
        // Unmapped, this would have been an opaque 500 — every refusal reported as a fault.
        var result = await Invoke(Throws(new ForbiddenException("Write access over Role is required.")));

        result.IsFailure.ShouldBeTrue();
        result.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        result.ExceptionMessage.ShouldBe("Write access over Role is required.");
    }
}
