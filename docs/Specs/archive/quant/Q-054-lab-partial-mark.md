# Q-054 - Lab partial mark

- **Status:** Implemented
- **Tier:** 1, with a Plan
- **Services:** Quant (Quant.Web: `Labs/LabNotice.cs`, `Labs/LabNotices.razor`, `Labs/LabSession.cs`,
  `Text/LabText.cs`, every `Lab*Lab.razor`), docs/Quant/spec
- **Architecture docs:** docs/Architecture/quant/lab-framework.md, docs/Architecture/quant/status.md

## Problem

ENG-04 says a computation error leaves the last valid view on show, "marked as partial, with the
reason". The sessions track it - `LabSession.IsPartial` (`Labs/LabSession.cs:209`) and
`Lab01Session.IsPartial` (`Lab01Distributions/Lab01Session.cs:224`) - but no page reads it except
the frame's `keepRunning` (for example `Lab01Lab.razor:407`), so a failed computation leaves the
last view with no mark. Q-032 put this out of scope for LAB01-LAB09 and required it of LAB10-LAB12
(its consumer rule C6, DEC-268); none of them built it either. A `LabSession` computation that
fails before any complete result (`_complete` null, `DrawState` `NotComputed`,
`LabSession.cs:224-227`) shows DEC-54's empty stage, which looks like "not computed yet".

When the frame callback itself throws, the page sets `Playback.Fail("stage-error")`
(`Lab01Lab.razor:414-420`, the same in every lab) and the stage module stops the stage for good;
nothing on the page says so.

Each page composes its notices itself (`_startFailed ? [.. _session.Notices,
LabNotice.StartFailure] : _session.Notices`, twelve copies), and `LabNotices.razor` gives every
notice a Dismiss button.

## Outcome

On every lab page, LAB01-LAB12, with or without a playback bar, an inline notice above the stage
with no Dismiss button says what went wrong: "Partial result: ..." while the last complete view
stays after a failure, "No result: ..." after a failure with nothing to show, and "The interactive
view stopped working. ..." after the stage stops. The first two go once a computation succeeds;
the third stays until the page reloads. Neither appearing nor going renders the island.

## Out of scope

- **Lab-specific reasons.** No engine classifies its failures; every lab uses DEC-268's fallback
  reason (DEC-428). A lab spec that classifies its failures adds its reasons then.
- **Playback controls while failed or stopped.** Play, Step, the scrubber and the panel behave as
  today.
- **A ui-check case or a failure hook in shipped code.** The page wiring is checked by hand with a
  scratch patch (*Acceptance*).
- **`Lab01Session`.** Unchanged: it throws on a failed first computation
  (`Lab01Session.cs:186-190`), so it always has a last view when it fails later and never has
  the no-result state.

## Contracts

No `*.Sdk` change. Quant.Web's shared surface:

- `LabNoticeKind` gains `Partial`, `NoResult` and `StageStopped`.
- `LabNotice.Dismissible` (bool, derived from the kind): false for the three new kinds, true for
  the others.
- `LabNotice.Partial`, `LabNotice.NoResult`, `LabNotice.StageStopped`: static instances, as
  `LabNotice.StartFailure`, with the texts of rules 1, 2 and 6 from `LabText`.
- `LabNotice.Shown(IReadOnlyList<LabNotice> link, bool startFailed, bool stageStopped,
  bool partial, bool noResult)`: the list a page shows (rule 4).
- `LabNotice.SameSequence(IReadOnlyList<LabNotice> a, IReadOnlyList<LabNotice> b)`: true for the
  same reference or element-wise equal lists (rule 10).
- `LabNotice.FocusAfterDismiss(IReadOnlyList<LabNotice> shown, LabNotice dismissed)`: the notice
  whose Dismiss gets focus, or null for the h1 (rule 9).
- `LabNotices.Show(IReadOnlyList<LabNotice> notices)`: renders the component alone (rule 10).
- `LabSession.IsFailedWithoutResult`: `Playback.State == Failed`, a failed key, and `_complete`
  null - `IsPartial`'s counterpart.
