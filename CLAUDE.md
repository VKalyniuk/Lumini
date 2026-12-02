# Lumini

Lumini is a microservice-based platform on .NET, structured as an ecosystem of services that share common building blocks. Code is split into platform-level services and domain ("Customer") services, with reusable infrastructure factored into BuildingBlocks.

## Authority

This file is **prescriptive**: it states the rules code must follow. Code that contradicts a rule here is a defect to fix in the code, not a reason to edit this file — a rule changes only by deciding to change it.

The three homes never swap jobs:

| Home | Mood | On a disagreement |
|---|---|---|
| `CLAUDE.md` | the rules code must follow | the rule wins; fix the code |
| `docs/Architecture/` | describes what is implemented | the code wins; fix the document |
| `docs/Specs/` | prescribes one change, until it merges | the spec wins, until merge |

So a claim about the **current state** of the codebase does not belong in this file. It belongs in `docs/Architecture/`, where the code wins and the claim gets corrected as the code moves.

## Documentation

- Architectural decisions live in `docs/Architecture/`; all architecture decisions and ADR-style records go there. Start at `docs/Architecture/README.md`. Quant's frontend has its own folder, `docs/Architecture/quant/`: a map, the status of what is built and still open, the shell, the lab framework and one file per lab; a change to one lab touches that lab's file and, only for what every lab shares, the framework file
- **Read by section, not whole.** Every file an agent opens stays in its context and is paid for again on every later turn, so a large document, spec or source file is read in the parts the work needs. Find the part first in the generated index: `docs/.index/ids.tsv` maps every `DEC-NN`, `UX-NN`, `ENG-NN` and other ID to its file and line, `docs/.index/sections.tsv` every heading to its line range and size; then read that range. Never grep `docs/Specs/archive/`, `07-decisions.md` or a whole `docs/Architecture/` document for a topic: look the ID or heading up in the index. Never page through a whole spec, architecture document, `07-decisions.md` or a multi-thousand-line source file in chunks
- **Documents stay readable by section.** A section of `docs/Architecture/` or `docs/Quant/spec/` - the text under one heading - stays under 8 KB; a growing one gets subheadings, not more text under the old one. Mechanical rules like this one, the spec budget, `Lumini.slnx` mirroring, banned packages and test names are checked by RepoLint locally and as a PR gate: `dotnet run --project tools/Kmg.Lumini.Tools.RepoLint -- check` runs the rules, `-- index` regenerates the index, which is committed with any change under `docs/`
- Change specifications live in `docs/Specs/` — prescriptive, one per change, archived at merge. Start at `docs/Specs/README.md`.

## Tech stack

- **.NET 10**, C#
- **.NET Aspire** for orchestration
- **PostgreSQL** as the primary database; one physical DB may hold a separate schema per service. A cache is reached through a service interface, never directly, so its backing store can change without touching Domain/Application
- **Blazor** frontends, each hosted by its own BFF: `Platform.Web` and `LeadGen.Web` as standalone WebAssembly clients; `Quant.Web` as the WebAssembly client of a Blazor Web App (static server rendering plus WebAssembly islands, no interactive server mode); own UI components, no external UI framework, **Tailwind CSS** v4 (built via an MSBuild target per web project → needs Node/npm)
- **YARP** reverse proxy in the BFF; **MediatR** for CQRS dispatch; **Refit** for SDK HTTP clients

## Architecture principles

