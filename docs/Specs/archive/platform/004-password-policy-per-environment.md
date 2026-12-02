# 004 - The password policy becomes an environment's decision

- **Status:** Implemented
- **Tier:** 2
- **Services:** Customer
- **Architecture docs:** docs/Architecture/11-Authentication-and-Authorization.md, docs/Selfhosted/01-K3s-Deployment.md

Tier 2 because it touches authentication and it changes deployment configuration: the rule it
moves is the one standing between somebody and an account.

## Problem

`PasswordPolicy` (`src/Customer/Kmg.Lumini.Customer.Application/Credentials/PasswordPolicy.cs`)
is a static class holding two compile-time constants - `MinimumLength = 12`,
`MaximumLength = 256` - and one method, `EnsureAcceptable(string password, string parameterName)`.
Two handlers call it: `ChangePassword` and `SetInitialPassword`, both in the same folder, each
on its first line, before anything is loaded or verified.

Because the rule is a constant, it is the same everywhere the image runs. That is right for
Stage and Prod and wrong for Dev, where it costs time without buying anything:

- The seeded administrator arrives with `MustChangePassword = true`
  (`AdministratorSeed.Decide`), so the **first thing** anybody does on a fresh dev deployment
  is change a password - and that change is the call that enforces the twelve-character rule.
- The seed itself does **not** go through `PasswordPolicy`: it applies whatever
  `PlatformAdministrator:Password` holds as long as it is not whitespace. So dev already
  accepts a short password at seeding and then refuses to let its owner replace it with
  another short one. The two halves of the same flow disagree.
- Nothing in `Platform.Web` validates length on the client, so the server is the only place
  the rule lives - which is good, and means there is exactly one thing to change.

A dev environment is a place to log in and look at something. The passwords there protect
seeded data on a single-node k3s box, they are typed by the person who deployed it, and the
twelve-character floor mostly produces a password nobody bothers to remember.

## Outcome

Observable end state:

1. **The minimum length is configuration, not a constant.** `PasswordPolicy` is an injected
   object bound from the `PasswordPolicy` configuration section, with `MinimumLength` as its
   one settable value. `MaximumLength` stays a `const` on the same class - see rule 4, and
   note that a constant is what makes "the same everywhere" a property of the type rather
   than of every overlay agreeing.
2. **Strict by omission.** A deployment that configures nothing gets `MinimumLength = 12` -
   the value in force today. Stage and Prod therefore keep today's rule by configuring
   nothing at all, and a typo in a key name, a lost Secret or a missing overlay can only ever
   leave the policy strict, never relax it. A configured `MinimumLength` above
   `MaximumLength` refuses every password there is, so it is refused at composition instead,
   the way `BffOptions.EnsureConfigured` refuses a BFF that does not know its application. A
   non-numeric value fails the bind at startup, which is also the wanted answer.
3. **Dev accepts any non-empty password.** `deploy/values/customer-dev.yaml` sets
   `PasswordPolicy__MinimumLength: "1"`, and the AppHost sets the same for local runs
   (`Kmg.Lumini.AppHost/AppHost.cs`, on the `customerapi` resource), so a developer typing a
   password by hand meets the same rule locally as on the dev box.
4. **Two rules do not move, in any environment:**
   - **An empty or whitespace password is still refused**, however low the minimum goes. It
     is not a weak password, it is the absence of authentication - and a required field a
     broken client left out would otherwise arrive looking like somebody's deliberate
     choice. Note what this is *not* resting on: `LocalCredential.HasUsablePassword` is
     `PasswordHash.Length > 0`, and the hash of an empty string is not empty, so nothing
     downstream would notice the difference. The handler is the only place that can refuse
     it.
   - **The maximum stays 256, as a `const`.** It is a cost rule, not a strength rule:
     hashing is deliberately slow, so an unbounded input is a way to make the server do
     arbitrary work per request. Relaxing it on Dev would remove a denial-of-service guard,
     not a password restriction - so it is not made configurable at all.
