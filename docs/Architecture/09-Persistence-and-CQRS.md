# Persistence & CQRS at the data layer

Every service that persists state uses **PostgreSQL** through EF Core with an
explicit **read/write split**. The shared machinery lives in BuildingBlocks so
each service only declares its own contexts and entity configurations.

- `BuildingBlocks.Application/Persistence` — the write port `IRepository<TAggregate, TId>`; `BuildingBlocks.Application/Queries` — the `ToPaginatedListAsync` query helper.
- `BuildingBlocks.Infrastructure/Persistence` — the EF Core implementations, registration helpers, and the command-commit pipeline behavior.

## Read/write split

CQRS is expressed at the connection level with two context base classes:

| Base class | Side | Behaviour |
|---|---|---|
| `WriteDbContext` | Command | Change-tracking on; dispatches domain events on `SaveChanges` (through the interceptor `AddWriteDbContext` attaches); committed once per command by the pipeline; owns migrations. |
| `ReadDbContext` | Query | No tracking, no auto-detect-changes; `SaveChanges` throws; never the unit of work. |

A service derives one of each and binds them to **connection names**. The examples
below use a domain service's names (`Customer`). Four services persist: Access, with
`AccessWriteDbContext` / `AccessReadDbContext` over the connection `access` and the schema
`access`; Customer, with `CustomerWriteDbContext` / `CustomerReadDbContext` over the
connection `customer` and the schema `customer`; Notifications, with
`NotificationsWriteDbContext` / `NotificationsReadDbContext` over the connection and schema
`notifications` - its read context, for the email templates, came with spec 026 and owns no
migration; and LeadGenSearch, with `LeadGenSearchWriteDbContext` / `LeadGenSearchReadDbContext`
over the connection and schema `leadgensearch`. The BFFs persist too, through one
`BffDbContext` in the schema `bff` (*The `bff` schema*, below):

```csharp
public sealed class CustomerWriteDbContext(DbContextOptions<CustomerWriteDbContext> options)
    : WriteDbContext(options)
{
    public DbSet<Subscription> Subscriptions => Set<Subscription>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("customer");                       // schema per service
        modelBuilder.ApplyWriteModelConfigurations(typeof(CustomerWriteDbContext).Assembly);
    }
}

public sealed class CustomerReadDbContext(DbContextOptions<CustomerReadDbContext> options)
    : ReadDbContext(options), IReadDb
{
    public IQueryable<SubscriptionReadModel> Subscriptions => Set<SubscriptionReadModel>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("customer");
        modelBuilder.ApplyReadModelConfigurations(typeof(CustomerReadDbContext).Assembly);
    }
}
```

