# 005 - Lumini uses no cookies: the browser holds the session token

- **Status:** Implemented
- **Tier:** 2
- **Services:** Platform.Bff, Platform.Bff.Infrastructure, Platform.Web, deploy (platform-dev)
- **Architecture docs:** docs/Architecture/05-BFF-Topology.md, docs/Architecture/08-Testing-Strategy.md, docs/Architecture/09-Persistence-and-CQRS.md, docs/Architecture/11-Authentication-and-Authorization.md, docs/Selfhosted/01-K3s-Deployment.md, CLAUDE.md

Tier 2 because it touches authentication, changes the contract between the browser and the
BFF, changes the persistence shape of the `bff` schema, changes what the dev deployment
publishes, and adds two rules to `CLAUDE.md`.

## Problem

The user's decision, stated before this spec was written: **no Lumini project uses cookies**,
for any purpose, in any environment. The one cookie that exists today is the session cookie,
and everything below is what holding that rule costs and where it lands.

Today a signed-in browser holds exactly one cookie, `lumini.session`
(`src/Platform/Kmg.Lumini.Platform.Bff/Auth/AuthCookie.cs`). It carries the session id,
protected with Data Protection so a tampered value fails as garbage
(`SessionCookie.Write`/`Read`/`Clear`, `Auth/SessionCookie.cs`). `ConfigureAuth.UseBffSession`
reads it on every request, resolves the `Session` from `ISessionStore.FindAsync`, slides the
idle expiry, publishes the session on `CurrentSession`, and runs `MustChangePasswordGate`.
`AuthEndpoints` writes the cookie on sign-in and clears it on sign-out and on an unknown id.

Three things follow from the cookie being the transport, and all three go with it:

- **The `Secure` flag ties sign-in to a browser-trusted origin.** `AuthCookie.Options()` sets
  `Secure = true` unconditionally, so signing in over `http://<node>:8080` answers 200 and
  the next request arrives signed out. `deploy/values/platform-dev.yaml`, the chart's
  `ingress.yaml` and `values.yaml`, and `docs/Selfhosted/01-K3s-Deployment.md` all explain
  this, and `05-BFF-Topology.md` records Traefik's self-signed certificate as the workaround.
  That refusal is also, today, the only thing that keeps a working session off the
  plain-HTTP `:8080` LoadBalancer port that `platform-dev.yaml` still publishes.
- **`SameSite=Lax` is the CSRF defence.** With no cookie there is nothing for a cross-site
  form post to carry, and the reasoning in `AuthCookieTests.CookieOptions_AreHttpOnlySecureAndSameSite`
  describes a threat that no longer applies.
- **The client never touches the credential.** `Platform.Web`'s `AuthState`
  (`src/Platform/Kmg.Lumini.Platform.Web/Auth/AuthState.cs`) posts to `auth/sign-in` through
  a scoped `new HttpClient { BaseAddress = ... }` registered in `Program.cs`, and relies on
  the browser to attach the cookie afterwards. The SDK clients are registered with the
  handler-less `AddCustomerSdk(baseUrl)`. Nothing in the WASM app stores, sends or forgets
  anything.

A fourth weakness is inherited rather than caused: the Data Protection keys sit unencrypted
in the same `bff` schema as the sessions (`09-Persistence-and-CQRS.md`), so anyone who can
read that database can protect any live session id and so forge a working cookie. Moving the
credential into a header that script can read is the moment to stop that being true.

`CLAUDE.md` states the current rule as *the browser holds an httpOnly cookie and never a
service token*. The second half stays true; the first half is what this spec replaces.

## Outcome

Observable end state:

1. **No response from any Lumini process carries a `Set-Cookie` header, and no request is
   read for a `Cookie` header.** `AuthCookie`, `SessionCookie`, `AuthCookieTests` and every
   `Cookies.Append`/`Cookies.Delete`/`Request.Cookies` call in the repo are gone.

