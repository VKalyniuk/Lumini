using System.Net;
using System.Net.Http.Json;
using Kmg.Lumini.Access.Sdk;
using Kmg.Lumini.Access.Sdk.Roles;
using Kmg.Lumini.Access.Sdk.Users;
using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.LeadGen.Web.Auth;
using Microsoft.JSInterop;

namespace Kmg.Lumini.LeadGen.Web.UnitTests.Auth;

// What this client leaves in the browser (LG-006 R12): its own two keys, never Platform's, and
// in them only the session token and the switch announcement - nothing the services answered.
public class BrowserStateTests
{
    private const string IssuedToken = "issued-token";

    private static readonly Guid Target = Guid.Parse("c3000000-0000-0000-0000-000000000001");

    private sealed class Bff : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var response = request.RequestUri!.AbsolutePath switch
            {
                "/auth/sign-in" => new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = JsonContent.Create(new { token = IssuedToken, mustChangePassword = false })
                },
                "/auth/session" => new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = JsonContent.Create(new { signedIn = true, mustChangePassword = false })
                },
                _ => new HttpResponseMessage(HttpStatusCode.NoContent)
            };

            return Task.FromResult(response);
        }
    }

    [Fact]
    public async Task BrowserState_LeadGenKeys_DoNotUsePlatformKeysOrStoreProviderContent()
    {
        LocalStorageSessionTokenStore.Key.ShouldBe("lumini.leadgen.session");
        LocalStorageActiveOrganizationBroadcast.Key.ShouldBe("lumini.leadgen.activeOrganization");

        var runtime = Substitute.For<IJSInProcessRuntime>();
        var time = Substitute.For<TimeProvider>();
        time.GetUtcNow().Returns(DateTimeOffset.FromUnixTimeMilliseconds(1_790_000_000_000));
        var users = Substitute.For<IUserApi>();
        users.GetCurrentAsync(Arg.Any<CancellationToken>()).Returns(Result<CurrentUserDto>.Success(new CurrentUserDto(
            Guid.Parse("c1000000-0000-0000-0000-000000000001"),
            "Somebody",
            null,
            "somebody@example.test",
            Roles: [],
            EffectiveAccesses: [new RoleAccessDto((int)EntityType.Search, "Search", AccessType.Write)],
            ActiveOrganizationId: Guid.Parse("c2000000-0000-0000-0000-000000000001"),
            ActiveOrganizationName: "Acme",
            Memberships: [])));
        var tokens = new LocalStorageSessionTokenStore(runtime);
        var state = new AuthState(
            new HttpClient(new SessionTokenHandler(tokens) { InnerHandler = new Bff() }) { BaseAddress = new Uri("https://bff.test/") },
            users,
            tokens,
            new LocalStorageActiveOrganizationBroadcast(runtime, time));

        await state.SignInAsync("somebody@example.test", "a password");
        await state.SwitchOrganizationAsync(Target);
        await state.SignOutAsync();

        var calls = runtime.ReceivedCalls()
            .Select(call => call.GetArguments())
            .Select(arguments => (Identifier: (string)arguments[0]!, Arguments: (object?[])arguments[1]!))
            .ToList();
        calls.ShouldNotBeEmpty();
        calls.ShouldAllBe(call => call.Identifier.StartsWith("localStorage."));
        calls.Select(call => (string)call.Arguments[0]!).Distinct().ShouldBe(
            [LocalStorageSessionTokenStore.Key, LocalStorageActiveOrganizationBroadcast.Key],
            ignoreOrder: true);
        calls.Where(call => call.Identifier == "localStorage.setItem")
            .Select(call => (string)call.Arguments[1]!)
            .ShouldBe([IssuedToken, "c3000000-0000-0000-0000-000000000001:1790000000000"]);
    }
}