- `LabText.PartialNotice`, `LabText.NoResultNotice`, `LabText.FailureFallbackReason`,
  `LabText.StageStoppedNotice`.

## Domain

No aggregate, no migration. Rules (`LabNotice`, `LabNotices`, `LabSession`, every lab page):

1. **Partial text.** "Partial result: " + `FailureFallbackReason` ("the calculation could not
   finish for these values") + ". Showing the last complete view; change a value to try again."
   (DEC-268, DEC-428).
2. **No-result text.** "No result: " + `FailureFallbackReason` + "; change a value to try again."
   The stage keeps DEC-54's not-computed state (DEC-430).
3. **Every lab.** The marks show on every lab page, with or without a playback bar; the bar shows
   no mark (DEC-428).
4. **Order.** `Shown` returns the link notices in session order, then `StartFailure` when
   `startFailed`, then one failure notice: `StageStopped` when `stageStopped`, else `Partial` when
   `partial`, else `NoResult` when `noResult`. With nothing to add it returns `link` itself.
5. **Stage stopped first.** With `stageStopped` the partial and no-result notices are not shown:
   changing a value cannot recover a stopped stage (DEC-429).
6. **Stage-stopped text.** "The interactive view stopped working. Reload the page to try again."
   (DEC-429).
7. **Not dismissible.** `LabNotices` renders the Dismiss button only for a `Dismissible` notice;
   `data-notice` is `partial`, `no-result` or `stage-stopped` for the new kinds.
8. **Announced once** (amended by review UX-1, tech-lead). The notices wrapper is always rendered
   as the live region - `role="status"`, `aria-atomic="false"`, `mt-0` and zero height when empty
   - and a notice carries no role of its own, so an added notice is read once; no `LabLiveRegion`
   announcement, and `@key` per notice keeps an unchanged notice's element.
9. **Focus after Dismiss** (amends Q-025 F10). `FocusAfterDismiss` returns the next dismissible
   notice after the dismissed one, else the nearest dismissible one before it, else null; on null
   focus moves to the lab's h1 even while a non-dismissible notice stays.
10. **Render on change only.** Each page's `Notices` is one `LabNotice.Shown(...)` call (LAB01
    passes `noResult: false`). In `Frame`, before `_readouts?.Flush()`, a page calls
    `_notices?.Show(Notices)` only when `IsPartial` or `IsFailedWithoutResult` differs from the
    value its last render of the row saw; `Show` re-renders only when `SameSequence` is false
    against the list it last rendered, and never renders the island (Q-012).
11. **Stage stopped.** The frame's catch, after `Playback.Fail(StageErrorReason)` and
    `_playbackBar?.Refresh()` where the page has a bar, sets the page's `_stageStopped` and calls
    `_notices?.Show(Notices)` before the rethrow; `_stageStopped` stays true while the island
    lives, a same-page navigation (Q-053) included.

## Acceptance

```
Kmg.Lumini.Quant.Web.UnitTests (Labs/NoticeTests.cs)
- Partial_Text_IsFallbackSentence                                   (1)
- NoResult_Text_IsFallbackSentence                                  (2)
- StageStopped_Text_IsReloadSentence                                (6)
- Shown_NothingAdded_ReturnsLinkNoticesInstance                     (4)
- Shown_StartFailed_AppendsStartFailureAfterLinkNotices             (4)
- Shown_Partial_AppendsPartialLast                                  (3, 4)
- Shown_NoResult_AppendsNoResultLast                                (4)
- Shown_StartFailedAndPartial_OrdersLinkThenStartFailureThenPartial (4)
- Shown_StageStoppedAndPartial_ShowsStageStoppedOnly                (5)
- Shown_StageStoppedAndNoResult_ShowsStageStoppedOnly               (5)
- Dismissible_NewKinds_AreFalse                                     (7)
- Dismissible_LinkAndStartFailureKinds_AreTrue                      (7)
- FocusAfterDismiss_DismissibleAfter_ReturnsNext                    (9)
- FocusAfterDismiss_OnlyPartialAfter_ReturnsPreviousDismissible     (9)
- FocusAfterDismiss_NoDismissibleLeft_ReturnsNull                   (9)
- SameSequence_NewListEqualNotices_ReturnsTrue                      (10)
- SameSequence_PartialAdded_ReturnsFalse                            (10)
- SameSequence_SameNoticesOtherOrder_ReturnsFalse                   (10)
- SameSequence_BothEmpty_ReturnsTrue                                (10)

Kmg.Lumini.Quant.Web.UnitTests (Labs/LabSessionProgressModeTests.cs)
- IsFailedWithoutResult_FailBeforeFirstComplete_IsTrue              (2)
- IsFailedWithoutResult_FailAfterComplete_IsFalse                   (2)
- IsFailedWithoutResult_LaterSuccess_IsFalse                        (2)
```

