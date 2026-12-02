# Q-053 - Lab island retention on same-page navigation

- **Status:** Implemented
- **Tier:** 2 - every Quant.Bff lab hosting page changes (rule 1), which is Tier 2 by Q-047's rule
  (tech-lead).
- **Services:** Quant (Quant.Bff: `Components/Pages/Labs/*.razor`; Quant.Web: `Labs/LabSession.cs`,
  `Labs/Lab01Distributions/Lab01Session.cs`, every `Labs/Lab*/Lab*Lab.razor`; `test/Quant/perf/`),
  docs/Quant/spec
- **Architecture docs:** docs/Architecture/quant/lab-framework.md, docs/Architecture/quant/status.md,
  docs/Architecture/quant/labs/lab01..lab12

## Problem

1. Every `Lab*Lab.razor` is written to be kept across a same-page navigation: `OnInitialized` opens the
   session; `OnParametersSet` returns when `Query == _lastQuery`, else calls `Reopen(Query)`, which live
   asks for a cross-fade and leaves the fill to the frames (`Lab11Lab.razor:200-242`,
   `LabSession.cs:324-336`, `Lab01Session.cs:331-343`; DEC-54).
2. The islands carry no `@key` (`DupireAndLocalVolatility.razor:27`, the same in all twelve pages). In
   ASP.NET Core's `WebRootComponent.UpdateAsync` (`WebRootComponentManager.cs`) a root component without
   a key is **re-created** when its parameters change and **not updated** when they are equal; with a
   key the same instance always gets the new parameters. So a navigation to another query re-creates
   the island - what Q-038 logged (`OnInitialized` again, `stageLive=False`) - and the bare path to the
   bare path (`Query` null to null) reaches nothing (tech-lead, read on the source's main branch).
3. The reopen cases (`measure.mjs` `reopen()`, x6, Release), navigation to final draw / longest task:
   LAB03 778.9 / 651.4, LAB04 774.3 / 664.0, LAB05 881.2 / 725.9, LAB06 1 143 / 926.7, LAB08 1 551 /
   1 377, LAB09 801.4, LAB10 1 009.5, LAB11 1 681 (DEC-410), LAB12 1 391.1 / 1 223.6 ms, against
   1 100 / 950 ms; LAB08, LAB11, LAB12 are residuals (DEC-355, DEC-379).
4. Even a kept island would not reset from the menu: `Reopen` compares the raw query with
   `LastAppliedQuery` and `CanonicalQuery` (`LabSession.cs:326-331`). Opened at the bare path,
   `LastAppliedQuery` is "" and `Reopen("")` is false whatever the state; opened from a link and now at
   the defaults, "" never equals `CanonicalQuery` (it always has `v` and `s`, `LabLink.cs:28-31`), so it
   re-opens to the same state.
5. The one reopen a user reaches is the Labs menu's entry for the current lab (`MainLayout.razor:46`,
   the bare path), and Back after it; tabs are full loads before live, `preventDefault` live (DEC-314).

## Outcome

- On LAB01-LAB12 every same-page navigation reaches the same island instance's `OnParametersSet`, and
  the session alone decides whether it re-opens (DEC-427).
- At x6 every lab's reopen case meets 1 100 ms to final draw and 950 ms longest task, or is a named
  residual in DEC-427's close-out (DEC-180).
- lab-framework.md and `measure.mjs` describe the keyed island, not Q-038's reading.

## Out of scope

- DEC-54's prerender: an enhanced-navigation request gets the same complete HTML as a crawler (rule 7);
  a fetch-dominated reopen is a residual and a product-owner question, not this spec.
- A session cache or handover kept across page leaves (rule 6); `NavigationManager.LocationChanged`
  (the island never reads its state from `NavigationManager`); a compute worker or AOT (status.md,
  *Deferred*); LAB11's release and drag residuals (DEC-355, DEC-410).
- Tabs' full-load navigation (DEC-314); the menu's `aria-current` marker.

## Contracts

No `*.Sdk`, endpoint, link key, `StageLayout` or CSP change. Public members keep their signatures.

### Behaviour (B)

- **B1.** A same-page navigation to a lab's path with another query keeps the island and its live stage;
  the new state comes from `Reopen` with `Transition.CrossFade` (instant under reduced motion), the
  controls stay enabled, the server SVG is never shown again, and the final state equals a full load of
  the same URL except the playback speed, which is kept (UX-13, DEC-54; product-owner).
