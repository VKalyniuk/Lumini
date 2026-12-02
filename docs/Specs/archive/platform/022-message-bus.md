# 022 - A message bus, with an outbox

- **Status:** Implemented
- **Tier:** 2
- **Services:** BuildingBlocks (Sdk, Application, Infrastructure), Access, Customer, Host, deploy
- **Architecture docs:** docs/Architecture/09-Persistence-and-CQRS.md,
  docs/Architecture/11-Authentication-and-Authorization.md, docs/Architecture/06-Orchestration.md,
  docs/Architecture/07-CICD-Pipelines.md, docs/Selfhosted/01-K3s-Deployment.md

Tier 2: it crosses services (Access publishes, Customer consumes), changes persistence shape (an
outbox and an inbox table per service, with migrations), and adds a piece of runtime
infrastructure to every environment.

## Problem

Lumini services talk only by synchronous HTTP, and nothing carries a fact from one service to
another after the fact. Domain events stay inside the service that raised them:
`DispatchDomainEventsInterceptor` (`BuildingBlocks.Infrastructure/Persistence/`) publishes them
through MediatR within the same `SaveChanges`, and only that service's handlers hear them.

The cost is recorded twice already:

- `11-Authentication-and-Authorization.md`, ⏳ *Subscriptions of a deleted organization*: Access
  deletes an organization (`Organization.Delete` raises `OrganizationDeletedDomainEvent`), Customer
  never learns of it, and that organization's subscriptions stay behind until somebody removes
  them by hand (spec 015, Open question 4).
- The coming Notifications service is to be driven by messages rather than calls (decided on
  2026-10-11), so a command that creates a user can ask for an invitation email without waiting
  on, or depending on, the service that sends it.

Publishing straight to a broker from a handler would not do: the handler runs inside
`SaveChanges`, before the commit, so a message could leave for a change that is then rolled back,
or a commit could succeed and its message be lost.

## Outcome

- **A broker.** RabbitMQ, in a container: `builder.AddRabbitMQ("messaging")` in
  `src/Host/Kmg.Lumini.AppHost/AppHost.cs` for local runs (with the management plugin), and a
  single-instance RabbitMQ in the `lumini-dev` namespace of k3s for dev (Open question 4). A
  service that publishes or consumes references it; a service that does neither does not.
- **A service does not depend on the broker to run.** It starts without one, and keeps serving
  HTTP while the broker is down. A `MessagingHost` (a `BackgroundService`) connects in the
  background and, after a failed attempt or a lost connection, connects again, waiting
  `Messaging:Reconnect:Delay` between attempts (default 5 seconds); the relay sends and the
  consumer consumes over the connection it holds. RabbitMQ.Client's own automatic recovery is
  switched off, so there is one reconnect loop, ours, unit-tested behind an `IBrokerConnector`
  seam (decided at implementation, 2026-10-11: the client's recovery does not retry a first
  connection that fails, so a loop of our own was needed anyway). Meanwhile the outbox only
  grows; nothing is lost and nothing a person does is refused for want of a broker.
- **A port, not a library, in the services.** The Application layer sees only:
  - `IMessagePublisher.Publish(IIntegrationMessage message)` (`BuildingBlocks.Application/Messaging/`)
    - stages a message to be sent once the command commits;
  - `IMessageHandler<TMessage>` (same place) - handles one integration message.

  The transport behind them is **our own thin wrapper over RabbitMQ.Client** (v7, async), in
  `BuildingBlocks.Infrastructure/Messaging/` (Open question 1). Nothing in `*.Domain` or
  `*.Application` references RabbitMQ.
- **The bus's logic sits behind three ports of its own**, in `BuildingBlocks.Infrastructure/Messaging/`,
  so it is unit-tested without a database or a broker (`08-Testing-Strategy.md`):
  - `IOutboxStore` - stage a row, claim a batch of pending rows, mark one sent or failed, delete
    sent rows older than the retention;
  - `IInboxStore` - whether a message was handled by a handler, record that it was;
  - `IMessageTransport` - send with the broker's confirm.

  `OutboxRelay`, `MessageDispatcher` and the retry decision are written against the ports. The
  consumer's side of the broker - acknowledging a message, rejecting it into the retry queue,
  moving it to the dead-letter queue - follows the dispatcher's decision, a `Disposition` it
  returns, so the decision is tested without a broker and the RabbitMQ consumer only carries it
  out. The queues a consumer declares are described by `ConsumerTopology`, a pure value, and the
  EF Core and RabbitMQ implementations are wiring, not decisions, checked by running the AppHost.
