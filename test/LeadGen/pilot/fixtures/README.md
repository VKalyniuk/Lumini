# Pilot fixture

What a pilot run creates and what its scripted source answers (spec LG-020). The runbook is
`../README.md`. Everything here is synthetic and exists only inside one run's disposable
containers; nothing was run when this was written.

## Organizations, roles and users

Created by the AppHost through the Platform BFF's ordinary authenticated routes (never SQL, never a
replaced caller), under the seeded LeadGen Platform organization. Names carry the run prefix; exact ids
and ownership are in `runs/<RunId>/fixture.json`, passwords only in `credentials.json`.

| Organization | Parent |
|---|---|
| `a` | LeadGen Platform organization |
| `a-child` | `a` (a readable descendant: its entities must not appear in `a`'s list pages) |
| `b` | LeadGen Platform organization (a second, unrelated organization) |

| Role (organization) | Permissions |
|---|---|
| `search-only` (a) | Search Write |
| `lead-only` (a) | Lead Write |
| `combined-read` (a) | Search Read, Lead Read |
| `combined-write` (a) | Search Write, Lead Write |
| `b-combined-write` (b) | Search Write, Lead Write |

| User | Organization | State |
|---|---|---|
| `search-only`, `lead-only`, `combined-read`, `combined-write` | a | LeadGen member with the same-named role |
| `b-combined-write` | b | LeadGen member with its role |
| `must-change` | a | `combined-write`, left at the password-change gate |
| `no-access` | a | LeadGen member, no role |
| `wrong-application` | a | role on the Platform membership only, no LeadGen membership |

The Platform administrator (`credentials.json`) drives administration, including organization deletion.
Before a check, state the user, its organization and its active organization.

### Authorization suite

The `authorization` check suite (spec LG-037) adds its own entities in its run, through the same
administration routes as the administrator, named `<prefix> authz-<nonce> <label>`:

| Organization | Parent | Seeded |
|---|---|---|
| `p` | LeadGen Platform organization | one Search and one Lead |
| `a` | `p` (the tested users' organization) | one Search and one Lead |
| `a-child` | `a` | nothing |
| `g` | `a-child` (`a`'s grandchild, inside a role of `a`'s reach) | one Search and one Lead |
| `b` | `p` (`a`'s sibling) | one Search and one Lead |

Each seeded organization has a writer with Search Write and Lead Write there. In `a`: `list-reader`,
`detail-reader`, `session-user`, `route-probe` and `signed-out` with Search Read and Lead Read,
`search-read` with Search Read only, `lead-read` with Lead Read only, and `no-access` with a LeadGen
membership and no role. Every user is a LeadGen member of their organization, has replaced their first
password and is in no other suite's case.

## Scripted source

The business source answers by the **first word of the search query**, whatever the location. Any other
query, or a page token the script did not issue, fails visibly in the host; there is no fallback to a real
source. All places are synthetic: `pilot-` place ids, no phone but the retention script's generated one,
websites only under `pilot-fixture.invalid`.

| Query starts with | Answer |
|---|---|
| `pilot-zero` | one empty page: completed, no results |
| `pilot-duplicates` | two pages with repeated place ids: `pilot-dup-a` to `pilot-dup-e` (a, b and a again on page 1 with c; b again, d and e on page 2) |
| `pilot-partial` | one page of two businesses, then a source failure on page 2 |
| `pilot-error` | a source failure on page 1 |
| `pilot-delay` | never answers: ends by the search deadline or the client's cancellation |
| `pilot-pages` | five full pages, more than the default per-run caps read |
| `pilot-retention <nonce>` | the retention check suite's page (spec LG-036): `pilot-retention-a` with a name, phone and `found.` website path holding sentinels derived from the 32-hex nonce, and `pilot-retention-b` with the name sentinel only |
| `pilot-quota <callId>` | the quota suite's page (spec LG-038): one last page of `pilot-quota-a` and `pilot-quota-b`, no websites; every call is counted under its 32-hex test call id by the host's call observer |
| `pilot-quota-fail <callId>` | a source failure on page 1, counted like `pilot-quota` |
| `pilot-budget-pages <callId>` | the budgets suite's pages (spec LG-040): four full pages of unique `pilot-budget-<page>-<n>` businesses, each naming a next page, so a search stops at its caps; counted like `pilot-quota` |
| `pilot-budget-duplicates <callId>` | four full pages of the same `pilot-budget-dup-<n>` businesses, each with a fresh page token; counted |
| `pilot-budget-fail <callId>` | one full page of unique businesses, then a source failure on page 2; counted |
| `pilot-budget-delay <callId>` | never answers: ends by the search deadline or the request's cancellation, which the observer records; counted |

The quota and budget scripts need a test call id as the query's second word, or they fail in the host. The call
observer is the pilot host's alone: with a check suite phase it writes `observer.json` in the run directory
(`{schemaVersion, runId, phase, peakWorkingSetBytes, calls:[{callId, sourceCalls, cancellationAcknowledged,
settled}]}`, replaced whole after every change; `peakWorkingSetBytes` is the host process's peak so far, a
diagnostic only), never a query, location or business, and no HTTP route serves it.

Social discovery (synthetic-enabled only) is scripted per website origin, all under `pilot-fixture.invalid`:

| Place | Website origin | Answer |
|---|---|---|
| `pilot-dup-a` | `found.` | completed, with candidates (and a scripted attribution, `Pilot Fixture Credit`) |
| `pilot-retention-a` | `found.`, with a sentinel path | completed, with one Instagram candidate holding the social sentinel derived from that path |
| `pilot-dup-b` | `not-found.` | completed, nothing found |
| `pilot-dup-d` | `homepage-failure.` | failed, fetch failed |
| `pilot-dup-e` | `unlisted.` | not on the allowlist: not checked |
| `pilot-dup-c` | none | no website: not checked before any inspection |

The three first origins are allowlisted inside the pilot host only; there is no production flag for it.

## Limits

- Fixture success proves the real handler, policy, quota, persistence and messaging around the two
  replaced ports (`IBusinessSource`, `IWebsiteSocialDiscovery`). It proves nothing of the Places adapter,
  robots, parsing, DNS, TLS or egress, and never permits enabling a capability in a deployment.
- The baseline scenario turns every source off, so it holds no Search: use it for refusals and fallback.
- Quota limits are the production defaults unless the operator exports `Search__*` before start.ps1.
- Customer, Notifications, Quant and a mail catcher are not composed.