5. Both handlers keep refusing before they load or verify anything: the policy is still the
   first line of `ChangePassword.Handle` and `SetInitialPassword.Handle`.
6. **Nobody already signed in is affected, in either direction.** Verification
   (`Credentials/Verify.cs`) applies no length rule at all, so a password stored under one
   minimum keeps working under another: raising the floor later locks nobody out, and
   lowering it on Dev makes no stored credential weaker than it already was. There is no
   data to migrate and nothing to backfill.
7. `11-Authentication-and-Authorization.md` no longer states the minimum as a fact of the
   system. Its *Local credentials* bullet - "Passwords are at least 12 characters and at most
   256" - says instead that the minimum is per-environment configuration whose default is 12,
   that Dev relaxes it to 1, and that the maximum is fixed everywhere and why.

## Out of scope

- **Composition rules** - a digit, a symbol, mixed case. `PasswordPolicy`'s own remarks argue
  against them and nothing here revisits that.
- **Breach-list checking.** Named as absent in `PasswordPolicy` today, still absent, still a
  real dependency rather than something to approximate.
- **Rate limiting and throttling.** 20 attempts a minute per address at the BFF
  (`ConfigureAuth.SignInPolicy`) and 10 failures per 15 minutes per address in Customer
  (`SignInThrottle`) are limits on *guessing*, not on what a password may be. They stay as
  they are in every environment, Dev included.
- **`MustChangePassword`.** A forced first change is not a password restriction; the dev
  administrator still replaces the seeded password, just with something short.
- **Making the administrator seed obey the policy.** `SeedAdministratorAsync` applies
  `PlatformAdministrator:Password` through `AdministratorSeed.Decide`, which asks only
  whether the value is whitespace - the policy never sees it. *Problem* names that as a
  disagreement between the two halves of one flow, and this spec deliberately leaves it:
  the seed is a bootstrap value an operator puts in a Secret and the platform applies once,
  not a password somebody chose in a form, and on Dev a short one is now precisely the
  point. After this change the halves agree in the direction that matters - what the seed
  accepts, the owner can also choose as a replacement.
- **Relaxing anything else on Dev** - session lifetimes, the `Secure` cookie, TLS. This spec
  moves one rule.
- **Making the hashing cost configurable.** `PasswordHasher<T>`'s parameters are the
  framework's, a re-hash on sign-in already upgrades stored hashes, and cheapening the hash on
  Dev would change what is being tested.

## Contracts

**No `*.Sdk` change. No route added, changed or removed.** `ChangePasswordCommand` and
`SetInitialPasswordCommand` keep their shape; what changes is the value the handler compares
a field against.

One signature does change, inside the service:
`ConfigureApplication.AddApplication(this IServiceCollection services)` becomes
`AddApplication(this IServiceCollection services, IConfiguration configuration)`, because the
Application layer now owns a setting and each layer wires its own DI (`CLAUDE.md`). Its only
caller is `src/Customer/Kmg.Lumini.Customer.Api/Program.cs`; no test composes the container
today.

That brings two package references into `Kmg.Lumini.Customer.Application`, which currently
has only `Microsoft.Extensions.DependencyInjection.Abstractions` and
`Microsoft.Extensions.Logging.Abstractions`:
`Microsoft.Extensions.Configuration.Abstractions` and
`Microsoft.Extensions.Configuration.Binder`. Named here because it is a layering decision,
not an implementation detail. The alternative - binding in `ConfigureApi.AddApi`, which
already receives `IConfiguration` - was rejected: `PasswordPolicy` is `internal` to the
Application assembly, so the Api could not name the type without making it public, and a
rule about what a password may be does not belong to the layer that maps routes. Abstractions
packages for a layer's own composition are what that layer already takes DI abstractions for.

