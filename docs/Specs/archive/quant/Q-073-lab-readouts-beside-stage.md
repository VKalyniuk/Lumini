# Q-073 - Readouts beside the stage from 1200 px

- **Status:** Implemented
- **Tier:** 1
- **Services:** Quant.Web (`Styles/app.css`), Quant.Web.UnitTests, `test/Quant/ui-check`
- **Architecture docs:** docs/Architecture/quant/lab-framework.md (*The island and its prerender*), docs/Architecture/quant/labs/lab01-distributions.md (*Page*), docs/Architecture/08-Testing-Strategy.md (ui-check)

Tier 1: CSS in one zone, no markup, SDK, auth, persistence or deployment change (decided by tech-lead).

Origin: the owner chose this change from the UI review `docs/Quant/ideas/UI review report.pdf` (2026-11-26): the readouts stand far from the chart. Its sibling is Q-072 (the paper); the two touch separate hunks of `app.css` and `PaperViewsTests.cs`, and whichever merges second rebases.

## Problem

From 1200 px `.quant-lab-grid` (`Styles/app.css`, `@media (width >= 1200px)`) has columns
`minmax(0, 1fr) minmax(0, 1fr) minmax(320px, 360px)` and areas ending in
`"playback playback panel" / "explain trythis readouts" / "explain caveats readouts"`. Every
`LabNNReadouts.razor` (LAB01-LAB15, root `[grid-area:readouts]`) therefore stands in the third
column only after the playback bar, beside What you see and Try this: below the fold, away from the
stage and its legend. Doc 02 section 2.3's drawing has the readouts under Parameters, beside the
stage. The explanation fills only the two left tracks (DEC-196).

## Outcome

From 1200 px, on every lab: the readouts card stands directly under the stage's playback bar and
is as wide as the stage; the parameter panel runs beside the stage, the playback bar and the
readouts; the explanation spans the whole frame as two equal columns (option b1, rule 6). The DOM, the markup and everything below 1200 px are unchanged.

## Out of scope

- The readouts card's own layout (DEC-55 pairs, a horizontal card): option b2, rejected by
  product-owner as new scope for 15 components.
- Readouts between the stage and the playback bar (option c): breaks DEC-415, DOM order is the
  visual order (tech-lead).
- Tablet and phone layouts (product-owner: unchanged).
- The paper: Q-072.

## Contracts

No SDK contract. `Styles/app.css`, the `@media (width >= 1200px)` block only:

1. `.quant-lab-grid` becomes:
   ```
   grid-template-columns: minmax(0, 1fr) calc(50% - 1.5 * var(--quant-space-6) - 360px) 360px;
   grid-template-rows: auto auto auto auto auto auto auto auto auto 1fr;
   grid-template-areas:
       "title title share"
       "noscript noscript noscript"
       "paper paper paper"
       "tabs tabs ."
       "notices notices panel"
       "stage stage panel"
       "playback playback panel"
       "readouts readouts panel"
       "explain trythis trythis"
       "explain caveats caveats";
   ```
   Three tracks: no area starts or ends between a second 1fr track and the first, so the halves are
   the first track and the last two with the gap between them, each (frame - 1.5rem) / 2. The stage
   keeps today's width (the frame less the panel track and one gap); the panel and Share stay in a
   360 px track, so Share's left edge stays on the panel's (DEC-201).
2. The playback bar stands directly under the stage, and the readouts card directly under the
   playback bar (directly under the stage on a lab without one, rule 4). The card is as wide as the
   stage, at its natural height, and never scrolls. Its pairs stand side by side where the wider card
   allows, by the existing DEC-55 container queries; the card's markup and layout rules are
   unchanged. `.quant-lab-params` keeps `contain: size; align-self: stretch; min-height: 24rem;
   overflow-y: auto`. It spans the notices, stage, playback and readouts rows, takes their height (at
   least 24rem) and scrolls on its own. Neither the panel nor the card opens a gap between the stage
   and the playback bar, or between the playback bar and the readouts (product-owner, after the
   spike).
