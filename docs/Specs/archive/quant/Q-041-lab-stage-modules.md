# Q-041 - The stage module as a core and one module per chart kind

- **Status:** Implemented
- **Tier:** 2 - browser JavaScript under the CSP, the served asset graph, Quant.Web and Quant.Bff tests (decided by tech-lead)
- **Services:** Quant.Web, Quant.Bff (tests only)
- **Architecture docs:** docs/Architecture/quant/lab-framework.md (*The stage module*, *The layout table*, *The bridge*), docs/Architecture/quant/frontend.md (*Quant's script tags*, *Tests*)

## Problem

`src/Quant/Kmg.Lumini.Quant.Web/wwwroot/js/lab-stage.js` is one module of 6 800 lines (309 KB)
holding every chart kind: the shared loop, keys, tweens and painting, and the kinds' sections
(means 2717, paths 2885, intervals 3440, tests 3906, walks 4554, Monte Carlo 5027, Brownian
5678). Each lab adds about 800 lines to it, and per-kind branches to `sameShape` (1451),
`between` (1519), `measure` (1832), `mainYTitles` (1943) and `drawFrame` (2461). Every change
to any lab reads and edits this file, so each lab costs more than the last. Helpers used by
several kinds sit inside one kind's section (`drawPlotAxes` 3254 and `drawPlotText` 3325 in
paths, `drawEndLabels` 3779 in intervals, `drawCaptionRow` in walks).

## Outcome

- `wwwroot/js/lab-stage.js` is a small entry with the same URL and the same nine exports;
  `LabStageInterop` and every C# caller are unchanged.
- `wwwroot/js/lab-stage/core.js` holds everything shared; `wwwroot/js/lab-stage/kinds/` holds
  one file per chart kind. A new lab adds one kind file, two lines in the entry and one
  `Kind*` constant line in core; nothing else in core grows.
- Every page draws pixel-identical canvases to `main`, with no measurable performance
  regression.

## Out of scope

- Any change to what a chart draws, to the layout tables' contents or `StageLayout.Version`.
- Splitting core further (`core/*.js`) - a later change if core itself grows (default proposed
  by tech-lead).
- Lazy loading of kinds; the open drafts Q-030..Q-040 adopt the new files when they rebase.

## Contracts

No `*.Sdk`, endpoint or C# signature changes. The JavaScript contract:

1. **The entry** `js/lab-stage.js` statically imports `./lab-stage/core.js` and each
   `./lab-stage/kinds/<kind>.js`, calls `registerKind(definition)` once per kind in its module
   body, and re-exports core's `start`, `stop`, `invalidate`, `draw`, `replaceUrl`,
   `cancelUrl`, `copyText`, `revealStage`, `focusHeading`. No dynamic `import()`.