2. **The browser holds a random session token, and the BFF stores only its hash.** On
   sign-in the BFF draws 32 bytes from `RandomNumberGenerator`, encodes them base64url
   without padding (43 characters), and returns that string as the token. The session row
   stores `SHA-256(token bytes)` in a new `token_hash` column; the token itself is never
   written anywhere on the server. A read of the `bff` schema therefore yields nothing that
   can be presented as a session. Two new types in `Platform.Bff/Auth/` carry the decisions,
   both free of I/O:
   - `BearerToken.Read(HttpRequest)` returns the parameter of an `Authorization: Bearer`
     header, or `null`. The scheme is matched case-insensitively (RFC 9110 section 11.1);
     the parameter is returned verbatim.
   - `SessionToken` has `Encode(ReadOnlySpan<byte>)`, which turns 32 random bytes into the
     token string, and `Hash(string)`, which returns the SHA-256 of the decoded bytes, or
     `null` when the string is not base64url or does not decode to exactly 32 bytes. The
     random draw itself happens in the sign-in endpoint, so no test depends on it.

   `SessionToken` replaces `SessionCookie` in `AddBffAuth`. The session id stays the row's
   primary key and remains what revocation, sliding and the must-change flag address.

3. **The BFF resolves the bearer, and nothing behind the lookup changes.** `UseBffSession`
   calls `BearerToken.Read`, then `SessionToken.Hash`, then
   `ISessionStore.FindByTokenHashAsync`, which replaces `FindAsync(Guid)` (its only caller is
   this middleware). From the found `Session` on, everything keeps its code and its tests:
   `Session`, `SessionPolicy` (30 minutes idle, 12 hours absolute, slide when under half
   remains), the application-ownership check, `CurrentSession`, `MustChangePasswordGate`,
   `CallerTokenFactory`, `CallerTokenHandler`, revocation on sign-out, own-password change
   and administrator reset. `Session` does not gain the hash: it is a storage key, passed to
   `ISessionStore.AddAsync(session, tokenHash)` and held only by `SessionRow`.

   A request with no `Authorization` header, a non-`Bearer` scheme, an empty parameter, a
   parameter that is not a well-formed token, or a token whose hash matches no live session
   of this application is a request with **no session**, answered exactly as an anonymous
   one is today. A malformed token does not reach the store. There is nothing to clear on
   the response; forgetting a dead token is the client's job (rule 6).

4. **The session token never reaches a service.** The YARP transform in
   `ConfigureAuth.AddCallerToken` already removes the inbound `Authorization` header and sets
   one minted from the session. That behaviour is now load-bearing rather than defensive: the
   inbound header *is* the browser's session token, and the Customer service must only ever
   see the two-minute caller token. The bullet in `05-BFF-Topology.md` is reworded from "the
   browser never sends an `Authorization` header anywhere" to "the browser's `Authorization`
   header is consumed at the BFF and never forwarded", and the transform's own summary
   comment says the same.

5. **The token lives in `localStorage`** in `Platform.Web`, under one key, `lumini.session`.
   It is read and written through `ISessionTokenStore` in `Platform.Web/Auth/`, whose
   production implementation `LocalStorageSessionTokenStore` calls `localStorage.getItem` /
   `setItem` / `removeItem` through `IJSInProcessRuntime`. The store is registered as a
   **singleton and keeps no copy in memory**: every read goes to `localStorage`. That is what
   makes the delegating handler, which `IHttpClientFactory` resolves in a scope of its own,
   see the same token `AuthState` wrote, and what makes a sign-out in one tab reach every
   other tab on its next request.

   `SessionTokenHandler : DelegatingHandler`, in the same folder and registered transient,
   adds `Authorization: Bearer <token>` to every outgoing request when a token is held, and
   nothing when none is. It is attached to the SDK clients by switching `Program.cs` from
   `AddCustomerSdk(baseUrl)` to the existing `AddCustomerSdk<SessionTokenHandler>(baseUrl)`
   overload, and to a named client `"bff"` registered with `AddHttpClient("bff", ...)` and
   the same handler. `AuthState` keeps its `HttpClient` constructor parameter and stays
   scoped; it is registered with a factory that passes
   `IHttpClientFactory.CreateClient("bff")`. The scoped `new HttpClient { ... }` registration
   is removed, so no token-less client is left to be injected by mistake.