**Hand check** (rules 7, 8, 10, 11; decided by tech-lead). A scratch patch, never committed: the
lab's step throws `InvalidOperationException` on a sentinel parameter value inside the session's
step catch (partial; above the work level before the first complete frame, no result), and
`Frame` throws on a second sentinel inside its try, before `_readouts?.Flush()` (stage stopped).
Under the AppHost on LAB02 (bar) and LAB11 (no bar), check: the notice sits above the stage with
no button; a second failing change keeps the same element and is not announced again; it goes on
a value change; the island renders neither when it appears nor when it goes (a temporary log in
`OnAfterRender`); the stage-stopped notice replaces it and survives a same-page navigation;
Dismiss on a link notice focuses the h1 while the failure notice stays. Revert with
`git checkout -- src/`, check `git diff --stat src/` is empty, and put the patch's few lines and
the outcomes in `Review`.

## Architecture docs at merge

- `quant/lab-framework.md`: *Shared controls, readouts and feedback* gains the notice kinds,
  `Shown`, the order and the not-dismissible focus rule (F10 amended); the Q-032 consumer line
  "ENG-04's partial mark as an inline `LabNotice`" points to it; *No control renders the island*
  gains `LabNotices.Show` and `SameSequence`.
- `quant/status.md`: the bullet "ENG-04's partial mark on LAB01-LAB09" is removed, an Implemented
  line added.

## Plan

1. The shared surface (task 1): `LabNoticeKind`'s new kinds, `LabNotice`'s statics, `LabText`'s
   texts, `LabNotices.razor` (Dismissible, `Show`, focus via `FocusAfterDismiss`, the h1 when no
   dismissible notice is left), `LabSession.IsFailedWithoutResult`, with every unit test of
   `Acceptance`. No page changes: each page's existing `Notices` expression still compiles.
2. The pages (tasks 2 and 3, in parallel): each `LabNNLab.razor` gets the `@ref` to its
   `LabNotices`, `Notices` as one `LabNotice.Shown(...)` call, the flip check in `Frame` (rule 10)
   and the catch's `_stageStopped` (rule 11). Split by lab number so the two never touch one file.

The hand check (*Acceptance*) runs in the review round on the finished branch, not as a task.

## Tasks

Wave 1: 1 - Wave 2: 2, 3

- [x] 1. Shared notice surface: `LabNoticeKind.Partial`/`NoResult`/`StageStopped`,
  `LabNotice.Dismissible`/`Partial`/`NoResult`/`StageStopped`/`Shown`/`SameSequence`/
  `FocusAfterDismiss`, `LabText.PartialNotice`/`NoResultNotice`/`FailureFallbackReason`/
  `StageStoppedNotice`, `LabNotices.razor` (rules 7-10: Dismiss only when dismissible,
  `data-notice` names, `Show`, focus target, h1 when no dismissible notice is left), and
  `LabSession.IsFailedWithoutResult`. Tests: every `NoticeTests.cs` name and the three
  `IsFailedWithoutResult_*` names in `LabSessionProgressModeTests.cs` from `Acceptance`.
  Depends on: none