- **B2.** The menu's own lab entry from a changed state re-opens at the defaults - the bare path's
  canonical state - keeping the playback speed; seed, progress and values go to the defaults, however
  the lab was entered. Scroll to top, h1 focus and menu close are as on any navigation; the h1 gets
  focus on a same-path navigation too, which `FocusOnNavigate` does not do (F8); a URL the lab writes
  for its own state never moves focus (product-owner).
- **B2a.** A re-open is a no-op exactly when the incoming query, parsed and adjusted as an opening would
  apply it, formats to the current `CanonicalQuery`.
- **B3.** Back after B2 re-opens the earlier state by the same path (replaceState left it in the entry,
  DEC-66), under the same gate (product-owner).

### The fix (F)

1. Each lab page in `Components/Pages/Labs/` gives its island a constant per-lab key:
   `<Lab11Lab @key="Lab11.Slug" Query="@_query" @rendermode="InteractiveWebAssembly" />`, and so on for
   LAB01-LAB12 (`LabNN.Slug`, DEC-237); the prerender stays the same HTML per URL.
2. `LabSession.Reopen` decides by B2a: a private helper applies the incoming link as `OpenFrom` would -
   `AdjustLink`, the progress clamp, progress pinned for a lab without progress - and compares
   `LabLink.Format` of it with `CanonicalQuery`. The private `Lab01Session.Open(LinkParseResult, string?,
   double)` side gets the same in `Lab01Session.Reopen`. `LastAppliedQuery` stays, deciding nothing.
3. Every `Lab*Lab.razor`'s `OnParametersSet` drops the `_lastQuery` guard and calls `Reopen(Query)` on
   every parameter set; the same mechanical edit in each file.
4. The live cost left after rules 1-3 is fixed where G2 measures it, in shared code (`LabSession`,
   `LabStageFrame` or a computation's `Retarget`), with a per-lab hook only if needed; the G3 commit
   names the place before code.
5. If G1 shows `blazor.web.js` sends no update for an unchanged marker even with a key, the spec goes
   back to tech-lead before any alternative.
6. No session cache or handover type is built.
7. The server prerender stays as DEC-54 says, with no branch on an enhanced-navigation header.
8. Every `Lab*Lab.razor`'s `OnParametersSet` after the first (for a keyed root component only a
   navigation sets parameters; the lab's own `replaceUrl` is no navigation) asks for
   `LabStageInterop.FocusHeading()` after the next render, once the stage module is loaded, whether
   `Reopen` re-opened or not; the same mechanical edit in each file.

### Start gate (G)

- **G1.** Before any other code, on a Release publish, LAB01-LAB12, scratch (never committed), before
  and after rule 1: the island marker's `key` in the fetched HTML for two queries and none; a `window`
  sentinel set before the navigation and read after it (a full load clears it); browser-only counts of
  instances, `OnInitialized` and `OnParametersSet` with old and new `Query`, and whether `Reopen` ran and
  what it returned; whether `blazor.web.js` sent an update for the bare-path to bare-path navigation.
- **G2.** After rules 1-3, each lab's reopen split from its trace: the fetch (a local, unthrottled lower
  bound), the DOM merge, `OnParametersSet` with `OnOpened`, the Blazor render, `Retarget`, the first
  fill and snapshot, the draw. Scratch, or in `measure.mjs` where M1 needs it.
- **G3.** A spec commit records G1-G2 per lab, confirms or refutes Problem 2, and names rule 4's place
  (or "none needed").

### Measurement (M)

- **M1.** `reopen()` omits the `?` when `to` is empty; new cases `l1-reopen-default` (another seed);
  `l3-reopen-menu` and `l11-reopen-menu` open the bare path, make a settled change through a control,
  then click `a[href="<lab path>"]` in the Labs menu (B2); `l3-reopen-back` then calls `page.goBack()`
  (B3). `measure.mjs:1400-1402` and the perf README's reopen rows say what G3 found.
- **M2.** After the fix, x6, Release, 3 repeats, median, `l4-reopen-default` as the same-session
  control: `l1-reopen-default`, `l2-reopen-10k`, `l3-reopen-default` .. `l9-reopen-default`,
  `l10b-reopen-default`, `l11-reopen-default`, `l12-reopen-default`, M1's menu and back cases, and
  `l3-memory-retained` (`l2-reopen-5m` optional). Gate 1 100 ms to final draw and 950 ms longest task on
  the same trace; a miss is a named residual (DEC-427, DEC-180). Under an hour, x6 only.