Registration (the service's Infrastructure `AddInfrastructure(IHostApplicationBuilder)`):

```csharp
builder.AddWriteDbContext<CustomerWriteDbContext>("customer");
builder.AddReadDbContext<CustomerReadDbContext>("customer");   // same name today
```

Both names resolve to the same physical database for now. The split is in
configuration, so the read side can be repointed at a **replica** later
(`AddReadDbContext<...>("customer-read")` + a `customer-read` connection string)
without touching application or domain code.

Entity configurations for both sides can live in the same Infrastructure
assembly: each is tagged with a marker — `IWriteModelConfiguration` or
`IReadModelConfiguration` — alongside `IEntityTypeConfiguration<T>`, and each
context's `OnModelCreating` applies only its side's marker. So a write aggregate
mapping and a read projection never bleed into the other context.

```csharp
internal sealed class SubscriptionConfiguration
    : IEntityTypeConfiguration<Subscription>, IWriteModelConfiguration { /* ... */ }

internal sealed class SubscriptionReadModelConfiguration
    : IEntityTypeConfiguration<SubscriptionReadModel>, IReadModelConfiguration { /* ... */ }
```

`AddWriteDbContext` wires: the Npgsql provider, `EnableRetryOnFailure`, the
migrations assembly, snake_case naming, the `DispatchDomainEventsInterceptor`, and
the command-commit pipeline behavior (below). `AddReadDbContext` wires the
provider, retry, snake_case, and forces `NoTracking` — no interceptor, no commit.

## Naming convention

`UseSnakeCaseNamingConvention()` (EFCore.NamingConventions) is applied by both
registration helpers, so `Subscription.OrganizationId` maps to
`subscriptions.organization_id` — no quoted PascalCase identifiers in SQL. Entity
configurations only need to specify what differs from the convention.

## Repositories and the commit boundary

The **write side** loads and mutates aggregates through `IRepository<TAggregate, TId>`
(declared in Application, implemented in Infrastructure over the write context).
Repositories only *stage* changes:

```csharp
internal sealed class SubscriptionRepository(CustomerWriteDbContext context)
    : Repository<CustomerWriteDbContext, Subscription, SubscriptionId>(context), ISubscriptionRepository;
```

There is **no `IUnitOfWork` and handlers never call `SaveChanges`.** Committing is
a cross-cutting concern handled once, in the MediatR pipeline, by
`CommitUnitOfWorkBehavior`:

```csharp
internal sealed class Create(ISubscriptionRepository subscriptions, ICallerContext callerContext)
    : ICommandHandler<CreateSubscriptionCommand, Guid>
{
    public async Task<Guid> Handle(CreateSubscriptionCommand request, CancellationToken ct)
    {
        var organizationId = request.OrganizationId ?? /* the caller's active organization */;
        var subscription = Subscription.Create(organizationId, request.Name);
        await subscriptions.AddAsync(subscription, ct);
        return subscription.Id.Value;  // the pipeline commits after the handler returns
    }
}
```

The behavior is constrained to `IBaseCommand`, so the DI container only applies it
to commands — **queries skip it** and never resolve the write context. Its single
`SaveChangesAsync` is also where domain events dispatch, so "commit the command"
and "publish its events" are one atomic step. A command that changes nothing
results in a no-op save.

> It lives in `BuildingBlocks.Infrastructure` because it is shared plumbing, not
> service code, and it commits through the `WriteDbContext` base (registered by
> `AddWriteDbContext`) — a building block cannot depend on a service-specific type.

What the commit does is `UnitOfWork.CommitAsync` (`BuildingBlocks.Infrastructure/Persistence/`),
which the behavior calls and the bus's `MessageDispatcher` calls too, so a command and a message
commit the same way: one `SaveChangesAsync`, a lost race or a foreign-key violation translated into
`ConcurrencyConflictException`, and the cache keys queued in `CacheInvalidationQueue` removed after a
successful save and discarded after a failed one (spec 022).

A repository that loads an aggregate loads what the aggregate decides from. The base
`GetByIdAsync` is a bare `FindAsync`, which loads no collection; `UserRepository` overrides it
to include every collection the aggregate owns - `Identities`, `Roles`, `Memberships` and
`LastActiveOrganizations` - because each of its rules is decided from the whole set. Loaded
without one, the rule runs over an empty list and is wrong without failing: a role is never
removed, a local identity is added twice, every membership looks like the first.

### Optimistic concurrency

**The rule** (`CLAUDE.md`, spec 028): the last write wins by default. An aggregate carries a
concurrency token only when a rule it enforces is decided from more than its own row - a set it
owns, or a one-time token - and the spec that adds it says so. Every race lost at commit
answers 409 "reload and try again"; a handler checks what it can before it stages, so the usual
case is a 409 that names the problem. Today `User` (`Version`), `Invitation` and
`PasswordReset` (their token hashes) carry a token; `Organization`, `Role` and `EmailTemplate`
are last-write-wins.

A commit that loses a race - a concurrency token no longer matching what was read - surfaces
as EF's `DbUpdateConcurrencyException`. `UnitOfWork.CommitAsync`, which `CommitUnitOfWorkBehavior`
calls, translates it into
`ConcurrencyConflictException` (`BuildingBlocks.Domain/Exceptions/`), which the response
decorator answers **409** "reload and try again"; untranslated it would be an opaque 500.

**A foreign-key violation at commit is the same race** and is translated the same way: a
`DbUpdateException` whose inner `PostgresException` has SQL state 23503 becomes
`ConcurrencyConflictException` too. It is generic, not tied to a constraint: handlers check
the references they know about before they stage, so a referenced row that is gone by commit
time was removed by another writer in between.

**A duplicate key at commit is the same race too** (spec 028): SQL state 23505 becomes
`ConcurrencyConflictException`, answered 409. Two concurrent adds of the same membership,
assignments of the same role, or first password-reset requests for one address reach it, and
the loser reloads and sees the winner's row. Because a handler that forgot its uniqueness check
fails the same way, the translation is also logged at `Warning`, naming the constraint and the
table. Any other database failure - a check or not-null violation, a lost connection - is not
translated and answers 500. A message handler's commit translates the same way; the bus retries
it as it retries any failure.

`User` is the aggregate that has a token: `Version`, bumped by every change to its
memberships, its role assignments and its remembered organization, mapped with
`IsConcurrencyToken()` on `users.version`. It guards the rules decided from the whole set:
one membership per application, never removing the last one, and the roles that sit on a
membership - an assignment racing a Move or a Remove fails on it, or on the foreign key from
`user_roles` to `user_memberships`, and answers 409 either way. It is explicit rather than
PostgreSQL's `xmin` because these changes write only `user_memberships` or `user_roles`:
`xmin` would not move, and two such changes from the same read would both commit - which is
how a user could be left with no membership at all. A rename (`users.first_name`, and the
nullable `users.last_name`) does not move it: two renames at once are last-write-wins, and a
rename racing a membership change writes other columns.

The **read side** does not use repositories. A query handler depends on a
per-service read port `IReadDb` (declared in Application), which exposes read models
as `IQueryable<T>`; the read `DbContext` in Infrastructure implements it. The handler
composes the query — ordering, projection to a read DTO, and paging via the shared
`ToPaginatedListAsync` extension (`BuildingBlocks.Application`) — and EF translates
it to SQL:

```csharp
internal sealed class Get(IReadDb db) : IPaginatedQueryHandler<GetUsersQuery, UserDto>
{
    public Task<PaginatedList<UserDto>> Handle(GetUsersQuery request, CancellationToken ct) =>
        db.Users
            .OrderBy(user => user.Name)
            .Select(user => new UserDto(user.Id, user.Name))
            .ToPaginatedListAsync(request.Skip, request.Take, ct);
}
```

`ToPaginatedListAsync` runs count + page as two queries; it uses EF's async
materialization when the source has an async provider and falls back to synchronous
evaluation otherwise (so it is unit-testable over an in-memory `IQueryable`). There
is no list/search/paging surface on `IRepository` by design — reads compose the
read context directly.

The read path therefore uses EF Core inside the Application layer (`IReadDb` and
`IQueryable`), whereas the **write** path keeps EF behind `IRepository` and the
commit behavior. This is the deliberate asymmetry of CQRS: commands go through the
rich domain model and its repositories; queries project read models straight to DTOs.

## Migrations

Only the write context owns migrations (its registration sets the migrations
assembly to its own assembly). A design-time factory lets the EF tools build it
without the host:

```csharp
public sealed class AccessWriteDbContextFactory
    : DesignTimeDbContextFactoryBase<AccessWriteDbContext>
{
    protected override string ConnectionName => "access";
    protected override AccessWriteDbContext Create(DbContextOptions<AccessWriteDbContext> options) => new(options);
}
```

```text
dotnet ef migrations add <Name> \
  --project src/Access/Kmg.Lumini.Access.Infrastructure \
  --startup-project src/Access/Kmg.Lumini.Access.Api \
  --context AccessWriteDbContext \
  --output-dir Database/Migrations
```

`--context` is needed because the Infrastructure project holds two contexts, and
`--output-dir` keeps new migrations beside the existing ones (the BFF's `BffDbContext`
keeps them in `Migrations`). `dotnet ef` is the `dotnet-ef` local tool pinned in
`.config/dotnet-tools.json`: run `dotnet tool restore` once. Its version moves with the
`Microsoft.EntityFrameworkCore.Design` package version.

The factory reads `ConnectionStrings__access` from the environment when set and
otherwise uses a local fallback (scaffolding a migration does not open a
connection). The AppHost supplies the live connection at run time
([06-Orchestration.md](06-Orchestration.md)).

### A reference into another service's schema

A schema belongs to one service, and no table points a foreign key into another service's
schema. Customer's `subscriptions.organization_id` names an Access organization: it is a
`uuid` with an index and nothing else. Whether it exists is checked once, when the
subscription is created, by the permission gate - an organization that does not exist has no
ancestry, which no scope reaches. Nothing re-checks it afterwards; what happens when the
organization is deleted is in
[11-Authentication-and-Authorization.md](11-Authentication-and-Authorization.md).

## Domain events

`AddWriteDbContext` attaches the `DispatchDomainEventsInterceptor` to the write context: aggregates record
events (`AggregateRoot<TId>.RaiseDomainEvent`), and they are published in the same
`SaveChanges` unit of work. The read context never dispatches events.

Application handlers react by implementing
`INotificationHandler<DomainEventNotification<TEvent>>` — MediatR discovers them
via `AddApplication`'s assembly scan, so no extra wiring is needed. For example,
`LogUserRegistered` handles `DomainEventNotification<UserRegisteredDomainEvent>`.
Because events fire inside the command's `SaveChanges`, handlers run in that same
scope; keep them idempotent, since the same event can be redelivered.

## Integration messages: the outbox and the inbox

A domain event stays inside its service. A fact another service needs travels as an
**integration message** over the message bus (RabbitMQ, the `messaging` resource - see
`06-Orchestration.md`), written so that it leaves only after the change that produced it commits,
and is never lost (spec 022).

- **Contracts.** A message is a record implementing `IIntegrationMessage`
  (`BuildingBlocks.Sdk/Messaging/`), declared in the publishing service's `*.Sdk` - today
  `Access.Sdk/Messages/OrganizationDeletedMessage`, `UserInvitedMessage` and
  `PasswordResetRequestedMessage`. Its record name is its name and its routing
  key, so it is never renamed once published and changes only by adding optional fields.
- **Publishing.** The Application layer calls `IMessagePublisher.Publish`
  (`BuildingBlocks.Application/Messaging/`) from a domain-event handler. That runs inside
  `SaveChanges`, and the publisher only adds a row to the service's **`outbox_messages`** table
  (its own schema), so the row commits with the change, or not at all.
- **The relay.** `OutboxRelay`, run by `OutboxRelayService` every `Messaging:Outbox:PollingInterval`,
  claims pending rows oldest first with `FOR UPDATE SKIP LOCKED` (replicas never send one row twice
  from the outbox), sends each to the topic exchange, and marks it sent only after the broker's
  publisher confirm. A failed send leaves the row pending with `attempts` and `last_error` updated,
  ends the pass so later rows do not overtake it, and is retried `Messaging:Outbox:RetryDelay`
  later, **without limit**. A pass is one execution of the write context's retrying strategy. Sent
  rows older than `Messaging:Retention` are deleted. Delivery is **at least once**.
- **Consuming.** A consuming service has one quorum queue named after itself (`customer`), bound
  to the names of the messages its `IMessageHandler<TMessage>`s handle (registered by
  `AddMessageHandlersFromAssembly`). `MessageDispatcher` handles each message in a DI scope of its
  own, skips a handler already recorded for the message in the service's **`inbox_messages`**
  (keyed by message id and handler), runs the others, records them, and commits once through
  `UnitOfWork.CommitAsync`. A handler that throws commits nothing. Handled rows older than
  `Messaging:Retention` are deleted by `InboxCleanup` every `Messaging:Cleanup:Interval`.
- **No gate.** The dispatcher is not MediatR's request pipeline, so `AuthorizationBehavior` never
  sees a message: it has no caller, and what it reports was authorized by the publishing service
  (`11-Authentication-and-Authorization.md`).
- **Retries.** A failed message is rejected on `<queue>`, which dead-letters it to `<queue>.retry`;
  that queue's TTL (`Messaging:Retry:Delay`) returns it to `<queue>`. The retries are counted from
  the broker-maintained `x-death` entry for `<queue>` with reason `rejected`; at
  `Messaging:Retry:Attempts` the message is moved to `<queue>.dead`, where it waits for a person.
  Nothing alerts on that queue yet.
- **Without a broker.** `MessagingHost` connects in the background and reconnects
  `Messaging:Reconnect:Delay` after a failure (RabbitMQ.Client's automatic recovery is off). A
  service starts and serves while the broker is away; the outbox only grows.
- **Not mandatory.** A message no queue is bound to is dropped by the broker, so a message
  nobody consumes never blocks the outbox. A consumer's queue is durable: once declared, it
  receives every message from then on, its service running or not.

Every number and name the bus runs by is an option in the `Messaging` section (`MessagingOptions`)
with a default: `Exchange` (`lumini`), `Retention` (7 days), `Reconnect:Delay` (5 s),
`Retry:Attempts` (5), `Retry:Delay` (30 s), `Outbox:RetryDelay` (30 s),
`Outbox:PollingInterval` (1 s), `Outbox:BatchSize` (100), `Cleanup:Interval` (1 h).

A service maps the tables explicitly - `modelBuilder.ApplyOutbox()` in `AccessWriteDbContext`,
`modelBuilder.ApplyInbox()` in `CustomerWriteDbContext` - because `ApplyWriteModelConfigurations`
scans only the service's own assembly, and composes the bus in its Infrastructure layer with
`AddMessagingPublisher()` or `AddMessagingConsumer("<queue>")`; either needs
`ConnectionStrings:messaging`.

## Email deliveries

An email cannot be rolled back, so it is never sent from inside a commit. The Notifications
service records it first and sends it later (spec 023):

- **A record first.** A message handler adds an `EmailDelivery` (one recipient, a subject, a
  plain-text body and an optional HTML one) through `IEmailDeliveryRepository`; it commits with the
  handler's inbox row through the bus's one commit. Whatever SMTP does afterwards, the bus has done
  its job. Today's handlers are `SendInvitationEmail` (spec 024) and `SendPasswordResetEmail`
  (spec 025); both build their links from `Frontend:BaseUrl` (`FrontendOptions`) and render the
  subject and bodies from their kind's email template (see *Email templates*). A handler checks
  `EmailDelivery.IsValidRecipient` first and drops an address that can never be sent to, rather
  than throwing and sending the message round the bus's retries into the dead-letter queue.
- **A relay sends it.** `EmailDeliveryRelay`, run by `EmailDeliveryRelayService` every
  `Email:Delivery:PollingInterval`, works one delivery at a time: `EfEmailDeliveryStore` begins a
  transaction and claims the `Pending` delivery due longest ago with `FOR UPDATE SKIP LOCKED`, the
  relay sends it through `IEmailSender` and records the outcome, and the store saves and commits
  before the next is claimed. The lock is held for the whole send, so replicas never send one
  delivery twice. `UnitOfWork.CommitAsync` is not used here: it saves but opens no transaction, and
  a `FOR UPDATE` outside one releases its lock at once. A pass is one execution of the write
  context's retrying strategy. Delivery is **at least once**.
- **Failures.** `IEmailSender` returns `Sent`, a transient failure or a permanent one; the SMTP
  sender maps a 5xx reply to permanent and a 4xx, a refused connection or a timeout to transient.
  A transient failure is retried after a delay that doubles from `Email:Delivery:InitialRetryDelay`
  until `Email:Delivery:MaxAttempts`, then the delivery is `Failed`; a permanent one is `Failed` at
  once. A refusal does not stop the pass; a server that cannot be reached ends it.
- **The content does not outlive the delivery.** The subject and bodies are cleared in the commit
  that makes a delivery `Sent` or `Failed`, and are never logged. The record that remains is deleted
  after `Email:Retention:Sent` (7 days) or `Email:Retention:Failed` (30 days). Nothing alerts on a
  failed delivery yet.

The options, each with a default: `Smtp` - `Host`, `Port` (25), `Security` (`StartTls`; `None` and
`SslOnConnect` too), `Username`, `Password`, `Timeout` (30 s); `Email` - `From` (required, no
default), `Retention:Sent`, `Retention:Failed`, `Delivery:PollingInterval` (5 s),
`Delivery:BatchSize` (50), `Delivery:MaxAttempts` (6), `Delivery:InitialRetryDelay` (1 min).

## Email templates

What an email says is a template an administrator can change, per organization (specs 026,
027). `EmailTemplate` (`Notifications.Domain/Templates/`) is an aggregate keyed by
`EmailTemplateId` (a `Guid`), holding the `OrganizationId` it overrides for and its kind,
`TemplateKind` (`Invitation`, `PasswordReset`), a Domain enum that the Application maps to the
Sdk's `EmailTemplateKind`, pinned by a mirror test. Its write side is `IEmailTemplateRepository`
(by organization and kind, by kind over a path, by organization).

- **A stored row only for an override.** The table `notifications.email_templates` holds `id`
  (uuid, PK), `organization_id` (uuid), `kind` (int), `subject`, `text_body` and `html_body`
  (null), unique on (`organization_id`, `kind`): an organization overrides a kind at most once.
  `organization_id` is held by value, with no foreign key. Nothing is seeded: each kind's
  built-in text lives in code, `EmailTemplateDefaults.For(kind)`, an `EmailTemplate.BuiltIn`
  with no organization (`IsBuiltIn`), never persisted; `Create` refuses an empty organization.
- **The nearest override wins.** `EmailTemplateResolution` (Domain, pure) answers, for a kind
  and a path of organizations nearest first, the override whose organization comes first on the
  path, or the default. A missing or empty path is read as the Platform root alone
  (`PathOf`); the Domain carries the root's id as the literal `PlatformRootId`, pinned to the
  Sdk's `PlatformRoot.OrganizationId` by `PlatformRootLiteral_EqualsPlatformRoot`. One function
  serves the emails and the pages, so a page shows what an email would be sent with.
- **Which path.** An email uses the recipient's: the `OrganizationAncestry` on
  `UserInvitedMessage` or `PasswordResetRequestedMessage`, which Access computes when it
  publishes (see
  [11-Authentication-and-Authorization.md](11-Authentication-and-Authorization.md), *Email
  templates*). A message without one - published before spec 027, or for an organization gone
  by then - stands at the root. The queries (`GetAll`, `Get`) use the caller's active
  organization's path from `IOrganizationAncestry` (`TemplateScope`), read the overrides on it
  through `IReadDb`, and report the source: `Overridden` (the active organization's own),
  `Inherited` (an ancestor's, named by `SourceOrganizationId`) or `Default`. `Update` stores or
  changes the active organization's override and never an ancestor's; `RemoveOverride` deletes
  it, which reveals the next one up, and does nothing where there is none.
- **Placeholders**, written `{{Name}}`, case-sensitive, no spaces inside: `{{FirstName}}`,
  `{{Email}}` (the recipient's address), `{{Link}}` and `{{ExpiresAt}}` (in UTC,
  `d MMMM yyyy, HH:mm 'UTC'`, invariant culture). Substitution is plain replacement in one pass,
  in-house: no conditions, loops, filters or expressions, no escaping and no template library.
  In the HTML body every value is HTML-encoded; in the subject and the text body values go in as
  they are. The template's own HTML is sent as the administrator wrote it, unsanitized.
- **A template that could send a broken email cannot be saved.** `EmailTemplate.Create` and
  `Update` throw `ArgumentException`, answered 400, and nothing is stored, when:
  - the subject is empty, holds a line break, or is longer than `SubjectMaxLength` (200) after
    trimming; it is stored trimmed;
  - the subject holds `{{Link}}` or `{{Email}}`, or `{{FirstName}}` or `{{ExpiresAt}}` more than
    once - which keeps every rendered subject under the delivery's 1000-character column;
  - the text body is empty, or either body is longer than `BodyMaxLength` (20,000);
  - any part holds an unknown placeholder, or a `{{` or `}}` without its pair;
  - the text body, or an HTML body that is present, lacks `{{Link}}`.
  An empty or whitespace HTML body is stored as none. So rendering never fails.
- **Rendered when the email is recorded.** The handler lists the overrides of its kind on the
  recipient's path, resolves, and renders into the `EmailDelivery` (`TemplatedEmail`). An edit
  applies to every email recorded after it commits; a delivery already recorded keeps its text.
- **An organization's overrides go with it.** `RemoveEmailTemplatesOfDeletedOrganization`
  handles `OrganizationDeletedMessage` and removes that organization's overrides only; Access
  refuses to delete an organization with descendants, so no child's override is left behind.
- **The last write wins.** `EmailTemplate` has no concurrency token; a save from a stale page
  replaces another administrator's change. Two first saves of one kind at one organization race
  on the unique key, and the loser is answered 409 (*Optimistic concurrency*, spec 028).
- **The migration** `ScopeEmailTemplatesToOrganizations` gave every existing row an id and the
  Platform root as its organization, so every email read as before. Its `Down` is lossy: the old
  shape holds one row per kind, so it deletes every override below the root.
- Who may read and change them is in
  [11-Authentication-and-Authorization.md](11-Authentication-and-Authorization.md), *Email
  templates*.

## LeadGen searches

The LeadGenSearch service (spec LG-005) keeps the history of searches in the schema `leadgensearch`
(migrations `Initial` and, from spec LG-008, `Leads`, applied by `MigrateDatabaseAsync`):

- **`searches`** - the `Search` aggregate: `id`, `organization_id` (held by value, no foreign key),
  `query`, `location` (each at most 200 characters), `status`, `incomplete_reason`,
  `result_count`, `provider_request_count`, `started_at`, `finished_at`. A search is written once
  and never changed. Index `(organization_id, started_at DESC, id)` serves the list.
- **`search_results`** - one row per found place, key `(search_id, rank)`, columns `source` and
  `source_place_id`, cascade-deleted with its search. **Only the provider's place id is stored**:
  never the name, address, phone, website or rating (`LG-DEC-09`; Google's terms limit storing
  Places content other than the place id). A search is shown from the live response of its run;
  opening it later returns each result's `SourcePlaceId`, `Rank` and a Google Maps link built in
  the handler.
- **A malformed provider page (spec LG-021)** uses the existing incomplete-run lifecycle: the
  adapter rejects a success that is not a JSON object of the expected shape as a source failure,
  returning none of it, and `RunSearch` stops the search with `SourceUnavailable` - `Partial` with
  the results of the pages before it, `Failed` with none. The request's reservations stay counted,
  and nothing of the rejected answer is parsed into storage or kept.
- **Provider response bounds (spec LG-022).** One page's answer is read within the deployment
  setting `Places:MaxResponseBytes` (default 1 MiB, a positive whole number; an invalid value
  stops startup without its value in the message), counted on the content stream after any
  decompression: a declared length over it is refused unread, otherwise at most the budget plus
  one byte is read and that byte refuses the page. One deadline of `Places:RequestTimeout`, on the
  registered `TimeProvider` and linked to the run's token, covers the page's headers and body. An
  oversize answer or the page's own deadline is a source failure like a malformed page above -
  `Partial` or `Failed` with `SourceUnavailable`, no retry, the reservation kept; the run's total
  deadline passing during a body read is still `Timeout`. The answer's body is never stored or logged.
- **Operational bounds at startup (spec LG-024).** `SearchOptions.Read` and `PlacesOptions.Read`,
  called while the layers are composed, refuse `Search:MaxResults` or `Search:MaxSourceRequests`
  of zero or less, a `Search:Timeout` not above zero or over 4294967294 ms (the timer's bound,
  compared as `TimeSpan`, so infinite fails) and a `Places:RequestTimeout` not above zero or over
  Int32.MaxValue ms (`HttpClient.Timeout`'s bound); the page deadline may exceed the run's, which
  then ends the page first. An unconvertible value of these or of the allowances is refused the
  same way: an `InvalidOperationException` naming the key, never its value or the binder's error,
  so the service does not start and no quota is reserved. `DailySearchesPerOrganization` and
  `MonthlySourceRequests` keep any `int`: zero or less means the allowance is disabled, not invalid.
  A missing API key still only warns.
- **Pagination progress (spec LG-023).** `RunSearch` remembers, for this run only, every
  continuation token it sent, compared ordinally as the source wrote it (never trimmed or
  case-folded). A page whose next token was already sent - the token just sent or any earlier
  one - keeps its unique results and stops the search with `SourceUnavailable` (`Partial` or
  `Failed`) before the repeated request is reserved or sent; the reservations made stay counted.
  `MaxResults` and `MaxSourceRequests` are the planned volume: a page that reaches either completes
  the search even when it names a next page, already sent or not, and that takes precedence over
  the cycle. An empty or duplicate-only page with a fresh token continues within those caps; an
  empty page without one completes with zero results. Tokens are never logged or stored.
- **`inbox_messages`** - the bus's inbox for the queue `leadgensearch`. The one consumer,
  `RemoveSearchesOfDeletedOrganization` (`OrganizationDeletedMessage`), deletes the organization's
  leads first and then its searches, in the inbox commit (a lead references its source search, so
  the order matters). Another organization's leads and the shared identities survive. The usage
  rows below stay: they hold no content.

**Social discovery (spec LG-014) stores nothing.** The command's commit writes no row, adds no migration and no `BusinessSocialProfile`; the fetched HTML, the submitted URL and the candidates live only in the request and the response, with no cache, outbox, job or log of content. A cancelled or failed inspection leaves the search, leads and triage unchanged.

**Usage counters.** `organization_daily_usage` `(organization_id, day)` counts searches per UTC
day; `source_monthly_usage` `(source, month)` counts provider requests per source month (the first
day of the month in `America/Los_Angeles`, the zone Google's free usage resets in). Both are
mapped only so the migration creates them and are never tracked. `EfSearchQuota` (port
`ISearchQuota`) reserves one unit per call with one atomic statement run at once on the write
context's connection, outside the command's commit:

```sql
INSERT ... VALUES (key, period, 1)
ON CONFLICT (key, period) DO UPDATE SET n = existing.n + 1 WHERE existing.n < @limit
RETURNING n
```

No row returned means refused. A limit of 0 or less refuses without running SQL. The statement
bypasses the context's retrying execution strategy, because a retry after a lost answer could
count a reservation twice. A reservation counts once made, whatever happens to the search.

**UI history (spec LG-007).** The Search pages add no persistence, migration or endpoint. History and detail read the stored `searches` and `search_results` rows through `GetSearchesQuery` and `GetSearchByIdQuery`; a stored result is shown as its rank and Maps link, and nothing is re-fetched from the provider. The run's live response exists only in the browser's memory (see [05-BFF-Topology.md](05-BFF-Topology.md), *LeadGen Search pages*). The list's filters are under *Search history filters* below.

**Result views (spec LG-012).** Local filtering and sorting of the live response is a view only: stored `search_results` stay reference-only and immutable, `ResultCount` is unchanged, and a projection never authorizes or alters a save (see *LeadGen result filters and sorting* in [05-BFF-Topology.md](05-BFF-Topology.md)).

**Business details (spec LG-013).** Inline business details add no persistence: provider content exists only in the live response in browser memory, stored history stays reference-only and is never re-fetched to fill them (see *LeadGen business result details* in [05-BFF-Topology.md](05-BFF-Topology.md)).

### Leads and business identities (spec LG-008)

- **`business_identities`** - the `BusinessIdentity` aggregate: internal `id` (`BusinessId`),
  `source`, `source_place_id`, nothing else. Unique `(source, source_place_id)`, compared exactly.
  It is one shared, content-free reference, not a tenant's business record, and no SDK exposes a
  global lookup of it.
- **`leads`** - the `Lead` aggregate: `id`, `organization_id` (by value, no foreign key),
  `business_id`, `source_search_id`, `status`, `note`, `created_at`, `updated_at`. Unique
  `(organization_id, business_id)` gives one lead per organization and business; index
  `(organization_id, created_at DESC, id)` serves the list. Foreign keys to `business_identities`
  and `searches` are restricted on delete. No concurrency token: triage is decided from its own
  row, last write wins; a unique-index loser is the commit-time 409.
- **Triage** is `Status` plus one plain-text `Note` of at most 4,000 characters, trimmed, with a
  whitespace-only note stored as null. Any status may follow any other. An update that changes
  neither normalized value leaves `UpdatedAt` and raises no event; a real change sets `UpdatedAt`
  from the injected clock. Organization, business, source search and `CreatedAt` never change.
  `Lead` raises content-free `LeadCreated`, `LeadTriageChanged` and `LeadDeleted` domain events
  (ids, organization, time; no note); no integration message is published.
- **One commit.** `SaveLead` finds or stages the identity, then returns the organization's
  existing lead as `AlreadySaved` (staging nothing, changing nothing) or stages a new one. The
  repositories (`IBusinessIdentityRepository`, `ILeadRepository`) never save; the command's
  commit stores identity and lead together, and a lost race is not caught or replayed.
- **Delete is permanent**: the lead and its note go, the search and the identity stay, and a
  later save creates a new lead with default triage.
- **Migration.** `Leads` creates the two tables and does not backfill leads from existing
  searches. Its `Down` drops leads before identities and loses their data, so a rollback after
  users have saved leads needs an explicit decision to preserve them. Access's
  `AddLeadEntityType` seeds the Lead grants (see [10-Roles-and-Access.md](10-Roles-and-Access.md)).

#### Lead list reference filter (spec LG-031)

`GetLeads` (`Leads/GetAll.cs`) validates the optional `SourcePlaceId` once, first: trimmed, blank is absent, and one over 256 characters throws `ArgumentException` (400) before the caller context or any queryable is touched (`MaxReferenceLength`). The equality predicate on the `business_identities` join projection is applied after the active-organization filter and the status filter and before ordering and paging, so `TotalCount` and the page count only matching leads of the active organization and nothing is materialized to filter. PostgreSQL text equality keeps case. No index, migration or stored field was added; omitted input keeps the earlier results and the `created_at DESC, id` order. Nothing about another organization's leads is exposed, whether or not the reference exists there.

#### Lead list sort order (spec LG-032)

`GetLeads` checks `Enum.IsDefined(SortOrder)` first, before the caller context or any queryable is touched, and throws `ArgumentException` (400) for an undefined value. One of three `OrderBy` branches is applied to the whole filtered, organization-scoped queryable before the count and the `Skip`/`Take` cut, never to a fetched page: `CreatedNewest` is `CreatedAt` descending, `CreatedOldest` is `CreatedAt` ascending, `UpdatedNewest` is `UpdatedAt` descending, each followed by `ThenBy(Id)`. `UpdatedAt` keeps `Lead.UpdateTriage` semantics, so a normalized no-op update does not move a row. Paging is offset over current data, not a snapshot: an update between two requests can move a row across pages, and the order is not an audit history. No index, migration or stored field was added; the default keeps the earlier `created_at DESC, id` order.


### Allowance snapshot (spec LG-016)

`ISearchAllowanceReader` (`EfSearchAllowanceReader`, registered beside `ISearchQuota`) reads the two counters without reserving: two sequential parameterized SELECTs on the write context's primary connection, opened and closed in `try/finally`, no transaction and no SaveChanges; a missing row reads 0. The handler captures the clock once and derives the UTC day, the source month in the source zone and both resets from that instant; a lowered or non-positive limit clamps remaining to 0 and keeps the reserved count. Tests use scripted command fakes (`Infrastructure.UnitTests/TestDoubles/ScriptedDbConnection`); a real PostgreSQL check of the table compatibility was not run in the spec.

### Search history filters (spec LG-018)

`Application/Searches/GetAll.cs` builds `GetSearchesQuery` as one `IQueryable` over `IReadDb.Searches`; nothing is materialized before paging and no migration or index was added.

- **Order of composition.** The active-organization predicate comes first, then the optional status (`SearchContract.ToDomain`, explicit mapping) and the optional text predicate; then `OrderByDescending(StartedAt).ThenBy(Id)`; then `ToPaginatedListAsync`, so `TotalCount` counts the same filtered set the page is cut from. Status and text combine with AND.
- **Text match.** The trimmed term is lowered once in the handler; the predicate is `Query.ToLower().Contains(lowered) || Location.ToLower().Contains(lowered)`, the same shape as Access's `Users/SearchReachableOrganizations.cs`. Npgsql translates it to `lower(...) LIKE` with the term as a parameter it escapes itself, so `%`, `_` and `\` match literally; the handler does not pre-escape and uses no Npgsql-specific API, so it also evaluates over an in-memory queryable in unit tests. Case folding is the database's `lower()`; no accent or transliteration folding.
- **Not yet verified (LG-018):** the spec's relational verification against a disposable PostgreSQL (literal `%`, `_` and `\`, mixed case, Unicode, combined predicates, filtered counts, representative row counts and query plans) was NOT run; only in-memory unit tests cover the predicates.

### Provider failure diagnostics (spec LG-025)

A source failure has two faces. The **public** one is unchanged and coarse: `RunSearch` catches `BusinessSourceUnavailableException` and stores `SourceUnavailable` (`Partial` or `Failed`, earlier pages and counted reservations kept); nothing finer is stored, serialized or exposed through the SDK or API. The **internal** one is transient: the exception's `BusinessSourceFailureKind` (`MissingConfiguration`, `HttpStatus`, `Transport`, `RequestTimeout`, `InvalidResponse`, `ResponseTooLarge`) and, for `HttpStatus` only, the numeric `StatusCode` (100..599); it lives only on the exception and in the log.

- **Safe exception.** `GooglePlacesTextSearch` throws only the classified constructor: a fixed message per kind, the status never in it, and no inner exception - the caught `HttpRequestException`, `OperationCanceledException` or `JsonException` is dropped, because its message can name the URL, quote the body or carry the provider's words. A status outside 100..599 is classified `InvalidResponse`. The legacy `(message, innerException)` constructor stays for source compatibility and leaves both properties null; it makes no safety claim.
- **One event.** Each failed call logs exactly one `ProviderRequestFailed` (EventId 2101) with the values `Source` = `google-places`, `FailureKind` and, for a status, `StatusCode`; no exception is attached and the adapter opens no scope. A status keeps the earlier severity - Warning for 429 or 5xx, Error for any other, 3xx included; every other kind is a Warning. A missing key logs the event and sends no request.
- **Not a failure.** The caller's cancellation propagates unwrapped and logs nothing; the adapter's own deadline, or `HttpClient`'s, is `RequestTimeout`. Any other exception - a programming error - propagates as itself, unlogged by the adapter.
- **Never logged** by this event: the key, the query, the location, the body, the URL, the page token, provider fields, an authorization token or an organization id. Framework telemetry is outside this guarantee (spec LG-020 checks it).

## Cache

`CLAUDE.md` requires a cache to be reached through a service interface rather than
directly, so its backing store can change without touching Domain or Application.

`ICacheService` lives in `BuildingBlocks.Application/Caching/`:

- `GetAsync<T>` reads a typed value - declared on its base, `ICacheReader`;
- `SetAsync<T>` writes one, with a lifetime, where `null` means until removed;
- `RemoveAsync` removes one.

**Reading is a port of its own.** A class that may read entries but must not write them takes
`ICacheReader`, which `AddRedisCache` resolves as the same singleton `ICacheService`. That is
how the shared authorization gate is kept from writing the entries only their owner writes
(*The cached caller* in [11-Authentication-and-Authorization.md](11-Authentication-and-Authorization.md)).

Each maps to one command (`GET`; `SET`, `SETEX` or `PSETEX`; `DEL`). It has no prefix, tag or scan
operation, because those are what would tie it to one store. Ask for a nullable type (`int?`,
`Guid?`) to tell a missing entry from a stored zero.

**One store, shared by every service** (spec 030). The backing store is a Valkey 9.0 server -
the AppHost resource `cache` locally, the `cache` Deployment in k3s - reached with
`StackExchange.Redis`. `RedisCacheService` (`BuildingBlocks.Infrastructure/Caching/`):

- writes immediately, not through a unit of work, so a throttle counter is recorded even when
  its command is refused;
- passes a lifetime to the server at millisecond precision; a lifetime of zero or less deletes
  the key, since expired equals absent;
- serializes through `CacheValueSerializer`, as JSON strings, keys verbatim.

The serializer is strict on reading. A payload of another shape - written by an older version
of the type - reads as a miss, logged at `Warning`, which the caller rebuilds, never as a
quietly wrong value.

**Registration.** A service calls `AddRedisCache("cache")`: one lazily connected singleton
`IConnectionMultiplexer` from `ConnectionStrings:cache`, and `RedisCacheService` as a singleton
`ICacheService` and `ICacheReader`. `AddRedisCacheReader("cache")` registers the reader only. The
options keep the client inside a restricted ACL user: `AbortOnConnectFail = false`, no
configuration channel, no tie-breaker, and `SUBSCRIBE`, `CONFIG`, `CLUSTER` and `SENTINEL`
disabled; the timeouts are the client's 5 s defaults, stated. Nothing migrates the store. In
k3s every service connects as its own ACL user (`access` reads and writes every key; `customer`
and `notifications` read `authz-*`; `quant` reads its application context); locally every
service uses the resource's default user. See
[`../Selfhosted/01-K3s-Deployment.md`](../Selfhosted/01-K3s-Deployment.md), *Valkey cache in-cluster*.

**A failed read fails the request.** A store error - connection, timeout, a refused command -
propagates from every member and is never read as a miss, because a throttle read as a miss
would fail open. The cache is a dependency of its own: while it is down every read waits for
the client timeout and fails. A failed removal never fails a request (below).

**The old Postgres schema.** The `cache` schema of the former Postgres cache stays in the
database, inert, so pods still on an older image keep working during the rollout; a later
Tier 0 Access migration drops it (spec 030, R7).

**Invalidation runs after the commit.** A domain-event handler queues the keys a change makes
stale with `ICacheInvalidation.Remove`, or the new value of a key no reader refills with
`ICacheInvalidation.Replace<T>(key, value, lifetime)` (spec Q-058). It does this while the unit
of work saves, which is before the transaction commits. `CacheInvalidationQueue` keeps one
`PendingCacheOperation` per key - the last queued wins, keys keep their first-queued order - and
`CommitUnitOfWorkBehavior` then:

- applies the queued operations only after `SaveChangesAsync` has succeeded, and discards them
  when it throws;
- applies them with `CancellationToken.None`, so a caller who disconnects after the commit
  cannot cancel them;
- logs a key whose operation fails at `Error` and goes on with the others. The change is already
  stored, and an error would invite a retry of a command that succeeded.

The queue is scoped, so one request never flushes another's. Only `CommitUnitOfWorkBehavior`
flushes it: a `SaveChangesAsync` outside a command, such as `SeedAdministratorAsync`, queues
into nothing.

**A write model requires the cache.** `AddWriteDbContext` registers the queue and a startup
check: a service that registers a write model without `AddRedisCache` fails to start, with a
message naming it. Otherwise it would fail on every command. `ValidateOnBuild` alone does not
catch it, because it skips open-generic registrations.

Its consumers are the **sign-in throttle**, **authorization** and the **application context**.
Authorization keeps a user's context and organization ancestries here, and Access keeps every
application's context here for its frontend (see
[11-Authentication-and-Authorization.md](11-Authentication-and-Authorization.md),
*The cached caller* and *The application context*).

The throttle replaced the BFF's session as the planned first consumer. A
session is not cache-shaped: it is revoked by person, which is a query over rows rather than
a keyed lookup, and an entry that quietly disappeared early would sign somebody out
mid-task. Sessions therefore live behind `ISessionStore` (see below), and what goes in the
cache is the counter of failed sign-in attempts per address - small, expendable, and correct
to lose.

Keys are built with `CacheKey.For`, which digests its parts: the key's length stops depending
on the input, an email address does not sit in a shared store as a readable key, and the
result is stable across processes. That last point is the reason it hashes rather than using
`string.GetHashCode`, which is randomized per process and would produce keys that look right
and silently stop matching after a restart. `CacheKey.For` folds case, which is right for an
email address. `CacheKey.ForExact` digests the parts as given, for identifiers compared
ordinally - an identity provider's subject is one - where folding would merge two identities.

## The `bff` schema

The BFF layer owns a second schema in the same database, through
`Kmg.Lumini.BuildingBlocks.Bff.Infrastructure`: `sessions`, and the Data Protection keys ASP.NET
Core keeps for whatever asks it for a protector. A session row is found by `token_hash`, the
SHA-256 of the token the browser holds, under a unique index; the token itself is never
stored. `active_organization_id` is where the session stands - nullable, and with no foreign
key, because this schema references nothing in `access`; a session pointing at an
organization deleted since falls back to the caller's membership on its next request.

It is **shared by every application's BFF**, with `application_id` telling the rows apart,
rather than one schema per BFF. That is a deliberate exception to schema-per-service: a store
per application would put session revocation back across a process boundary, and "end this
person's sessions everywhere" would mean calling every other BFF. Its owner is the BFF layer
as a whole - the migrations live with `BuildingBlocks.Bff.Infrastructure` (moved there from the Platform BFF in spec LG-006, schema and migration history unchanged, no replacement initial migration) and no domain service touches it. The Platform and LeadGen BFFs both use it. Not yet verified: applying the migrations to a disposable database and continuing a Platform session across the move - a pending pre-pilot check.

The context there is not a `WriteDbContext`: nothing in it is an aggregate, there are no
domain events to dispatch and there is no command pipeline to commit once per request. It
writes immediately, and an expired session is answered as absent and deleted on the way past,
so nothing has to own a sweeper.

Nothing of the session depends on the Data Protection keys: a read of this schema yields
hashes, not tokens. The keys are stored with `PersistKeysToDbContext` so what one replica
protects another can read, across deployments. They are **not encrypted at rest** unless a
deployment configures `ProtectKeysWith*`.

## Testing

Per [08-Testing-Strategy.md](08-Testing-Strategy.md), `*.Infrastructure` carries a
unit-test project only for logic that needs no I/O: `Kmg.Lumini.Access.Infrastructure.UnitTests`
covers schema naming and DI composition, `Kmg.Lumini.Customer.Infrastructure.UnitTests` the same
for Customer, and `Kmg.Lumini.BuildingBlocks.Infrastructure.UnitTests`
covers what the cache serializes, how `RedisCacheService` maps each member to the client (over a
substitute multiplexer), the cache's registration and options, and when
`CommitUnitOfWorkBehavior` removes queued keys. The cache server and its ACL are checked by hand
on dev (spec 030). The I/O itself — the commit behaviour, the
repositories and the contexts — is left to the integration tier when it lands, and the
Application-side addition here (`IRepository`) is a pure interface with no behaviour.
