# Q-026 - LAB06 and LAB07 audit alignment

- **Status:** Implemented
- **Tier:** 1
- **Services:** Quant (Quant.Web: the LAB06 and LAB07 stages, readouts and `Text/`, the stage module
  `wwwroot/js/lab-stage.js`)
- **Architecture docs:** docs/Architecture/05-BFF-Topology.md

Tier 1: inside the Quant frontend; it applies to LAB06 and LAB07 the decisions Q-025 made for
LAB01-LAB05. No new decision: every rule below is an existing DEC. Fast track at the user's request
(2026-10-20): no review rounds, ui-check or manual checks in this session; the PR stays open for
those to run in another session before it is approved.

## Problem

Q-025 left LAB06 and LAB07 out of scope (`docs/Architecture/05-BFF-Topology.md`, *Current state*,
"Q-025's residuals"): their readouts have no `LabTip`, their y titles stay one line, the band
swatches use a fixed alpha, the other walks are drawn at 0.45 (below A11Y-01's 3:1 in dark), their
sans numbers keep U+202F, and LAB07's caption rows grow with the current caption.

## Outcome

1. Every readout name and every "—" in `Lab06Readouts` and `Lab07Readouts` (full card and phone
   strip) is a `LabTip`, as DEC-186 and Q-025 review UX-2 state (strip pair labels carry both tips).
2. Their charts' y titles use `ChartYTitle` in the SVG and `drawYTitle` / `yTitleLines` on the canvas
   (DEC-190), replacing the one-line form.
3. Band swatches use `--quant-band-fill-alpha` through an inner element with opacity (Q-025 F12).
4. LAB06's other walks use `--quant-others-alpha` on the canvas and in the SVG and legend (DEC-184's
   rule); `WalksOthersAlpha` is removed.
5. Sans strings in `Lab06Text` and `Lab07Text` use `NumberFormat.Prose` (DEC-183); canvas captions
   use `plainProse`; mono places keep U+202F.
6. LAB07's caption rows are sized from the reachable caption templates at final values, with sizer
   spans in `Lab07StageSvg` and the same reservation in `lab-stage.js` (DEC-55, as Q-025 F22).

## Tasks

- [x] 1. Readouts and text: `LabTip` in `Lab06Readouts` and `Lab07Readouts` (Outcome 1);
  `NumberFormat.Prose` in `Lab06Text` and `Lab07Text` (Outcome 5); host and unit tests updated.
- [x] 2. SVG and markup: `ChartYTitle` in `Lab06StageSvg` and `Lab07StageSvg`, band swatches, the
  others alpha in the LAB06 SVG and legend, LAB07 caption sizers (Outcomes 2, 3, 4, 6 - markup).
- [x] 3. Stage module: `drawYTitle` for LAB06 and LAB07, `--quant-others-alpha` for the walks,
  `plainProse` in their captions, LAB07 caption rows from the reachable templates (Outcomes 2, 4, 5,
  6 - canvas).

## Review

Deferred to another session at the user's request; merged as PR 150 without it. The outstanding
review and checks are a "not yet implemented" marker in `docs/Architecture/05-BFF-Topology.md`,
*Current state* ("Q-026's verification").