6. **The client forgets the token when the BFF says it is dead, and only then.** `AuthState`
   removes it from the store when:
   - **sign-out** is attempted. The token is removed once the request has finished, in a
     `finally`, so it is gone whatever the server answers, including when the request throws.
     Not before it is sent: the handler reads the store at send time, so a token removed
     first would never reach the BFF, and the session it names would outlive the sign-out;
   - `GET /auth/session` answers `signedIn: false`;
   - `/api/users/me` answers with an envelope whose `StatusCode` is 401;
   - any other `/auth/*` call made by `AuthState` answers HTTP 401.

   Nothing else forgets it. In particular an envelope from `/api/users/me` carrying 403, 404,
   409 or 500, a bare 5xx from the BFF, and a thrown `HttpRequestException` all leave the
   token in place: they say something went wrong, not that the session ended. `AuthState`
   still shows the signed-out screen for a missing `/api/users/me` result as it does today;
   what changes is only whether the token survives for the next attempt. A stale token is
   gone after one round-trip, and until then it is only ever sent to the BFF that issued it.

7. **Plain HTTP stops being a way in.** The `service:` block that publishes the BFF as a
   `LoadBalancer` on `:8080` is removed from `deploy/values/platform-dev.yaml`, so the
   chart's default `ClusterIP` applies and the BFF is reachable only through the Traefik
   ingress over HTTPS. Its comment already said it was meant to go once HTTPS was confirmed,
   and without the `Secure` cookie it would be a working plain-HTTP sign-in on a public node
   port. The VM firewall rule for 8080 is closed by the operator after the first rollout;
   `01-K3s-Deployment.md` says so. The architecture doc states plainly that TLS remains
   required for anything beyond a developer's own machine, because a bearer token on the
   wire is a bearer token for whoever reads the wire.

8. **The trade is named where the rationale lives.** `05-BFF-Topology.md`'s "Token security"
   bullet stops claiming the browser holds nothing script can read. It says instead: the
   browser holds an opaque session token that script on the page can read; what bounds the
   damage of a leaked one is the server-side session (30 minutes idle, 12 hours absolute,
   revocable on sign-out and on any password change), the fact that it resolves nowhere but
   this BFF, that the server keeps only its hash, and that no browser client loads
   third-party script (rule 10). The caller token still never leaves the BFF.

9. **Data Protection stays registered, with nothing of the session depending on it.**
   `ConfigureBffInfrastructure` and the keys table in the `bff` schema are unchanged. The
   comments there, in `BffDbContext` and in `09-Persistence-and-CQRS.md` that say the keys
   protect the auth cookie are rewritten to say the session no longer uses them, and that
   they remain for whatever in ASP.NET Core asks for a protector.

10. **`CLAUDE.md` gains two rules under *Architecture principles*,** and the BFF-topology
    bullet loses its cookie clause, so the three read:

    > - A **Blazor WASM + BFF** topology: the browser talks to a same-origin BFF that hosts
    >   the WASM client and proxies/aggregates to internal services (not publicly exposed);
    >   the browser never holds a service token
    > - **No cookies, anywhere.** No Lumini process sets or reads a cookie, for any purpose.
    >   The browser holds an opaque session token and sends it to the BFF as a bearer; the
    >   BFF consumes it and never forwards it
    > - **No third-party script in a browser client.** A frontend loads only JavaScript it
    >   builds and serves itself, because any script on the page can read the session token

