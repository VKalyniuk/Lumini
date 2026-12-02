# LeadGen ui-check

Keyboard, focus, dynamic-state and layout regression checks of the LeadGen Web client in a real
browser (spec LG-019). The .NET unit tests in `test/LeadGen/Kmg.Lumini.LeadGen.Web.UnitTests`
test pure decisions with a fake JS runtime; this tool checks what only a DOM can show - focus,
dialogs, live regions and layout. It is a local developer tool: nothing here is served to a
browser, nothing runs in CI, and it is independent of `test/Quant/ui-check`.

It is not an accessibility certification, and its checks run against mocks: they say nothing
about server authorization, provider integration or real DNS/TLS/egress behaviour.

## Prerequisites

- **Node.js 20 or later** and npm.
- **Google Chrome** installed on the machine (Playwright's `chrome` channel). No browser is
  downloaded; `playwright-core` is the only dependency, pinned in `package-lock.json`.
- **The LeadGen BFF running on a loopback address**, serving the real built Web client. The BFF
  needs its database and the Access service to start, so run it under the Aspire AppHost:

  ```
  dotnet run --project src/Host/Kmg.Lumini.AppHost
  ```

  and take the LeadGen BFF's `http://localhost:<port>` address from the Aspire dashboard. The
  runner starts nothing itself; an unreachable target, a target that does not serve the LeadGen
  entry point, a missing Chrome or missing fixtures is a setup failure (exit code 2), never a
  skipped success.
- **Where the AppHost cannot run** (it needs Docker), the Web project's own dev server serves the
  same built client on a loopback address and the runner answers every `/auth` and `/api` call
  itself, so it is enough for these checks:

  ```
  dotnet run --project src/LeadGen/Kmg.Lumini.LeadGen.Web --no-launch-profile --urls http://127.0.0.1:5399
  ```

  The report records the base URL; say in the hand-over which target served the client.

## Files

| File | Holds |
|---|---|
| `check.mjs` | the runner: arguments, request boundary, evidence, manual report, the two `Runner_` cases |
| `journeys.mjs` | the browser journeys of the other nine cases |
| `fixtures.mjs` | the synthetic organizations, personas, Searches, Leads and every `/auth` and `/api` answer, including live results (`live`), social answers (`social`), allowance and capabilities |

## Commands

From this directory:

```
npm ci
npm run check -- --base-url http://localhost:<port>
npm run check -- --base-url http://localhost:<port> --case <exact case id> [--case <id> ...]
```

| Option | Meaning |
|---|---|
| `--base-url <url>` | Required. An origin (no path, query or credentials) whose host resolves only to loopback addresses; anything else is refused before a browser starts. |
| `--case <id>` | Repeatable. An explicit development subset; every id must be in the manifest. The report's scope is `partial`. |
| `--manual-report <path>` | Manual evidence for a case the browser cannot automate (see below). |
| `--out <dir>` | Where the evidence goes, default `./out`. Emptied first, but only when it is empty or was written by this tool. |
| `--headed` | A visible browser instead of headless. |

Exit codes: `0` every selected case passed; `1` a case failed, was not run or is missing; `2`
setup failure (arguments, target, Chrome, fixtures, manual report or output directory).

A run without `--case` is the **full** run: it requires every case of the manifest and exits
nonzero while any of them is missing. A `--case` run is **partial**: each selected case must
exist and pass, and a partial success never satisfies the spec's acceptance.

## Cases

The manifest (`MANIFEST` in `check.mjs`) is the spec's Acceptance list:

| Case | Requirement |
|---|---|
| `Keyboard_SearchToLeadJourney_RequiresExplicitActivation` | R3 |
| `Keyboard_ReadOnlyAndLeadOnlyContexts_ShowOnlyPermittedActions` | R2-R3 |
| `Dialog_OpenTabEscapeAndCancel_PreservesFocusWithoutWriting` | R4 |
| `Dialog_ConfirmWhileBusy_DispatchesOnlyOneIntendedWrite` | R4 |
| `DynamicStates_ErrorsAndOutcomes_HaveLabelsRelationshipsAndText` | R5 |
| `DynamicStates_FilteredSelection_KeepsCountAndMeaningfulFocus` | R5 |
| `Layout_LongContentAcrossViewports_KeepsControlsAndNoticesReachable` | R6 |
| `Layout_ZoomedDialogAndErrors_RemainsOperable` | R6 (manual result allowed) |
| `ContextChange_DelayedReplies_DiscardsOldContentWithoutWriteReplay` | R7 |
| `Runner_UnexpectedNetworkOrMissingFixture_FailsWithoutExternalWork` | R1-R2 |
| `Runner_FailedCase_ProducesSanitizedEvidenceAndNonzeroExit` | R8 |

A case without an implementation is reported `Missing`. The two `Runner_` cases check the runner
itself: the first provokes a missing fixture, an unknown `/api` and `/auth` route, a write to a
static path, a WebSocket and a navigation to another origin and checks each is stopped and
recorded; the second runs a deliberately failing probe as a separate process and checks its exit
code, its sanitized report and its screenshot.

## Mock boundary

Each check gets a fresh browser context with service workers blocked; its request interception
is installed before the first navigation.

- `GET`/`HEAD` requests for the target origin's static assets and SPA documents reach the BFF,
  without the page's credentials. A redirect is refused, never followed.
- Every `/auth` and `/api` request is answered by a fixture from `fixtures.mjs`, matched by
  origin, method and exact path, or aborted and recorded as a missing fixture. Nothing under
  `/auth` or `/api` is ever forwarded, so no request reaches Access or LeadGenSearch.
- Everything else - another origin, any other method on a static path, a WebSocket - is aborted
  and recorded.

A recorded violation fails the check unless the check provoked it on purpose. Fixture answers
are counted at the same boundary, which is where the checks assert request counts.

`fixtures.mjs` holds two synthetic organizations, one synthetic person with a writer,
lead-only or Search read-only persona, and synthetic Searches and Leads with long text. The
envelopes follow the merged SDK (`Result<T>`, `PaginatedList<T>`, camelCase JSON, enums as
camelCase strings) and the BFF's `/auth` routes. The session token is synthetic and stays in the
check's own browser profile. A capability or allowance answered here is test data, never
evidence that a deployment may enable anything.

## Evidence

`out/` (ignored by git) holds `report.json` and, for each failure, `screenshots/<case>-<viewport>.png`.
The report records `commit` (with a note when the working tree has changes), `environment`
(`label`, Node, Chrome, headless, base URL), `scope` (`full` or `partial`), `selectedCases` and
one result per case and viewport: `caseId`, `viewport`, `outcome`, `message`, `screenshotPath`,
`source` (`automated` or `manual`). Outcomes are `Pass`, `Fail`, `NotRun`, `Missing` and
`ManualPass`.

Messages are sanitized: the synthetic token and password, authorization headers and query
strings are removed. No trace, HAR, video, storage dump or response body is written.

## Manual report

A case the browser cannot automate - the actual 200% browser zoom of
`Layout_ZoomedDialogAndErrors_RemainsOperable`, when it is not proved automatically - answers
`NotRun`, and the run exits nonzero until a manual result is attached with `--manual-report`:

```json
{
  "commit": "<full or at least 7-character sha of the checked-out commit>",
  "environment": "<the label the runner prints, e.g. win32 10.0.19045 x64>",
  "browserVersion": "<Chrome version, e.g. 156.0.8078.75>",
  "capturedAt": "2026-11-07T18:00:00Z",
  "operator": "<who did the check>",
  "cases": [
    {
      "caseId": "Layout_ZoomedDialogAndErrors_RemainsOperable",
      "outcome": "Pass",
      "evidence": "<what was done and seen>",
      "zoomPercent": 200,
      "cssViewport": { "width": 640, "height": 400 }
    }
  ]
}
```

`outcome` is `Pass`, `Fail` or `NotRun`; `evidence` is required unless the outcome is `NotRun`.
A malformed file is a setup failure. The file is accepted only when its `commit`, `environment`
and `browserVersion` match the run and the working tree has no changes; otherwise every manual
result is rejected and the case stays `NotRun`. For the zoom case the result must also record
`zoomPercent` 200 and the resulting `cssViewport`. An accepted `Pass` becomes `ManualPass`,
never an automated `Pass`; a `Fail` anywhere in an accepted file fails the run; other items are
listed in the report as recorded, and an unchecked item stays `NotRun`.

## Zoom

`Layout_ZoomedDialogAndErrors_RemainsOperable` uses the browser's own zoom: a throwaway profile
whose default page zoom is 200 percent, so Chrome zooms every page itself. Before the case relies
on it, it proves the zoom against an unzoomed baseline of the same window: `devicePixelRatio`
doubled, the CSS viewport width halved (631 of 1280 CSS pixels; the window's scrollbar and frame
account for the rest), no pinch scale (`visualViewport.scale` is 1) and no CSS transform or zoom
on `html` or `body`. The result records those numbers. If any of them does not hold, the case
answers Not run and a manual result is required; device-scale emulation, a narrower viewport or
a CSS transform never stand in for it.

## Manual checklist

What a DOM assertion cannot show. Each item is done by a person on a real display, with the real
environment recorded, and ticked only when that was actually done; an unticked item is not done
and is not a Pass. Do not claim general accessibility certification from this list or from the
automated run.

Environment of the pass (fill in; leave blank until it is done): browser and version ____,
operating system ____, screen reader and version ____, operator ____, date ____, commit ____.

Keyboard, Tab only (no mouse), Chrome:

- [ ] Sign-in: Tab order is Email, Password, Sign in, Forgot password; focus is visible on each.
- [ ] Header: Tab reaches Searches, Leads, the organization switcher and Sign out in reading order.
- [ ] Organization switcher: opens on Enter, focus lands on the current organization, arrows move,
      Enter switches, Escape closes and returns to the switcher.
- [ ] New search: fields, Refresh allowance, Run search and Cancel in reading order; nothing runs
      while only typing.
- [ ] Live results: checkboxes, View business, Discover social links, Save lead, Close in reading
      order; the focus ring is visible on each; a row that disappears does not strand focus.
- [ ] Bulk-save dialog: focus enters it, Tab and Shift+Tab stay inside, Escape and Cancel return
      to Save selected, Confirm saves once.
- [ ] Lead pages: list, detail, Edit, Cancel, Save, Delete and its dialog, in reading order.
- [ ] History filters: Apply, Enter in the text field and Clear filters.

Announcements, with a screen reader (name it in the environment line):

- [ ] Allowance refresh: one completion message is spoken, not repeated on typing.
- [ ] Selection count: changing the selection or the filters speaks the new count once, and the
      count says how many selected rows the filters hide.
- [ ] Social check: Checking, then the result, is spoken once; "Link found - not verified",
      "No link found on the checked homepage", "Failed" and "Not checked" are distinguishable.
- [ ] Bulk save and single save: one outcome message is spoken; focus moves to the result heading
      after a bulk save.
- [ ] Form errors (empty Search, too-long note): the error is spoken with the field.
- [ ] Dialogs: the title is spoken on open.

Narrow screens, by eye:

- [ ] At 320 and 360 CSS pixels every page of the Search and Lead flows is readable and operable
      with no sideways page scroll and no clipped notice, with long references, queries and notes.
- [ ] At 200 percent browser zoom the dialogs' buttons and the forms' errors stay reachable.

Not run in the task that shipped this checklist: nothing above was performed by a person.
