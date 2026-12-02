# Q-008 - O-02 design directions

- **Status:** Implemented
- **Tier:** 2
- **Services:** Quant (Quant.Web styling, fonts and stage module), docs/Quant/spec
- **Architecture docs:** docs/Architecture/05-BFF-Topology.md, docs/Architecture/08-Testing-Strategy.md

Tier 2 rather than tech-lead's Tier 1: the change stays inside the Quant frontend zone, but it
adds licensed font assets and a new test over colour contrast, and ends with a product
decision that closes O-02; when the tier is unclear, take the higher one (CLAUDE.md).

Fourth spec of the first vertical slice (DEC-26, DEC-28): its code starts after Q-006 merges and
runs in parallel with Q-007. It is delivered in two phases on one branch and one PR: phase 1
builds two alternative token sets and a review page for the owner; the owner chooses (O-02);
phase 2 keeps the chosen set only. The two-direction state is never in `main`'s tree and never
deployed (the PR's merge commit keeps phase-1 commits in history). The autonomous pipeline stops
at the owner's choice - a planned stop, not an escalation (decided by tech-lead).

## Problem

O-02 - which design direction Quant adopts - is open, and it blocks the visual sign-off of the
first slice (DEC-25, DEC-26). Since Q-006 the LAB01 page is styled from design tokens in
`src/Quant/Kmg.Lumini.Quant.Web/Styles/app.css` with the provisional look of DEC-25 (the 2.4
initial colours, system font stacks), and the stage module reads colour tokens from `<html>`.
But a few visual values are still literals in `app.css` (the popover's `blur(12px)` and
`box-shadow`, line-heights), several of DEC-28's axes have no token at all (glow, elevation,
panel blur, chart stroke widths, weights, tracking), and there is no second direction to
compare. DEC-28 decided that the agents prepare two directions as alternative token sets on the
running LAB01 page, in both themes, with screenshots for the owner.

## Outcome

- Every visual value of the Quant frontend is a `--quant-*` token; the stage module draws glow
  and strokes from tokens too. With no direction applied the page looks exactly as before.
- During the review, two complete directions exist on the spec branch - A "Observatory" and B
  "Graph Paper" - each a token set plus its self-hosted fonts.
- The owner receives one private review page with 12 screenshot pairs and one short recording
  per direction, and answers A or B, optionally swapping named token families.
- After the answer, only the chosen set remains: its tokens are the base tokens, the other set
  and its fonts are gone, O-02 is closed by a DEC by the owner, DEC-25 is superseded, and the
  product spec 2.4/2.5 states the adopted values.
- A11Y-01 contrast holds for the chosen set in both themes and is checked by a unit test.

## Out of scope

