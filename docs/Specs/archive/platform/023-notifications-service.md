# 023 - The Notifications service, sending email over SMTP

- **Status:** Implemented
- **Tier:** 2
- **Services:** Notifications (new zone), Host, deploy, pipelines, terraform
- **Architecture docs:** docs/Architecture/01-Solution-Structure.md,
  docs/Architecture/02-Service-Architecture.md, docs/Architecture/06-Orchestration.md,
  docs/Architecture/07-CICD-Pipelines.md, docs/Architecture/08-Testing-Strategy.md,
  docs/Architecture/09-Persistence-and-CQRS.md, docs/Selfhosted/01-K3s-Deployment.md

Tier 2: a new backend service with its own schema and migrations, a new consumer on the bus, a
new piece of runtime infrastructure (an SMTP catcher) under the AppHost and in dev, and new CI/CD
pipelines and branch policies.

## Problem

Lumini cannot send an email. No project references an SMTP client, no service owns outgoing
mail, and the flows that need it are blocked on that:

- Spec 009's administrator gives a new user a starting password (`SetInitialPasswordCommand`,
  `Access.Application/Credentials/SetInitialPassword.cs`) and must hand it over by some other
  channel - spec 009 left mail of any kind out of scope. The agreed replacement is an
  **invitation link** - a one-time token that sets the password and so verifies the address -
  which has to be mailed (decided 2026-10-11, spec order: service identity -> bus -> Notifications
  -> invitation -> password reset).
- Password reset, which needs a verified address and a mailed link, follows the invitation.

Spec 022 built the bus these flows will use: a service publishes through its outbox, and a
consumer handles each message once through its inbox (`MessageDispatcher`,
`BuildingBlocks.Infrastructure/Messaging/`). Its *Out of scope* named the Notifications service as
the next consumer. Nothing consumes a `notifications` queue today, and there is no `src/Notifications/`
zone (`01-Solution-Structure.md`: a new backend service gets a zone of its own).

Sending mail from inside a message handler would not do: the handler's changes and its inbox row
commit together after it returns (`UnitOfWork.CommitAsync`), but an email cannot be rolled back. A
handler that sends and then fails to commit is retried by the bus and sends again; an SMTP server
that is down would burn the bus's five retries (`Messaging:Retry:Attempts`) in two and a half
minutes and push the message to `notifications.dead`.

## Outcome

- **A zone of its own.** `src/Notifications/` with `Kmg.Lumini.Notifications.{Api,Application,Domain,Infrastructure,Sdk}`
  in the standard layering (`02-Service-Architecture.md`), and `test/Notifications/` with
  `Kmg.Lumini.Notifications.{Domain,Application,Infrastructure}.UnitTests`. All registered in
  `Lumini.slnx` under `/src/Notifications/` and `/test/Notifications/`.
  - `*.Sdk` is created empty. The services where things happen publish facts in their own SDKs and
    Notifications renders the emails from templates of its own (Open question 1), so its SDK may
    stay empty; it exists because the layout in `CLAUDE.md` has one per service.
  - `*.Api` is the composition root and maps only the default endpoints (`MapDefaultEndpoints`):
    the service has **no HTTP API** in this spec, so it configures no caller authentication and
    the BFF gets no route to it. `*.Application` registers MediatR and no authorization gate; the
    gate is added with the service's first request type.
- **Its own schema.** Connection name and schema `notifications` in the one `lumini` database,
  created at startup and migrated like Customer's (`MigrateDatabaseAsync`, `NotificationsSchema`).
  A write context `NotificationsWriteDbContext`; no read context, since nothing is queried yet.
  `AddWriteDbContext` requires a cache (`CacheRegistrationCheck`), so Notifications registers
  `AddPostgresCache("notifications")` as Customer does, and no BuildingBlocks code changes. It caches
  nothing and queues no invalidation, so the cache table is never touched and Notifications does
  **not** wait for Access, which applies the cache's schema (Open question 7).
- **A consumer on the bus, with nothing bound yet.** `builder.AddMessagingConsumer("notifications")`
  and `modelBuilder.ApplyInbox()`, so the queues `notifications`, `notifications.retry` and
  `notifications.dead` are declared and the inbox exists. No `IMessageHandler<T>` ships here, so the
  queue is bound to no message name; the invitation spec adds the first handler. Nothing in
  BuildingBlocks changes.