- **Topology.** One durable topic exchange, `lumini`. A message's routing key is its name. Each
  consuming service declares one durable quorum queue named after itself (`customer`, later
  `notifications`), bound to the names it handles (Open question 2).
- **Nothing about the bus is hard-coded.** Every number and name it runs by is an option in the
  `Messaging` configuration section (`MessagingOptions`), with a default that applies when it is
  absent: the reconnect delay (5 seconds), the consumer's retry attempts (5) and the delay between them (30 seconds), the outbox's
  delay between sends that fail (30 seconds; it retries without limit), the retention of sent outbox
  and handled inbox rows (7 days), the relay's polling interval (1 second) and batch size (100), how
  often a consumer deletes old inbox rows (`Messaging:Cleanup:Interval`, 1 hour), and the exchange
  name (`lumini`). A deployed environment overrides any of them in its values file without a
  build.
- **Messages are contracts, SDK-first.** An integration message is a record implementing
  `IIntegrationMessage` (`BuildingBlocks.Sdk/Messaging/`), declared in the publishing service's
  `*.Sdk` (e.g. `Access.Sdk/Messages/OrganizationDeletedMessage`), so a consumer references the
  publisher's SDK as it does for calls. Its name - the record's name - is its routing key; a
  message is never renamed once published, and changes only by adding optional fields.
- **The outbox: published only after commit, never lost.**
  - `Publish` adds a row to the publishing service's `outbox_messages` table (in that service's own
    schema) through its `WriteDbContext`. Called from a domain-event handler, which runs inside
    `SaveChanges`, the row is written in the same transaction as the change: both or neither.
  - An `OutboxRelay` (a `BackgroundService` in each publishing service) reads pending rows in the
    order written, sends each to the broker, and marks it sent only after the broker confirms
    (publisher confirms). A send that fails leaves the row pending, counts the attempt and
    records the error, and is retried **without limit**, `Messaging:Outbox:RetryDelay` apart
    (default 30 seconds): a broker that is down is no reason to lose a message, so the outbox
    never gives one up. `attempts` and `last_error` are for diagnosis only.
  - Several replicas can relay at once without sending a row twice from the outbox: rows are
    claimed with `FOR UPDATE SKIP LOCKED`.
  - Delivery is **at least once**: a relay that crashes between the broker's confirm and marking
    the row sends it again. Consumers absorb that (below).
- **The inbox: a consumer handles a message once.**
  - A consuming service has an `inbox_messages` table in its own schema, keyed by message id and
    handler. A `MessageDispatcher` runs the handler and records the message in the inbox in one
    unit of work; a message already recorded is acknowledged without running the handler again.
  - **One commit, the same everywhere.** What `CommitUnitOfWorkBehavior`
    (`BuildingBlocks.Infrastructure/Persistence/`) does today moves into a `UnitOfWork.CommitAsync`
    next to it, which both the MediatR pipeline and `MessageDispatcher` call: save the
    `WriteDbContext` once (domain events dispatched within it, as now); translate a lost
    concurrency race or a foreign-key violation into `ConcurrencyConflictException`; after a
    successful commit, remove the cache keys handlers queued in `CacheInvalidationQueue`, and on a
    failed one discard them. `CommitUnitOfWorkBehavior` keeps its behaviour and becomes a thin
    caller, so the existing tests of the commit keep covering it, and now cover the dispatcher too.
  - **One scope per message.** The dispatcher handles each message in a DI scope of its own, so the
    `WriteDbContext`, the invalidation queue and the handler's dependencies are the message's alone,
    as they are a request's.
  - A handler that throws commits nothing - neither its changes nor the inbox row - and the message
    is retried, `Messaging:Retry:Attempts` times (default 5) with `Messaging:Retry:Delay` between
    them (default 30 seconds), then goes to the service's dead-letter queue, `<queue>.dead`, where
    it waits for a person.
  - **How the delay works.** RabbitMQ has no delayed redelivery of its own, so the wrapper declares,
    beside each consumer's `<queue>`, a `<queue>.retry` queue with `x-message-ttl = Retry:Delay`
    whose dead-letter target is `<queue>`, and a `<queue>.dead` queue; `<queue>`'s own dead-letter
    target is `<queue>.retry`. A message whose handler throws is **rejected without requeue** on
    `<queue>`, so the broker moves it to `<queue>.retry`; when its TTL runs out the broker returns
    it to `<queue>`. The retries so far are counted from the message's `x-death` header - the
    `count` of its entry for `<queue>` with reason `rejected`; once they reach `Retry:Attempts` the
    message is published to `<queue>.dead` and acknowledged instead. Rejecting rather than
    republishing is deliberate (decided at implementation, 2026-10-11): `x-death` is maintained by
    the broker, and since RabbitMQ 3.13 the broker no longer updates an `x-death` header that a
    client republishes, so a republished message would never count up. The standard RabbitMQ
    pattern: no plugin, and the wait survives a restart of the service. The TTL is per queue, so the
    delay is the same for every message in one queue - set by the option, never in code.
