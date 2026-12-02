# LeadGen change specifications

Active LeadGen change specifications live here by the owner's instruction of 2026-11-01.
They use `LG-NNN-kebab-title.md`, continuing the existing stream, and the lifecycle,
template, tier budgets and review gates in `docs/Specs/README.md`. These are change
specifications, separate from the product requirements in the parent directory.

| Spec | Status | Depends on | Outcome |
| --- | --- | --- | --- |
| [LG-006](../../Specs/archive/leadgen/LG-006-leadgen-authentication-and-organization-context.md) | Implemented | Implemented LG-001..005 | Sign-in, shared sessions, organization context and backend proxy |
| [LG-007](../../Specs/archive/leadgen/LG-007-leadgen-search-pages.md) | Implemented | Implemented LG-006 | Search form and reference-only run/history baseline; live business display follows LG-011 |
| [LG-008](../../Specs/archive/leadgen/LG-008-leadgen-leads-backend.md) | Implemented | Implemented LG-005 | Reference-only Leads, triage, permissions and persistence |
| [LG-009](../../Specs/archive/leadgen/LG-009-leadgen-lead-pages.md) | Implemented | LG-006, LG-007, LG-008 | Lead entity pages, reference saving and partial bulk outcomes |
| [LG-010](../../Specs/archive/leadgen/LG-010-leadgen-search-rerun.md) | Implemented | LG-007 | Authorized prefill and explicit fresh search |
| [LG-011](../../Specs/archive/leadgen/LG-011-leadgen-provider-attribution.md) | Implemented | LG-005, LG-006, LG-007 | Provider attribution, public notices and conditional capability availability |
| [LG-012](../../Specs/archive/leadgen/LG-012-leadgen-result-filters-and-sorting.md) | Implemented | LG-007, LG-009, LG-011 | Live filters/sorting with stable original-rank selection |
| [LG-013](../../Specs/archive/leadgen/LG-013-leadgen-business-result-details.md) | Implemented | LG-007, LG-009, LG-010, LG-011, LG-012 | Inline transient business details without a persistent Business catalog |
| [LG-014](../../Specs/archive/leadgen/LG-014-leadgen-social-discovery-backend.md) | Implemented | LG-005, LG-011 | Authorized bounded homepage inspection returning unverified social candidates |
| [LG-015](../../Specs/archive/leadgen/LG-015-leadgen-social-discovery-pages.md) | Implemented | LG-006, LG-007, LG-009, LG-011, LG-012, LG-013, LG-014 | Explicit discovery UI, exact BFF proxy and distinct transient platform states |
| [LG-016](../../Specs/archive/leadgen/LG-016-leadgen-search-allowance-backend.md) | Implemented | Implemented LG-005; LG-011 for consumer composition | Read-only active-organization allowance and coarse source availability |
| [LG-017](../../Specs/archive/leadgen/LG-017-leadgen-search-allowance-pages.md) | Implemented | LG-006, LG-007, LG-010, LG-011, LG-016 | Advisory allowance display, explicit refresh and exact GET proxy |
| [LG-018](../../Specs/archive/leadgen/LG-018-leadgen-search-history-filters.md) | Implemented | Implemented LG-005; LG-006, LG-007, LG-010 | Scoped status/text history filters with server paging |
| [LG-019](../../Specs/archive/leadgen/LG-019-leadgen-keyboard-and-responsive-checks.md) | Implemented | LG-006, LG-007, LG-009, LG-010, LG-011, LG-012, LG-013, LG-015, LG-017, LG-018 | Local browser regression tool for keyboard, focus and responsive states |
| [LG-020](../../Specs/archive/leadgen/LG-020-leadgen-pilot-readiness-verification.md) | Implemented | LG-006..019 for complete acceptance | Test-only real-service fixture and cross-service/database/deployment evidence matrix |

LG-016..020 were prepared in the separate documentation worktree requested on
2026-11-03 and are Accepted after independent review and planning on 2026-11-04.
Spec-reviewer and tech-lead reviewed the designs; product-owner confirmed the defaults
recorded in LG-DEC-21..23 and each spec, and independent plan-audit checked task graphs
and exact acceptance ownership. Accepted corrections are under Plan / Pre-code review.
No unresolved design question remains. This is coding readiness after predecessors,
not a claim that production code, browser cases or the pilot fixture have run.
LG-018 extends Search history; LG-009 already covers saved-Lead status filtering.
LG-019 verifies existing UI rules; LG-020 delivers test-only real-service fixtures
and separates verification-artifact delivery from the human owner's pilot decision.

The batch worktree is documentation only. Give each spec its own implementation
branch/PR, integrating shared-file changes sequentially. Dependencies refer to
designs until predecessor code lands; deployment checks and the unresolved pilot
country are not satisfied by accepting these specifications. The first stage table
below describes LG-006..015; the follow-on table covers the reviewed batch.