- **A live switch on the dev host** (`/design-review`): the two-direction state is never
  deployed (product-owner withdrew it under tech-lead's constraint).
- **Committing the screenshots, recordings or a comparison document to the repository**: the
  review page lives outside the repo (product-owner).
- **New pages or behaviour**: Q-007 builds the shell pages on tokens; nothing here changes
  behaviour, copy or the CSP.
- **Brand assets** (logo, name, domain): O-03.

## Contracts

No `*.Sdk`, no endpoint, no behaviour change.

### Phase 1 - tokens, two directions, fonts

- **Tokenise first** (permanent, tech-lead): every literal visual value becomes a token with
  today's value, in `Styles/app.css` **and** in the markup - every `.razor` under
  `src/Quant/Kmg.Lumini.Quant.Web/Labs/` and `src/Quant/Kmg.Lumini.Quant.Bff/Components/`, and
  the SVG prerender (`Lab01StageSvg`). Markup moves to token-backed utilities: spacing
  (`p-panel`, `gap-control`, `gap-section`), radii (`rounded-control`, `rounded-panel`,
  `rounded-chip`), type (`text-title` and friends) and new weight, tracking, leading and case
  utilities aliased in `@theme inline` from `--quant-weight-*`, `--quant-tracking-*`,
  `--quant-leading-*` (line-heights leave the `@theme inline` literals) and
  `--quant-case-label`; SVG stroke width and dash come from CSS (`[stroke-width:var(...)]`,
  which outranks the presentation attribute). The font families become `--quant-font-sans`
  and `--quant-font-mono`, aliased in `@theme inline`. New tokens cover the axes without one
  (names a two-way door): glow `--quant-glow-line-blur`/`-alpha`,
  `--quant-glow-marker-blur`/`-alpha`, `--quant-glow-bar-edge` (0 in the light theme, so the
  module has no theme branch); strokes `--quant-stroke-line`/`-theory`/`-axis`/`-bar-edge` and
  `--quant-empirical-edge`; grid `--quant-grid-style` (`none` | `dots` | `lines`),
  `--quant-grid-step`, `--quant-grid-alpha`, `--quant-grid-major-alpha`,
  `--quant-grid-under-data-alpha`; glass `--quant-glass-alpha`, `--quant-glass-filter`,
  `--quant-shadow-floating`, `--quant-glass-highlight`; `--quant-page-pattern` (a `body`
  `background-image`, default `none`); and `--quant-control-boundary` (product-owner, DEC-38).
- **What the stage module reads** (tech-lead): every token `lab-stage.js` reads is a literal -
  hex, rgba, a number or px, never `var()` or `color-mix()`; trimmed and `parseFloat`ed.
  `ctx.font` is built from the font tokens; the module re-reads its tokens and redraws without
  recomputing on `document.fonts` `loadingdone` (canvas text does not re-render when a swapped
  face arrives) as well as on the `data-theme`/`data-motion` changes it already observes.
  `ctx.shadowBlur` is multiplied by `devicePixelRatio` and applied once per path (the polyline,
  the current marker), never per bar; no `ctx.filter`. Glow and grid style are stage-only: the
  SVG prerender and the no-script page keep plain grid lines and no glow.
- **Two override files** (spec branch only): `Styles/direction-a.css` and
  `Styles/direction-b.css`, imported by two `@import` lines directly after
  `@import "tailwindcss"`. Selectors are chosen so that order never decides (tech-lead):
  theme-dependent values (colours, glow, shadow colours) under
  `:root[data-direction="x"][data-theme="light"]` and `...[data-theme="dark"]` (specificity
  0,3,0 - above both dark blocks and the reduced-motion blocks); motion values under
  `:root[data-direction="x"][data-motion="full"]`, so reduced motion always wins; everything else
  under `:root[data-direction="x"]`. No product code reads or sets `data-direction`: no query
  flag, no storage key, no boot-script branch, no cookie. The capture script sets it (below).
- **Fonts** (product-owner; mechanics tech-lead): self-hosted WOFF2 under
  `Quant.Web/wwwroot/fonts/<family>/`, the upstream's published per-subset files committed
  unmodified - no subsetting in-house, because IBM Plex reserves its font name under the OFL
  and a home-made subset is arguably a modification (Manrope's and JetBrains Mono's reserved
  names are checked before choosing their source); downloads handled as untrusted data in
  their own scratch folder. Each folder holds `OFL.txt` and a one-line source note (URL,
  version). One `@font-face` per subset with `unicode-range` (Latin, Cyrillic), so Cyrillic
  downloads only when used; `font-display: swap`; URLs root-absolute
  (`url("/fonts/<family>/<file>.woff2")`, since Tailwind rebases relative URLs against
  `Styles/`). They are not fingerprinted, so they answer `no-cache` with an `ETag` (a 304 per
  load, as measured for plain static URLs); no `@Assets` preload (it would fetch a second,
  fingerprinted copy). Fallbacks: one `@font-face` per family on `local("Arial")` /
  `local("Courier New")` with `size-adjust`, `ascent-override`, `descent-override` and
  `line-gap-override` computed once from the font files and hard-coded with a comment on how.
  Browsers load faces lazily by used family, which is why a direction downloads only its own.
  `font-src 'self'` already admits them; the CSP does not change. Weights only as used.

Shared rules for both directions (product-owner): colour roles keep their meaning, only values
change; glow only on plotted data, never on text, readouts or large fills; the stage never
behind glass; histogram bars with square corners; legend and axis text in `text` /
`text-muted` with a colour swatch.

| Family | A "Observatory" | B "Graph Paper" |
|---|---|---|
| Character | A deep, quiet night sky where the data is light: soft, spacious, luminous; rounded panels, frosted floating glass, data lines with a visible halo, a barely visible dot grid; motion glides. Calm wonder, for exploring. | A precision bench instrument and a drafting sheet: flat, dense, exact; hairline borders instead of shadows, near-square corners, a visible line grid, almost no glass, crisp lines, uppercase tracked labels; motion is snappy. Engineering exactness, for measuring. |
| Colour dark / light | the 2.4 initial palette as is | bg `#0C0E12` / `#F6F6F3`; surface `#14171C` / `#FFFFFF`; border `rgba(255,255,255,0.10)` / `rgba(20,22,26,0.14)`; text `#E8EAED` / `#14161A`; muted `#949AA4` / `#5C6370`; empirical `#5AA9FF` / `#1F6FD1`; theory `#FFA94D` / `#C2570C`; highlight `#F472B6` / `#B4237A`; positive `#3FB97A` / `#1A7F4B`; negative `#F0616D` / `#C62F3E`; warning `#E8C547` / `#9A6B00` |
| Typography | Manrope (UI), JetBrains Mono (numbers, seeds); sentence case; weights 400/500, titles 600 | IBM Plex Sans (UI), IBM Plex Mono (numbers); captions and labels UPPERCASE, tracking 0.08em; weights 400/500, titles 500 |
| Type scale | caption 0.8rem, label 0.875rem, body 1rem, readout 2rem (mono 400), title 2.5rem | caption 0.75rem, label 0.8125rem, body 1rem, readout 1.75rem (mono 500), title 2rem |
| Spacing | control 12px, panel 24px, section 3rem | control 8px, panel 12px, section 24px |
| Radii | control 8px, panel 16px, chip pill | control 2px, panel 4px, chip 2px |
| Floating panels | surface at 72 %, `blur(20px) saturate(140%)`, a 1px top highlight `rgba(255,255,255,0.06)` (dark), shadow `0 16px 48px` at `rgba(0,0,0,0.45)` dark / `rgba(11,18,32,0.12)` light; in-page panels solid surface with a border | surface at 94 %, `blur(8px)`, shadow `0 2px 8px` at `rgba(0,0,0,0.30)` dark / `rgba(20,22,26,0.10)` light; in-page panels no fill, hairline borders |
| Glow (dark only) | lines and current marker: halo blur 8px at 45 % of the role colour; bars only on the 1px top edge | lines 2px halo at 25 %; highlight/current marker 4px at 35 %; bars none |
| Light strokes | lines 2px | lines 1.5px, bars with a 1px darker edge (`--quant-empirical-edge`) |
| Dark strokes | as light, plus the halo | as light, plus the halo |
| Control boundary (DEC-38) | >= 3:1 on bg and surface, both themes | >= 3:1 on bg and surface, both themes |
| Grid | dot grid every 24px on the stage, alpha 0.06 dark / 0.07 light | line grid on the stage: minor every 8px at 0.04, major at the axis ticks at 0.09; page background 32px lines at 0.03 (`--quant-page-pattern` on `body`) |
| Under data | grid fades to about 0.02 alpha under bars and areas | same |
| Motion | ui 180ms, morph 240ms, cross-fade 280ms, ease `cubic-bezier(0.22, 1, 0.36, 1)` | ui 100ms, morph 160ms, cross-fade 200ms, ease `cubic-bezier(0.2, 0, 0, 1)` |

Both stay within UX-12/13 and the 2.4 *Avoid* list; reduced motion is unchanged. A colour may be
adjusted within its hue only to meet A11Y-01, and the measured ratios are recorded.

### The review (phase 1, no commit)

- **Capture** (tech-lead): Playwright for Node and Chromium from a scratch folder outside the
  repo, against the spec branch run locally under the AppHost. One fresh browser context per
  image: `addInitScript` sets `localStorage` `quant-theme` and `quant-motion = full` and sets
  `data-direction` on `DOMContentLoaded` (before the island boots, so the module's first token
  read sees it); `reducedMotion: "no-preference"`; one `goto` per shot to its LAB01 URL
  (explicit seed and `t`; enhanced navigation would strip the attribute); wait for
  `[data-stage-live]`, then `document.fonts.ready`, then 500 ms; assert `data-direction` is
  still on `<html>` and that a sentinel token the direction changes (e.g.
  `--quant-radius-panel`) has its exact authored text; capture at device scale factor 2. The
  capture platform is named on the page.
- **Shots** (product-owner; 12 per direction, identical for A and B): desktop 1440 x 900 in
  both themes for four states - ready (no `t`), Normal paused at `t=2500`, Normal Completed
  (`t=5000`), and the `coin-flips` preset Completed with the Display popover open; tablet
  1024 x 768 in both themes, mid-way with the parameter drawer open; phone 390 x 844 in both
  themes, mid-way with the bottom sheet half open. The exact URLs are written into this spec by
  the main agent in a spec commit from the capture's output.
- **Recordings**: one per direction, about 10 s, the same script for both - drag a parameter,
  press Play, switch the theme dark to light and back - at desktop width, reduced motion off;
  `recordVideo` at 1440 x 900; Playwright's VP8 WebM converted by a system `ffmpeg`
  (`-c:v libx264 -pix_fmt yuv420p -movflags +faststart`) to MP4/H.264 so it plays inline on iOS
  Safari; the page notes that about 25 fps shows 100-280 ms motion in only a few frames.
- **Delivery** (product-owner): one private review page published by the main agent as a
  claude.ai artifact - first probed (task 0) with one PNG and one MP4 to confirm both display and
  the page is private; if not, a self-contained HTML page (PNGs at scale 1.5 or JPEG q90) handed
  to the owner, and the spec records which was used - a short comparison text (what differs and the trade-offs, also copied
  into this spec), the 12 pairs side by side in shot-list order, the two recordings, and the
  question "Which direction: A or B? Any element you want from the other?" Nothing in the repo.
- **Answer**: "A" or "B", optionally swapping whole families from the fixed list colour,
  typography, type scale, density, radii, glass/elevation, glow, grid, motion. A mixed answer
  gets one confirmation round of the four desktop shots in both themes; a plain A or B none.

### Phase 2 - adopt (after the owner's answer)

- A spec commit records the answer: a new DEC by the owner closing O-02 (quoting the answer and
  linking the review page), DEC-25 marked superseded, this spec's decisions filled in.
- The adopt task folds the chosen values into the base `:root` and theme blocks, deletes both
  direction files, their import lines and the other direction's fonts, keeps the token names
  stable, and updates the product spec: 2.4's colour-role table with final values ("Dark" /
  "Light", no longer "initial"), a typography line naming the fonts and their licence, the
  token families as Decided, 2.5 item 1 done.
