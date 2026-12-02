# LG-001 - The LeadGen application in Access

- **Status:** Implemented
- **Tier:** 2
- **Services:** Access, tooling (RepoLint, spec commands and agents)
- **Architecture docs:** docs/Architecture/10-Roles-and-Access.md, docs/Architecture/11-Authentication-and-Authorization.md, docs/Architecture/09-Persistence-and-CQRS.md, docs/Architecture/08-Testing-Strategy.md

Tier 2: it changes seeded persistence (a migration adding an organization, application and
role) and authorization data (a role), and it adds a third spec stream to the process
tooling. It is the first of four LeadGen init specs on one branch and one PR: LG-001 (this),
LG-002 the frontend zone, LG-003 the backend service zone, LG-004 CI/CD and Terraform.

## Problem

Access knows two products. `ApplicationType` (`Access.Domain/Applications/ApplicationType.cs`)
holds `Platform` and `Quant`, and the seeds hold only their worlds: Quant Platform, the Quant
application and Quant Admin (archived spec Q-001, migration `AddQuantApplication`). A LeadGen
frontend has no application id to run as and nothing to authorize against.

LeadGen's specs have no home either. `docs/Specs/README.md` (*Naming and registration*)
knows two streams, `NNN` and `Q-NNN`; `ActiveSpecFile` in
`tools/Kmg.Lumini.Tools.RepoLint/Rules.cs` matches only `(Q-)?\d{3}-`, so an `LG-001-*.md`
spec would silently escape the spec-size budget; `DocsIndex.IsSectionSource` indexes
`docs/Quant/**` but not `docs/LeadGen/**`, so the "read by section" rule of `CLAUDE.md`
cannot be followed for the LeadGen product documents.

## Outcome

After the migration is applied, as Q-001 *Outcome* for Quant, with these values:

1. The catalog holds `LeadGen` (`a1000000-0000-0000-0000-000000000003`, single-instance).
2. **LeadGen Platform** (`00000000-0000-0000-0000-000000000003`), level 2, child of the root,
   has closure rows: itself at depth 0, the root at depth 1.
3. **LeadGen** (`a2000000-0000-0000-0000-000000000003`), an application of type LeadGen with
   settings `{}`, is installed in LeadGen Platform.
4. **LeadGen Admin** (`b1000000-0000-0000-0000-000000000003`) is a role defined at LeadGen
   Platform. It holds `Write` on exactly `EntityTypeAccess.LeadGenTypes`, empty here, so it
   has no grants yet. Platform Admin is unchanged. A LeadGen entity type, when one is added,
   is in `All` and `LeadGenTypes`, and its spec flushes the authorization cache (Q-001 *Out
   of scope*).
5. Deleting LeadGen Platform, the LeadGen application or LeadGen Admin answers 409
   `"<Name> is built in and cannot be deleted."`, `<Name>` the record's current name, after
   the not-found check and, for an organization, after the root guard, and before every
   other check of the handler; all three can be renamed.
6. Creating an application of type LeadGen answers 409
   `"LeadGen is a built-in application; another one cannot be created."` and
   `GET /api/applications/types` does not list LeadGen. Both already follow from
   `IsSingleInstance`; this spec adds only the LeadGen test cases.
7. No membership is seeded. No Access endpoint, route, DTO or SDK type changes.

The stream and tooling outcome:

8. A spec of the LeadGen product is `LG-NNN-kebab-title.md`, heading `# LG-NNN - Title`,
   numbered from `LG-001` and one above the highest `LG` number across
   `docs/Specs/LG-*.md` and `docs/Specs/archive/leadgen/`; it is archived to
   `docs/Specs/archive/leadgen/` (decided by tech-lead, Open questions 1).
9. RepoLint measures an `LG-NNN` spec against the tier budget like any other.
10. RepoLint indexes the headings of `docs/LeadGen/**` into `sections.tsv`. It puts none of
    its IDs into `ids.tsv`: the ID pattern (`Markdown.IdPattern`) needs `-<digits>` right
    after the letters, so `LG-DEC-01` is not extracted and widening the pattern is outside
    this change.