- **M3.** Scratch counters: after the fix no lab makes a second island instance on any M2 case, and B2
  at the defaults re-opens nothing on both entry routes (bare path, link).

## Domain

No aggregate, persistence or migration.

## Acceptance

```
Kmg.Lumini.Quant.Web.UnitTests  (LabSessionTests.cs with ModeSession/ModeLab; Lab01SessionTests.cs)
- Reopen_EmptyQueryAfterChangeFromBarePathOpen_ReopensAtDefaultsKeepingSpeed  (B2, F2; both files)
- Reopen_EmptyQueryAtDefaultsOpenedFromLink_ReturnsFalse                      (B2a; both files)
- Reopen_QueryCanonicallyEqualToCurrentState_ReturnsFalse                     (B2a; both files)
- Reopen_EarlierQueryAfterReset_ReopensEarlierState                           (B3; both files)
- Reopen_WhenLive_DoesNotFillSynchronously      (B1, characterisation; LabSessionTests.cs)
- Reopen_WhenLive_AsksForCrossFade              (B1, characterisation; LabSessionTests.cs)
- every existing Reopen_* test stays green, except where B2a decides otherwise: SameQueryAgain_DoesNotReopen
  (Lab01SessionTests) keeps only its canonical-equal assertion and expects a re-open for the earlier
  link; Lab10SessionTests.Reopen_ClearsTabProgressMemoryAndHeldAxes and
  Lab06StageFrameTests.Step_AfterReopen_UsesFittedMax reopen a query that differs canonically

Kmg.Lumini.Quant.Bff.IntegrationTests
- Get_EveryLab_IslandMarkerHasConstantComponentKey   (F1: two queries and none, key non-empty and equal)
- Get_EveryLab_EnhancedNavigationAccept_SameHtml       (F7: "blazor-enhanced-nav=on" in Accept changes nothing)
```

Rule 4 adds one test per changed member, named at G3. F3 has no component test (no bUnit in
`test/Quant`); M3 and the manual checks cover it. Perf and manual (main agent, Release, Production, CSP
enforced): G1-G2 in *Review*; M2's table before and after; M3; B1-B3 by hand on LAB03 and LAB11 at 320
and 1280 px - no SVG flash, controls enabled, cross-fade, focus on the h1 after the menu click and after
Back (F8), a slider keeps focus after its change, no console error.

## Architecture docs at merge

- `quant/lab-framework.md`: *The island and its prerender* - the keyed island and why (Problem 2), B2a
  in place of "differs from the last applied query and from the current canonical one", the "as
  measured" paragraph gone; *`Lab01Session`* likewise; the wrong "fills synchronously above the level"
  corrected (nothing is computed above it, DEC-54).
- `quant/status.md`: the "Island retention" marker removed (it also says "above the level").
- `quant/labs/lab01..lab12`: each *Performance* reopen line at M2's value; LAB08, LAB11, LAB12
  residuals closed or kept with the new value.

## Plan

1. **Start gate, before (main agent):** G1 on a Release publish of the spec branch before any code -
   the marker keys, sentinel, counts and update for LAB01-LAB12 as they are; the findings go into the
   briefs, and a spec commit first if Problem 2 is refuted (rule 5).
2. **Wave 1, three zones in parallel:** the Bff pages and host tests (F1, F7); the sessions and the
   twelve islands (F2, F3); the perf tool (M1).
3. **Start gate, after (main agent):** G1 again and G2 on a Release publish of wave 1; G3's spec commit
   names rule 4's place or "none needed", and the members and tests task 4 changes.
4. **Wave 2:** rule 4's fix, only if G3 names one.

The review round (`/implement`) runs M2, M3 and the manual checks. No migration, no SDK contract, no
deployment order.

## Tasks

Wave 1: 1, 2, 3 - Wave 2: 5 (4 dropped at G3)

- [x] 1. Bff: a constant `@key="LabNN.Slug"` on the island in every `Components/Pages/Labs/*.razor`
  (F1); tests `Get_EveryLab_IslandMarkerHasConstantComponentKey`,
  `Get_EveryLab_EnhancedNavigationAccept_SameHtml` - Depends on: none - Mechanical: yes