LG-DEC-16 records the owner's conditional source-use decision: drafting/development
continue, while unresolved or prohibited deployed capabilities stay disabled. LG-011
supplies attribution and source capability gates; LG-012 transformations and LG-014
website discovery have their own enablement conditions. No draft grants provider or
website permission, permits richer retention, or requires blanket written Google approval.
LG-015 implements social-status filters after LG-012 for full acceptance; its core
panel remains usable when transformations are disabled at runtime. Dependencies on active specs are design dependencies, not claims
that their proposed helpers/routes exist in the current code.

LG-006's trusted TLS and effective ingress checks are pre-pilot deployment gates, not
unanswered design prerequisites. LG-007/010 explicitly use LG-DEC-20's free-text geography
scope; resolved-area selection remains deferred. LG-007 does not depend on LG-011:
its baseline suppresses provider business fields, and real provider operation remains
disabled until LG-011's separate enablement conditions are met. LG-008 can proceed from
the implemented backend independently; LG-009 adds reference-only Lead pages.

LG-006..015 are Accepted and independently reviewed for coding on 2026-11-03.
Spec-reviewer and tech-lead checked all ten designs; plan-audit checked task graphs.
Accepted findings and their corrections are recorded under each spec's Plan / Pre-code
review. No unanswered design question or unassigned Acceptance remains. This is coding
readiness, not a claim that predecessor code or release checks already exist.

The full implementation sequence is:

| Stage | Specs | Required predecessors |
| --- | --- | --- |
| 1 | LG-006, LG-008 | Implemented LG-001..005 |
| 2 | LG-007 | LG-006 |
| 3 | LG-009, LG-010, LG-011 | LG-009 needs LG-007/008; LG-010/011 need LG-007 |
| 4 | LG-012, LG-014 | LG-012 needs LG-009/011; LG-014 needs LG-011 |
| 5 | LG-013 | LG-009/010/011/012 and LG-007 |
| 6 | LG-015 | LG-009/011/012/013/014 and LG-006/007 |

Stages describe dependencies, not permission to edit the same files in parallel.
Specs touching common files integrate sequentially. Keep one implementation branch/PR
per spec, with every assigned acceptance case before close-out. LG-013/015's declared
predecessors ensure their integration tests are implemented rather than deferred;
permission/capability-dependent controls remain conditional at runtime.

The follow-on batch proceeds by these dependency gates, not by running every row
as an independent parallel change:

| Spec | Implementation prerequisite | Planned tasks / waves |
| --- | --- | --- |
| LG-016 | Implemented LG-005; consumer capability composition remains LG-011 | 3 / 3 |
| LG-018 | Implemented LG-005, LG-006, LG-007, LG-010 | 2 / 2 |
| LG-017 | LG-006, LG-007, LG-010, LG-011, LG-016 | 3 / 2 |
| LG-019 | All declared UI predecessors, including LG-015, LG-017, LG-018 | 2 / 2 |
| LG-020 | LG-006..019 for complete artifact acceptance | 3 / 3 |

LG-016 and LG-018 both change Search contracts/handlers and integrate sequentially.
LG-017 consumes the additive deployed LG-016 API. LG-019's partial development smoke
reports do not satisfy full acceptance. LG-020's fixture replaces external source
ports only; real authorization, database and messaging stay intact, while actual
TLS/egress/source-use evidence and owner pilot authorization remain separate gates.

LG-006 and LG-008 are implemented and archived. The remaining specifications are
ready to implement once their declared predecessors land. Trusted TLS, effective
route deadlines, source-use evidence, permitted origins and real DNS/TLS/egress checks
remain their specified deployment gates. No task is marked implemented by this review.

Count numbers across this directory, legacy active `docs/Specs/LG-*.md` and
`docs/Specs/archive/leadgen/`; never reuse a number. LG-001..006 and LG-008 are implemented and
remain in that archive. At merge, archive a completed spec there and move its durable
implemented facts into `docs/Architecture/`. Register every file in the matching
`Lumini.slnx` folder and regenerate `docs/.index/`.

RepoLint's current active-spec matcher covers `docs/LeadGen/specs/LG-NNN-*.md`;
the section index also includes `docs/LeadGen/**/*.md`. Run both `index` and `check`
after documentation changes. This batch changes specifications/registration only;
the tools and test hosts they prescribe are future implementation work.

## LG-021 through LG-040: coding readiness

The owner requested this specification-only batch in one shared worktree and PR,
overriding the usual one-spec branch/PR rule for preparation only. Implementation
still uses one branch/PR per spec. All twenty are Accepted after independent
spec review, technical review where Tier 2, verified corrections and plan audits on
2026-11-04. Authors did not issue their own independent review verdicts:

| Authored batch | Independent spec reviewer | Independent technical reviewer | Plan audit |
| --- | --- | --- | --- |
| LG-021..025 | specs_026_030 | specs_031_035 | Both peer reviewers |
| LG-026..030 | specs_031_035 | root | Peer reviewer and root |
| LG-031..035 | root | specs_021_025 | Root and peer reviewer |
| LG-036..040 | specs_021_025 | specs_026_030 | Both peer reviewers |

Review findings and fixes stay in each spec. No unanswered design question remains;
every Acceptance check belongs to one bounded task. Accepted means ready to code
once prerequisites land, never that code, runtime checks or release gates passed.