- **A message handler is not a request through the gate.** It is dispatched by the bus, not by
  MediatR's request pipeline, so `AuthorizationBehavior` never sees it: there is no caller to
  authorize. What the message reports was authorized where it happened - in the publishing service,
  whose gate admitted the command that raised it. A handler therefore does exactly what its message
  says and nothing broader, and the broker's credentials are what keep anybody else from
  publishing.
- **First message: an organization was deleted.**
  - Access publishes `OrganizationDeletedMessage { OrganizationId }` from a handler of
    `OrganizationDeletedDomainEvent` (`Access.Application/Organizations/`), so it leaves only if the
    deletion commits.
  - Customer consumes it (`Customer.Application/Subscriptions/`): every subscription whose
    `OrganizationId` is that organization is loaded in one query through a new
    `ISubscriptionRepository.ListByOrganizationAsync(Guid organizationId)` (Customer's own
    repository; the shared `IRepository` is unchanged), and removed with `Remove`, each calling
    `Subscription.MarkDeleted()` first, so `SubscriptionDeletedDomainEvent` is raised for each as on
    any other deletion. Subscriptions of other organizations are untouched; none at all is a no-op.
  - This removes the ⏳ *Subscriptions of a deleted organization* from `11`.

An observer can check it: delete, as the platform administrator, an organization that has a
subscription; the subscription is gone from Customer within seconds, and the RabbitMQ management
UI shows the message published once and acknowledged once.

## Out of scope

- **The Notifications service** and any message to it - the next spec, which uses this one.
- **Orphaned subscriptions that already exist** - left behind by deletions before this change. Dead
  data across the platform is cleaned up later, together (Open question 7); nowhere in this spec.
- **Ordering across messages.** Messages from one outbox leave in the order written, but a retry,
  a second replica or a redelivery can reorder them at the consumer; nothing here depends on order.
- **A schema registry, versioned message types, sagas, scheduled messages.** Nowhere until needed.
- **High availability for the broker.** One node in dev, like Postgres
  (`deploy/postgres/postgres.dev.yaml`); a cluster belongs with the stg/prod environments
  (`07-CICD-Pipelines.md`, *Current scope: dev only*).

## Contracts

- `BuildingBlocks.Sdk/Messaging/IIntegrationMessage` - marker for an integration message. No
  members: the message id and the time it was raised belong to the envelope the outbox writes, not
  to the contract.
- `Access.Sdk/Messages/OrganizationDeletedMessage(Guid OrganizationId)` : `IIntegrationMessage` -
  the first message.
- No HTTP route changes.
- Configuration: the broker's connection string, `ConnectionStrings:messaging`, from the AppHost
  reference locally and from a Secret in k3s (Open question 4).

## Domain

No aggregate changes and no new domain event. Persistence:

- **`outbox_messages`**, in each publishing service's schema (Access today): `id` (uuid, the
  message id), `type` (the message name), `payload` (jsonb), `occurred_at`, `sent_at` (null while
  pending), `attempts`, `last_error`. Index on `sent_at` (pending first, then by `occurred_at`).
- **`inbox_messages`**, in each consuming service's schema (Customer today): `message_id`,
  `handler`, `handled_at`; primary key (`message_id`, `handler`).