2. **A kind module** has `export default { kinds, sameShape, between?, measure?, yTitles?, draw }`.
   `kinds` is an array literal of core's `Kind*` constant names, imported from core
   (`[KindPaths]`). `sameShape` and `draw` are required. `between` is optional: absent, core's
   `betweenPlots` - today's default tail of `between` (1539-1582), body verbatim - serves it
   (LAB01's kinds and means). `measure` is optional: absent, core's generic body (1871-1938,
   verbatim) serves it (LAB01's kinds, paths, means); present, it is the kind's existing
   `measureX(stage, width, chart, fonts)` (intervals, tests, walks, Monte Carlo, Brownian).
   `yTitles` is read only by that generic body: LAB01's kinds, paths and means supply today's
   `mainYTitles` branch; absent, it answers `{ plot: null, secondPlot: null }` as today's
   `default:` does (decided by tech-lead).
3. **Core** owns the stage registry, the single `requestAnimationFrame` loop, the
   `MutationObserver`, the `keydown` listeners, the tips, tokens, tweens' shared part, painting,
   y titles, `yTickLabels` (2089-2106, called only by the generic measure), the tag, glow, ticks,
   the generic `Layout` packing (line ~322), the shared numbers (line ~77) with all nine
   `Kind*` constants, exported, and the top-level `getAssemblyExports` await (73-74). Every kind
   dispatch site uses the registry:
   - `draw`'s allow-list (1037-1043) becomes "the kind is registered"; an unknown kind still
     throws "lab-stage: the layout does not follow the layout table.";
   - `sameShape` keeps "kinds differ -> false" (1452-1455), then calls the kind's `sameShape`;
   - `between`, `measure`, `mainYTitles` and `drawFrame` call the kind's member or core's
     default (rule 2);
   - the one exception: the compact Monte Carlo square in `measure` (1840-1845) stays in core
     verbatim (default proposed by tech-lead).

   A lookup of an unregistered id elsewhere throws `Error("lab-stage: no kind module for kind
   <id>")`; it is reachable only by a programming error, because `draw` rejects unknown kinds
   first. Core never imports a kind; a kind imports only core, never another kind.
4. **Kind files**, named after `StageLayout`: `distributions.js` (kinds 0 and 1, LAB01),
   `paths.js`, `means.js`, `intervals.js`, `tests.js`, `walks.js`, `monte-carlo.js`,
   `brownian.js`.
5. **Imports are relative** (`./`, `../`) everywhere, never absolute or fingerprinted: the
   `<ImportMap>` of Quant.Bff (`App.razor:15`, no custom definition) maps every labelled `.js`
   asset, nested folders included, so each module resolves to one fingerprinted URL and one
   instance (decided by tech-lead).

## Domain

No domain change, no migration. The rules of the move:

6. **Verbatim.** Functions move unchanged. The only edits allowed: `export`/`import`; the
   registry dispatch (rule 3); an inline per-kind branch of `sameShape`, `between`, `measure`
   or `mainYTitles` becoming a named function with its body verbatim (the means and LAB01
   `sameShape` checks, 1465-1467 and 1509-1511, go to their kind files); helpers moved to core
   (rule 8); and shared mutable state - where a kind assigns a module-level `let` of core, core
   gets a setter or the state moves into a shared object (none is known: kinds read `tokens`
   and `wideQuery` through live bindings; `monteCarloRasterCanvas` stays in `monte-carlo.js`). The move task lists every non-verbatim edit in its commit message. No renames,
   no reformatting, no logic change (decided by tech-lead).
7. **Layout tables** go to their kind file unless core or a second kind reads them; then core.
   So `Lab01Layout`, `PathsLayout` and `MeansLayout` stay in core (the generic measure,
   `betweenPlots`, `drawStrip` and means read them); `IntervalsLayout`, `WalksLayout`,
   `MonteCarloLayout` and `BrownianLayout`, with their flag constants, move to their kind files
   (decided by tech-lead). `TestsLayout` stays in core by the same condition - `strokeTestsCurve`,
   shared by tests and Monte Carlo and so in core by rule 8, reads `TestsLayout.PointStride` -
   while the tests flags move to `tests.js` (found by task 1; the rule's own condition, applied
   by the main agent).
8. **Helpers**: a function or constant used by two or more kinds, or by core, lives in core;
   one used by a single kind lives in that kind's file - e.g. `measureIntervals` and
   `intervalsYLabels` to `intervals.js`, `measureTests`, `familiesNotes` and `familiesNote` to
   `tests.js`; `measureSmallPair` is shared and stays in core (default proposed by tech-lead).
9. **C# and test comments** that cite `lab-stage.js <name>` name the file that now holds it
   (`lab-stage/core.js PlotClipPx`, `lab-stage/kinds/brownian.js ...`), in
   `src/Quant/Kmg.Lumini.Quant.Web` and `test/Quant` (decided by tech-lead).
10. **`test/Quant/perf/measure.mjs`** attributes the stage time to every stage module: the
    regex at line 794 matches `/js/lab-stage` followed by `.` or `/`; the bucket label (688)
    and `test/Quant/perf/README.md` name the module graph.
11. **Architecture docs at merge**: `quant/lab-framework.md` *The stage module* (the module
    graph, the registry contract, the relative-import rule, "a new lab adds a kind file"),
    *The layout table* (which file holds each mirror) and *The bridge*; `quant/frontend.md`
    *Quant's script tags* and *Tests*; `08-Testing-Strategy.md`'s Quant.Web.UnitTests
    exception (274-276) now names the source-text guard test.

## Acceptance

```
Kmg.Lumini.Quant.Bff.IntegrationTests (QuantBffHostTests.StageModules.cs)
- Get_Page_ImportMapMapsEveryStageModule            (rule 5: the import map is present, with keys for ./js/lab-stage.js, ./js/lab-stage/core.js and each of the eight kinds, listed explicitly)
- Get_StageModule_IsServedAsJavaScriptUnderThePolicy (Theory over the ten plain URLs; each, and the fingerprinted URL the page's import map gives it: 200, text/javascript, the CSP header; as Get_StaticAsset_CarriesTheContentSecurityPolicy)

Kmg.Lumini.Quant.Web.UnitTests (Labs/StageModulesTests.cs; entry, core.js and kinds/*.js embedded, as app.css is)
- StageModules_EveryStageLayoutKind_HasExactlyOneRegisteredKindModule (rules 1, 2, 4: each name in the kinds literals maps to the StageLayout constant of the same name and value; together they are every Kind* constant except KindIndex, none twice; every kinds file imported and registered by the entry)
- StageModules_Imports_AreRelativeAndCoreImportsNoKind (rules 3, 5: every import specifier starts with ./ or ../; core.js imports no kinds file; a kinds file imports only core.js)
```

If the Development host renders no import map, or one without the nested entries, the
implementer stops and reports (rule 5 is then wrong); no workaround.

**Close-out checks** (a step of `/implement` before the PR, not a review; results recorded in
`Review`):

- **Pixels**: with the `test/Quant/ui-check` Playwright tooling, each lab's default link at
  360 and 1280 px wide, both themes, and `/` and `/labs` with their compact card previews;
  `data-motion=reduce`, one DPR; the hash of each canvas's `getImageData` is equal on `main`
  and on the branch.
- **Performance**: `measure.mjs` (after rule 10) on one lab at x6, 3 repeats, `main` against the
  branch: no measurable regression in the stage-js bucket or the first draw. One cold-cache
  run with "Fast 4G" network throttling records the first-draw delta of the extra module
  round trip as a number, not a gate (default proposed by tech-lead).

Review mode: `review=none` by the owner's default; the close-out checks are the verification.

## Plan

1. The split itself, with the tests that prove the module graph is served and complete - one
   implementer, because every step edits the same new files.
2. The pointers that follow the new file names (C# and test comments, the perf script) -
   mechanical, after the names exist.

No migration, no SDK contract, no deployment order. The architecture docs (rule 11) are written
at close-out; the close-out checks run on the finished branch before the PR.

## Tasks

Wave 1: 1 - Wave 2: 2

- [x] 1. Split `wwwroot/js/lab-stage.js` into the entry, `lab-stage/core.js` and the eight
  `lab-stage/kinds/*.js` by rules 1-8 (verbatim; the commit message lists every non-verbatim
  edit), embed the entry, core and kinds in `Kmg.Lumini.Quant.Web.UnitTests` and add
  `Labs/StageModulesTests.cs` (`StageModules_EveryStageLayoutKind_HasExactlyOneRegisteredKindModule`,
  `StageModules_Imports_AreRelativeAndCoreImportsNoKind`), and add
  `QuantBffHostTests.StageModules.cs` (`Get_Page_ImportMapMapsEveryStageModule`,
  `Get_StageModule_IsServedAsJavaScriptUnderThePolicy`); stop and report if the import map lacks
  the nested entries - Depends on: none
- [x] 2. Point every C# and test comment that cites `lab-stage.js <name>` at the file now holding
  the name (rule 9), and fix `test/Quant/perf/measure.mjs` (regex at 794, label at 688) and
  `test/Quant/perf/README.md` (rule 10) - Depends on: 1 - Mechanical: yes

## Review

Not reviewed: review=none (owner's default).

Close-out checks (branch 11fcafe3 against `main` e0b16458, Development AppHost):

- **Pixels: passed.** 80 canvases - the eight labs' default links and `/` and `/labs` with their
  card previews, 360 and 1280 px, light and dark, `data-motion=reduce`, DPR 1 - each with an
  equal SHA-256 of its `getImageData` on both sides.
- **Performance: passed (tech-lead).** LAB02 `l2-load-10k`, x6, 3 repeats, median [min-max]:
  stage-js 18.1 [16.9-18.2] ms on `main`, 21.3 [17.9-22.1] ms on the branch; first draw 11567
  [10690-11606] ms against 11013 [10953-11554] ms. The +3.2 ms is within the 3-repeat method's
  resolution (the ranges overlap) and under 0.03 % of the first draw, which did not regress.
- **Fast 4G cold cache** (recorded, not a gate): first draw 25604 ms on `main`, 25802 ms on the
  branch, +198 ms and +9 requests (core and the eight kinds).
- During task 1, `TestsLayout` stayed in core by rule 7's own condition (spec commit 7d98fe24).

## Open questions

- Static or dynamic kind imports? Static; `draw` is synchronous and a dynamic import adds a frame without a chart - decided by tech-lead.
- Does `<ImportMap>` map nested modules? Yes, `FromResourceCollection` labels every `.js` under wwwroot; proven by `Get_Page_ImportMapMapsEveryStageModule` - decided by tech-lead.
- Layout tables: in their kind module, beside the code that reads them - decided by tech-lead.
- Helpers: used by two or more kinds goes to one `core.js`; no further split now - default proposed by tech-lead.
- C# comments: updated to the new file, a mechanical task - decided by tech-lead.
- Guard unit test on kind registration: ship it, narrow - default proposed by tech-lead.
- May a kind import another kind? No; shared code goes through core - decided by tech-lead.
- Preload the kind modules? No; the cold-cache run measures the extra round trip first - default proposed by tech-lead.