| Spec | Status | Outcome | Implementation prerequisite |
| --- | --- | --- | --- |
| [LG-021](../../Specs/archive/leadgen/LG-021-leadgen-provider-protocol-validation.md) | Implemented | Provider success-envelope validation | Implemented LG-005; preserve LG-011 adapter changes |
| [LG-022](../../Specs/archive/leadgen/LG-022-leadgen-provider-response-bounds.md) | Implemented | Bounded response streaming and body deadline | LG-021 |
| [LG-023](../../Specs/archive/leadgen/LG-023-leadgen-pagination-progress.md) | Implemented | Repeated-token/cycle protection | Implemented LG-005; serialize shared RunSearchTests |
| [LG-024](../../Specs/archive/leadgen/LG-024-leadgen-search-option-validation.md) | Implemented | Safe startup option validation | LG-022 |
| [LG-025](../../Specs/archive/leadgen/LG-025-leadgen-safe-provider-diagnostics.md) | Implemented | Finite safe diagnostic classifications | LG-021, LG-022, LG-024 |
| [LG-026](../../Specs/archive/leadgen/LG-026-leadgen-tree-request-lifecycle.md) | Implemented | Tree opening and paging ownership | Implemented LG-006 |
| [LG-027](../../Specs/archive/leadgen/LG-027-leadgen-organization-switcher-lifecycle.md) | Implemented | Picker input/opening/switch completion ownership | LG-026 |
| [LG-028](../../Specs/archive/leadgen/LG-028-leadgen-account-submission-recovery.md) | Implemented | Single-flight account forms and failure recovery | Implemented LG-006 |
| [LG-029](../../Specs/archive/leadgen/LG-029-leadgen-password-policy-messages.md) | Implemented | Policy-neutral credential messages and visible hint | LG-028 |
| [LG-030](../../Specs/archive/leadgen/LG-030-leadgen-dialog-interop-lifecycle.md) | Implemented | Dialog import/render/disposal ownership | Implemented LG-006 |
| [LG-031](../../Specs/archive/leadgen/LG-031-leadgen-saved-lead-reference-filter.md) | Implemented | Exact saved-reference lookup | LG-008, LG-009 |
| [LG-032](../../Specs/archive/leadgen/LG-032-leadgen-saved-lead-sort-order.md) | Implemented | Saved-Lead sort choices | LG-009, LG-031 |
| [LG-033](../../Specs/archive/leadgen/LG-033-leadgen-lead-list-navigation-state.md) | Implemented | Canonical list URL and browser history | LG-009, LG-031, LG-032 |
| [LG-034](../../Specs/archive/leadgen/LG-034-leadgen-note-length-feedback.md) | Implemented | Normalized accessible note feedback | LG-008, LG-009 |
| [LG-035](../../Specs/archive/leadgen/LG-035-leadgen-delete-confirmation-identity.md) | Implemented | Captured deletion identity and unknown outcomes | LG-008, LG-009, LG-034 |
| [LG-036](../../Specs/archive/leadgen/LG-036-leadgen-automated-retention-checks.md) | Implemented | Opt-in composed reference-only retention suite | LG-020 |
| [LG-037](../../Specs/archive/leadgen/LG-037-leadgen-automated-authorization-boundaries.md) | Implemented | Opt-in real-session boundary suite | LG-020, LG-036 |
| [LG-038](../../Specs/archive/leadgen/LG-038-leadgen-automated-quota-races.md) | Implemented | Opt-in PostgreSQL quota concurrency suite | LG-020, LG-036, LG-037 |
| [LG-039](../../Specs/archive/leadgen/LG-039-leadgen-automated-organization-cleanup.md) | Implemented | Opt-in bus/database cleanup and restart suite | LG-020, LG-036, LG-038 |
| [LG-040](../../Specs/archive/leadgen/LG-040-leadgen-synthetic-search-budget-checks.md) | Implemented | Opt-in correlated synthetic resource-bound suite | LG-020, LG-021..025, LG-036, LG-038, LG-039 |
| [LG-041](../../Specs/archive/leadgen/LG-041-leadgen-social-discovery-telemetry-conformance.md) | Implemented | Website client out of exported HTTP and DNS metrics (LG-014 R-1) | LG-014 |

Shared-file changes integrate sequentially even when their feature graphs are
otherwise independent. In particular LG-021/022/024/025 share the provider adapter
and options; LG-021/023/025 share RunSearchTests; LG-028/029 share AuthState;
LG-031/032/033 share the Lead list, LG-034/035 share LeadDetail; and LG-036 through
LG-040 share runner registration/start.ps1/README. The explicit runner chain is
LG-036 -> LG-037 -> LG-038 -> LG-039 -> LG-040. LG-026/027 and LG-030 concern
different lifecycle owners; their eventual integration must preserve both contracts.

LG-036..040 automate selected LG-020 manual cases in disposable local fixtures.
They are explicit opt-in executable suites outside ordinary fast test discovery;
real TLS/ingress/egress, source-use evidence and owner pilot authorization stay
separate. These are proposed test artifacts, not already-existing commands.
The twenty specs plus solution registration, product defaults and generated index
are the only changes in this batch. No production code is written.