- Before folding, the branch is rebased onto `main` (Q-007 merged) and Q-007's markup is swept
  to token utilities the same way.
- Sign-off criteria (product-owner), all in the adopt task: A11Y-01 in both themes (text and
  muted on bg and surface >= 4.5:1; every data role on the stage background - `surface` -
  >= 3:1; the focus ring (`theory`) and `--quant-control-boundary` >= 3:1 on bg and surface,
  where control boundaries are the slider track and thumb, field outlines, the selected-segment
  indicator, checkbox/radio/switch outlines and icon-only buttons - panel borders and dividers
  stay decorative (DEC-38); text on glass over the worst-case backdrop); legibility (nothing
  below 0.75rem, uppercase labels >= 0.75rem with tracking, tabular readouts with no width
  jitter; chart text >= 0.75rem at every width in the canvas **and** the SVG prerender at 390 px,
  tick labels thinned - first and last kept, axis titles always - never shrunk (DEC-40); the
  mechanism, without script for the SVG, by tech-lead in the adopt task, the canvas following
  the same rule);
  empirical and theory distinguishable without colour (A11Y-05, DS-10); reduced motion still
  instant with the new motion tokens and no animated glow - static glow stays (DEC-39); the owner sees the adopted page on dev after the merge.

## Domain

No aggregate, no persistence, no migration, no engine change.