- Microservice architecture with clear service boundaries and data ownership
- Each backend service follows the same internal style: **Clean Architecture**, **DDD with Rich Domain Model**, **CQRS** with explicit read/write separation
- **SDK-first integration**: services expose typed Refit-based SDKs; consumers register clients via `AddApiHttpClientsFor<TClient>`
- A **Blazor WASM + BFF** topology: the browser talks to a same-origin BFF that hosts the WASM client and proxies/aggregates to internal services (not publicly exposed); the browser never holds a service token
- **No cookies, except where Quant's frontend needs one.** No Lumini process sets or reads a cookie, for any purpose, with one exception: the Quant frontend (`src/Quant/`) may set a cookie that is strictly necessary for what the visitor asked for, and any other cookie only after the visitor's consent (DEC-16 in `docs/Quant/spec/07-decisions.md`); every other zone, Platform included, sets and reads none. Wherever there is a session, the browser holds an opaque session token and sends it to its BFF as a bearer; the BFF consumes it and never forwards it, and no cookie ever carries it
- **No third-party script in a browser client.** A frontend loads only JavaScript it builds and serves itself, because any script on the page can read the session token
- Reusable code is extracted into **BuildingBlocks**
- Authorization is permission-based, not role-based: the primary authorization unit is an effective permission tuple (`Application`, `EntityTypeAccess`, `EntitySubTypeAccess?`, `AccessType`); roles are only administrative containers for assigning permission sets. A **service** calling on its own behalf - not relaying a person - is no person: it holds no roles or grants and is admitted per request type by name (`[AllowsService("<name>")]`), outside the permission tuple; a request that names no service refuses every service. A **message handler** dispatched by the bus is not a request through the gate either: it has no caller to authorize, what its message reports was authorized by the service that published it, and it does exactly what the message says and nothing broader - never wrap it in an authorization it cannot pass
- **List pages follow the active organization.** A list page is a routed page in a frontend whose content is a list of one entity type (Users, Applications, Roles, ...). It shows only entities that belong to the caller's active organization itself, not its descendants; the query behind it applies the filter on the server, and it narrows the caller's existing scope, never widens it. A list page may be an exception only when its spec decides so, and the exception is then recorded in `docs/Architecture/`. Other lists - catalogs, enums, lookups for a form field, the organization switcher - are not list pages and are not covered
- **An entity is shown and edited on its own detail page.** Every entity type with a list page in a frontend also has a detail page there. The list page only lists: a row opens `/<entities>/{id}`, a "New" button above the list opens `/<entities>/new`, and the list holds no create form and no edit controls. The detail page shows the entity read-only; "Edit" opens `/<entities>/{id}/edit`, the same page in edit mode with Save and Cancel, and `/<entities>/new` is that page in edit mode with an empty entity. Save returns to the entity's detail page; Cancel discards without asking and returns to the detail page, or to the list from a create. An action that is not editing a field - setting a password, for one - is a button on the detail page outside edit mode, confirmed in a dialog. A control for what the caller's grants do not allow is not shown, and an edit or new URL opened without them goes to the detail page or the list; the server still decides, and hiding is a convenience, not a check
- **Concurrent writes: the last write wins by default.** An aggregate carries a concurrency token only when a rule it enforces is decided from more than its own row - a set it owns, or a one-time token - and the spec that adds it says so. Every race lost at commit - a stale token, a reference removed in between, a duplicate key - answers 409 "reload and try again". A handler checks the uniqueness and the references it knows about before it stages, so the usual case is a 409 that names the problem; the commit-time 409 covers only the race between the check and the commit
- **Creates default to the active organization.** When a created entity belongs to an organization, it gets the caller's active organization unless the request names another one. A form pre-selects the active organization. An organization named explicitly is still checked like any other target the caller acts on

## Conventions

- Project naming: `Kmg.Lumini.<Zone>.<Layer>` (e.g. `Kmg.Lumini.BuildingBlocks.Domain`, `Kmg.Lumini.Access.Api`, `Kmg.Lumini.Customer.Api`); a frontend zone's projects are `Kmg.Lumini.<Zone>.<Part>[.<Layer>]` (`Kmg.Lumini.Platform.Bff`, `Kmg.Lumini.Platform.Web`, `Kmg.Lumini.Quant.Bff`, `Kmg.Lumini.Quant.Web`, `Kmg.Lumini.LeadGen.Bff`, `Kmg.Lumini.LeadGen.Web`)
- Per-service project layout: `*.Api`, `*.Application`, `*.Domain`, `*.Infrastructure`, `*.Sdk`
- Internal layering: `Api → Application → Domain`, `Infrastructure → Application`; each layer references its BuildingBlocks counterpart
- DTOs and request contracts (commands/queries) live in `*.Sdk` (SDK-first); handlers live in `*.Application`
- Each layer wires its own DI via a `Configure*` extension (`AddApi`, `AddApplication`); `Program.cs` is just a composition root
- Endpoints implement `IEndpoint` and are auto-registered via `AddEndpoints`/`UseEndpoints`; mediated endpoints use `MediateGet/Post/Put/Delete`
- A MediatR handler's response type must exactly match the `IQuery<T>`/`IPaginatedQuery<T>` declared on the request — a mismatch fails handler resolution at runtime, not compile time
- Solution: `Lumini.slnx` (XML-based slnx format)
- **Solution folders must mirror the physical folder structure** — when adding folders/projects/files on disk, reflect them in `Lumini.slnx` at the same relative path
- Root-level repo files (`CLAUDE.md`, `.gitignore`, …) belong under `/SolutionItems/` in `Lumini.slnx`
- `src/` zones: `BuildingBlocks/` (shared), `Host/` (Aspire AppHost + ServiceDefaults), **one zone per frontend** - `Platform/` (the Platform's BFF and Web client), `Quant/` (Quant's BFF and Web client), `LeadGen/` (LeadGen's BFF and Web client) - and **one zone per backend service** - `Access/`, `Customer/`, `LeadGenSearch/`, `Notifications/`. A frontend zone holds one BFF and the client it hosts, never a backend service. A new backend service gets a zone of its own, never a folder inside another zone: Quant's compute service is `QuantCompute/`
- Run the whole system locally via the Aspire AppHost: `dotnet run --project src/Host/Kmg.Lumini.AppHost`. Services address each other by resource name through service discovery, so the BFF expects to run under the AppHost (not standalone against a fixed URL)

## Spec-driven development

Changes are specified before they are implemented. Specs live in `docs/Specs/`; the process - streams, branches and commits, who decides what, the gates, the final review and the close-out - is in `docs/Specs/README.md`, and the commands in `.claude/commands/` run it.

- **Tier 0** — single-file fix, dependency bump, config value: no spec, the PR description is the record. Also a translation by the recipe (`docs/Architecture/quant/lab-framework.md`, *Text in every language*): it only adds `Text/Es/<Name>Es` and `Text/Uk/<Name>Uk` subclasses of an already-converted text class, their lines in `QuantText`'s factory table, their y titles' entries in `ChartTitleWidths`, glossary entries, and the documentation lines that list the page's languages (with the regenerated index). It changes no English text, no other class, no call site and no test, and it passes every gate the recipe names. Anything more is Tier 1 (owner's decision of 2026-10-28, DEC-440 as revised)
- **Tier 1** — a feature inside one service: a short spec before the code
- **Tier 2** — crosses services or layers, breaks a published SDK contract, or touches auth, persistence shape or deployment: a full spec, reviewed before any production code is written
- When the tier is unclear, take the higher one
- Two entry points: `/simple` for Tier 0 and small Tier 1 (the limits are in the command), `/sdd-full` for everything above it. **LeadGen** (`docs/LeadGen/`, and its code zone when it exists) defaults to `/simple`; its scope gate still sends a change that crosses services, breaks an SDK contract or touches auth, persistence shape or deployment to `/sdd-full`
- Workflow: `/spec` → `/spec-review` → `/plan` → `/implement`. No production code before the spec review; every task commit builds and passes its tests
- Nobody invents an answer: a business, UX or design question goes to the `product-owner` subagent, a technical one to the `tech-lead` subagent, and only an advisor's `ESCALATE` goes to the user. Every decision is recorded in the spec with the advisor that made it
- One spec, one working branch, one PR. At merge the spec's durable rules move into `docs/Architecture/` and the spec is archived (see **Authority**)