11. **Nothing that describes the system still describes the cookie.** Besides the places
    rules 4, 7, 8 and 9 name, these are rewritten to say what is now true:
    - `05-BFF-Topology.md`: the diagram's two cookie lines, the "stolen cookie" wording in the
      sliding-session bullet, the *Current state* line that says "Cookie authentication", and
      the not-yet-implemented certificate item, which stops citing `AuthCookie.Options` as the
      reason TLS is required and cites rule 7 instead;
    - `08-Testing-Strategy.md`: "the cookie's flags" in the `Platform.Bff.UnitTests`
      exception becomes "reading the bearer and hashing the token"; the new
      `Platform.Web.UnitTests` exception is added beside it; the `test/` tree gains the
      `Platform/` zone with both projects, which it is missing today;
    - `docs/Selfhosted/01-K3s-Deployment.md`: the *Edge exposure* row in the decision table,
      the `platform-dev.yaml` excerpt and the *Port vs ingress* note in section 4.2, the
      *Signing in needs TLS* note and the `:8080` fallback paragraph, and the troubleshooting
      row "Sign-in succeeds, the next request is signed out";
    - `deploy/charts/lumini-service/templates/ingress.yaml` and `values.yaml`: the comments
      that justify TLS by the `Secure` cookie justify it by rule 7 instead;
    - XML comments in `CurrentSession`, `Session`, `SessionPolicy`, `BffDbContext`,
      `AuthState` and the BFF's `Program.cs` that say "cookie".

## Out of scope

- **Stateless JWT for the browser, refresh tokens.** Rejected by the user in favour of keeping
  the server-side session. Nowhere.