## Acceptance

```
Kmg.Lumini.Quant.Web.UnitTests

TokenContrastTests                     (phase 1 over both directions, phase 2 the chosen set)
- TextOnBackgroundAndSurface_BothThemes_AtLeast4_5To1
- DataRolesOnStage_BothThemes_AtLeast3To1
- FocusRingAndControlBoundary_BothThemes_AtLeast3To1

TokenSetTests
- DarkFallbackBlock_EqualsDarkThemeBlock
- TypeScale_NoTokenBelow0_75rem
- GlowTokens_LightTheme_AreZero
```

Both classes parse the `--quant-*` declarations of the named blocks from `Styles/app.css`
(and, in phase 1, the direction files) linked into `Kmg.Lumini.Quant.Web.UnitTests` as an
`<EmbeddedResource>` - assembly memory, not the file system, so within CLAUDE.md's no-I/O
rule, and no hand-kept table to drift (default proposed by tech-lead; no Lumini precedent).
Colours are composited over their background (alpha, source-over in sRGB) before the WCAG 2.2
relative-luminance ratio. The ratios recorded in this spec come from these tests. Every existing test stays green; the
host tests confirm the CSP is unchanged.

**Manual verification**, recorded in this spec:

1. Phase 1: with no `data-direction` the page is pixel-identical to before tokenising (a
   before/after capture of the four desktop states); both direction files present in the built
   `wwwroot/css/app.css`; the sentinel assertion passes for every capture.