11. A LeadGen product decision that outlives its spec is one row in
    `docs/LeadGen/06_Decisions.md` (`LG-DEC-NN`, citing the spec), as Quant's
    `07-decisions.md`. The six open items of `01_MVP_Scope.md` section 10 are renamed
    `LG-DEC-01..06` (prefix only); a resolved item keeps its number, new decisions start at
    `LG-DEC-07`, and the resolving spec adds the row and marks the item "Resolved: see
    LG-DEC-0N". This spec resolves none.

## Out of scope

Product-owner P5 list (LG-DEC-01..06 are all open and none is resolved here):

- Search, results, business card, enrichment, filters, saving and managing leads, search
  history, tags (`docs/LeadGen/01_MVP_Scope.md` section 4, MVP-01..10).
- Any external data source, Google Maps/Places included: `05_Search_Enrichment_Spec.md`
  sets a gate (terms, storage, attribution, quotas, cost, robots.txt, personal-data law,
  anti-spam) before development; scraping is never an assumed approach.
- Personal-data, privacy and retention posture, analytics and consent. LeadGen sets no
  cookie and loads no third-party script (`CLAUDE.md`, *Architecture principles*).
- Export, CRM integration, outreach (LG-DEC-05, `01_MVP_Scope.md` section 5).
- Accounts, sign-in, workspaces and any user concept (LG-DEC-01). A LeadGen membership
  is not seeded; the seeded administrator administers LeadGen Platform from Platform.Web
  through the root membership, as for Quant Platform.
- Languages, countries, niches (LG-DEC-02); per-search limits and budget (LG-DEC-04).
- Deployment, domain and removing `noindex` beyond LG-004.
- Entity types, application settings.
- Indexing LeadGen IDs in `ids.tsv` (rule 10) and a section-size rule for `docs/LeadGen/`
  (`CLAUDE.md` scopes the 8 KB rule to `docs/Architecture/` and `docs/Quant/spec/`).
- A shared protection of the Platform seeds (Q-001 *Out of scope* still applies).
- The Access and Platform.Web unit tests that use `...0003` ids as ordinary data
  (`Users/UpdateTests.cs`, `Invitations/ResendInvitationTests.cs`,
  `Credentials/SetInitialPasswordTests.cs`, `Roles/GetTests.cs`, Platform.Web
  `MembershipListTests.cs`) test no delete guard and keep passing; they are not renamed.

## Contracts

None. `Access.Sdk` does not change; `GetApplicationTypesQuery` and `CreateApplicationCommand`
keep their contracts, their behaviour for LeadGen follows Q-001 rules unchanged.

## Domain

All in `Kmg.Lumini.Access.Domain`, as Q-001 *Domain*; the constants are seed values only and
no runtime code reads the names.

- `ApplicationType.LeadGen = new(new Guid("a1000000-0000-0000-0000-000000000003"), "LeadGen",
  isSingleInstance: true)`, added to `All`.
- `Organization.LeadGenPlatformId` (`00000000-0000-0000-0000-000000000003`) and
  `LeadGenPlatformName` (`"LeadGen Platform"`).
- `Application.LeadGenApplicationId` (`a2000000-0000-0000-0000-000000000003`).
- `Role.LeadGenAdminId` (`b1000000-0000-0000-0000-000000000003`), `LeadGenAdminName`
  (`"LeadGen Admin"`).
- `EntityTypeAccess.LeadGenTypes`, `IReadOnlyCollection<EntityTypeAccess>`, empty, beside
  `QuantTypes`; every entry is also in `All`.

Handlers in `Kmg.Lumini.Access.Application`, each guard next to the Quant one with the same
message and position:

- `Organizations/Delete.cs`: `id == Organization.LeadGenPlatformId` after the root guard.
- `Applications/Delete.cs`: `id == Application.LeadGenApplicationId` before the members check.
- `Roles/Delete.cs`: `id == Role.LeadGenAdminId` before `AnyHoldingRoleAsync`.
- `Applications/Create.cs` and `Applications/GetTypes.cs` change nothing.

