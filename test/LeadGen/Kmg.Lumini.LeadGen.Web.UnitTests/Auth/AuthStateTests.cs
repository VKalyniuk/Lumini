using System.Net;
using System.Net.Http.Json;
using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.Access.Sdk;
using Kmg.Lumini.Access.Sdk.Roles;
using Kmg.Lumini.Access.Sdk.Users;
using Kmg.Lumini.LeadGen.Web.Auth;

namespace Kmg.Lumini.LeadGen.Web.UnitTests.Auth;

public class AuthStateTests
{
    private const string HeldToken = "held-token";
    private const string IssuedToken = "issued-token";

    /// <summary>Answers each route with what the test scripted, and records what was asked.</summary>
    private sealed class ScriptedBff : HttpMessageHandler
    {
        private readonly Dictionary<string, Func<HttpResponseMessage>> routes = new();

        public ScriptedBff Answer(string path, HttpStatusCode status, object? body = null)
        {
            routes[path] = () => new HttpResponseMessage(status)
            {
                Content = body is null ? null : JsonContent.Create(body)
            };
            return this;
        }

        public ScriptedBff Answer(string path, Func<HttpResponseMessage> answer)
        {
            routes[path] = answer;
            return this;
        }

        public ScriptedBff Throw(string path)
        {
            routes[path] = () => throw new HttpRequestException("The network is down.");
            return this;
        }

        public List<string> Asked { get; } = [];

        /// <summary>The body of the last request to each route, as sent.</summary>
        public Dictionary<string, string> Sent { get; } = new();

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var path = request.RequestUri!.AbsolutePath.TrimStart('/');
            Asked.Add(path);

            if (request.Content is not null)
            {
                Sent[path] = request.Content.ReadAsStringAsync(cancellationToken).GetAwaiter().GetResult();
            }