The refusal a caller sees is unchanged: `ArgumentException`, mapped by `ResponseDecorator` to
HTTP 400 in the envelope. Its message still names the minimum in force, so a refused caller is
told the rule that actually applied to them rather than a hardcoded twelve.

## Domain

**Nothing.** No aggregate, no invariant, no domain event, and **no migration**. The domain
never sees a password - only a hash - which is why the policy lives in `*.Application` and
stays there.

Files the change touches:

- `Customer.Application/Credentials/PasswordPolicy.cs` - static class becomes an injectable one.
- `Customer.Application/Credentials/ChangePassword.cs`, `SetInitialPassword.cs` - take
  `PasswordPolicy` as a constructor dependency.
- `Customer.Application/ConfigureApplication.cs` - binds the section, refuses a minimum above
  the maximum, registers the singleton.
- `Customer.Application/Kmg.Lumini.Customer.Application.csproj` - the two configuration
  package references named under `Contracts`.
- `Customer.Api/Program.cs` - passes `builder.Configuration`.
- `deploy/values/customer-dev.yaml`, `Host/Kmg.Lumini.AppHost/AppHost.cs` - the Dev value.
- `docs/Architecture/11-Authentication-and-Authorization.md` - the bullet.

## Acceptance

```
Kmg.Lumini.Customer.Application.UnitTests
- EnsureAcceptable_WhenNothingIsConfigured_RefusesShorterThanTwelve
- EnsureAcceptable_WhenNothingIsConfigured_AcceptsTwelve
- EnsureAcceptable_WhenTheMinimumIsRelaxed_AcceptsASingleCharacter
- EnsureAcceptable_WhenTheMinimumIsRelaxed_StillRefusesAnEmptyPassword
- EnsureAcceptable_WhenTheMinimumIsRelaxed_StillRefusesWhitespace
- EnsureAcceptable_WhenLongerThanTheMaximum_Throws
- EnsureAcceptable_WhenTheMinimumIsRaised_RefusesWhatTheDefaultWouldAccept
- AddApplication_WithNoPasswordPolicySection_RegistersTheStrictDefault
- AddApplication_WithAConfiguredMinimum_RegistersIt
- AddApplication_WhenTheMinimumExceedsTheMaximum_Throws
- ChangePassword_WithAnUnacceptableNewPassword_Throws
- ChangePassword_WhenThePolicyIsRelaxed_AcceptsAShortNewPassword
- SetInitialPassword_WithAnUnacceptablePassword_Throws
- SetInitialPassword_WhenThePolicyIsRelaxed_AcceptsAShortPassword
```

Mapping, so nothing stated above is left unchecked:

| Rule in **Outcome** | Test |
|---|---|
| 1 - the minimum comes from configuration | `AddApplication_WithAConfiguredMinimum_RegistersIt`, `EnsureAcceptable_WhenTheMinimumIsRaised_RefusesWhatTheDefaultWouldAccept` |
| 2 - strict by omission | `AddApplication_WithNoPasswordPolicySection_RegistersTheStrictDefault`, `EnsureAcceptable_WhenNothingIsConfigured_RefusesShorterThanTwelve`, `EnsureAcceptable_WhenNothingIsConfigured_AcceptsTwelve` |
| 2 - a nonsensical minimum is refused at composition | `AddApplication_WhenTheMinimumExceedsTheMaximum_Throws` |
| 3 - Dev accepts any non-empty password | `EnsureAcceptable_WhenTheMinimumIsRelaxed_AcceptsASingleCharacter`; the overlay values themselves are configuration, checked at review |
| 4 - empty and whitespace stay refused | `EnsureAcceptable_WhenTheMinimumIsRelaxed_StillRefusesAnEmptyPassword`, `EnsureAcceptable_WhenTheMinimumIsRelaxed_StillRefusesWhitespace` |
| 4 - the maximum is fixed | `EnsureAcceptable_WhenLongerThanTheMaximum_Throws` |
| 5 - both handlers still refuse first, and both obey the configured policy | `ChangePassword_WithAnUnacceptableNewPassword_Throws`, `ChangePassword_WhenThePolicyIsRelaxed_AcceptsAShortNewPassword`, `SetInitialPassword_WithAnUnacceptablePassword_Throws`, `SetInitialPassword_WhenThePolicyIsRelaxed_AcceptsAShortPassword` |
| 6 - existing passwords are unaffected | not a test; it is the absence of a length check in `Verify`, and a test cannot assert that a call does not exist |
| 7 - the architecture document matches | not a test; documentation, checked at review |