- [x] 2. Web: `LabSession.Reopen` and `Lab01Session.Reopen` decide by B2a (F2), every `Lab*Lab.razor`'s
  `OnParametersSet` without the `_lastQuery` guard (F3); tests
  `Reopen_EmptyQueryAfterChangeFromBarePathOpen_ReopensAtDefaultsKeepingSpeed`,
  `Reopen_EmptyQueryAtDefaultsOpenedFromLink_ReturnsFalse`,
  `Reopen_QueryCanonicallyEqualToCurrentState_ReturnsFalse`,
  `Reopen_EarlierQueryAfterReset_ReopensEarlierState` (each in `LabSessionTests.cs` and
  `Lab01SessionTests.cs`), `Reopen_WhenLive_DoesNotFillSynchronously`,
  `Reopen_WhenLive_AsksForCrossFade` (`LabSessionTests.cs`) - Depends on: none
- [x] 3. perf: `reopen()` without `?` for an empty `to`, `l1-reopen-default`, `l3-reopen-menu`,
  `l11-reopen-menu` (bare path, control change, menu click), `l3-reopen-back` (`page.goBack()`), the
  `measure.mjs:1400-1402` comment and README rows (M1) - Depends on: none
- [x] 4. Rule 4's live-cost fix at the place G3 names, with the tests G3 names; dropped if G3 says
  "none needed" - Depends on: 1, 2 - **Dropped:** G3 says none needed (*Review*).
- [x] 5. Web: every `Lab*Lab.razor` focuses the h1 after a navigation's parameter set (F8, B2, B3);
  covered by the manual checks (no bUnit) - Depends on: 2 - Mechanical: yes

## Review

### Start gate

- **G1 before** (Release, Production, Chrome 156, `5f54b50c`): the marker's `key` is
  `{"locationHash":"90F3...:23","formattedComponentKey":""}` for every query; on LAB01-LAB12 a
  `Blazor.navigateTo` to `?s=7` and back to the bare path keeps the `window` sentinel (no full load) and
  replaces the stage canvas element - the island is re-created. Problem 2 confirmed.
- **G1 after** (wave 1, `87791eb2`): `formattedComponentKey` is the lab's slug; on LAB01-LAB12 both
  navigations keep the sentinel and the same canvas element - the island is kept. No scratch C# counter
  was needed: the canvas element's identity is the instance (a re-created island renders a new one).
- **G2/G3:** M2 (below) meets the gate on every lab with the longest task 156-624 ms, so no live-cost
  fix is needed: task 4 dropped (rule 4, "none needed").
- **Focus** (manual, LAB03 and LAB11, before and after): a menu click to another lab focuses its h1, a
  menu click to the current lab leaves focus on the menu toggle - `FocusOnNavigate` acts on a path
  change only. B2's "h1 focus" kept and made true by F8 (product-owner, Q12); task 5 added.

### Round 1