- **An email is a delivery record first, and sent later.** A handler (from the next spec on) never
  talks to SMTP: it adds an `EmailDelivery` through `IEmailDeliveryRepository`, and that row commits
  with its inbox row through the bus's one commit. Whatever happens to SMTP afterwards, the bus has
  done its job and acknowledges the message.
- **A delivery relay sends them.** `EmailDeliveryRelay` (Notifications.Infrastructure), run by a
  `BackgroundService` every `Email:Delivery:PollingInterval`. It follows spec 022's `OutboxRelay` in
  how it holds rows - the store owns the transaction, not `UnitOfWork` - but not in its order:
  - **One delivery, one transaction.** For each delivery, inside the write context's execution
    strategy, `IEmailDeliveryStore` begins a transaction and claims one due delivery - `Pending`,
    `next_attempt_at <= now` - with `FOR UPDATE SKIP LOCKED`; the relay sends it through
    `IEmailSender`, records the outcome on the aggregate, and the store saves and commits
    (`CompleteAsync`), which releases the row. Only then is the next one claimed, up to
    `Email:Delivery:BatchSize` per pass. The lock is held for the whole send, so a second replica
    skips that row and never sends it too. `UnitOfWork.CommitAsync` is not used: it saves, but it
    opens no transaction, and a `FOR UPDATE` outside one releases its lock at once.
  - **At least once.** A relay that stops between the server's acceptance and its commit sends that
    email again; so does a pass the execution strategy retries after a database failure that came
    after the send.
  - **Order does not matter, an unreachable server does.** A delivery the server refuses does not
    stop the pass: the next one is claimed. A server that cannot be reached at all - the connection
    refused or timed out - ends the pass after recording that delivery's failure, so a batch does
    not wait out `Smtp:Timeout` fifty times; the next pass comes a `PollingInterval` later.
- **Transient and permanent failures are told apart.** `IEmailSender.SendAsync` returns an
  `EmailSendResult`: `Sent`, `TransientFailure(reason, serverUnreachable)` or
  `PermanentFailure(reason)`. The SMTP implementation maps a 5xx reply to permanent (the server
  refuses this message for good, e.g. no such mailbox), and a 4xx reply, a refused connection or a
  timeout to transient - the last two with `serverUnreachable`. **An exception thrown by
  `IEmailSender`** is treated by the relay as a transient failure with the server unreachable.
  - **Transient:** the delivery stays `Pending`, its attempt is counted, its error kept, and its next
    attempt scheduled after a delay that doubles each time from `Email:Delivery:InitialRetryDelay`;
    once attempts reach `Email:Delivery:MaxAttempts` it becomes `Failed`.
  - **Permanent:** it becomes `Failed` at once.
  - A `Failed` delivery is never retried; nothing alerts on it yet.
- **The content does not outlive the delivery.** It will carry one-time links. When a delivery
  becomes `Sent` or `Failed`, its subject and bodies are cleared in that same commit; what remains -
  recipient, status, attempts, last error, timestamps - is the record (Open question 6). The relay
  deletes `Sent` records older than `Email:Retention:Sent` and `Failed` records older than
  `Email:Retention:Failed`.
- **A port, not a library, in the Application layer.** `IEmailSender`, `EmailMessage` and
  `EmailSendResult` live in `Notifications.Application/Emails/`. The implementation,
  `SmtpEmailSender`, is in `Notifications.Infrastructure/Emails/` over **MailKit** (Open question 2);
  nothing in `*.Domain` or `*.Application` references it. It builds the MIME message through an
  `EmailComposer` - the sender from `Email:From`, never from the message; a plain-text part always,
  and an HTML alternative when there is one.
- **The content is never logged.** The relay logs a delivery's id, its status and the error, never
  its subject or body; `SmtpEmailSender` attaches no MailKit protocol logger, so the SMTP
  conversation is not logged either.