The XML summaries of the three delete handlers name Quant only; they now say "the built-in
Quant and LeadGen ..." so they stay true.

Seeds in `Kmg.Lumini.Access.Infrastructure/Domain/` by EF `HasData`, one row each, as Q-001
*Seeds*: `OrganizationConfiguration` (LeadGen Platform, level 2),
`OrganizationClosureConfiguration` (two rows), `ApplicationConfiguration` (LeadGen, type
LeadGen, in LeadGen Platform, name `"LeadGen"`, settings `"{}"`), `RoleConfiguration`
(LeadGen Admin), `RoleAccessConfiguration` (one `Write` row per `LeadGenTypes` entry, none
now).

**Migration:** one, `AddLeadGenApplication`, generated with its snapshot, inserting the
organization, its two closure rows, the application and the role. It is generated last, on
the branch rebased onto current `main`, after every local branch is scanned for unmerged
Access migrations. Up and Down are checked by script and rollback (the EF CLI looks for the
history table in `public`). `Down` keeps the generated `DeleteData` and is refused while
anything restricts it, as Q-001 *Down*. No cache flush: Platform Admin's grants do not change.

## Tooling: the LeadGen stream

Each edit below is made in this PR, in the task before the first `LG` spec is archived; the
cited places were read and name the stream today.

1. `docs/Specs/README.md` *Naming and registration*: "two streams" becomes three; table row
   `LeadGen | LG-NNN-kebab-title.md | archive/leadgen/`; the slnx folder list gains
   `/docs/Specs/archive/leadgen/`; the *Who does what* sentence on decision rows gains: "A
   LeadGen product decision that outlives its spec gets one row in
   `docs/LeadGen/06_Decisions.md` (`LG-DEC-NN`), citing the spec."
2. `.claude/commands/spec.md` rule 4 (stream and numbering) and rules 1, 2, 6: rule 1 (the files /spec
   may change) gains `docs/LeadGen/06_Decisions.md` and the "Resolved" mark in
   `01_MVP_Scope.md` section 10; rule 2 (the read list) gains the `docs/LeadGen/*.md`
   sections the change touches; rule 6 gains the decision-row sentence of 1.
   `.claude/commands/simple.md` has no matching rule and is unchanged.
3. `.claude/commands/implement.md` close-out: archive target `docs/Specs/archive/leadgen/`
   and its slnx folder; the decision-row step names `06_Decisions.md` for LeadGen.
4. `.claude/agents/spec-reviewer.md`: the stream check knows `LG-NNN`; the cited-docs
   reading adds `docs/LeadGen/`. `.claude/agents/product-owner.md` and `tech-lead.md`: add
   `docs/LeadGen/*.md` as LeadGen's product source, LG-DEC-01..06 as open items.
5. `Rules.cs` `ActiveSpecFile`: `^docs/Specs/(Q-|LG-)?\d{3}-[^/]*(?<!\.copy)\.md$`; its
   comment lists the three forms. File selection is `Rules.IsActiveSpec`, so the test is
   there, not in `CheckSpecBudget`, which ignores its path.
6. `DocsIndex.cs`: `IsSectionSource` also matches `^docs/LeadGen/.+\.md$`; `IsIdSource`
   does not (rule 10). The generated `README.md` text lists `docs/LeadGen/**` among the
   sources of `sections.tsv`. The index is regenerated and committed.
7. `docs/LeadGen/06_Decisions.md` is created (heading, one line on the convention of
   rule 11, an empty table), `01_MVP_Scope.md` section 10 is renamed (rule 11), and both
   are registered in `Lumini.slnx` under `/docs/LeadGen/` (06 is new; 01 is already there).
8. `Lumini.slnx`: folder `/docs/Specs/archive/leadgen/` (empty folders are not kept, so it
   is added by the first archived spec; the README names it).

Order: the tooling lands before the first `LG` spec is archived. Archive order is LG-001,
LG-002, LG-003, LG-004 (see *Open questions*, one-PR exception).