2. Phase 1: direction A dark (8px halo) frame time while dragging, Performance panel, against
   ENG-61 (>= 60 fps reference laptop, >= 30 fps reference phone proxy) - recorded here.
3. Phase 2, the chosen set in both themes: the contrast table (from the tests); a theme switch
   recolours the chart without reset (DS-02); reduced motion makes motion instant and has no
   animated glow (A11Y-03, DEC-39); phone 390 px with script off - every chart text >= 12 px, no
   overlapping tick labels (DEC-40); the light theme has no glow (DS-03); with script off the fallback is
   coherent; no CSP violation; fonts served from the own origin with `font-display: swap` and
   no invisible text; Q-007's pages (if merged) styled by tokens only.

**Phase 1 results (2026-10-15)**:

- **Task 0.** The delivery probe passed: a private claude.ai artifact served one PNG
  (`image/png`) and one H.264 MP4 (`video/mp4`, 1440 x 900, 25 fps, 0.7 MB) as files next to
  the page, so the review page is a private artifact with its images and recordings as files.
  No system `ffmpeg` exists; the conversion uses the npm `ffmpeg-static` 5.3.0 (ffmpeg 6.1.1,
  libx264) installed in a scratch folder, nothing on the system or in the repo. Capture platform:
  playwright-core 1.56.1 with the system Chrome 152 headless on Windows 10. The baseline (four
  desktop states, both themes) was taken from a0984d5.
- **Shot list, as captured** (main agent): from 768 px the Display controls are inline in the
  top bar and their button is hidden, so at 1440 px there is no popover to open; the
  `coin-flips` shot shows the inline Theme and Motion controls instead. URLs (seed `3f9a01c2`):
  ready `?v=1&s=3f9a01c2`; paused `&t=2500`; Completed `&t=5000`; coin flips
  `?v=1&s=3f9a01c2&dist=binom&p=0.5&t=5000` (m = 20 is the default).
- **Token readings** (task 1 and task 2 agree; accepted by the main agent):
  `--quant-stroke-line` is the continuous theory curve and `--quant-stroke-theory` the discrete
  pmf marker outlines; the "current marker" is the newest sample-strip mark; the bar-edge glow
  is a blur in px with the line glow's alpha; grid style `none` keeps today's hairlines at the
  y ticks, while `dots`/`lines` replace them, step from the plot's bottom-left, major lines at
  the ticks only above zero alpha, fading under the bars. The base `--quant-control-boundary`
  equals today's border (below 3:1 by design, for pixel identity); its DEC-38 rows run for the
  direction sets now and for the base set from task 7.
- **V1 - pass.** At 5f82157 (tasks 1 and 2) all eight baseline shots are byte-identical to the
  a0984d5 baseline (0 of 5 184 000 pixels differ); the served CSS has no `data-direction` rule;
  no console error but the automatic `/favicon.ico` 404 (as at baseline); no CSP violation; the
  no-script SVG prerender renders in both themes.
- **Capture (task 6, again after 6a, at 89664d8).** 24 PNGs and two MP4s (H.264, 1440 x 900,
  25 fps, 0.7 and 1.1 MB); the sentinel passed on every shot and both recordings. Tablet and
  phone URLs add `&t=2500` to the ready link. The first capture (f03c073) found the defects that
  task 6a fixed.
- **Manual check 2.** Dragging the mean, desktop dark, median of three headless runs (this
  environment paints at about 55.6 Hz). n = 5 000: base 3.6 ms of work per frame at x1 and
  20.2 ms at x6 (32.1 fps); A with its 8 px glow 3.6 ms and 21.3 ms (31.7 fps) - the glow costs
  nothing measurable and both meet ENG-61. n = 100 000: about 12 ms at x1 for both, and 11-13 fps
  at x6 for both - the engine miss Q-006 recorded (ENG-14 follow-up), not the direction's.