- [x] 2. LAB01-LAB06 pages (`Lab01Lab.razor` .. `Lab06Lab.razor`): `@ref` to `LabNotices`,
  `Notices` via `LabNotice.Shown` (LAB01 `noResult: false`), the `Frame` flip check before
  `_readouts?.Flush()` (rule 10), the catch's `_stageStopped` and `Show` (rule 11). No new tests
  (page wiring, hand-checked). Mechanical: yes. Depends on: 1
- [x] 3. LAB07-LAB12 pages (`Lab07Lab.razor` .. `Lab12Lab.razor`), as task 2; LAB11 and LAB12 have
  no playback bar, so their catch calls `Show` after `Playback.Fail` (rule 11). No new tests.
  Mechanical: yes. Depends on: 1

## Review

Round 1 (`7b88b932..fecddac2`, review=full: code, UI, UX; app at the spec head under the
AppHost): code PASS, UI PASS (notice row measured 320-1920 px, both themes; ui-check 1 227 cases
green). Round 2 (`fecddac2..bae14a16`, UX only, from the code): PASS, UX-1 closed.

| ID | Severity | Place | Problem | Disposition |
|---|---|---|---|---|
| UX-1 | major | `LabNotices.razor` | a failure notice inserted mid-session with its own `role="status"` and text is not reliably announced | fixed in bae14a16: the wrapper is the always-rendered live region, no role per notice (rule 8 amended ed3f7437, tech-lead) |

Hand check (rules 7, 8, 10, 11), after bae14a16. Scratch patch, reverted, never committed:
`Lab02RunComputation.Fill` / `Lab11RunComputation.Fill` throw when `Run.Seed.Value == 0x13 &&
OperatingSystem.IsBrowser()`; `Lab02Lab`/`Lab11Lab` `Frame` throws when `_session.Seed.Value ==
0x14` before `_readouts?.Flush()`; `OnAfterRenderAsync` logs "Q054 island render".

- LAB02 (bar): empty wrapper 0 px tall, margin-top 0. A same-page navigation to `s=00000013` gave
  "Partial result: ..." as one child added to the same wrapper (MutationObserver: 1 add), no
  button, no role, above the stage with its edges. A second failing change (sequences +1) kept the
  element (0 adds). New seed removed it (1 removal) with no island render logged. A fresh load
  above the work level with `s=00000013` gave "No result: ...". `s=00000014` gave the
  stopped-stage notice; it stayed through a same-page navigation, and Dismiss on the version
  notice moved focus to the h1 while it stayed.
- LAB11 (no bar): a seed change without noise computes nothing, so `s=00000013` then σ0 +1 gave
  "Partial result: ..." from a frame, no button, no role, the stage's edges; `s=00000014` gave the
  stopped-stage notice, kept through a same-page navigation.
- Not checked: a real screen reader (the announcement is inferred from ARIA and the single add).

## Open questions

- Mark on labs with a bar? DEC-268's notice on every lab, none in the bar - product-owner (DEC-428).
- Per-lab reasons? DEC-268's fallback for all - product-owner, the code cannot tell failures apart.
- Order and controls? Link, start failure, then the failure notice; controls unchanged - product-owner.
- Stage error? Own notice without Dismiss, replacing partial - product-owner (DEC-429).
- Failure before any result? "No result: ..." notice, DEC-54 stage kept - product-owner (DEC-430).
- All twelve labs in one spec? Yes, closing Q-032's C6 - product-owner.
- Announcement? `role="status"` only - product-owner, WCAG 4.1.3.
- Where the list is composed? Pure statics on `LabNotice` - tech-lead, `_startFailed` is island state.
- Dismissible? Derived from the kind; focus target a pure static - tech-lead.
- Re-render? `LabNotices.Show` on a flip via `SameSequence`, never the island - tech-lead, Q-012.
- Hand check? Scratch patch with sentinels, reverted; no hook in shipped code - tech-lead.
- Tier? 1 with a Plan - tech-lead, one project.
- Live region (review UX-1)? Always-rendered wrapper as the status region, none per notice - tech-lead.