- **Nothing about delivery is hard-coded.** Two configuration sections, each value with a default
  that applies when absent, overridable per environment in its values file (defaults confirmed,
  Open question 5):
  - `Smtp` (`SmtpOptions`): `Host`, `Port` (25), `Security` (`None` | `StartTls` | `SslOnConnect`,
    default `StartTls`), `Username` and `Password` (both optional; no authentication when absent),
    `Timeout` (30 seconds).
  - `Email` (`EmailOptions`): `From` (required - no default; startup fails without it),
    `Retention:Sent` (7 days), `Retention:Failed` (30 days), and `Delivery` - `PollingInterval`
    (5 seconds), `BatchSize` (50), `MaxAttempts` (6), `InitialRetryDelay` (1 minute).
  - Locally and in dev `Email:From` is `Lumini <no-reply@lumini.local>` (Open question 4).
- **A mail catcher where there is no real server.** Locally, the AppHost runs **Mailpit** as a plain
  container, `builder.AddContainer("mailpit", "axllent/mailpit", <pinned tag>)`, SMTP on 1025 and its
  web UI on 8025 linked from the dashboard, with no new package (Open question 3); `notificationsapi`
  gets `Smtp__Host` and `Smtp__Port` from the container's SMTP endpoint, `Smtp__Security=None`, and
  `Email__From`. In dev, `deploy/mailpit/mailpit.dev.yaml` - a Deployment and a Service, no volume -
  applied by `Bootstrap DEV`; its UI is reached by `kubectl port-forward`, like RabbitMQ's. No email
  leaves either environment.
- **Under the AppHost.** `notificationsapi` (`launchProfileName: null`, `WithHttpEndpoint()` like
  Customer) references `notificationsDb`, `messaging` and Mailpit, and waits for its database only.
- **In dev, like every other service.**
  - `pipelines/notifications.yml` (CD) and `pipelines/notifications-ci.yml` (PR gate), declared
    through the `services` map in `terraform/azure-devops/project/main.tf`, with path filters for
    `src/Notifications`, `src/BuildingBlocks`, `src/Host/Kmg.Lumini.ServiceDefaults` and their tests.
  - `deploy/values/notifications-dev.yaml`: internal only, no ingress; mounts `notifications-db` and
    `messaging`; sets `Smtp__Host: mailpit`, `Smtp__Port: 1025`, `Smtp__Security: None` and
    `Email__From`.
  - `Bootstrap DEV` creates the `notifications-db` Secret (same database, schema `notifications`)
    and applies Mailpit.
  - **Deployment order.** The Notifications pipelines do not exist until the `Azure DevOps` pipeline
    applies the Terraform on merge, so the merge commit triggers no Notifications CD. After that
    apply: run `Bootstrap DEV`, then queue the Notifications CD by hand; its first deploy waits for
    a manual "Permit" on the `dev` environment, as Customer's first did (spec 015).

An observer can check it, by hand (Open question 8): under the AppHost, insert a `Pending` row into
`notifications.email_deliveries`; within seconds it is `Sent`, its subject and bodies are empty, and
the email is in Mailpit's UI. Stop Mailpit and insert another: it stays `Pending`, its attempts count
up with doubling gaps, and it is sent once Mailpit is back.

## Out of scope

- **What triggers an email, and its content.** The first trigger, the invitation with email
  verification, is the next spec; password reset follows. Their facts, the templates and
  localization come with them. A note for that spec: an address that `EmailDelivery.Create` refuses
  makes the handler throw, and the bus would retry it five times and dead-letter it; the handler has
  to deal with an invalid address itself.
- **The production SMTP server.** The user runs their own; standing it up - the server, a static IP
  with PTR, SPF, DKIM and DMARC for the sending domain - is infrastructure outside this repository
  for now, and Lumini has no stg/prod environment yet (`07-CICD-Pipelines.md`, *Current scope: dev
  only*). This spec only makes the server an option (`Smtp:*`), and the production `Email:From`
  waits for its domain.
- **Throughput controls** - a rate limit per destination domain, warm-up of a new IP, bounce and
  complaint processing. Volume is low now (~10,000 emails/day later); revisit with the production
  server.
- **Alerting** on `Failed` deliveries or on `notifications.dead`. Nowhere yet, like `customer.dead`.
- **Telegram and WhatsApp.** Telegram later, WhatsApp postponed; neither shapes this spec beyond
  naming the aggregate `EmailDelivery` rather than something channel-generic.