- **Review page**: https://claude.ai/artifact/4SKUdsjZBKQp4RMSza1G9c (private). Its comparison
  text: *A "Observatory" is a deep, quiet night sky where the data is the light: soft, spacious
  and luminous - rounded panels, frosted floating glass, data lines with a visible halo in the
  dark theme, a barely visible dot grid, and motion that glides; it suits exploring. B "Graph
  Paper" is a precision bench instrument on a drafting sheet: flat, dense and exact - hairline
  borders instead of shadows, near-square corners, a visible line grid, almost no glass, crisp
  thin lines, uppercase tracked labels, and snappy motion; it suits measuring. The trade-off: A
  is calmer and more inviting, but it uses more space, so the parameter panel and the tablet
  drawer need scrolling sooner, and its frosted glass lets the chart's colour bloom through. B
  fits more on every screen and reads as precise, but it is denser and its uppercase labels feel
  more technical.* Left for the adoption step in both: phone tick labels below 12 px (DEC-40),
  and the parameter panel scrolling inside itself when taller than the chart.

**Phase 2 results (2026-10-15)**, manual check 3 on the adopted set A (the Quant BFF run
locally in Development, playwright-core 1.56.1 with Chrome 152 headless, seed `3f9a01c2`):

- **Contrast**: `TokenContrastTests` green (30). Dark / light: text on bg 16.70 / 17.46, on
  surface 15.48 / 18.72; muted 6.66 / 5.41 and 6.18 / 5.81; on surface empirical 10.09 /
  3.78, theory 6.70 / 6.11, highlight 6.89 / 5.53, positive 9.49 / 3.38, negative 6.78 /
  4.57, warning 10.93 / 5.06; focus ring on bg 7.23 / 5.70; control boundary on bg and
  surface 3.62 and 3.35 / 3.39 and 3.63.
- **Theme switch** (DS-02): desktop at `t=2500`, dark -> light -> dark - URL, scrubber,
  progress and readouts unchanged, one redraw per switch, dark before and after
  pixel-identical; light draws no bar-edge glow path.
- **Reduced motion** (A11Y-03, DEC-39): by the OS and by the Motion control the duration
  tokens are 0s and transitions 0.01 ms, also with script off; a parameter change draws one
  frame; the dark glow is static (the same in every frame).
- **Chart text** (DEC-40, DEC-42): script off at 320, 390 and 1440 px, both themes, Normal and
  Binomial - ticks 12 px, titles 14 px, no overlap, first and last x labels visible and inside,
  axis titles present; the canvas draws the same sizes; at 1440 px the visible ticks are the
  same before and after the hand-off; at 390 px the canvas may show more y ticks than the
  prerender's band (decision 12).