The 8 KB section rule (`SectionSizeFile`) is not extended to `docs/LeadGen/`; `CLAUDE.md`
scopes it to `docs/Architecture/` and `docs/Quant/spec/`.

## Acceptance

```
Kmg.Lumini.Access.Domain.UnitTests
- ApplicationTypeTests.LeadGen_IsInTheHardcodedCatalog
- ApplicationTypeTests.FromId_WithLeadGenId_ReturnsLeadGen
- ApplicationTypeTests.IsSingleInstance_ForLeadGen_IsTrue
- EntityTypeAccessTests.LeadGenTypes_EveryEntry_IsInTheCatalog

Kmg.Lumini.Access.Application.UnitTests
- Organizations/DeleteTests.Handle_WhenOrganizationIsLeadGenPlatform_ThrowsAndRemovesNothing
- Applications/DeleteTests.Handle_WhenApplicationIsLeadGen_ThrowsAndRemovesNothing
- Roles/DeleteTests.Handle_WhenRoleIsLeadGenAdmin_ThrowsAndRemovesNothing
- Applications/CreateTests.Handle_WithTheLeadGenType_ThrowsAndStagesNothing
- Applications/GetTypesTests.Handle_LeavesOutTheLeadGenType

Kmg.Lumini.Access.Infrastructure.UnitTests
- Domain/Organizations/SeededLeadGenPlatformTests.Seed_LeadGenPlatform_IsNamedLeadGenPlatformAtLevelTwo
- Domain/Organizations/SeededLeadGenPlatformTests.Seed_LeadGenPlatformClosure_HoldsItselfAtDepthZeroAndTheRootAtDepthOne
- Domain/Organizations/SeededLeadGenPlatformTests.Seed_LeadGenPlatformClosure_MatchesWhatCreateChildOfRootBuilds
- Domain/Applications/SeededLeadGenApplicationTests.Seed_LeadGenApplication_IsLeadGenOfTypeLeadGenInLeadGenPlatformWithEmptySettings
- Domain/Roles/SeededLeadGenAdminTests.Seed_LeadGenAdmin_IsNamedLeadGenAdminInLeadGenPlatform
- Domain/Roles/SeededLeadGenAdminTests.Seed_LeadGenAdmin_HoldsWriteOnExactlyTheLeadGenTypes

Kmg.Lumini.Tools.RepoLint.UnitTests
- RulesTests.IsActiveSpec_Path_ClassifiesIt gains InlineData ("docs/Specs/LG-001-thing.md",
  true), ("docs/Specs/LG-001-thing.copy.md", false),
  ("docs/Specs/archive/leadgen/LG-001-x.md", false)
- DocsIndexTests.Sources_Path_IsIndexedAsExpected gains InlineData
  ("docs/LeadGen/01_MVP_Scope.md", false, true)
- DocsIndexTests.Build_LeadGenHeading_IsInSectionsAndItsLgDecIdIsNotInIds
```

The Quant tests for the single-instance rules (`CreateTests`, `GetTypesTests`) assert on
`ApplicationType.Quant` only; the LeadGen cases above are added beside them, not folded in.

## Architecture docs at merge

- `10-Roles-and-Access.md`: the application-type catalog, *Seeded data* and the built-in
  delete guards gain LeadGen Platform, the LeadGen application and LeadGen Admin.
- `11-Authentication-and-Authorization.md` rule 12 (*Nothing is deleted from under a
  member*): the built-in LeadGen Platform and LeadGen application join Quant's.
- `docs/Specs/README.md` is edited by this spec (Tooling 1); `CLAUDE.md` is not: LG-002 owns
  every `CLAUDE.md` edit of the init.

## Plan

Three waves. The RepoLint change and the Access domain change share no files and run in
parallel; the process documents wait for RepoLint because the docs index is regenerated by
the changed tool; the seeds wait for the domain constants; the migration is generated last,
on the branch rebased onto current `main` (*Domain*, Migration).

## Tasks