- **Recipient preferences, unsubscribe, a sent-mail UI, a "send a test email" feature.** Nowhere
  until a flow needs them.

## Contracts

- **No `*.Sdk` contract and no HTTP route.** `Kmg.Lumini.Notifications.Sdk` exists, empty (see
  *Outcome*).
- **Application ports** (internal to the service, not published):
  - `IEmailSender.SendAsync(EmailMessage message, CancellationToken)` -> `EmailSendResult`;
  - `EmailMessage(string To, string Subject, string TextBody, string? HtmlBody)` - the sender's
    address comes from `Email:From`, never from the message;
  - `EmailSendResult` - `Sent`, `TransientFailure(string Reason, bool ServerUnreachable)`,
    `PermanentFailure(string Reason)`;
  - `IEmailDeliveryRepository` - `Add(EmailDelivery)`, for the handlers to come.
- **Infrastructure port**, for the relay's unit tests, as `IOutboxStore` is the outbox relay's:
  `IEmailDeliveryStore` - claim the next due delivery in a transaction of its own, complete (save and
  commit) it, and delete `Sent` and `Failed` records older than a given time.
- **Configuration:** `ConnectionStrings:notifications` (AppHost reference locally, the
  `notifications-db` Secret in k3s), `ConnectionStrings:messaging` (as Customer), and the `Smtp` and
  `Email` sections above.

## Domain

A new aggregate, `EmailDelivery` (`Notifications.Domain/Emails/`), id `EmailDeliveryId`:

- `Recipient` (one address), `Subject?`, `TextBody?`, `HtmlBody?`, `Status` (`Pending` | `Sent` |
  `Failed`), `Attempts`, `NextAttemptAt`, `LastError?`, `CreatedAt`, `SentAt?`, `FailedAt?`.
- `Create(recipient, subject, textBody, htmlBody, now)` - `Pending`, due at `now`. Throws
  `ArgumentException` for a recipient that is not a single valid address, an empty subject, or an
  empty text body. One recipient per delivery, so each one's outcome is its own; a plain-text part
  always, since every client can show it and HTML is optional.
- `MarkSent(now)` - `Sent`, `SentAt = now`, subject and bodies cleared. Only from `Pending`.
- `RecordTransientFailure(error, now, retryDelay, maxAttempts)` - counts the attempt and keeps the
  error; below `maxAttempts` stays `Pending` with `NextAttemptAt = now + retryDelay`; at it becomes
  `Failed`, `FailedAt = now`, subject and bodies cleared. Only from `Pending`.
- `RecordPermanentFailure(error, now)` - `Failed` at once, `FailedAt = now`, subject and bodies
  cleared. Only from `Pending`.
- The doubling delay is computed by `EmailDelivery.RetryDelay(attempts, initialDelay)` -
  `initialDelay * 2^(attempts - 1)` - so the relay passes the result in rather than deciding it.
- No domain events: nothing else in the service reacts to a delivery yet.

**Persistence.** Table `email_deliveries` in schema `notifications`; index on (`status`,
`next_attempt_at`) for the claim. Plus `inbox_messages` from `ApplyInbox()`. **Migration:**
`Initial` in Notifications - a new schema, reversible by dropping it. No existing data.

**Personal data.** The table holds recipient addresses until the retention deletes them, and the
content of an email only while it is `Pending`.

Docs at merge: `01` - the Notifications zone; `02` - Notifications has the standard shape with no HTTP
API yet; `06` - `notificationsapi` and Mailpit in the AppHost; `07` and
`docs/Selfhosted/01-K3s-Deployment.md` - the pipelines, the `notifications-db` Secret, Mailpit in
dev; `08` - what `Kmg.Lumini.Notifications.Infrastructure.UnitTests` covers, in the exceptions list;
`09` - deliveries as records sent by a relay, next to the outbox.

## Acceptance