`ChangePassword_WithAnUnacceptableNewPassword_Throws` and
`SetInitialPassword_WithAnUnacceptablePassword_Throws` exist today as `[Theory]` cases over
`""` and `"short"`. They stay, with the policy now passed in rather than reached statically -
which is also what proves a handler cannot quietly bypass it.

The two `..._WhenThePolicyIsRelaxed_AcceptsAShort...` tests are the ones that would have
failed before this change, and they are what says the relaxation actually reaches the call a
person makes rather than only the class in isolation.

## Plan

Three slices: the rule, the value, the record. The first cannot be split - the moment
`PasswordPolicy` stops being static, both handlers and `Program.cs` stop compiling, so they
move together or not at all.

**1. The rule becomes configuration.**

- `PasswordPolicy` (`Customer.Application/Credentials/`) stops being `static`:
  `MinimumLength` becomes a settable property defaulting to 12, `MaximumLength` stays
  `public const int = 256`, and `EnsureAcceptable` becomes an instance method keeping its
  signature and its three refusals in their current order - empty first, then short, then
  long.
- `ChangePassword` and `SetInitialPassword` take `PasswordPolicy` as a primary-constructor
  parameter and call `policy.EnsureAcceptable(...)` on the same first line of `Handle`.
- `ConfigureApplication.AddApplication` gains an `IConfiguration` parameter, binds
  `configuration.GetSection("PasswordPolicy").Get<PasswordPolicy>() ?? new PasswordPolicy()`,
  throws `InvalidOperationException` when the bound minimum exceeds `MaximumLength`, and
  registers the instance as a singleton - the shape `ConfigureAuth.AddBffAuth` already uses
  for `BffOptions`.
- `Kmg.Lumini.Customer.Application.csproj` gains `Microsoft.Extensions.Configuration.Abstractions`
  and `Microsoft.Extensions.Configuration.Binder`, at the version the other
  `Microsoft.Extensions.*` references in this repo already use.
- `Customer.Api/Program.cs`: `AddApplication(builder.Configuration)`.
- The two existing `[Theory]` cases over `""` and `"short"` keep their names and gain the
  injected policy; the four new handler and composition tests come with them.

**2. Dev gets the relaxed value.**

- `deploy/values/customer-dev.yaml`, under the existing `env:` map (the chart renders it
  through `range $k, $v := .Values.env`): `PasswordPolicy__MinimumLength: "1"`, with a
  comment saying why and that its absence elsewhere is what keeps Stage and Prod strict.
- `Host/Kmg.Lumini.AppHost/AppHost.cs`: the same value via `WithEnvironment` on the
  `customerapi` resource, so a local run and the dev box refuse the same passwords.

No tests: this is configuration, and rule 3's behaviour is already covered by
`EnsureAcceptable_WhenTheMinimumIsRelaxed_AcceptsASingleCharacter`.

**3. The architecture document stops stating the minimum as a fact.**

`11-Authentication-and-Authorization.md`, *Local credentials*: the bullet "Passwords are at
least 12 characters and at most 256" becomes the rule as it now is - minimum from
per-environment configuration defaulting to 12, Dev relaxed to 1, maximum fixed at 256
everywhere and why, and the seed still exempt.

**Flags.** No migration. No published SDK contract changes. One ordering note, internal to
this PR: task 2's value does nothing until task 1's code is in the image, and both merge
together, so there is no cross-deployment sequence to observe. Nothing about existing stored
passwords changes - see Outcome 6.