- [x] 1. RepoLint for the LG stream: `Rules.cs` `ActiveSpecFile` and its comment,
  `DocsIndex.cs` `IsSectionSource` and the generated `README.md` text (Tooling 5, 6), with
  `RulesTests.IsActiveSpec_Path_ClassifiesIt` (three rows),
  `DocsIndexTests.Sources_Path_IsIndexedAsExpected` (one row) and
  `DocsIndexTests.Build_LeadGenHeading_IsInSectionsAndItsLgDecIdIsNotInIds` - Depends on: none
- [x] 2. Process documents for the LG stream (Tooling 1-4, 7): `docs/Specs/README.md`,
  `.claude/commands/spec.md` and `implement.md`, the three `.claude/agents/*.md`,
  `docs/LeadGen/06_Decisions.md`, the `LG-DEC` rename in `01_MVP_Scope.md` section 10, the
  `Lumini.slnx` registration, and the regenerated docs index (RepoLint `index`, then `check`
  green). The `/docs/Specs/archive/leadgen/` slnx folder is not added here (Tooling 8).
  Mechanical: yes - Depends on: 1
- [x] 3. Access domain and handlers (*Domain*): `ApplicationType.LeadGen`, the
  `Organization`, `Application` and `Role` constants, `EntityTypeAccess.LeadGenTypes`, the
  three delete guards and their XML summaries, with the Domain tests (four) and the
  Application tests (five) of *Acceptance* - Depends on: none
- [x] 4. Access seeds: the five `HasData` configurations and the `Seeded*` Infrastructure
  tests (six) - Depends on: 3
- [x] 5. Migration `AddLeadGenApplication` with its snapshot, generated last: scan every
  local branch for unmerged Access migrations and rebase onto current `main` first; check Up
  and Down by script and rollback (the EF CLI looks for the history table in `public`);
  **migration** - Depends on: 4

Wave 1: 1, 3 - Wave 2: 2, 4 - Wave 3: 5

## Review

Round 1 (range d4790345..9c739ef4): `security-reviewer` only (review=none, selected by the range: Access.Infrastructure and authorization data) - PASS, no findings. `code-reviewer`, `ui-reviewer` and `ux-reviewer` did not run: review=none (owner's default). Migration Up and Down were checked on a throwaway PostgreSQL container: 0/0/0/0 to 1/2/1/1 new rows after Up and back to 0 after Down.

## Open questions

- Spec stream for LeadGen (`LG-NNN`, `archive/leadgen/`) and its tooling edits - decided by
  tech-lead; Quant's DEC-10 is the precedent.
- Four init specs LG-001..LG-004 on one branch and one PR - decided by the Owner, a one-time
  exception to "one spec, one branch, one PR"; no `README.md` or `CLAUDE.md` rule changes
  (tech-lead). Each spec closes out in the one PR in order LG-001..LG-004, with its own
  commits, final review and close-out commit that archives it to `archive/leadgen/`; the PR
  merges when all four are archived. LG-001 goes first because the stream tooling must land
  before the first archive.
- `CLAUDE.md` edits of the init (zones, naming, tech stack) belong to LG-002 alone - decided
  by tech-lead.
- Names LeadGen Platform / LeadGen / LeadGen Admin - default proposed by product-owner,
  mirrors Q-001 and Quant DEC-11/DEC-12; "LeadGen" is a working name, no brand assets.
- Same fixed-id pattern, suffix `...0003`, no collision in `src/` - decided by tech-lead.
- Single-instance type, no seeded membership, no sign-in - decided by product-owner (P3), the
  first account spec decides after LG-DEC-01.
- LG-DEC-01..06 stay open; LG-DEC-01 must be answered before the first LeadGen feature
  spec - product-owner flag, not blocking the init.
- Where LeadGen product decisions are recorded - `docs/LeadGen/06_Decisions.md`, ids
  `LG-DEC-NN`, matching Quant's log; the open items keep their numbers when resolved. Default
  proposed by product-owner (By: product-owner); the owner may override.
- Index the `LG-DEC-NN` ids - not done: the ID pattern does not match them (rule 10); a
  tooling spec may widen it. Consistent with tech-lead's reading of `DocsIndex`.