- The entity configurations live in `BuildingBlocks.Infrastructure/Messaging/`. A service applies
  them explicitly in its write context's `OnModelCreating` - `modelBuilder.ApplyOutbox()` in
  `AccessWriteDbContext`, `modelBuilder.ApplyInbox()` in `CustomerWriteDbContext` - because
  `ApplyWriteModelConfigurations(assembly)` scans only the service's own assembly. **Migrations:** `AddOutbox` in Access,
  `AddInbox` in Customer - additive, and reversible by dropping the table.
- Sent outbox rows are deleted by the relay, and handled inbox rows by an `InboxCleanup` the
  consuming service runs every `Messaging:Cleanup:Interval`, once they are older than
  `Messaging:Retention` (default 7 days). A consumer has no relay of its own to do it (decided at
  implementation, 2026-10-11).

**`CLAUDE.md` changes too**, in its own task: a message handler from the bus is not a request
through the gate - it does exactly what its message says, and what the message reports was
authorized by the service that published it. Without that rule, a handler could be "fixed" by
wrapping it in an authorization it can never pass (raised by review, 2026-10-11).

Docs at merge: `08` - what the new `BuildingBlocks.Infrastructure.UnitTests` cover, in its list of
exceptions (the relay, the dispatcher and the retry decision, against fakes of the ports); `09` - the
outbox, the inbox and the dispatcher next to *Domain events*; `11` - the ⏳
removed and the handler rule (*not a request through the gate*); `06` - the `messaging` resource;
`07` and `docs/Selfhosted/01-K3s-Deployment.md` - the broker in dev and its Secret.

## Acceptance

```
Kmg.Lumini.BuildingBlocks.Infrastructure.UnitTests
- OutboxMessagePublisherTests
  - Publish_StagesARowWithTheMessageNameAndPayload
  - Publish_StagesNothingOnTheBroker
- OutboxRelayTests
  - RelayOnce_SendsPendingMessagesInTheOrderWritten
  - RelayOnce_MarksAMessageSentOnlyAfterTheBrokerConfirms
  - RelayOnce_WhenTheBrokerRefuses_LeavesTheMessagePendingAndCountsTheAttempt
  - RelayOnce_KeepsRetryingAMessageTheBrokerRefuses
  - RelayOnce_WithNothingPending_SendsNothing
  - RelayOnce_WhileTheBrokerIsUnreachable_LeavesEveryMessagePending
- MessagingHostTests
  - Start_WithTheBrokerUnreachable_DoesNotFailTheHost
  - Run_AfterALostConnection_ReconnectsAfterTheConfiguredDelay
- CommitUnitOfWorkBehaviorTests - every existing test passes unchanged once the behaviour calls
  UnitOfWork.CommitAsync; they are what pins the shared commit
- MessageDispatcherTests
  - Dispatch_CommitsThroughTheSharedUnitOfWork
  - Dispatch_HandlesEachMessageInAScopeOfItsOwn
  - Dispatch_RunsTheHandlerAndRecordsTheMessageInOneCommit
  - Dispatch_AMessageAlreadyRecorded_SkipsTheHandlerAndAcknowledges
  - Dispatch_WhenTheHandlerThrows_CommitsNothing
  - Dispatch_DoesNotGoThroughTheAuthorizationGate
- InboxCleanupTests
  - CleanOnce_DeletesHandledRowsOlderThanTheRetention
- MessageNameTests
  - NameOf_IsTheRecordsName
- MessagingOptionsTests
  - Bind_WithNothingConfigured_UsesTheDefaults
  - Bind_WithValuesConfigured_UsesThem
- OutboxRelayTests (retention, by the options)
  - RelayOnce_DeletesSentRowsOlderThanTheRetention
- MessageDispatcherTests (retries, by the options)
  - Consume_AfterTheConfiguredAttempts_DeadLettersTheMessage
  - Consume_WhenTheHandlerThrows_SendsTheMessageToTheRetryQueue
  - Consume_CountsTheAttemptFromTheXDeathHeader
- ConsumerTopologyTests
  - Declare_TheRetryQueueHasTheConfiguredDelayAndReturnsToTheQueue
  - Declare_TheDeadLetterQueueIsNamedAfterTheQueue

Kmg.Lumini.Access.Application.UnitTests
- PublishOrganizationDeletedTests
  - Handle_OrganizationDeleted_PublishesTheMessageWithItsId

Kmg.Lumini.Customer.Application.UnitTests
- RemoveSubscriptionsOfDeletedOrganizationTests
  - Handle_RemovesEverySubscriptionOfTheOrganization
  - Handle_MarksEachDeletedSoItsEventIsRaised
  - Handle_LeavesOtherOrganizationsSubscriptions
  - Handle_WithNoSubscriptions_DoesNothing
  - Handle_LoadsTheOrganizationsSubscriptionsInOneQuery
```