- **Light theme** (DS-03): every glow token 0, no canvas shadow.
- **Script off**: the notice shows, the lab controls are disabled, no horizontal scroll at 390
  and 1440 px. At 320 px the full Readouts card overflowed (A's 2rem readout) - fixed by task
  8a (DEC-43) and re-checked: no horizontal scroll and no broken number on LAB01 (four states)
  and on home, catalogue, Methodology and About at 320 px, both themes, script on and off;
  card values 24 px at 320, 390 and 767 px, 32 px at 768 px.
- **CSP**: no violation and no page error on home, `/labs`, LAB01 (with Play), Methodology and
  About.
- **Fonts**: only `/fonts/manrope/` and `/fonts/jetbrains-mono/` WOFF2 from the own origin,
  four `@font-face` rules with `font-display: swap`, nothing from B; with font responses held
  back 5 s the text shows in the fallbacks.
- **Q-007's pages**: no raw visual literal left in the 28 Quant `.razor` files; the remaining
  `text-xs` are DEC-42's chart ticks, `rounded-full` the legend marker, the `rounded-none` /
  `shadow-none` the inline popover reset.

Seen, not from Q-008: with script off the top bar's Theme and Motion buttons stay enabled and do
nothing; `/favicon.ico` is 404 (O-03 brand assets).

The review page and the probe artifact were removed after the owner's choice; the links above
and in DEC-41 no longer open.

## Architecture docs at merge

- `05-BFF-Topology.md`, *Quant frontend*: a "Quant design tokens" note - tokens in
  `Styles/app.css` by `data-theme` and `data-motion`, the chart reading them from `<html>` (the
  extended list), redraw on font load, the self-hosted fonts, their licences and their
  `no-cache` + `ETag` caching.
- `08-Testing-Strategy.md`: the token tests and the embedded-resource pattern.
- Product spec (phase 2 task): `02-experience-and-design.md` 2.4 and 2.5 as above;
  `07-decisions.md` the closing DEC and DEC-25 superseded.

## Plan

**Order constraint:** code starts after Q-006 merges (branch rebased onto `main`). The token
names above are fixed in this spec so tasks 1-3 can run in parallel. One owner per shared file:
`app.css` and the markup task 1, `lab-stage.js` task 2, the test project task 3, each direction
file its own task.

Wave 0 (main agent, no commit): task 0 - probe the review artifact with one PNG and one MP4,
check `ffmpeg -version`, capture the baseline (four desktop states, both themes) from the
rebased branch. Waves: {1, 2, 3} -> {V1 pixel identity against the baseline} -> {4, 5} ->
{6 capture, no commit} -> the main agent writes the URLs (spec commit) and publishes the page ->
**GATE: the owner's choice (planned stop)**; a mixed answer adds 6b (confirmation round) ->
spec commit (the closing DEC, DEC-25 superseded) -> rebase onto `main` (Q-007) -> {7} -> {8}.

## Tasks

- [x] 1. Tokenise: `app.css` literals and new tokens with today's values, the markup sweep
  (Quant.Web `Labs/`, Quant.Bff `Components/`, the SVG prerender) to token utilities, the font
  tokens, `--quant-control-boundary`, the two `@import` lines and empty direction files.
  - Depends on: none (after Q-006 merges)
- [x] 2. `lab-stage.js` reads the glow, stroke, grid, font and edge tokens as literals,
  `ctx.font` from tokens, redraw on `document.fonts` `loadingdone`, dpr-scaled `shadowBlur` per
  path. - Depends on: none (after Q-006 merges)
- [x] 3. `TokenContrastTests` and `TokenSetTests` over the embedded `app.css`. - Depends on: none
- [x] V1. Pixel identity: with no `data-direction`, the four desktop states in both themes equal
  the baseline (manual check 1). - Depends on: 1, 2
- [x] 4. `direction-a.css` and the Manrope and JetBrains Mono fonts with their licences; the
  contrast tests extended to A's rows. - Depends on: 1, 2, 3
- [x] 5. `direction-b.css` and the IBM Plex Sans and Mono fonts with their licences; the
  contrast tests extended to B's rows. - Depends on: 1, 2, 3
- [x] 6. Capture (no commit): 24 PNGs, 2 MP4s, an index and the URL list in scratch; the frame
  time of A dark (manual check 2). - Depends on: 4, 5
- [x] 6a. Pre-review fixes found by the capture, so the owner judges the directions and not
  defects (main agent; the legend by product-owner): parameter symbols never change case under
  an uppercase label (B showed "MEAN M", "STD. DEVIATION Σ"); A's parameter panel no longer
  clips the presets on the coin-flips state, and A's phone sheet shows its grab handle; on the
  stage, canvas and SVG prerender alike, the rotated y-axis title clears the tick labels and
  "Value x" clears the sample strip; the theory legend follows the drawn form - "Theory
  (dashed)" with a dashed swatch for a continuous distribution, "Theory (outlined markers)" with
  an outlined-marker swatch for a discrete one, "Sample (filled bars)" unchanged - and *What you
  see* reads "The theory is drawn over it: a dashed density curve for a continuous
  distribution, or outlined markers for the probability of each value of a discrete one."
  (product-owner, applying DS-10 and the LAB01 wording). Then task 6 is captured again.
  - Depends on: 6
- [x] 7. Adopt (after the owner's choice and the rebase): fold the chosen set into all base
  blocks (both dark blocks), delete the other direction, its fonts and both import lines and
  files, sweep Q-007's markup, the legibility mechanism for SVG and canvas text (DEC-40), the
  tests on the final set, and the product spec 2.4/2.5 and A11Y-03 clarification.
  - Depends on: 6 and the owner's choice
- [x] 7a. The canvas draws chart text at the fixed sizes of DEC-42 (no `x scale` term in
  `lab-stage.js`), and `05-BFF-Topology.md` says so. - Depends on: 7
- [x] 8a. DEC-43: the `readout-compact` step below 768 px in the full Readouts card (not the
  phone strip), readout cells able to shrink, the product spec A11Y-07 row and the typography and
  phone lines; then manual check 3 repeated at 320 px. - Depends on: 8
- [x] 8. Manual verification for phase 2 (check 3), reported; the main agent records it.
  - Depends on: 7

## Open questions

Answered:

1. **The two directions**: A "Observatory" and B "Graph Paper" as tabled, each family
   independent so the owner can mix. Default proposed by product-owner - DEC-36.
2. **Fonts**: self-hosted OFL 1.1 WOFF2, Latin and Cyrillic; Manrope + JetBrains Mono (A), IBM
   Plex Sans + Mono (B). Decided by product-owner over tech-lead's system-font default (a
   typeface is a product choice; DEC-25 limited fonts only until O-02); mechanics by tech-lead.
3. **How the sets coexist**: tokenise first (permanent), two override files under
   `data-direction`, no product switch - the capture script sets the attribute. Decided by
   tech-lead.
4. **What the owner receives**: one private review page (12 pairs, two recordings), nothing in
   the repo, no live switch on dev. Decided by product-owner under tech-lead's constraint that
   the two-direction state is never deployed - DEC-37.
5. **Phases and PR**: one branch, one PR, opened after the owner's choice is folded in and the
   other set removed. Decided by tech-lead.
6. **Contrast check**: a unit test over a C# table of the chosen hex values. Decided by
   tech-lead (colour changes allowed by product-owner).

7. **Control boundaries**: 3:1 only where the boundary identifies the control or its state,
   through `--quant-control-boundary`; panel borders decorative. Decided by product-owner -
   DEC-38.
8. **Glow under reduced motion**: static glow stays; only animated glow is removed. Decided by
   product-owner - DEC-39.
9. **Chart text on narrow screens**: >= 0.75rem in the canvas and the SVG prerender; ticks
   thinned, never shrunk. Decided by product-owner - DEC-40; mechanism by tech-lead in task 7.
10. **Spec review, 2026-10-15** (main agent and tech-lead), all applied: tokenising covers the
    markup and the SVG, not only `app.css`; an order-independent selector scheme; fonts on the
    canvas (font tokens, redraw on load, capture waits for fonts); the contrast test composites
    alpha and names the focus ring and stage background; a probe of the delivery mechanism; font
    URLs, caching, unmodified upstream subsets and reserved names, fallback metrics; literal
    tokens for the module and the glow cost; the token tests over the embedded `app.css`;
    capture details; "never in main's tree"; the plan with the owner gate. Decided by
    tech-lead.

11. **O-02** - the owner chose A "Observatory" as it is, no families swapped from B, so no
    confirmation round (task 6b) is needed. Decided by the owner - DEC-41, which supersedes
    DEC-25.
12. **DEC-40 mechanism**: in the full form, the chart text is HTML at a fixed rem size placed
    around a plot-only SVG (viewBox `0 0 800 400`, no `<text>`), positioned by percentage style
    attributes. Without script, ticks are thinned per fixed container-query band
    (`ChartTickBands`, literal Tailwind `@min-[Xrem]` classes), each band evaluated at its lower
    edge by `ChartTicks.Thin`: the smallest stride, with the first and last tick always kept.
    `lab-stage.js` mirrors `Thin` with measured widths and a font floor of 0.75 x the root size.
    Decided by tech-lead (Lumini precedent: the C# rule mirrored in the module, `ChartTicks.cs`).
13. **Canvas chart text size**: the canvas uses the prerender's fixed sizes - ticks 0.75rem,
    titles 0.875rem - at every width, with no scaling by chart width, so the hand-off shows no
    change in text size; its thinning stays continuous on measured widths (decision 12). Decided
    by product-owner - DEC-42, refining DEC-40.
14. **Reflow at 320 px and the phone readout**: no horizontal page scroll at 320 CSS px, both
    themes, script on and off (A11Y-07); below 768 px the full Readouts card's values use
    `readout-compact` 1.5rem (Default), 2rem from 768 px; the phone strip keeps `label`
    0.875rem; numbers never broken, truncated or scaled to fit.
    Found by manual check 3 (a regression from A's 2rem readout). Decided by product-owner -
    DEC-43, refining DEC-41.
15. **`readout-compact` mechanism**: a new token `--quant-text-readout-compact` with the theme
    utility `text-readout-compact`, switched with `md:text-readout`; no token is redefined per
    breakpoint, so `QuantTokenSheet`'s resolved values stay true and a later presentation-mode
    override stays order-independent. Tested by `TokenSetTests` (in the type scale, smaller than
    `readout`); reflow by manual check. Decided by tech-lead.

Open: none.