## Testing

See `docs/Architecture/08-Testing-Strategy.md` for the full strategy.

- **Every new feature or behaviour change in `*.Domain`, `*.Application`, or `BuildingBlocks` (Domain/Application) must ship with unit tests in the same PR; a bug fix ships with a test that fails without the fix.** This rule applies to AI-assisted changes.
- Tests live under `test/`, mirroring the `src/` zone structure, with **one test project per testable production project** named `Kmg.Lumini.<Zone>.<Layer>.UnitTests`. `*.Domain` and `*.Application` (and their BuildingBlocks counterparts) always get one; `*.Api`/`*.Sdk` do not, unless a genuinely unit-testable decision lives in one — see the exceptions list in `08-Testing-Strategy.md`. `*.Infrastructure` and `Host/` get one only for logic that needs no I/O — see the exceptions list in `08-Testing-Strategy.md`. Reflect new test projects in `Lumini.slnx` under `/test/`.
- Toolchain (all free for commercial use): **xUnit v3**, **NSubstitute**, **Shouldly**, coverage via **coverlet**. Do not introduce FluentAssertions (commercial license) or Moq.
- Unit tests are fast and deterministic: no DB, HTTP, file system, or real clock/`Guid.NewGuid()`. Naming: `Method_Scenario_ExpectedOutcome`.
- The merge gate into `main` blocks if any test fails (per-service, path-scoped — see `07-CICD-Pipelines.md`). Coverage is reported, not gated.

## Working practices

- This file is repo-local policy for coding agents; a more specific instruction from the user wins
- Read nearby code and the relevant architecture docs before changing behaviour
- Prefer existing patterns and BuildingBlocks APIs over new abstractions
- Keep changes scoped to the requested behaviour; do not refactor unrelated code alongside a feature or fix
- Do not add an external UI framework unless the user explicitly asks and the architecture docs are updated
- Never edit generated `bin/`/`obj/` output, and preserve changes already present in the working tree
- Use ASCII in new text unless the surrounding file already requires non-ASCII

## Commands

- Build: `dotnet build Lumini.slnx --no-restore -m:1`
- Test: `dotnet test Lumini.slnx --no-restore -m:1`
- Test one zone (the set its CD runs, from `pipelines/test-zones.json`): `dotnet run --project tools/Kmg.Lumini.Tools.RepoLint -- tests <Zone> --run`
- Test the zones a branch touched: `dotnet run --project tools/Kmg.Lumini.Tools.RepoLint -- tests --changed-from origin/main --run`
- Run locally through Aspire: `dotnet run --project src/Host/Kmg.Lumini.AppHost`

Use `--no-restore` when dependencies are already restored; if a restore is needed, say so explicitly, because it may require network access.