Not unit-tested, by `CLAUDE.md`'s rule (no broker, no database in a unit test): the EF Core and
RabbitMQ implementations of the three ports - that the outbox row and the change commit together,
`FOR UPDATE SKIP LOCKED`, publisher confirms against a real broker, and the queues as declared. They are checked by running the AppHost (the observer's check in
*Outcome*), and belong to the integration tier `08-Testing-Strategy.md` plans.

## Plan

Inside out: the contracts and the options (BuildingBlocks), the shared commit, the outbox, the
inbox and the dispatcher - all against ports, unit-tested on fakes - then the EF Core and RabbitMQ
implementations, then the first publisher (Access) and the first consumer (Customer), then the
broker under the AppHost and in dev, then the rule in `CLAUDE.md`. Until task 7 nothing publishes;
until task 10 there is no broker to reach, and a service runs without one by design.

`docs/Architecture/` and `docs/Selfhosted/` are folded in by `/implement` at close-out.

**Network:** `dotnet restore` needs it for `RabbitMQ.Client` (task 5) and `Aspire.Hosting.RabbitMQ`
(task 10), which are not in the local NuGet cache.

**Migrations:** `AddOutbox` in Access (task 6), `AddInbox` in Customer (task 8) - additive, reversible
by dropping the table. **Contracts:** `IIntegrationMessage` (task 1) and `OrganizationDeletedMessage`
in `Access.Sdk` (task 7) - additive. **Deployment order:** after merge, the `Azure DevOps` pipeline
applies the Terraform (task 11) and then `Bootstrap DEV` must be run once (task 12) to create the
broker and its Secrets. Access and Customer mount the `messaging` Secret, so until that run their
new pods cannot start - the previous pods keep serving - and their CD runs, which wait up to ten
minutes for the rollout, fail; run `Bootstrap DEV` as soon as the Terraform is applied, and re-run a
CD that failed meanwhile (found at implementation, 2026-10-11). Once the Secret exists, a broker that
is down stops nothing: Access's outbox grows, Customer consumes nothing, and both catch up.

## Tasks

- [x] 1. feat(messaging): integration-message contracts, ports and options
  - `BuildingBlocks.Sdk/Messaging/IIntegrationMessage`; `BuildingBlocks.Application/Messaging/`
    `IMessagePublisher`, `IMessageHandler<TMessage>`; `BuildingBlocks.Infrastructure/Messaging/`
    `MessageName.Of`, `MessagingOptions` (section `Messaging`, every default from *Outcome*).
  - **New contract, additive.**
  - Tests: `MessageNameTests.NameOf_IsTheRecordsName`;
    `MessagingOptionsTests.Bind_WithNothingConfigured_UsesTheDefaults`,
    `MessagingOptionsTests.Bind_WithValuesConfigured_UsesThem`.
- [x] 2. refactor(persistence): one commit for requests and messages
  - `BuildingBlocks.Infrastructure/Persistence/UnitOfWork.CommitAsync` takes over the save, the
    exception translation and the cache-key removal; `CommitUnitOfWorkBehavior` calls it.
  - Tests: every existing `CommitUnitOfWorkBehaviorTests` passes unchanged.
- [x] 3. feat(messaging): the outbox - publisher and relay, against their ports
  - `IOutboxStore`, `IMessageTransport` (ports); `OutboxMessagePublisher` (`IMessagePublisher`
    over `IOutboxStore`); `OutboxRelay.RelayOnce` (send in order, mark sent after the confirm,
    retry without limit, delete past the retention).
  - Tests: `OutboxMessagePublisherTests` - `Publish_StagesARowWithTheMessageNameAndPayload`,
    `Publish_StagesNothingOnTheBroker`; `OutboxRelayTests` -
    `RelayOnce_SendsPendingMessagesInTheOrderWritten`,
    `RelayOnce_MarksAMessageSentOnlyAfterTheBrokerConfirms`,
    `RelayOnce_WhenTheBrokerRefuses_LeavesTheMessagePendingAndCountsTheAttempt`,
    `RelayOnce_KeepsRetryingAMessageTheBrokerRefuses`, `RelayOnce_WithNothingPending_SendsNothing`,
    `RelayOnce_WhileTheBrokerIsUnreachable_LeavesEveryMessagePending`,
    `RelayOnce_DeletesSentRowsOlderThanTheRetention`.