Mode `review=none` (owner's default): `security-reviewer` only, selected by the `*.Bff` pages. Round 1 on
`5a923230..1b093a21`: PASS, no findings - a constant `@key` on each island, the re-open decision on the
same `LabLink.Parse` and `AdjustLink`, and the existing `focusHeading` import; no route, CSP, cookie or
served JS change. No round 2.

Manual (headless Chrome, Release, Production, `1b093a21`): LAB03 and LAB11 at 320 and 1280 px, light and
dark - the island kept, no SVG shown during the reopen, no disabled control, scroll at the top, focus on
the h1 after the menu click and after Back, Back back at `?s=7`, no console error; a slider keeps focus
after its change wrote the URL. The cross-fade itself was not inspected frame by frame.

### Results

M2, x6, Release, Production, 3 repeats, `87791eb2`; navigation to final draw / longest task, ms, each
repeat; before = the last recorded value (spec in brackets), other sessions:

| Case | After | Median | Before |
|---|---|---|---|
| `l1-reopen-default` | 404.9/212.8, 390.6/221.1, 388.5/215.0 | 390.6/215.0 | - (new) |
| `l2-reopen-10k` | 473.1/203.5, 457.5/222.6, 475.9/191.5 | 473.1/203.5 | - |
| `l3-reopen-default` | 494.4/218.5, 438.1/196.8, 464.0/220.4 | 464.0/218.5 | 778.9/651.4 (Q-014) |
| `l3-reopen-menu` | 557.3/197.7, 567.9/199.7, 540.7/189.9 | 557.3/197.7 | - (new) |
| `l3-reopen-back` | 334.6/188.8, 312.4/160.2, 324.0/156.4 | 324.0/160.2 | - (new) |
| `l4-reopen-default` (control) | 1036.1/624.6, 457.3/235.3, 458.7/258.1 | 458.7/258.1 | 774.3/664.0 (Q-017) |
| `l5-reopen-default` | 643.9/269.3, 820.1/384.2, 697.1/294.1 | 697.1/294.1 | 881.2/725.9 (Q-020) |
| `l6-reopen-default` | 824.1/250.2, 922.3/330.7, 790.2/240.3 | 824.1/250.2 | 1 143/926.7 (Q-022) |
| `l7-reopen-default` | 1015.0/202.5, 1064.8/258.7, 973.4/185.7 | 1015.0/202.5 | - |
| `l8-reopen-default` | 944.8/353.3, 902.1/315.0, 774.8/247.7 | 902.1/315.0 | 1 551/1 377 (Q-029) |
| `l9-reopen-default` | 466.6/258.3, 453.2/261.3, 479.6/245.3 | 466.6/258.3 | 801.4 (Q-031) |
| `l10b-reopen-default` | 558.4/261.3, 601.8/364.5, 561.4/290.1 | 561.4/290.1 | 1 009.5 (Q-035) |
| `l11-reopen-default` | 998.6/262.9, 957.5/234.8, 967.3/217.1 | 967.3/234.8 | 1 681 (Q-046) |
| `l11-reopen-menu` | 542.9/175.6, 580.0/203.7, 544.7/193.9 | 544.7/193.9 | - (new) |
| `l12-reopen-default` | 812.8/393.1, 738.5/336.4, 833.7/380.4 | 812.8/380.4 | 1 391.1/1 223.6 (Q-043) |
| `l2-reopen-5m` (optional) | 8949.3/414.2, 8879.1/405.9, 9044.4/511.4 | 8949.3/414.2 | - |

`l2-reopen-5m` is above LAB02's level: the live fill takes 252 hold frames by design (DEC-54), its
longest task under 950 ms. `l3-memory-retained`, x1: 172.7 after, 145.0 before (same session; WebAssembly
memory 165.6 MB, JS heap peak 7.1 MB, renderer private bytes 255.5 MB) - the retained island keeps the
earlier run's buffers, inside ENG-65's 256 MB for JS heap plus linear memory. M3: no second instance on
any lab (G1 after); B2a at the defaults by the unit tests.

## Open questions

- Q1: tier? Tier 2 - all Bff lab pages change; decided by tech-lead (Q-047's rule).
- Q2: why is the island re-created? No `@key`: changed parameters re-create a root component, equal ones are skipped (Problem 2); decided by tech-lead from ASP.NET Core source, confirmed at G1.
- Q3: how B2 reaches the island (null to null)? A constant per-lab `@key` (F1), not `LocationChanged` or a stamp; default proposed by tech-lead (one state input, same HTML per URL).
- Q4: when is a re-open a no-op? Canonical comparison (B2a, F2), guard removed (F3); default proposed by tech-lead (spec review 1, spec-reviewer SR-1/SR-2).
- Q5: skip the prerender's fill on enhanced navigation? No (F7); decided by tech-lead (DEC-54).
- Q6: session cache across navigations? Not built (F6); decided by tech-lead (memory, a new pattern).
- Q7: the menu's own lab entry - reset or no-op? Reset at defaults keeping speed, normal focus and scroll (B2, B3); default proposed by product-owner (a link loads its URL), DEC-427.
- Q8: what the user sees? Live cross-fade, no SVG, controls enabled (B1); decided by product-owner (UX-13, DEC-54).
- Q9: gate and residuals? 1 100 / 950 ms on every lab, misses named under DEC-180; decided by product-owner, DEC-427.
- Q10: re-measure scope? M1-M3, LAB01, menu and back cases added; default proposed by tech-lead (perf scope habit).
- Q11: old tests that reopen the current state (LastAppliedQuery dedupe)? Rewritten to B2a: canonical-equal is a no-op, an earlier link re-opens; main agent at task 2, following B2a (tech-lead).
- Q12: same-path navigation leaves focus on the menu toggle (FocusOnNavigate acts on a path change only) - accept or focus the h1? Focus the h1, never on the lab's own URL writes (F8, task 5); decided by product-owner (B2 as written, consistency with every navigation).