## Tasks

- [x] 1. The password policy becomes an injected, configurable object instead of a static
  constant.
  Tests: `EnsureAcceptable_WhenNothingIsConfigured_RefusesShorterThanTwelve`,
  `EnsureAcceptable_WhenNothingIsConfigured_AcceptsTwelve`,
  `EnsureAcceptable_WhenTheMinimumIsRelaxed_AcceptsASingleCharacter`,
  `EnsureAcceptable_WhenTheMinimumIsRelaxed_StillRefusesAnEmptyPassword`,
  `EnsureAcceptable_WhenTheMinimumIsRelaxed_StillRefusesWhitespace`,
  `EnsureAcceptable_WhenLongerThanTheMaximum_Throws`,
  `EnsureAcceptable_WhenTheMinimumIsRaised_RefusesWhatTheDefaultWouldAccept`,
  `AddApplication_WithNoPasswordPolicySection_RegistersTheStrictDefault`,
  `AddApplication_WithAConfiguredMinimum_RegistersIt`,
  `AddApplication_WhenTheMinimumExceedsTheMaximum_Throws`,
  `ChangePassword_WithAnUnacceptableNewPassword_Throws`,
  `ChangePassword_WhenThePolicyIsRelaxed_AcceptsAShortNewPassword`,
  `SetInitialPassword_WithAnUnacceptablePassword_Throws`,
  `SetInitialPassword_WhenThePolicyIsRelaxed_AcceptsAShortPassword`.
- [x] 2. Dev accepts any non-empty password, on the box and under the AppHost.
- [x] 3. Record the per-environment rule in `11-Authentication-and-Authorization.md`.

## Open questions

**1. Does anything need to stop Dev's relaxed value from reaching Stage or Prod by
accident?**

The overlays are separate files and the strict rule is the default, so silence is safe: a
missing or misspelled key leaves 12 in force, and only an explicit
`PasswordPolicy__MinimumLength` in `customer-stage.yaml` or `customer-prod.yaml` could relax
those. Neither file exists yet.

**Answered: no extra guard in the code.** A startup refusal - "a minimum below 12 outside
Dev is a misconfiguration" - would need the service to decide security from
`ASPNETCORE_ENVIRONMENT`, which is a string an overlay sets, and which
`08-Testing-Strategy.md` records `ServiceDefaults` deliberately moving *away* from for the
health rule. It would also be a guard whose only failure mode is somebody explicitly
writing the relaxed key into a Stage or Prod overlay - an act, not an omission, and one that
shows up in a diff on a file that does not exist yet.

What carries the requirement instead is rule 2: the strict value is the default, so Stage
and Prod get it by writing nothing. The counter-argument - a relaxed floor in Prod is the
kind of mistake nobody notices until it matters - is answered by the composition refusal
added under rule 2 catching the *incoherent* cases, and by those overlays being reviewed
when they are first written.

**2. Should the message a refused caller sees name the configured minimum?**

It does today, by interpolating the constant. Keeping that means a Dev refusal says "at least
1 character", which is odd but honest; hardcoding twelve in the message would tell Stage the
truth and Dev a lie.

**Answered: keep naming the value in force.** A refusal that quotes a number the caller was
not actually judged against is a refusal that cannot be acted on, and this is the one place
where relaxing the rule becomes visible to a person rather than to a configuration file.
"At least 1 character" reading oddly on Dev is the message doing its job.

**3. Does the seed have to agree with the policy?**

Raised by review: *Problem* calls the seed's bypass a disagreement, and no rule fixed it.

**Answered: no, the seed stays exempt - see *Out of scope*.** It is a value an operator puts
in a Secret and the platform applies once to an account nobody has used yet, not a password
chosen in a form. Recorded as a decision rather than left as an inconsistency somebody
"fixes" later without knowing it was deliberate.