- **A trusted certificate in front of the BFF** (cert-manager, Let's Encrypt). Unchanged, still
  the not-yet-implemented item in `05-BFF-Topology.md`. With `:8080` gone, the self-signed
  Traefik certificate is the only way in to dev, past a browser warning, exactly as today.
- **A Content Security Policy** on the BFF's responses. With the token readable by script it
  becomes the next worthwhile defence after rule 10; a later spec, noted as not yet
  implemented in `05-BFF-Topology.md`.
- **Reacting at once to a 401 from `/api/*`.** A page whose SDK call comes back unauthorized
  keeps showing an empty list or an error, as it does with the cookie today, and the person
  reaches the sign-in screen on the next `RefreshAsync`. Decided at review, see open
  question 3. A later Tier 1 change if it turns out to matter.
- **Cross-tab sign-out as an event** (reacting to the `storage` event so other tabs redirect
  at once). Each tab stops sending the token on its next request, because the store reads
  `localStorage` every time (rule 5), and learns it is signed out then. Nowhere unless it
  turns out to matter.
- **Removing Data Protection or its keys table.** Nothing in the session uses them after rule
  2, but ASP.NET Core resolves protectors for its own features, and removing the table is a
  persistence change with no reason of its own here. Nowhere unless a reason appears.
- **Anything in the Customer service.** Its bearer handler validates the caller token the BFF
  mints and nothing else about it moves.

## Contracts

No `*.Sdk` project changes. The contract that changes is the BFF's own browser-facing surface,
which lives in `AuthEndpoints` and is consumed only by `Platform.Web`:

| Route | Today | After |
|---|---|---|
| `POST /auth/sign-in` | `200 { mustChangePassword }` + `Set-Cookie` | `200 { token, mustChangePassword }`, no cookie |
| `POST /auth/sign-out` | `204`, clears the cookie | `204`, nothing to clear |
| `GET /auth/session` | reads the cookie | reads `Authorization: Bearer` |
| every other `/auth/*` | reads the cookie, `401` without a session | reads `Authorization: Bearer`, `401` without a session |
| `/api/*` | reads the cookie, mints the caller token | reads `Authorization: Bearer`, mints the caller token, never forwards the inbound header |

`SignInResponse` gains `string Token`. `SessionResponse`, the request records and every status
code stay as they are. `429` from the sign-in rate limiter is unchanged.

Request-side rule for every client of the BFF: a request that carries a session carries
`Authorization: Bearer <token>`, the scheme in any letter case and the token exactly as
`POST /auth/sign-in` returned it. Any other header is treated as absent. The BFF adds no
`WWW-Authenticate` challenge: the only client is the app the BFF itself serves, and it
already knows what to do with a 401.

Existing sessions do not survive the change. A browser that holds the old cookie sends it,
the BFF no longer reads it, and the person signs in again once. Their old session rows are
deleted by the migration (see *Domain*).

## Domain

No aggregate and no domain event. `Session` and `SessionPolicy` are untouched.

Persistence, in `Platform.Bff.Infrastructure`:

- `SessionRow` gains `byte[] TokenHash`, mapped to `token_hash bytea not null` with a
  **unique index**, which is also the lookup path.
- `ISessionStore.AddAsync(Session, byte[] tokenHash, CancellationToken)` replaces
  `AddAsync(Session, CancellationToken)`; `FindByTokenHashAsync(byte[] tokenHash,
  CancellationToken)` replaces `FindAsync(Guid, CancellationToken)`. It answers `null` for an
  unknown or expired session and deletes an expired row on the way past, as `FindAsync` does.
  Every other member is unchanged.
- One migration, `SessionTokenHash`. `Up` deletes every row in `sessions` first, because no
  existing row has a token and none is reachable once the cookie is not read, then adds the
  column and the index. `Down` drops the index and the column. It is reversible in shape; the
  deleted sessions are not restored, and could not be used if they were.

## Acceptance

Tests that go: `AuthCookieTests.CookieOptions_AreHttpOnlySecureAndSameSite` and
`AuthCookieTests.CookieOptions_DoNotOutliveTheSession`, with the file.

Tests that stay untouched, because the code they hold in place is untouched:
`SessionPolicyTests` (which already covers an expired session and a session of another
application being no session), `CallerTokenFactoryTests`, `MustChangePasswordGateTests`,
`ConfigureAuthTests`, `BffOptionsTests`.

New, by project. The BFF ones need no I/O: `DefaultHttpContext` stands in for the request,
and the token bytes are fixed arrays in the test.

```
Kmg.Lumini.Platform.Bff.UnitTests
- BearerToken_Read_WhenNoAuthorizationHeader_ReturnsNull
- BearerToken_Read_WhenSchemeIsNotBearer_ReturnsNull
- BearerToken_Read_WhenBearerHasNoParameter_ReturnsNull
- BearerToken_Read_WhenSchemeDiffersOnlyInCase_ReturnsTheParameter
- BearerToken_Read_WhenWellFormed_ReturnsTheParameterUnchanged
- SessionToken_Encode_ReturnsFortyThreeBase64UrlCharacters
- SessionToken_Hash_OfAnEncodedToken_IsSha256OfItsBytes
- SessionToken_Hash_WhenTokenIsNotBase64Url_ReturnsNull
- SessionToken_Hash_WhenTokenIsNotThirtyTwoBytes_ReturnsNull
- SessionToken_Hash_WhenOneCharacterChanges_ReturnsADifferentHash

Kmg.Lumini.Platform.Web.UnitTests          (new project, see open question 2)
- SessionTokenHandler_SendAsync_WhenATokenIsHeld_AddsBearerAuthorization
- SessionTokenHandler_SendAsync_WhenNoTokenIsHeld_SendsNoAuthorization
- AuthState_SignInAsync_WhenSignInSucceeds_StoresTheReturnedToken
- AuthState_SignInAsync_WhenSignInIsRefused_StoresNothing
- AuthState_SignInAsync_WhenThrottled_StoresNothingAndReportsIt
- AuthState_RefreshAsync_WhenSessionIsNotSignedIn_ForgetsTheToken
- AuthState_RefreshAsync_WhenCurrentUserIsUnauthorized_ForgetsTheToken
- AuthState_RefreshAsync_WhenCurrentUserFailsOtherwise_KeepsTheToken
- AuthState_RefreshAsync_WhenSignedInAndAbleToWork_KeepsTheToken
- AuthState_ChangePasswordAsync_WhenUnauthorized_ForgetsTheToken
- AuthState_ChangePasswordAsync_WhenRefused_KeepsTheToken
- AuthState_SignOutAsync_WhenServerAnswers_ForgetsTheToken
- AuthState_SignOutAsync_WhenRequestThrows_ForgetsTheToken
```

The Web tests take `ISessionTokenStore` as an in-memory fake, `HttpClient` over a scripted
`HttpMessageHandler`, and `IUserApi` as an NSubstitute substitute. No JS runtime, no browser.

Rules with no unit test, stated so they are not mistaken for covered. All are wiring or I/O,
and wait for the integration tier as `08-Testing-Strategy.md` already records for the BFF's
middleware order:

- that `UseBffSession` runs before `MapReverseProxy`, and that `AddCallerToken` drops the
  inbound header (rule 4);
- that no `Set-Cookie` leaves any process (rule 1);
- that sign-in draws the token from `RandomNumberGenerator`, returns it and stores its hash,
  that `SessionStore` finds by hash, and that the migration deletes old rows (rules 2 and 3,
  *Domain*);
- that `LocalStorageSessionTokenStore` uses the key `lumini.session`, and that `Program.cs`
  attaches the handler to both the SDK clients and the `"bff"` client (rule 5);
- that the dev deployment no longer publishes `:8080` (rule 7), checked by hand after the
  first rollout with `kubectl -n lumini-dev get svc platform` showing `ClusterIP`.

## Plan

Client first, then the server, so that every commit leaves a system a person can sign in
to. While the cookie still works, a client that stores a token when one is returned and
sends a bearer when it holds one changes nothing: sign-in returns no token yet, and the
BFF neither reads the inbound `Authorization` header nor forwards it. The server then
switches from the cookie to the bearer in one commit, because the store's new signatures,
the migration and the two callers of the store cannot compile or run apart. Deployment and
documentation follow the code they describe.

1. **The BFF's two pure decisions,** added and tested before anything calls them: reading
   the bearer, and encoding and hashing the token.
2. **The client's transport.** The token store, the delegating handler and its wiring,
   with the new Web test project and its exception recorded in `08-Testing-Strategy.md`.
3. **The client's rules.** `AuthState` stores the token on sign-in and forgets it by rule 6.
4. **The server switch.** The store keys on the token hash, the migration runs, sign-in
   issues the token, `UseBffSession` reads the bearer, and the cookie goes with its tests.
5. **The deployment.** `:8080` goes, and every deploy file and the k3s guide stop citing the
   cookie.
6. **The rules and the architecture.** `CLAUDE.md` gains its two rules, and `05` and `09`
   describe what task 4 implemented.

Flags:

- **Migration:** task 4 adds `SessionTokenHash`, which deletes every existing session. It
  runs at BFF startup through `MigrateBffDatabaseAsync`, so every signed-in person on the
  environment signs in once more after the rollout.
- **Contract:** no published `*.Sdk` contract changes. The browser-facing `/auth/sign-in`
  response gains `token` in task 4. Its only consumer is `Platform.Web`, which ships in the
  same image and learns to read it in task 3.
- **Deployment order:** none across services; the BFF and the WASM client are one image.
  During a rolling update an old pod still running the cookie code cannot insert a session
  into the migrated table, because it writes no `token_hash`, so a sign-in answered by the
  old pod fails until it is replaced. Dev runs one replica, so this is a matter of seconds.
  After task 5 is rolled out, the operator closes port 8080 on the VM firewall.

## Tasks

- [x] 1. The BFF reads a bearer token and hashes a session token, as pure types nothing calls yet. `BearerToken` and `SessionToken` in `Platform.Bff/Auth/`. Tests: `BearerToken_Read_WhenNoAuthorizationHeader_ReturnsNull`, `BearerToken_Read_WhenSchemeIsNotBearer_ReturnsNull`, `BearerToken_Read_WhenBearerHasNoParameter_ReturnsNull`, `BearerToken_Read_WhenSchemeDiffersOnlyInCase_ReturnsTheParameter`, `BearerToken_Read_WhenWellFormed_ReturnsTheParameterUnchanged`, `SessionToken_Encode_ReturnsFortyThreeBase64UrlCharacters`, `SessionToken_Hash_OfAnEncodedToken_IsSha256OfItsBytes`, `SessionToken_Hash_WhenTokenIsNotBase64Url_ReturnsNull`, `SessionToken_Hash_WhenTokenIsNotThirtyTwoBytes_ReturnsNull`, `SessionToken_Hash_WhenOneCharacterChanges_ReturnsADifferentHash`.
- [x] 2. The WASM client sends the session token it holds as a bearer on every request to the BFF. `ISessionTokenStore`, `LocalStorageSessionTokenStore` (singleton, no copy in memory), `SessionTokenHandler` (transient); `Program.cs` switches to `AddCustomerSdk<SessionTokenHandler>`, adds the `"bff"` named client, registers `AuthState` over it and drops the scoped `new HttpClient`. Creates `test/Platform/Kmg.Lumini.Platform.Web.UnitTests`, registers it in `Lumini.slnx` under `/test/Platform/`, and records the exception and the `Platform/` zone of the tree in `08-Testing-Strategy.md`. Tests: `SessionTokenHandler_SendAsync_WhenATokenIsHeld_AddsBearerAuthorization`, `SessionTokenHandler_SendAsync_WhenNoTokenIsHeld_SendsNoAuthorization`.
- [x] 3. `AuthState` stores the token sign-in returns and forgets it only when the BFF says the session is dead. Rule 6, including removing the token in a `finally` after the sign-out request, and its remarks stop saying "cookie". Tests: `AuthState_SignInAsync_WhenSignInSucceeds_StoresTheReturnedToken`, `AuthState_SignInAsync_WhenSignInIsRefused_StoresNothing`, `AuthState_SignInAsync_WhenThrottled_StoresNothingAndReportsIt`, `AuthState_RefreshAsync_WhenSessionIsNotSignedIn_ForgetsTheToken`, `AuthState_RefreshAsync_WhenCurrentUserIsUnauthorized_ForgetsTheToken`, `AuthState_RefreshAsync_WhenCurrentUserFailsOtherwise_KeepsTheToken`, `AuthState_RefreshAsync_WhenSignedInAndAbleToWork_KeepsTheToken`, `AuthState_ChangePasswordAsync_WhenUnauthorized_ForgetsTheToken`, `AuthState_ChangePasswordAsync_WhenRefused_KeepsTheToken`, `AuthState_SignOutAsync_WhenServerAnswers_ForgetsTheToken`, `AuthState_SignOutAsync_WhenRequestThrows_ForgetsTheToken`.
- [x] 4. **Migration.** The BFF resolves sessions from the bearer token's hash, and sets and reads no cookie. `SessionRow.TokenHash` with its unique index, `ISessionStore.AddAsync(session, tokenHash)` and `FindByTokenHashAsync` replacing `FindAsync`, migration `SessionTokenHash` (deletes existing rows; `Down` drops index and column); sign-in draws the token and answers `{ token, mustChangePassword }`; `UseBffSession` reads the bearer and clears nothing; sign-out clears nothing; `AddCallerToken`'s summary says the inbound header is consumed here. Deletes `AuthCookie`, `SessionCookie` and `AuthCookieTests`. Rewrites the cookie comments in `CurrentSession`, `Session`, `SessionPolicy`, `BffDbContext`, `ConfigureBffInfrastructure`, the BFF's `Program.cs` and the Bff test csproj, and "the cookie's flags" in `08-Testing-Strategy.md`. Tests: `AuthCookieTests` removed; no new names, the ones this relies on landed in task 1.
- [x] 5. **Deployment.** Dev publishes the BFF only through the HTTPS ingress, and no deploy file cites the cookie. Removes the `service:` block from `deploy/values/platform-dev.yaml`; rewrites the cookie comments there and in the chart's `ingress.yaml` and `values.yaml`; rewrites `docs/Selfhosted/01-K3s-Deployment.md` (*Edge exposure* row, section 4.2 excerpt and notes, the troubleshooting row) including the firewall step for the operator. Tests: none, deploy configuration.
- [x] 6. `CLAUDE.md` forbids cookies and third-party script, and the architecture describes the bearer session. The three bullets of rule 10; `05-BFF-Topology.md` (diagram, *Token security*, the sliding-session and `Authorization` bullets, *Current state*, the certificate item, the not-yet-implemented Content Security Policy); `09-Persistence-and-CQRS.md` (what the `bff` schema holds and what the Data Protection keys are for). Tests: none, documentation.

## Open questions

**1. Should the bearer be a random secret whose hash is stored, rather than the protected
session id?**

The first draft specified `IDataProtector.Protect(sessionId)`: no schema change and exactly
the protection the cookie had. Its weakness is inherited from the cookie: the Data Protection
keys sit unencrypted in the same `bff` schema as the sessions, so anyone who can read the
database can mint a token for any live session. The user had earlier said the session store
does not change, which left open whether that meant its behaviour or its shape.

**Answered: hash the token now.** The decision about the store was about its behaviour -
lifetimes, sliding, revocation, the must-change flag - and none of that moves. Its shape gains
one column. The sign-in contract is being changed anyway, and doing it now means the browser
contract changes once rather than twice. Rules 2 and 3 and *Domain* carry it.

**2. Does `Platform.Web` get a unit test project?**

`08-Testing-Strategy.md` gives a host project one only for a decision that needs no I/O.
Rule 6 - when the client forgets its token - is such a decision, and getting it wrong means
either a browser that keeps sending a dead token forever or one that drops a live one on a
transient failure.

**Answered: yes, recorded as an exception.** `Kmg.Lumini.Platform.Web.UnitTests` under
`test/Platform/`, registered in `Lumini.slnx` under `/test/Platform/`, and listed in
`08-Testing-Strategy.md` beside `Platform.Bff.UnitTests` with the reason above (rule 11).

**3. Should `Platform.Web` react at once when a `/api/*` call comes back unauthorized?**

With a token that can go stale in `localStorage` while a tab sits open, `SessionTokenHandler`
could observe an unauthorized envelope and trigger `AuthState.RefreshAsync`, so the person is
sent to the sign-in screen rather than left on a page that answers nothing.

**Answered: not in this spec.** The cookie behaves the same way today, so removing it does not
make it worse, and doing it would make the handler read response bodies and depend on
`AuthState`. Recorded under *Out of scope*.

**4. Where does the "no cookies" rule sit in `CLAUDE.md`, and how is it worded?**

**Answered: its own bullet under *Architecture principles*,** in the wording rule 10 quotes,
with the cookie clause removed from the BFF-topology bullet. The rule covers every project,
not just the BFF, so it does not belong inside a sentence about the BFF.

**5. What happens to the `:8080` LoadBalancer port?**

Raised by review. The first draft kept it out of scope as a deploy change with its own
reasons. But the `Secure` cookie is the only thing that makes sign-in fail on it today, so
removing the cookie without removing the port turns it into a working plain-HTTP sign-in on
a public node port, carrying the password and then the token in the clear.

**Answered: remove it in this spec.** Rule 7 carries it.

**6. Does "no third-party script" become a rule?**

Raised by review. Rule 8 bounds the damage of a readable token partly by `Platform.Web`
loading no third-party script. That is true today - `index.html` loads only
`_framework/blazor.webassembly.js` - but as a description of the current state it would
live in `docs/Architecture/`, where a later change could quietly make it false.

**Answered: yes, a `CLAUDE.md` rule,** in the wording rule 10 quotes.