```
Kmg.Lumini.Notifications.Domain.UnitTests
- EmailDeliveryTests
  - Create_WithValidFields_IsPendingAndDueNow
  - Create_WithAnInvalidRecipient_Throws
  - Create_WithMoreThanOneRecipient_Throws
  - Create_WithAnEmptySubject_Throws
  - Create_WithAnEmptyTextBody_Throws
  - Create_WithoutAnHtmlBody_IsAllowed
  - MarkSent_FromPending_IsSentAtThatTime
  - MarkSent_ClearsTheSubjectAndBodies
  - MarkSent_WhenNotPending_Throws
  - RecordTransientFailure_BelowTheLimit_StaysPendingAndIsDueAfterTheDelay
  - RecordTransientFailure_BelowTheLimit_KeepsTheSubjectAndBodies
  - RecordTransientFailure_ReachingTheLimit_IsFailedAndClearsTheSubjectAndBodies
  - RecordTransientFailure_KeepsTheLastError
  - RecordPermanentFailure_IsFailedAtOnceAndClearsTheSubjectAndBodies
  - RecordFailure_WhenNotPending_Throws
  - RetryDelay_DoublesWithEachAttempt

Kmg.Lumini.Notifications.Application.UnitTests
- ConfigureApplicationTests
  - AddApplication_RegistersNoAuthorizationBehavior

Kmg.Lumini.Notifications.Infrastructure.UnitTests
- EmailDeliveryRelayTests
  - DeliverOnce_SendsEachDueDelivery
  - DeliverOnce_WithNothingDue_SendsNothing
  - DeliverOnce_StopsAtTheConfiguredBatchSize
  - DeliverOnce_WhenTheSenderSucceeds_MarksTheDeliverySent
  - DeliverOnce_OnATransientFailure_SchedulesTheNextAttempt
  - DeliverOnce_OnATransientFailureAtTheLimit_MarksTheDeliveryFailed
  - DeliverOnce_OnAPermanentFailure_MarksTheDeliveryFailed
  - DeliverOnce_CompletesEachDeliveryBeforeClaimingTheNext
  - DeliverOnce_AfterAFailureForOneDelivery_ContinuesWithTheNext
  - DeliverOnce_WhenTheServerIsUnreachable_EndsThePass
  - DeliverOnce_WhenTheSenderThrows_TreatsItAsUnreachable
  - DeliverOnce_NeverLogsTheSubjectOrBody
  - DeliverOnce_DeletesSentDeliveriesOlderThanTheirRetention
  - DeliverOnce_DeletesFailedDeliveriesOlderThanTheirRetention
- SmtpFailureTests
  - Classify_A5xxReply_IsPermanent
  - Classify_A4xxReply_IsTransient
  - Classify_AConnectionFailure_IsTransientAndUnreachable
  - Classify_ATimeout_IsTransientAndUnreachable
- EmailComposerTests
  - Compose_TakesTheSenderFromTheOptions
  - Compose_WithoutHtml_IsPlainTextOnly
  - Compose_WithHtml_HasBothParts
- EmailOptionsTests
  - Bind_WithNothingConfigured_UsesTheDefaults
  - Bind_WithValuesConfigured_UsesThem
  - Bind_WithoutAFromAddress_Throws
- SmtpOptionsTests
  - Bind_WithNothingConfigured_UsesTheDefaults
  - Bind_WithValuesConfigured_UsesThem
- NotificationsSchemaTests
  - Name_IsNotifications
- ConfigureInfrastructureTests
  - AddInfrastructure_ConsumesOnTheNotificationsQueue
  - AddInfrastructure_RegistersTheSmtpSenderAsTheEmailSender
```