- [x] 4. feat(messaging): the inbox and the dispatcher, against their ports
  - `IInboxStore` (port); `InboxCleanup`; `MessageDispatcher` - a scope per message, the handler and the inbox row in
    one `UnitOfWork.CommitAsync`, no authorization gate, the retry and dead-letter decision from
    `x-death` and the options.
  - Tests: `MessageDispatcherTests` - `Dispatch_CommitsThroughTheSharedUnitOfWork`,
    `Dispatch_HandlesEachMessageInAScopeOfItsOwn`, `Dispatch_RunsTheHandlerAndRecordsTheMessageInOneCommit`,
    `Dispatch_AMessageAlreadyRecorded_SkipsTheHandlerAndAcknowledges`,
    `Dispatch_WhenTheHandlerThrows_CommitsNothing`, `Dispatch_DoesNotGoThroughTheAuthorizationGate`,
    `Consume_AfterTheConfiguredAttempts_DeadLettersTheMessage`,
    `Consume_WhenTheHandlerThrows_SendsTheMessageToTheRetryQueue`,
    `Consume_CountsTheAttemptFromTheXDeathHeader`; `InboxCleanupTests.CleanOnce_DeletesHandledRowsOlderThanTheRetention`.
- [x] 5. feat(messaging): the RabbitMQ transport and the messaging host
  - `RabbitMqTransport` (`IMessageTransport`, publisher confirms), `ConsumerTopology` (exchange,
    `<queue>` dead-lettering to `<queue>.retry`, `<queue>.retry` with the TTL dead-lettering back,
    `<queue>.dead`), `MessagingHost` over `IBrokerConnector` - connects in the background and
    reconnects after `Messaging:Reconnect:Delay`, automatic recovery off; `AddMessagingPublisher` /
    `AddMessagingConsumer` registrations. Package `RabbitMQ.Client` - **restore needs network**.
  - Tests: `ConsumerTopologyTests` - `Declare_TheRetryQueueHasTheConfiguredDelayAndReturnsToTheQueue`,
    `Declare_TheDeadLetterQueueIsNamedAfterTheQueue`; `MessagingHostTests` -
    `Start_WithTheBrokerUnreachable_DoesNotFailTheHost`,
    `Run_AfterALostConnection_ReconnectsAfterTheConfiguredDelay`.
- [x] 6. feat(messaging): EF Core stores for the outbox and the inbox
  - `OutboxMessage` / `InboxMessage` entities and configurations, `ApplyOutbox()` / `ApplyInbox()`,
    `EfOutboxStore` (claims with `FOR UPDATE SKIP LOCKED`), `EfInboxStore`.
  - Access: `modelBuilder.ApplyOutbox()` in `AccessWriteDbContext`, migration **`AddOutbox`**.
  - No unit tests: EF wiring (see *Acceptance*).
- [x] 7. feat(access): publish OrganizationDeleted through the outbox
  - `Access.Sdk/Messages/OrganizationDeletedMessage` - **new contract, additive**; the handler of
    `OrganizationDeletedDomainEvent` in `Access.Application/Organizations/` calls `IMessagePublisher`;
    Access composes `AddMessagingPublisher`.
  - Tests: `PublishOrganizationDeletedTests.Handle_OrganizationDeleted_PublishesTheMessageWithItsId`.
- [x] 8. feat(customer): consume messages through an inbox
  - `modelBuilder.ApplyInbox()` in `CustomerWriteDbContext`, migration **`AddInbox`**; Customer
    composes `AddMessagingConsumer` with the queue `customer`.
  - No unit tests: composition and EF wiring.
- [x] 9. feat(customer): remove the subscriptions of a deleted organization
  - `ISubscriptionRepository.ListByOrganizationAsync` and its implementation; the
    `IMessageHandler<OrganizationDeletedMessage>` in `Customer.Application/Subscriptions/`.
  - Tests: `RemoveSubscriptionsOfDeletedOrganizationTests` -
    `Handle_RemovesEverySubscriptionOfTheOrganization`, `Handle_MarksEachDeletedSoItsEventIsRaised`,
    `Handle_LeavesOtherOrganizationsSubscriptions`, `Handle_WithNoSubscriptions_DoesNothing`,
    `Handle_LoadsTheOrganizationsSubscriptionsInOneQuery`.