3. The explanation: `explain` (What you see over Theory) and `trythis` over `caveats` are two equal
   halves of the frame, stacked independently as DEC-196 has them. From 1200 px each block (What you
   see, Theory, Try this, every page's Caveats) is as wide as its half: `.quant-lab-prose` keeps
   `max-width: none`, and the new rule `.quant-lab-prose :is(p, ul, ol, blockquote, dl) { max-width: 75ch; }`
   caps its text at DS-17's measure. Headings, equations, figures, tables and code blocks may use the
   block's full width. The space between a paragraph's right edge and its block's edge is the text's
   ragged margin, not a strip (product-owner).
4. A lab without a playback bar (LAB11, LAB12) leaves `playback` empty, and the readouts stand
   directly under the stage; the tab row of LAB10, LAB11 and LAB15 is unchanged.
5. The comments describe this grid (the readouts under the playback bar, the panel spanning four
   rows): the lab page layout comment (`app.css`, "From 1200 px a grid",
   which still says "320-360 px", "readouts span those two rows" and "releases its 65ch measure"),
   the `.quant-lab-prose` comment ("released in the grid below so the block fills its track": now
   the text is capped at 75ch from 1200 px) and the desktop block's header comment (the paper
   "across all three tracks" stays true, the tracks' meaning changes).
6. **Fallback, applied** (product-owner, after the spike). Under option a (readouts in the panel
   column under the panel, beside the lower stage) the preset row was below the panel's fold on every
   lab at 1200x800, and the readouts card, 445-1395 px tall at 360 px wide, opened gaps of up to
   998 px between the stage and the playback bar. So every lab takes option b1 (rules 1-2 above).
   Acceptance at 1200x800, 1280, 1440 and 1920, script on and off, every lab:
   (a) The playback bar's top equals the stage's bottom plus the bar's margin-top, within 1 px. There
   is no growth exception: this fails rather than reports.
   (b) The readouts' top equals the playback bar's bottom plus the readouts' margin-top, within 1 px;
   on LAB11 and LAB12 the stage's bottom instead.
   (c) The readouts' left and right edges equal the stage's, within 1 px; their `scrollHeight` is at
   most their `clientHeight`.
   (d) The panel is at least 24rem tall, and its second slider's bottom lies within the panel's
   visible height without scrolling the panel.
   (e) Reported, not gated: the panel's preset row bottom against the panel's visible height, the
   readouts card's height, and the stage's top at 1200x800.
   Visibility in the viewport (the fold) is not a criterion: the stage's top already lies at 465-831 px
   at 1200x800 under any layout, because of the paper and tab rows above it (Q-072's ground), not
   this grid.

## Domain

None. No migration.

## Acceptance

```
Kmg.Lumini.Quant.Web.UnitTests (Styles/PaperViewsTests.cs)
- AppCss_DesktopGrid_HasTabsRowAfterPaper          updated: 10 rows, 3 tracks, "tabs tabs ." after the paper row, 1fr last (rule 1)
- AppCss_DesktopGrid_ReadoutsUnderPlaybackBesidePanel (rules 1, 2: the "readouts readouts panel" row follows "playback playback panel";
                                                    "panel" runs through the notices, stage, playback and readouts rows)
- AppCss_DesktopGrid_ExplanationHalvesTheFrame     (rules 1, 3: the last two rows and the calc() middle track)
- AppCss_LabProseFrom1200_CapsTextAt75ch           (rule 3: in the >= 1200px block the 75ch rule targets p, ul, ol,
                                                    blockquote, dl inside .quant-lab-prose; .quant-lab-prose itself is not capped)

Kmg.Lumini.Quant.Bff.IntegrationTests
- Get_EveryLab_DockPrecedesReadouts                unchanged (DOM order, DEC-415)
- Get_EveryLab_ReadoutsPrecedeExplanation          unchanged
```

`test/Quant/ui-check/check.mjs`, finding `Q073`, every lab, script on and off, at 1200x800, 1280,
1440 and 1920 px; the run's output goes into this spec's *Review* block:

- `readouts-under-playback` (rules 2, 6b, 6c): the readouts' top equals the playback bar's bottom
  plus the readouts' margin-top, within 1 px; their left and right edges equal the stage's, within
  1 px; their `scrollHeight` at most their `clientHeight`.
- `playback-under-stage` (rules 2, 6a): the playback bar's top equals the stage's bottom plus the
  bar's margin-top, within 1 px; no growth exception, it fails.
- `panel-sliders-visible` (rule 6d): the panel at least 24rem tall, its second slider's bottom within
  the panel's visible height without scrolling the panel; after the line it reports (6e) the preset
  row's bottom against the panel's visible height, the card's height and, at 1200x800, the stage's
  top.
- `stage-width` (rule 1): the stage's width equals the frame width less 360 px and `--quant-space-6`,
  within 1 px.
- `no-playback-readouts` (rules 4, 6b): on LAB11 and LAB12 the readouts stand directly under the
  stage (top at the stage's bottom plus their margin-top, edges at the stage's, within 1 px).
- `explain-halves` (rule 3): What you see and Try this start at the left edges of the two halves, and
  each block's right edge lies at its half's right edge, within 1 px.
- `prose-measure` (rule 3): every `p`, `li`, `blockquote` and `dd` in `.quant-lab-prose` is at most 75
  times the width of "0" in its computed font, plus 1 px.
- `no-dead-strip`: counts each child of `.quant-lab-explain` (What you see, Theory) as its own box
  instead of the wrapper, so the strip between them and Try this / Caveats is measured; it stays at
  most 3rem. Its behaviour on other pages is unchanged.
- `share-at-panel-edge`, `explain-stacks-tight`, `frame-edges` pass unchanged.

## Architecture docs at merge

- `quant/lab-framework.md`, *The island and its prerender* (the reading order paragraph): from 1200 px
  the readouts stand under the playback bar as wide as the stage, the panel beside stage, bar and readouts; the grid is three tracks, the middle one calc()-sized (DEC-597).
- `quant/labs/lab01-distributions.md`, *Page* (the desktop grid): the new areas and columns; DEC-196's
  explanation layout superseded by DEC-597.
- `08-Testing-Strategy.md`, the ui-check case list, and `test/Quant/ui-check/README.md`: the new
  cases and `no-dead-strip`'s per-block measure; `formula-fits`' basis ("380, its column at 1200 px,
  DEC-196") restated for the ~570 px half, in `check.mjs`'s header comment too (with the task).
- `docs/Quant/spec/02-experience-and-design.md` 2.3, the desktop bullet: the readouts under the
  playback bar, as wide as the stage; the explanation spans the frame. Its drawing (readouts under
  Parameters) no longer matches; redrawing it is a follow-up, not part of this spec (product-owner).

## Plan

Two independent commits in one wave, in two separate parts of the repo. Task 1 is the stylesheet
and its unit tests (rules 1-5); it is also rule 6's spike: before committing, its implementer runs
the ui-check at 1200x800, 1280, 1440 and 1920 on every lab and records the gaps rule 6 names. If the
1200x800 criterion fails on any lab, it stops and reports: the switch to b1 is a spec commit before
any build. Task 2 is the browser check (`test/Quant/ui-check`), which reads the rendered page only
and needs no stylesheet change to be written; on today's grid its new `Q073` cases fail, which is
their point, and the review round runs them on the finished branch. The spike ran on wave 1's first
attempt and fired rule 6; b1 applies (Open question 9). No migration, no SDK contract,
no deployment order. Q-072 changes other hunks of `app.css` and `PaperViewsTests.cs`; whichever
merges second rebases (Open question 1).

## Tasks

Wave 1: 1, 2

- [x] 1. The desktop lab grid with the readouts under the playback bar beside the panel, the explanation in two halves and
  its text at 75ch; the three `app.css` comments rewritten (rules 1-5, b1 per rule 6). Tests:
  `AppCss_DesktopGrid_HasTabsRowAfterPaper` (updated), `AppCss_DesktopGrid_ReadoutsUnderPlaybackBesidePanel`,
  `AppCss_DesktopGrid_ExplanationHalvesTheFrame`, `AppCss_LabProseFrom1200_CapsTextAt75ch`;
  `Get_EveryLab_DockPrecedesReadouts` and `Get_EveryLab_ReadoutsPrecedeExplanation` pass unchanged.
  Files: `Styles/app.css`, `test/Quant/Kmg.Lumini.Quant.Web.UnitTests/Styles/PaperViewsTests.cs`. - Depends on: none
- [x] 2. The `Q073` ui-check cases and `no-dead-strip`'s per-block measure: `readouts-under-playback`,
  `playback-under-stage`, `panel-sliders-visible`, `stage-width`, `no-playback-readouts`,
  `explain-halves`, `prose-measure`; `formula-fits`' basis comment restated; the case list in
  `test/Quant/ui-check/README.md`. Files: `test/Quant/ui-check/check.mjs`, its `README.md`. - Depends on: none

## Review

Not reviewed: review=none (owner's default). No `security-reviewer` selected: the range changes
`app.css`, unit tests and the manual ui-check only.

Rule 6's spike (wave 1, first attempt, option a; BFF standalone, scratch Playwright on system
Chrome, nothing committed): the preset row below the panel's fold on every lab at 1200x800 (its
bottom 424-1245 px into a 384 px panel); the readouts card 445-1395 px tall at 360 px; gaps from
the stage's bottom to the playback bar's top of 83-998 px at 1200x800, 39-938 at 1280, 24-840 at
1440, 24-816 at 1920; panel to readouts 24 px everywhere. Rule 6 fired; b1 applies (Open
question 9).

b1 as built (task 1, commit fa9d12d2; Release BFF, the same scratch measurement): LAB01-LAB15 and
the tabs with a playback bar (LAB10 `tab=monte-carlo`, `tab=hedging`; LAB15 `tab=paths`) at
1200x800, 1280x800, 1440x900 and 1920x1080, script on and off - 144/144 pass. (a) and (b): 0 px
gaps; (c): the readouts' edges at the stage's, 0 px, no scrolling; the stage width at the frame
less 360 px and 1.5rem, 0 px; (d): the panel 1005-2450 px tall, the second slider 695-2231 px
inside its visible height. (e) at 1200x800, script on - preset row slack / card height / stage
top, px: LAB01 478/616/568, LAB02 558/403/548, LAB03 708/525/568, LAB04 652/455/542, LAB05
575/403/568, LAB06 814/385/523, LAB07 952/395/568, LAB08 549/525/619, LAB09 257/367/593, LAB10
39/456/831 (monte-carlo 209/385/831, hedging 636/480/831), LAB11 585/597/643, LAB12
688/1166/568, LAB13 1121/890/614, LAB14 913/1086/465, LAB15 229/356/610 (paths 765/491/610);
script off moves the stage top about 70 px down. The preset row fits on every lab. The DEC-55
pairs compute to `table-cell` (side by side) on every lab that has them; `contain: size` on the
four-row panel inflates no row. The committed `check.mjs` `Q073` cases were not run in a browser
on this branch; they encode the same criteria.

## Open questions

1. One spec or two with the paper? Two; separate hunks, the later rebases (decided by tech-lead).
2. Placement from 1200 px? Option b1 per rule 6, after the spike (Open question 9); first proposed as option a, under the panel beside the stage (default proposed by product-owner, with tech-lead's cost view).
3. What fills the third column beside the explanation? Nothing apart: the explanation spans all tracks in two equal halves (default proposed by product-owner).
4. The grid for two equal halves over a 360 px panel? A calc()-sized middle track in three tracks (rule 1); a second 1fr track does nothing, and four equal tracks would break the panel's 320 px minimum (default proposed by tech-lead, design review).
5. When to fall back to b1? The 1200x800 criterion of rule 6, for every lab at once, since one grid serves all (default proposed by product-owner).
6. The 75ch measure against DS-17's 3rem strip? Blocks fill their half; their paragraphs and lists are capped at 75ch; no DS-17 exception; `no-dead-strip` measures each explanation block (decided by product-owner; tech-lead had kept the check as it is, the stricter reading kept).
7. Readouts spanning the stage and playback rows cannot give rule 2 (CSS Grid splits a spanning item's height across auto rows, leaving a gap under the stage)? Readouts in row 7 only, beside the lower stage, the cell beside the playback bar empty (superseded by b1, Open question 9); DEC-597 amended (proposed by tech-lead, accepted by product-owner; spec review SR-1).
8. When the stage is shorter than 24rem plus the readouts? Superseded by Open question 9: under b1 there is no growth case (was: rows 6-7 grow, the check reports the gap; tech-lead).
9. The spike failed rule 6 under option a: the preset row below the panel's fold on every lab at 1200x800, gaps of 83-998 px between the stage and the playback bar at 1200x800 (up to 938 px at 1280-1920), the readouts card 445-1395 px tall at 360 px. b1 applies, and the fold criterion is restated as edge alignments (rule 6a-6e), because the stage starts 465-831 px down at 1200x800 under any layout (decided by product-owner).