Not unit-tested, by `CLAUDE.md`'s rule (no database, no network in a unit test): the EF Core store
(the transaction, `FOR UPDATE SKIP LOCKED`, the migration), MailKit talking to a real server, the
absence of a protocol logger, and the Mailpit wiring. They are checked by running the AppHost (the
observer's check in *Outcome*).

## Plan

Inside out: the aggregate (Domain), the ports (Application, with the empty SDK), the pure parts of
Infrastructure - the options, the MIME composer and the SMTP failure rule - then the relay against
its ports, then the EF Core store, the SMTP sender and the composition, then the host and its
migration. Until task 6 nothing runs; until task 7 nothing runs under the AppHost. Then Mailpit and
the service in dev, and last the pipelines, whose Terraform apply on merge creates them.

`docs/Architecture/` and `docs/Selfhosted/` are folded in by `/implement` at close-out.

**Network:** `dotnet restore` needs it for `MailKit` (task 3), which is not in the local NuGet cache.

**Migration:** `Initial` in Notifications (task 6) - a new schema, reversible by dropping it. It comes
after the Api project, because `dotnet ef` needs the Api as its startup project.

**Contracts:** no published SDK contract changes; `Kmg.Lumini.Notifications.Sdk` is new and empty
(task 2).

**Deployment order** (tasks 8 and 9): on merge the `Azure DevOps` pipeline applies the Terraform,
which creates the Notifications pipelines and branch policy - the merge commit itself triggers no
Notifications CD. Then run `Bootstrap DEV` once (the `notifications-db` Secret and Mailpit), then
queue the `Notifications` CD by hand and "Permit" its first deploy on the `dev` environment. Nothing
existing changes: Access, Customer and the BFF are untouched, and their pods are only restarted by the
Bootstrap run, as on every run.

## Tasks

- [x] 1. feat(notifications): the zone and the EmailDelivery aggregate
  - `Kmg.Lumini.Notifications.Domain` (`Emails/EmailDelivery`, `EmailDeliveryId`, `EmailDeliveryStatus`)
    and `Kmg.Lumini.Notifications.Domain.UnitTests`, both in `Lumini.slnx` under `/src/Notifications/`
    and `/test/Notifications/`.
  - Tests: `EmailDeliveryTests` - `Create_WithValidFields_IsPendingAndDueNow`,
    `Create_WithAnInvalidRecipient_Throws`, `Create_WithMoreThanOneRecipient_Throws`,
    `Create_WithAnEmptySubject_Throws`, `Create_WithAnEmptyTextBody_Throws`,
    `Create_WithoutAnHtmlBody_IsAllowed`, `MarkSent_FromPending_IsSentAtThatTime`,
    `MarkSent_ClearsTheSubjectAndBodies`, `MarkSent_WhenNotPending_Throws`,
    `RecordTransientFailure_BelowTheLimit_StaysPendingAndIsDueAfterTheDelay`,
    `RecordTransientFailure_BelowTheLimit_KeepsTheSubjectAndBodies`,
    `RecordTransientFailure_ReachingTheLimit_IsFailedAndClearsTheSubjectAndBodies`,
    `RecordTransientFailure_KeepsTheLastError`,
    `RecordPermanentFailure_IsFailedAtOnceAndClearsTheSubjectAndBodies`,
    `RecordFailure_WhenNotPending_Throws`, `RetryDelay_DoublesWithEachAttempt`.
- [x] 2. feat(notifications): the application layer and its email ports
  - `Kmg.Lumini.Notifications.Sdk` (empty), `Kmg.Lumini.Notifications.Application` -
    `Emails/IEmailSender`, `EmailMessage`, `EmailSendResult`, `IEmailDeliveryRepository`;
    `AddApplication` (MediatR, no authorization gate) - and
    `Kmg.Lumini.Notifications.Application.UnitTests`.
  - **New project, no contract** in the SDK.
  - Tests: `ConfigureApplicationTests.AddApplication_RegistersNoAuthorizationBehavior`.
- [x] 3. feat(notifications): the email options, the MIME composer and the SMTP failure rule
  - `Kmg.Lumini.Notifications.Infrastructure` and its `.UnitTests`: `SmtpOptions` (section `Smtp`),
    `EmailOptions` (section `Email`, `From` required), `EmailComposer` (MimeKit), `SmtpFailure.Classify`
    (MailKit exceptions -> `EmailSendResult`). Package `MailKit` - **restore needs network**.
  - Tests: `SmtpOptionsTests` - `Bind_WithNothingConfigured_UsesTheDefaults`,
    `Bind_WithValuesConfigured_UsesThem`; `EmailOptionsTests` - `Bind_WithNothingConfigured_UsesTheDefaults`,
    `Bind_WithValuesConfigured_UsesThem`, `Bind_WithoutAFromAddress_Throws`; `EmailComposerTests` -
    `Compose_TakesTheSenderFromTheOptions`, `Compose_WithoutHtml_IsPlainTextOnly`,
    `Compose_WithHtml_HasBothParts`; `SmtpFailureTests` - `Classify_A5xxReply_IsPermanent`,
    `Classify_A4xxReply_IsTransient`, `Classify_AConnectionFailure_IsTransientAndUnreachable`,
    `Classify_ATimeout_IsTransientAndUnreachable`.
- [x] 4. feat(notifications): the delivery relay, against its ports
  - `IEmailDeliveryStore` (claim the next due delivery in its own transaction, complete it, delete
    finished records before a time); `EmailDeliveryRelay.DeliverOnce` (one delivery per transaction,
    continue after a refusal, end the pass when the server is unreachable, a throw counts as
    unreachable, both retentions, no content in logs); `EmailDeliveryRelayService` (a pass every
    `Email:Delivery:PollingInterval`, inside the write context's execution strategy).
  - Tests: `EmailDeliveryRelayTests` - `DeliverOnce_SendsEachDueDelivery`,
    `DeliverOnce_WithNothingDue_SendsNothing`, `DeliverOnce_StopsAtTheConfiguredBatchSize`,
    `DeliverOnce_WhenTheSenderSucceeds_MarksTheDeliverySent`,
    `DeliverOnce_OnATransientFailure_SchedulesTheNextAttempt`,
    `DeliverOnce_OnATransientFailureAtTheLimit_MarksTheDeliveryFailed`,
    `DeliverOnce_OnAPermanentFailure_MarksTheDeliveryFailed`,
    `DeliverOnce_CompletesEachDeliveryBeforeClaimingTheNext`,
    `DeliverOnce_AfterAFailureForOneDelivery_ContinuesWithTheNext`,
    `DeliverOnce_WhenTheServerIsUnreachable_EndsThePass`,
    `DeliverOnce_WhenTheSenderThrows_TreatsItAsUnreachable`, `DeliverOnce_NeverLogsTheSubjectOrBody`,
    `DeliverOnce_DeletesSentDeliveriesOlderThanTheirRetention`,
    `DeliverOnce_DeletesFailedDeliveriesOlderThanTheirRetention`.
- [x] 5. feat(notifications): persistence, the SMTP sender and the composition
  - `NotificationsSchema`, `NotificationsWriteDbContext` (+ design-time factory, `ApplyInbox()`),
    `EmailDeliveryConfiguration`, `EmailDeliveryRepository`, `EfEmailDeliveryStore` (transaction,
    `FOR UPDATE SKIP LOCKED`), `SmtpEmailSender` (MailKit, no protocol logger);
    `AddInfrastructure` - the write context, `AddPostgresCache("notifications")`,
    `AddMessagingConsumer("notifications")`, the sender, the options, the relay service;
    `MigrateDatabaseAsync`.
  - Tests: `NotificationsSchemaTests.Name_IsNotifications`; `ConfigureInfrastructureTests` -
    `AddInfrastructure_ConsumesOnTheNotificationsQueue`,
    `AddInfrastructure_RegistersTheSmtpSenderAsTheEmailSender`.
- [x] 6. feat(notifications): the host, and the Initial migration
  - `Kmg.Lumini.Notifications.Api` - `Program.cs` (service defaults, `AddApplication`,
    `AddInfrastructure`, `MigrateDatabaseAsync`, `MapDefaultEndpoints`), `appsettings.json`;
    migration **`Initial`** (`email_deliveries`, `inbox_messages`) with the Api as startup project.
  - No unit tests: the composition root and EF output.
- [x] 7. feat(host): Notifications and Mailpit under the AppHost
  - `AddContainer("mailpit", "axllent/mailpit", <pinned tag>)` with SMTP and UI endpoints;
    `notificationsDb`; `notificationsapi` referencing them and `messaging`, with `Smtp__*` and
    `Email__From = Lumini <no-reply@lumini.local>`, waiting for its database only.
  - Checked by running the AppHost: the observer's check in *Outcome* - a hand-inserted row is sent
    to Mailpit with its content cleared, and retried with doubling gaps while Mailpit is stopped.
- [x] 8. feat(deploy): Notifications and Mailpit in dev
  - `deploy/mailpit/mailpit.dev.yaml` (Deployment + Service, no volume); `pipelines/bootstrap-dev.yml`
    creates the `notifications-db` Secret and applies Mailpit; `deploy/values/notifications-dev.yaml`
    (no ingress; `notifications-db`, `messaging`; `Smtp__*`, `Email__From`).
  - **Deployment:** run `Bootstrap DEV` once after merge, before the first Notifications deploy.
- [x] 9. ci(notifications): the Notifications pipelines and branch policy
  - `pipelines/notifications.yml` (CD, release `notifications`, tests `test/Notifications`,
    `test/BuildingBlocks`, `test/Host`) and `pipelines/notifications-ci.yml` (PR gate);
    the `notifications` entry in the `services` map of `terraform/azure-devops/project/main.tf`;
    `pipelines/README.md`.
  - **Deployment:** applied by the `Azure DevOps` pipeline on merge; then the first CD is queued by
    hand and permitted on `dev`, after task 8's `Bootstrap DEV` run.

## Open questions

1. **Who decides what an email says?** Two shapes for the next spec's trigger:
   (a) the service where it happens publishes a fact in its own `*.Sdk` (`UserInvitedMessage` from
   Access), and Notifications owns the templates and renders the email - spec 022's rule that a
   message is declared by its publisher holds; or (b) Notifications.Sdk declares a generic
   `SendEmailMessage { To, Subject, Body }` that any service publishes with its content already
   rendered - against 022's rule.

   **Answer (2026-10-12): (a), facts and templates.** The details are the invitation spec's; this
   spec does not depend on them, since either way a handler ends by adding an `EmailDelivery`.
2. **The SMTP library.** Draft: **MailKit** (MIT), which Microsoft recommends over
   `System.Net.Mail.SmtpClient` (that class's own docs advise against it for new development); it
   reports the SMTP reply code the transient/permanent rule needs. **Restore needs network.**

   **Answer (2026-10-12): MailKit.**
3. **Mailpit under Aspire.** Draft: a plain `builder.AddContainer("mailpit", "axllent/mailpit", <pinned tag>)`
   with its two endpoints - no new package - rather than `CommunityToolkit.Aspire.Hosting.MailPit`.

   **Answer (2026-10-12): a plain container.**
4. **The sender address.** `Email:From` has no default by design. What for local runs and dev?

   **Answer (2026-10-12): `Lumini <no-reply@lumini.local>`**, the domain the test users already use
   (`spec019@lumini.local`); it routes nowhere. Production waits for the domain of the user's own
   SMTP server.
5. **The defaults.** Draft: 6 attempts, the first retry after 1 minute, doubling (1, 2, 4, 8, 16
   minutes - about half an hour in all), then `Failed`; SMTP on port 25 with `StartTls` and a
   30-second timeout; the relay polling every 5 seconds, 50 deliveries per pass.

   **Answer (2026-10-12): as drafted**, all of them options.
6. **Retention of finished deliveries.** Bodies will carry one-time links, and a `Failed` delivery has
   no alert and no UI, so deleting it on the same schedule as a sent one would lose it unseen (raised
   by review, 2026-10-12).

   **Answer (2026-10-12): the content is cleared the moment a delivery is `Sent` or `Failed`**, in the
   same commit; the record without it is deleted after 7 days when `Sent` and after 30 days when
   `Failed` (`Email:Retention:Sent`, `Email:Retention:Failed`).
7. **The shared cache.** `AddWriteDbContext` requires a cache (`CacheRegistrationCheck`), and
   Notifications caches nothing. Register `AddPostgresCache` as Customer does, or let a write model run
   without a cache (a BuildingBlocks change)? Review corrected the draft: since Notifications queues
   no invalidation, the cache table is never touched, so registering it does not mean waiting for
   Access.

   **Answer (2026-10-12): register `AddPostgresCache("notifications")`, and no `WaitFor(accessApi)`.**
8. **Checking it end to end without a trigger.** Draft: by hand - insert a row under the AppHost - and
   no "send a test email" feature, which would bring an HTTP API, authentication and a BFF route.

   **Answer (2026-10-12): by hand.**