- [x] 10. feat(host): RabbitMQ under the AppHost
  - `builder.AddRabbitMQ("messaging").WithManagementPlugin()`, referenced by Access and Customer;
    package `Aspire.Hosting.RabbitMQ` - **restore needs network**.
  - Checked by running the AppHost: delete an organization with a subscription; the subscription
    is gone, and the management UI shows the message sent once and acknowledged once.
- [x] 11. ci(terraform): the broker's password in the dev Key Vault
  - `terraform/azure-devops/environments`: a `random_password` for RabbitMQ into `kv-lumini-dev`,
    exposed through `secrets-dev` - the spec 017 path. **Deployment:** applied on merge.
- [x] 12. feat(deploy): RabbitMQ in dev
  - `deploy/rabbitmq/rabbitmq.dev.yaml` (StatefulSet, `rabbitmq:4-management`, local-path volume);
    `pipelines/bootstrap-dev.yml` creates the `rabbitmq` and `messaging` Secrets and applies it;
    `deploy/values/access-dev.yaml` and `customer-dev.yaml` mount `messaging`.
  - **Deployment:** run `Bootstrap DEV` once after task 11 is applied.
- [x] 13. docs(claude): a message handler is not a request through the gate
  - `CLAUDE.md`, the authorization principle, as decided in review (see *Domain*).

## Open questions

1. **Which library under the port?** Draft recommendation: a thin wrapper over **RabbitMQ.Client**
   (v7, async). The outbox and the inbox are ours either way, the topology is small, and a framework
   would bring a second dispatch model beside MediatR. The alternative is **Rebus** (MIT): retries,
   dead-lettering and serialization ready-made, at the cost of its own conventions. MassTransit v9
   is excluded (commercial).

   **Answer (2026-10-11): our own thin wrapper over RabbitMQ.Client, in BuildingBlocks.**
2. **Topology.** Draft: one durable topic exchange `lumini`; routing key = message name; each
   consuming service declares one durable quorum queue (`customer`, later `notifications`) bound to
   the names it handles. The alternative is an exchange per publishing service.

   **Answer (2026-10-11): routing key = message name; a quorum queue per consuming service.** One
   topic exchange, as drafted; its name is an option (`Messaging:Exchange`, default `lumini`).
3. **Retries and the dead-letter queue.** Draft: 5 attempts, 30 seconds apart, then the service's
   dead-letter queue (`<queue>.dead`). Nothing alerts on it yet. Confirm the numbers.

   **Answer (2026-10-11): those are the defaults, and they are options, not constants**
   (`Messaging:Retry:Attempts`, `Messaging:Retry:Delay`). The same holds for every other value the
   bus runs by - see *Nothing about the bus is hard-coded*.
4. **The broker in dev, and its credentials.** Draft: a plain manifest `deploy/rabbitmq/rabbitmq.dev.yaml`
   (StatefulSet, official `rabbitmq:4-management` image, local-path volume), applied by
   `Bootstrap DEV` like Postgres, its password generated by Terraform into `kv-lumini-dev` and
   reaching the pipeline through `secrets-dev` - the spec 017 path - and a `messaging` Secret
   mounted by Access and Customer. In this spec, because once the services need a broker, dev
   cannot run without one. Or the operator, or a separate spec?

   **Answer (2026-10-11): yes, as drafted, in this spec.**
5. **Retention.** Draft: sent outbox rows and inbox rows are deleted after 7 days by the relay.

   **Answer (2026-10-11): yes**, 7 days by default, as an option (`Messaging:Retention`).
6. **Local runs.** `AddRabbitMQ` adds a container to every `dotnet run` of the AppHost. Acceptable,
   or only when a flag is set?

   **Answer (2026-10-11): acceptable** - the container runs with every local AppHost run.
7. **Already-orphaned subscriptions.** The message fixes deletions from now on. Existing orphans -
   subscriptions whose organization no longer exists - stay. Remove them once by hand, or with a
   one-off command in this spec?

   **Answer (2026-10-11): neither, here.** Dead data across the platform is cleaned up later,
   together; this spec does not touch existing orphans.