            return routes.TryGetValue(path, out var answer)
                ? Task.FromResult(answer())
                : throw new InvalidOperationException($"Nothing scripted for {path}.");
        }
    }

    private static CurrentUserDto UserWithAccess() => new(
        Guid.Parse("c1000000-0000-0000-0000-000000000001"),
        "Somebody",
        null,
        "somebody@example.test",
        Roles: [],
        EffectiveAccesses: [new RoleAccessDto((int)EntityType.Search, "Search", AccessType.Read)],
        ActiveOrganizationId: Guid.Parse("c2000000-0000-0000-0000-000000000001"),
        ActiveOrganizationName: "Acme",
        Memberships: []);

    private static (AuthState State, InMemorySessionTokenStore Tokens) Create(
        ScriptedBff bff,
        Result<CurrentUserDto>? me = null,
        string? heldToken = null,
        Result<CurrentUserDto>? meNext = null,
        IActiveOrganizationBroadcast? broadcast = null)
    {
        var users = Substitute.For<IUserApi>();
        var first = me ?? Result<CurrentUserDto>.Success(UserWithAccess());
        if (meNext is null)
        {
            users.GetCurrentAsync(Arg.Any<CancellationToken>()).Returns(first);
        }
        else
        {
            users.GetCurrentAsync(Arg.Any<CancellationToken>()).Returns(first, meNext);
        }

        var tokens = new InMemorySessionTokenStore(heldToken);
        var http = new HttpClient(bff) { BaseAddress = new Uri("https://bff.test/") };

        return (new AuthState(http, users, tokens, broadcast ?? Substitute.For<IActiveOrganizationBroadcast>()), tokens);
    }

    private static ScriptedBff SignedIn() =>
        new ScriptedBff().Answer("auth/session", HttpStatusCode.OK, new { signedIn = true, mustChangePassword = false });

    [Fact]
    public async Task AuthState_SignInAsync_WhenSignInSucceeds_StoresTheReturnedToken()
    {
        var (state, tokens) = Create(SignedIn()
            .Answer("auth/sign-in", HttpStatusCode.OK, new { token = IssuedToken, mustChangePassword = false }));

        var message = await state.SignInAsync("somebody@example.test", "a password");

        message.ShouldBeNull();
        tokens.Token.ShouldBe(IssuedToken);
        state.Status.ShouldBe(AuthStatus.Ready);
    }

    [Fact]
    public async Task AuthState_SignInAsync_WhenSignInIsRefused_StoresNothing()
    {
        var (state, tokens) = Create(new ScriptedBff().Answer("auth/sign-in", HttpStatusCode.Unauthorized));

        var message = await state.SignInAsync("somebody@example.test", "wrong");

        message.ShouldBe("That email address and password do not match.");
        tokens.Token.ShouldBeNull();
    }

    [Fact]
    public async Task AuthState_SignInAsync_WhenNotAMember_StoresNothingAndSaysSo()
    {
        var (state, tokens) = Create(new ScriptedBff().Answer("auth/sign-in", HttpStatusCode.Forbidden));

        var message = await state.SignInAsync("somebody@example.test", "correct horse");

        message.ShouldBe("You have no access to this application.");
        tokens.Token.ShouldBeNull();
    }

    [Fact]
    public async Task AuthState_SignInAsync_WhenThrottled_StoresNothingAndReportsIt()
    {
        var (state, tokens) = Create(new ScriptedBff().Answer("auth/sign-in", HttpStatusCode.TooManyRequests));

        var message = await state.SignInAsync("somebody@example.test", "a password");

        message.ShouldBe("Too many attempts from here. Wait a minute and try again.");
        tokens.Token.ShouldBeNull();
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.BadGateway)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    public async Task SignInAsync_ServerFailure_UsesUnavailableMessageWithoutDiscardingToken(HttpStatusCode status)
    {
        var (state, tokens) = Create(new ScriptedBff().Answer("auth/sign-in", status), heldToken: HeldToken);

        var message = await state.SignInAsync("somebody@example.test", "a password");

        message.ShouldBe("Sign-in is temporarily unavailable. Try again.");
        tokens.Token.ShouldBe(HeldToken);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, "That email address and password do not match.")]
    [InlineData(HttpStatusCode.Forbidden, "You have no access to this application.")]
    [InlineData(HttpStatusCode.TooManyRequests, "Too many attempts from here. Wait a minute and try again.")]
    public async Task SignInAsync_KnownRefusal_PreservesCredentialAccessAndThrottleMessages(HttpStatusCode status, string expected)
    {
        var (state, _) = Create(new ScriptedBff().Answer("auth/sign-in", status));

        var message = await state.SignInAsync("somebody@example.test", "a password");

        message.ShouldBe(expected);
    }

    [Fact]
    public async Task RunAsync_RefreshFailsAfterWrite_DoesNotReplayOrClaimSuccess()
    {
        var bff = new ScriptedBff()
            .Answer("auth/change-password", HttpStatusCode.NoContent)
            .Throw("auth/session");
        var (state, tokens) = Create(bff, heldToken: HeldToken);
        var submission = new AccountSubmissionState();

        var succeeded = await submission.RunAsync(
            () => state.ChangePasswordAsync("current", "a new password"),
            AccountMessages.RequestFailed);

        succeeded.ShouldBeFalse();
        submission.Message.ShouldBe("The request could not be completed. Try again.");
        submission.IsBusy.ShouldBeFalse();
        bff.Asked.Count(path => path == "auth/change-password").ShouldBe(1);
        tokens.Token.ShouldBe(HeldToken);
    }

    [Fact]
    public async Task AuthState_RefreshAsync_WhenSessionIsNotSignedIn_ForgetsTheToken()
    {
        var (state, tokens) = Create(
            new ScriptedBff().Answer("auth/session", HttpStatusCode.OK, new { signedIn = false, mustChangePassword = false }),
            heldToken: HeldToken);

        await state.RefreshAsync();

        tokens.Token.ShouldBeNull();
        state.Status.ShouldBe(AuthStatus.SignedOut);
    }

    [Fact]
    public async Task AuthState_RefreshAsync_WhenCurrentUserIsUnauthorized_ForgetsTheToken()
    {
        var (state, tokens) = Create(
            SignedIn(),
            me: Result<CurrentUserDto>.Failure("Not signed in.", HttpStatusCode.Unauthorized),
            heldToken: HeldToken);

        await state.RefreshAsync();

        tokens.Token.ShouldBeNull();
        state.Status.ShouldBe(AuthStatus.SignedOut);
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.Conflict)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task AuthState_RefreshAsync_WhenCurrentUserFailsOtherwise_KeepsTheToken(HttpStatusCode status)
    {
        // A fault says something went wrong, not that the session ended; the next attempt
        // may well succeed with the same token.
        var (state, tokens) = Create(
            SignedIn(),
            me: Result<CurrentUserDto>.Failure("Something went wrong.", status),
            heldToken: HeldToken);

        await state.RefreshAsync();

        tokens.Token.ShouldBe(HeldToken);
    }

    [Fact]
    public async Task AuthState_RefreshAsync_WhenSignedInAndAbleToWork_KeepsTheToken()
    {
        var (state, tokens) = Create(SignedIn(), heldToken: HeldToken);

        await state.RefreshAsync();

        tokens.Token.ShouldBe(HeldToken);
        state.Status.ShouldBe(AuthStatus.Ready);
        state.Email.ShouldBe("somebody@example.test");
    }

    [Fact]
    public async Task AuthState_RefreshAsync_WithNoActiveOrganization_IsNoAccess()
    {
        // Grants in place, but no membership left in this application: every gated request
        // will be refused, so the client says so rather than rendering pages that all fail.
        var (state, tokens) = Create(
            SignedIn(),
            Result<CurrentUserDto>.Success(UserWithAccess() with { ActiveOrganizationId = null }),
            heldToken: HeldToken);

        await state.RefreshAsync();

        state.Status.ShouldBe(AuthStatus.NoAccess);
        tokens.Token.ShouldBe(HeldToken);
    }

    [Fact]
    public async Task AuthState_ChangePasswordAsync_WhenUnauthorized_ForgetsTheToken()
    {
        var (state, tokens) = Create(
            new ScriptedBff().Answer("auth/change-password", HttpStatusCode.Unauthorized),
            heldToken: HeldToken);

        var message = await state.ChangePasswordAsync("current", "a new password");

        message.ShouldNotBeNull();
        tokens.Token.ShouldBeNull();
        state.Status.ShouldBe(AuthStatus.SignedOut);
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.BadGateway)]
    public async Task AuthState_ChangePasswordAsync_WhenRefused_KeepsTheToken(HttpStatusCode status)
    {
        var (state, tokens) = Create(
            new ScriptedBff().Answer("auth/change-password", status),
            heldToken: HeldToken);

        var message = await state.ChangePasswordAsync("current", "a new password");

        message.ShouldNotBeNull();
        tokens.Token.ShouldBe(HeldToken);
    }

    [Fact]
    public async Task ChangePasswordAsync_BadRequest_UsesSharedPolicyNeutralMessage()
    {
        var (state, tokens) = Create(
            new ScriptedBff().Answer("auth/change-password", HttpStatusCode.BadRequest),
            heldToken: HeldToken);

        var message = await state.ChangePasswordAsync("current", "a new password");

        message.ShouldBe(AccountMessages.PasswordPolicyRejected);
        tokens.Token.ShouldBe(HeldToken);
    }

    [Fact]
    public async Task ChangePasswordAsync_UnauthorizedOrForbidden_PreservesSessionAndPasswordDistinctions()
    {
        var (signedOut, signedOutTokens) = Create(
            new ScriptedBff().Answer("auth/change-password", HttpStatusCode.Unauthorized),
            heldToken: HeldToken);
        var (wrongPassword, wrongPasswordTokens) = Create(
            new ScriptedBff().Answer("auth/change-password", HttpStatusCode.Forbidden),
            heldToken: HeldToken);

        var sessionMessage = await signedOut.ChangePasswordAsync("current", "a new password");
        var passwordMessage = await wrongPassword.ChangePasswordAsync("current", "a new password");

        sessionMessage.ShouldBe("You are no longer signed in. Sign in again to change your password.");
        signedOutTokens.Token.ShouldBeNull();
        signedOut.Status.ShouldBe(AuthStatus.SignedOut);

        passwordMessage.ShouldBe("That is not your current password.");
        wrongPasswordTokens.Token.ShouldBe(HeldToken);

        sessionMessage.ShouldNotBe(AccountMessages.PasswordPolicyRejected);
        passwordMessage.ShouldNotBe(AccountMessages.PasswordPolicyRejected);
    }

    [Fact]
    public async Task AuthState_SignOutAsync_WhenServerAnswers_ForgetsTheToken()
    {
        // The token must still be held while the request is sent: the handler reads it then,
        // and a sign-out that carried no token could not end the session it names.
        InMemorySessionTokenStore? store = null;
        string? heldWhileSending = null;
        var bff = new ScriptedBff().Answer("auth/sign-out", () =>
        {
            heldWhileSending = store!.Token;
            return new HttpResponseMessage(HttpStatusCode.NoContent);
        });
        var (state, tokens) = Create(bff, heldToken: HeldToken);
        store = tokens;

        await state.SignOutAsync();

        bff.Asked.ShouldBe(["auth/sign-out"]);
        heldWhileSending.ShouldBe(HeldToken);
        tokens.Token.ShouldBeNull();
        state.Status.ShouldBe(AuthStatus.SignedOut);
    }

    [Fact]
    public async Task AuthState_SignOutAsync_WhenRequestThrows_ForgetsTheToken()
    {
        var (state, tokens) = Create(new ScriptedBff().Throw("auth/sign-out"), heldToken: HeldToken);

        await state.SignOutAsync();

        tokens.Token.ShouldBeNull();
        state.Status.ShouldBe(AuthStatus.SignedOut);
    }

    [Fact]
    public async Task AuthState_RefreshAsync_WhenReady_KeepsTheActiveOrganization()
    {
        var (state, _) = Create(SignedIn(), heldToken: HeldToken);

        await state.RefreshAsync();

        state.ActiveOrganizationId.ShouldBe(Guid.Parse("c2000000-0000-0000-0000-000000000001"));
        state.ActiveOrganizationName.ShouldBe("Acme");
    }

    [Fact]
    public async Task AuthState_RefreshAsync_WhenNoAccessWithAMembership_KeepsTheActiveOrganization()
    {
        // Holding nothing where they stand, but standing somewhere: kept, so they can switch away.
        var (state, _) = Create(
            SignedIn(),
            Result<CurrentUserDto>.Success(UserWithAccess() with { EffectiveAccesses = [] }),
            heldToken: HeldToken);

        await state.RefreshAsync();

        state.Status.ShouldBe(AuthStatus.NoAccess);
        state.ActiveOrganizationId.ShouldBe(Guid.Parse("c2000000-0000-0000-0000-000000000001"));
        state.ActiveOrganizationName.ShouldBe("Acme");
    }

    [Fact]
    public async Task AuthState_RefreshAsync_WithNoActiveOrganization_ClearsTheActiveOrganization()
    {
        // Able to work first, then no membership left: nothing of where they stood survives.
        var (state, _) = Create(
            SignedIn(),
            heldToken: HeldToken,
            meNext: Result<CurrentUserDto>.Success(
                UserWithAccess() with { ActiveOrganizationId = null, ActiveOrganizationName = null }));
        await state.RefreshAsync();

        await state.RefreshAsync();

        state.Status.ShouldBe(AuthStatus.NoAccess);
        state.ActiveOrganizationId.ShouldBeNull();
        state.ActiveOrganizationName.ShouldBeNull();
    }

    [Fact]
    public async Task AuthState_RefreshAsync_WhenReady_CanSwitchOrganization()
    {
        var (state, _) = Create(SignedIn(), heldToken: HeldToken);

        await state.RefreshAsync();

        state.CanSwitchOrganization.ShouldBeTrue();
    }

    [Fact]
    public async Task AuthState_RefreshAsync_WhenNoAccessWithAMembership_CanSwitchOrganization()
    {
        // Offered whether or not they hold a role anywhere: a membership is enough.
        var (state, _) = Create(
            SignedIn(),
            Result<CurrentUserDto>.Success(UserWithAccess() with { EffectiveAccesses = [], Roles = [] }),
            heldToken: HeldToken);

        await state.RefreshAsync();

        state.CanSwitchOrganization.ShouldBeTrue();
    }

    [Fact]
    public async Task AuthState_RefreshAsync_WithNoActiveOrganization_CannotSwitchOrganization()
    {
        // No membership in this application: no reach to switch within.
        var (state, _) = Create(
            SignedIn(),
            Result<CurrentUserDto>.Success(UserWithAccess() with { ActiveOrganizationId = null }),
            heldToken: HeldToken);

        await state.RefreshAsync();

        state.CanSwitchOrganization.ShouldBeFalse();
    }

    [Fact]
    public async Task AuthState_RefreshAsync_WhenSignedOut_CannotSwitchOrganization()
    {
        var bff = SignedIn();
        var (state, _) = Create(bff, heldToken: HeldToken);
        await state.RefreshAsync();
        bff.Answer("auth/session", HttpStatusCode.OK, new { signedIn = false, mustChangePassword = false });

        await state.RefreshAsync();

        state.CanSwitchOrganization.ShouldBeFalse();
    }

    [Fact]
    public async Task AuthState_RefreshAsync_WhenSignedOut_ClearsTheActiveOrganization()
    {
        var bff = SignedIn();
        var (state, _) = Create(bff, heldToken: HeldToken);
        await state.RefreshAsync();
        bff.Answer("auth/session", HttpStatusCode.OK, new { signedIn = false, mustChangePassword = false });

        await state.RefreshAsync();

        state.Status.ShouldBe(AuthStatus.SignedOut);
        state.ActiveOrganizationId.ShouldBeNull();
        state.ActiveOrganizationName.ShouldBeNull();
    }

    private static CurrentUserDto Granted(params RoleAccessDto[] grants) =>
        UserWithAccess() with { EffectiveAccesses = grants };

    private static RoleAccessDto Grant(EntityType entityType, AccessType access) =>
        new((int)entityType, entityType.ToString(), access);

    private static async Task<AuthState> ReadyWith(params RoleAccessDto[] grants)
    {
        var (state, _) = Create(SignedIn(), Result<CurrentUserDto>.Success(Granted(grants)), heldToken: HeldToken);
        await state.RefreshAsync();
        state.Status.ShouldBe(AuthStatus.Ready);

        return state;
    }

    [Fact]
    public async Task AuthState_SearchOrLeadRead_EnablesPermittedLandingAndSections()
    {
        // Search only: the history is the landing, and only its section is offered.
        var searchOnly = await ReadyWith(Grant(EntityType.Search, AccessType.Read));
        searchOnly.Grants.ShouldBe(new ProductGrants(SearchRead: true, SearchWrite: false, LeadRead: false, LeadWrite: false));
        searchOnly.Grants.Landing.ShouldBe("searches");
        searchOnly.Grants.ShowsSearches.ShouldBeTrue();
        searchOnly.Grants.ShowsLeads.ShouldBeFalse();

        // Lead only is a way in too: the Leads are the landing, and no Search section is offered.
        var leadOnly = await ReadyWith(Grant(EntityType.Lead, AccessType.Read));
        leadOnly.Status.ShouldBe(AuthStatus.Ready);
        leadOnly.Grants.Landing.ShouldBe("leads");
        leadOnly.Grants.ShowsSearches.ShouldBeFalse();
        leadOnly.Grants.ShowsLeads.ShouldBeTrue();

        // Lead Write implies its Read.
        var leadWriter = await ReadyWith(Grant(EntityType.Lead, AccessType.Write));
        leadWriter.Grants.ShouldBe(new ProductGrants(SearchRead: false, SearchWrite: false, LeadRead: true, LeadWrite: true));
        leadWriter.Grants.Landing.ShouldBe("leads");

        // Both: the history first, both sections.
        var both = await ReadyWith(Grant(EntityType.Lead, AccessType.Read), Grant(EntityType.Search, AccessType.Write));
        both.Grants.Landing.ShouldBe("searches");
        both.Grants.ShowsSearches.ShouldBeTrue();
        both.Grants.ShowsLeads.ShouldBeTrue();

        // Neither, even with another grant: no access, the switcher kept, nothing offered.
        var (neither, _) = Create(
            SignedIn(),
            Result<CurrentUserDto>.Success(Granted(Grant(EntityType.Organization, AccessType.Write))),
            heldToken: HeldToken);
        await neither.RefreshAsync();
        neither.Status.ShouldBe(AuthStatus.NoAccess);
        neither.CanSwitchOrganization.ShouldBeTrue();
        neither.Grants.ShouldBe(ProductGrants.None);
        neither.Grants.Landing.ShouldBe("no-access");
    }

    [Fact]
    public async Task AuthState_Can_WithAWriteGrant_AllowsWrite()
    {
        var state = await ReadyWith(Grant(EntityType.Search, AccessType.Write));

        state.Can(EntityType.Search, AccessType.Write).ShouldBeTrue();
    }

    [Fact]
    public async Task AuthState_Can_WithAWriteGrant_AllowsRead()
    {
        var state = await ReadyWith(Grant(EntityType.Search, AccessType.Write));

        state.Can(EntityType.Search, AccessType.Read).ShouldBeTrue();
    }

    [Fact]
    public async Task AuthState_Can_WithOnlyAReadGrant_RefusesWrite()
    {
        var state = await ReadyWith(Grant(EntityType.Search, AccessType.Read));

        state.Can(EntityType.Search, AccessType.Read).ShouldBeTrue();
        state.Can(EntityType.Search, AccessType.Write).ShouldBeFalse();
    }

    [Fact]
    public async Task AuthState_Can_WithNoGrantForTheEntityType_RefusesRead()
    {
        var state = await ReadyWith(Grant(EntityType.Search, AccessType.Read));

        state.Can(EntityType.User, AccessType.Read).ShouldBeFalse();
    }

    [Fact]
    public async Task AuthState_Can_WhenNoAccess_RefusesEverything()
    {
        // Grants in place, but no membership to stand in: nothing will be admitted.
        var (state, _) = Create(
            SignedIn(),
            Result<CurrentUserDto>.Success(Granted(Grant(EntityType.Search, AccessType.Write)) with { ActiveOrganizationId = null }),
            heldToken: HeldToken);

        await state.RefreshAsync();

        state.Status.ShouldBe(AuthStatus.NoAccess);
        state.Can(EntityType.Search, AccessType.Read).ShouldBeFalse();
    }

    [Fact]
    public async Task AuthState_Can_WhenNoAccessWithAMembership_RefusesEverything()
    {
        // Standing somewhere, and kept there for the switcher, but holding nothing in it.
        var (state, _) = Create(
            SignedIn(),
            Result<CurrentUserDto>.Success(UserWithAccess() with { EffectiveAccesses = [] }),
            heldToken: HeldToken);

        await state.RefreshAsync();

        state.ActiveOrganizationId.ShouldNotBeNull();
        state.Can(EntityType.Search, AccessType.Read).ShouldBeFalse();
    }

    [Fact]
    public async Task AuthState_Can_AfterSignOut_RefusesEverything()
    {
        var (state, _) = Create(
            SignedIn().Answer("auth/sign-out", HttpStatusCode.NoContent),
            Result<CurrentUserDto>.Success(Granted(Grant(EntityType.Search, AccessType.Write))),
            heldToken: HeldToken);
        await state.RefreshAsync();
        state.Can(EntityType.Search, AccessType.Read).ShouldBeTrue();

        await state.SignOutAsync();

        state.Can(EntityType.Search, AccessType.Read).ShouldBeFalse();
    }

    [Fact]
    public async Task AuthState_Can_WhenMustChangePassword_RefusesEverything()
    {
        var bff = SignedIn();
        var (state, _) = Create(bff, Result<CurrentUserDto>.Success(Granted(Grant(EntityType.Search, AccessType.Write))), heldToken: HeldToken);
        await state.RefreshAsync();
        bff.Answer("auth/session", HttpStatusCode.OK, new { signedIn = true, mustChangePassword = true });

        await state.RefreshAsync();

        state.Status.ShouldBe(AuthStatus.MustChangePassword);
        state.Can(EntityType.Search, AccessType.Read).ShouldBeFalse();
    }

    private static readonly Guid Target = Guid.Parse("c3000000-0000-0000-0000-000000000001");

    private static ScriptedBff Switching(HttpStatusCode status) =>
        SignedIn().Answer("auth/active-organization", status);

    [Fact]
    public async Task AuthState_SwitchOrganizationAsync_WhenAccepted_PostsTheOrganizationAndReturnsNoMessage()
    {
        var bff = Switching(HttpStatusCode.NoContent);
        var (state, _) = Create(bff, heldToken: HeldToken);

        var message = (await state.SwitchOrganizationAsync(Target)).Message;

        message.ShouldBeNull();
        bff.Sent["auth/active-organization"].ShouldContain(Target.ToString());
    }

    [Fact]
    public async Task AuthState_SwitchOrganizationAsync_WhenNotFound_SaysItIsNoLongerAvailable()
    {
        var (state, _) = Create(Switching(HttpStatusCode.NotFound), heldToken: HeldToken);

        var message = (await state.SwitchOrganizationAsync(Target)).Message;

        message.ShouldBe("That organization is no longer available to you.");
    }

    [Fact]
    public async Task AuthState_SwitchOrganizationAsync_WhenConflict_SaysToTryAgain()
    {
        var (state, _) = Create(Switching(HttpStatusCode.Conflict), heldToken: HeldToken);

        var message = (await state.SwitchOrganizationAsync(Target)).Message;

        message.ShouldBe("Your organizations changed at the same time. Try again.");
    }

    [Fact]
    public async Task AuthState_SwitchOrganizationAsync_WhenRefused_KeepsTheActiveOrganization()
    {
        var (state, tokens) = Create(Switching(HttpStatusCode.NotFound), heldToken: HeldToken);
        await state.RefreshAsync();

        await state.SwitchOrganizationAsync(Target);

        state.Status.ShouldBe(AuthStatus.Ready);
        state.ActiveOrganizationName.ShouldBe("Acme");
        tokens.Token.ShouldBe(HeldToken);
    }

    [Fact]
    public async Task AuthState_SwitchOrganizationAsync_WhenUnauthorized_ForgetsTheTokenAndSignsOut()
    {
        var (state, tokens) = Create(Switching(HttpStatusCode.Unauthorized), heldToken: HeldToken);

        await state.SwitchOrganizationAsync(Target);

        tokens.Token.ShouldBeNull();
        state.Status.ShouldBe(AuthStatus.SignedOut);
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.BadGateway)]
    [InlineData(null)]
    public async Task AuthState_SwitchOrganizationAsync_OnAnyOtherFailure_KeepsTheTokenAndSaysItFailed(HttpStatusCode? status)
    {
        // null stands for the network failing: no answer at all.
        var bff = status is { } answered ? Switching(answered) : SignedIn().Throw("auth/active-organization");
        var (state, tokens) = Create(bff, heldToken: HeldToken);

        var message = (await state.SwitchOrganizationAsync(Target)).Message;

        message.ShouldBe("The organization could not be switched.");
        tokens.Token.ShouldBe(HeldToken);
    }

    [Fact]
    public async Task AuthState_SwitchOrganizationAsync_WhenForbidden_RefreshesToNoAccess()
    {
        var (state, tokens) = Create(
            Switching(HttpStatusCode.Forbidden),
            heldToken: HeldToken,
            meNext: Result<CurrentUserDto>.Success(UserWithAccess() with { ActiveOrganizationId = null }));
        await state.RefreshAsync();

        var message = (await state.SwitchOrganizationAsync(Target)).Message;

        message.ShouldBeNull();
        state.Status.ShouldBe(AuthStatus.NoAccess);
        tokens.Token.ShouldBe(HeldToken);
    }

    [Fact]
    public async Task AuthState_SwitchOrganizationAsync_WhenAccepted_AnnouncesTheOrganization()
    {
        var broadcast = Substitute.For<IActiveOrganizationBroadcast>();
        var (state, _) = Create(Switching(HttpStatusCode.NoContent), heldToken: HeldToken, broadcast: broadcast);

        await state.SwitchOrganizationAsync(Target);

        broadcast.Received(1).Announce(Target);
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.Conflict)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task AuthState_SwitchOrganizationAsync_WhenRefused_AnnouncesNothing(HttpStatusCode status)
    {
        var broadcast = Substitute.For<IActiveOrganizationBroadcast>();
        var (state, _) = Create(Switching(status), heldToken: HeldToken, broadcast: broadcast);

        await state.SwitchOrganizationAsync(Target);

        broadcast.DidNotReceiveWithAnyArgs().Announce(default);
    }

    [Fact]
    public async Task AuthState_SwitchOrganizationAsync_WhenAccepted_ReportsMoved()
    {
        var (state, _) = Create(Switching(HttpStatusCode.NoContent), heldToken: HeldToken);

        var result = await state.SwitchOrganizationAsync(Target);

        result.Moved.ShouldBeTrue();
        result.Message.ShouldBeNull();
    }

    [Fact]
    public async Task AuthState_SwitchOrganizationAsync_WhenForbidden_ReportsNotMovedWithNoMessage()
    {
        // The state already refreshed to where the user now stands; there is nothing to add.
        var (state, _) = Create(
            Switching(HttpStatusCode.Forbidden),
            heldToken: HeldToken,
            meNext: Result<CurrentUserDto>.Success(UserWithAccess() with { ActiveOrganizationId = null }));
        await state.RefreshAsync();

        var result = await state.SwitchOrganizationAsync(Target);

        result.Moved.ShouldBeFalse();
        result.Message.ShouldBeNull();
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.Conflict)]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task AuthState_SwitchOrganizationAsync_WhenRefused_ReportsNotMovedWithAMessage(HttpStatusCode status)
    {
        var (state, _) = Create(Switching(status), heldToken: HeldToken);

        var result = await state.SwitchOrganizationAsync(Target);

        result.Moved.ShouldBeFalse();
        result.Message.ShouldNotBeNullOrWhiteSpace();
    }

    // LeadGen's own rules (LG-006 R4-R6): readiness is a Search grant where the session stands,
    // and a context that could not be loaded is a retry, not a sign-out.

    [Theory]
    [InlineData(AccessType.Read)]
    [InlineData(AccessType.Write)]
    public async Task AuthState_SearchReadOrWrite_IsReady(AccessType access)
    {
        var (state, tokens) = Create(
            SignedIn(),
            Result<CurrentUserDto>.Success(Granted(Grant(EntityType.Search, access))),
            heldToken: HeldToken);

        await state.RefreshAsync();

        state.Status.ShouldBe(AuthStatus.Ready);
        state.Can(EntityType.Search, AccessType.Read).ShouldBeTrue();
        state.CanSwitchOrganization.ShouldBeTrue();
        tokens.Token.ShouldBe(HeldToken);
    }

    [Fact]
    public async Task AuthState_UnrelatedGrants_IsNoAccessWithSwitcher()
    {
        // Platform administration grants, held where the session stands, are not LeadGen work.
        var (state, tokens) = Create(
            SignedIn(),
            Result<CurrentUserDto>.Success(Granted(
                Grant(EntityType.User, AccessType.Write),
                Grant(EntityType.Organization, AccessType.Write),
                Grant(EntityType.Role, AccessType.Read))),
            heldToken: HeldToken);

        await state.RefreshAsync();

        state.Status.ShouldBe(AuthStatus.NoAccess);
        state.ActiveOrganizationId.ShouldBe(Guid.Parse("c2000000-0000-0000-0000-000000000001"));
        state.CanSwitchOrganization.ShouldBeTrue();
        state.Can(EntityType.User, AccessType.Read).ShouldBeFalse();
        state.Can(EntityType.Search, AccessType.Read).ShouldBeFalse();
        tokens.Token.ShouldBe(HeldToken);
    }

    [Theory]
    [InlineData("fault")]
    [InlineData("network")]
    [InlineData("no-membership")]
    public async Task AuthState_ContextFailureOrMissingMembership_DisablesActionsAndOffersCorrectRecovery(string scenario)
    {
        var users = Substitute.For<IUserApi>();
        var ready = Result<CurrentUserDto>.Success(UserWithAccess());
        switch (scenario)
        {
            case "fault":
                users.GetCurrentAsync(Arg.Any<CancellationToken>()).Returns(
                    Result<CurrentUserDto>.Failure("Something went wrong.", HttpStatusCode.InternalServerError),
                    ready);
                break;
            case "network":
                users.GetCurrentAsync(Arg.Any<CancellationToken>()).Returns(
                    _ => throw new HttpRequestException("The network is down."),
                    _ => ready);
                break;
            default:
                users.GetCurrentAsync(Arg.Any<CancellationToken>()).Returns(
                    Result<CurrentUserDto>.Success(UserWithAccess() with { ActiveOrganizationId = null, ActiveOrganizationName = null }));
                break;
        }

        var tokens = new InMemorySessionTokenStore(HeldToken);
        var state = new AuthState(
            new HttpClient(SignedIn()) { BaseAddress = new Uri("https://bff.test/") },
            users,
            tokens,
            Substitute.For<IActiveOrganizationBroadcast>());

        await state.RefreshAsync();

        // Nothing is enabled either way, and the live token survives.
        state.Can(EntityType.Search, AccessType.Read).ShouldBeFalse();
        state.CanSwitchOrganization.ShouldBeFalse();
        tokens.Token.ShouldBe(HeldToken);

        if (scenario == "no-membership")
        {
            // A member of nothing here: no reach to switch within, so no switcher - only sign-out.
            state.Status.ShouldBe(AuthStatus.NoAccess);
            state.ActiveOrganizationId.ShouldBeNull();
            return;
        }

        // A failed load offers a retry, which succeeds once the service answers again.
        state.Status.ShouldBe(AuthStatus.ContextUnavailable);
        state.ActiveOrganizationId.ShouldBeNull();

        await state.RefreshAsync();

        state.Status.ShouldBe(AuthStatus.Ready);
    }

    [Theory]
    [InlineData(HttpStatusCode.NoContent, true)]
    [InlineData(HttpStatusCode.NotFound, false)]
    [InlineData(HttpStatusCode.Conflict, false)]
    [InlineData(HttpStatusCode.InternalServerError, false)]
    public async Task AuthState_SwitchSuccess_AnnouncesReloadWhileRefusalPreservesContext(HttpStatusCode status, bool moves)
    {
        var broadcast = Substitute.For<IActiveOrganizationBroadcast>();
        var (state, tokens) = Create(Switching(status), heldToken: HeldToken, broadcast: broadcast);
        await state.RefreshAsync();

        var result = await state.SwitchOrganizationAsync(Target);

        result.Moved.ShouldBe(moves);
        tokens.Token.ShouldBe(HeldToken);
        if (moves)
        {
            // The other tabs reload on the announcement; this one is the caller's to reload.
            result.Message.ShouldBeNull();
            broadcast.Received(1).Announce(Target);
            return;
        }

        result.Message.ShouldNotBeNullOrWhiteSpace();
        broadcast.DidNotReceiveWithAnyArgs().Announce(default);
        state.Status.ShouldBe(AuthStatus.Ready);
        state.ActiveOrganizationId.ShouldBe(Guid.Parse("c2000000-0000-0000-0000-000000000001"));
        state.ActiveOrganizationName.ShouldBe("Acme");
    }
}
