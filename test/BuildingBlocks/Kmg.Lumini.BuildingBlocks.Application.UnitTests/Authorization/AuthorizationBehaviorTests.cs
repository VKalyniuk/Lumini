using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using MediatR;

namespace Kmg.Lumini.BuildingBlocks.Application.UnitTests.Authorization;

// The behaviour's whole job is ordering: the question is asked before the handler, not
// alongside it. A refusal that arrives after the work has run is not a refusal.
public class AuthorizationBehaviorTests
{
    private sealed record SomeRequest : IRequest<string>;

    [Fact]
    public async Task Authorization_WhenCallerLacksRequiredGrant_RejectsBeforeHandlerRuns()
    {
        var handlerRan = false;
        var authorizer = Substitute.For<IRequestAuthorizer>();
        authorizer
            .AuthorizeAsync(Arg.Any<object>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException(new InvalidOperationException("refused")));
        var behavior = new AuthorizationBehavior<SomeRequest, string>(authorizer);

        await Should.ThrowAsync<InvalidOperationException>(() => behavior.Handle(
            new SomeRequest(),
            _ =>
            {
                handlerRan = true;
                return Task.FromResult("handled");
            },
            TestContext.Current.CancellationToken));

        handlerRan.ShouldBeFalse();
    }

    [Fact]
    public async Task Handle_WhenAuthorizationPasses_RunsTheHandlerAndReturnsItsResult()
    {
        var authorizer = Substitute.For<IRequestAuthorizer>();
        var behavior = new AuthorizationBehavior<SomeRequest, string>(authorizer);

        var result = await behavior.Handle(
            new SomeRequest(),
            _ => Task.FromResult("handled"),
            TestContext.Current.CancellationToken);

        result.ShouldBe("handled");
        await authorizer.Received(1).AuthorizeAsync(Arg.Any<SomeRequest>(), Arg.Any<CancellationToken>());
    }
}
