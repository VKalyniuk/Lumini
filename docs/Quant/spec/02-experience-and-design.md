# 2. Experience and Visual Design

This document defines how the Learning Lab behaves and looks. Engine rules behind the behaviour are in [document 3](03-lab-engine.md). No mockups exist yet; section 2.4 is the brief for creating them.

## 2.1 Site map

All pages are public (PRD-02).

| Page | Purpose |
| --- | --- |
| Home | One-screen pitch with a **live hero**: a display-only LAB01 at its defaults that builds once into the bell curve and holds, beside the headline. Links to the catalogue and to the featured labs (built labs only, at most three). Behaviour per DEC-32. |
| Lab catalogue | Built labs grouped as "Probability & Statistics" and "Quantitative Finance"; a group is shown only when it has a built lab, followed by one line linking to the roadmap on About. Each card shows a small preview (a still of the default state that plays on hover or focus), title, one-line question it answers, prerequisites, and estimated time (5–15 min). Behaviour per DEC-33. |
| Lab page | One per lab, anatomy in 2.3. Stable path, for example `/labs/clt`. |
| Methodology | Random number generation, seeds, reproducibility, numerical methods and tolerances, in plain language. |
| About | What Quant is, the staged roadmap, credits and references. |
| For organizations | `/for-organizations`: what Quant offers organizations and how to get in touch (PRD-09). Required before the public launch; its copy waits on O-12 and its contact channel on O-15. |

Public pages are made to be found and shared: each page has a meaningful title, description and link-preview image (for labs, a still of the default state), and the explanation text is readable by search engines.

The top bar is present on every page: logo, "Labs" menu ("All labs" first, then the built labs under their group; DEC-26, DEC-35), link to Methodology, and the "Display" dropdown holding the theme switcher and the Motion switcher (System / Reduced / Full, default System; DEC-27, DEC-433).

The footer is present on every page: links "Labs · Methodology · About" and the line "Every lab runs in your browser. Same link, same numbers." (DEC-35). Ownership, contact and legal notice are not shown yet (O-11).

## 2.2 Live interaction

### Parameter controls

| ID | Requirement |
| --- | --- |
| UX-10 | Every model parameter is a direct control: a slider with an editable numeric field for continuous values, a stepper or slider for integers, a segmented control for small enumerations. Every slider shows its current value, unit and range. |
| UX-11 | Dragging a slider updates the visualization continuously during the drag, not on release. The drag is never blocked by computation; if a full recomputation cannot keep up, the view shows a progressive preview (ENG-14) and refines when the user stops. A model slider or bins drag previews; a size parameter (n) drag holds, updating per ready rung (DEC-44, DEC-46). |
| UX-12 | Changes morph. Bars, curves, points and paths move from old to new positions; numeric readouts roll to their new values. Morph duration is 120–250 ms with ease-out for discrete changes (typed value, preset, toggle). During a drag, the view tracks the pointer without delay or added easing. |
| UX-13 | The kind of transition depends on the parameter class (ENG-11): *model* parameters morph the existing data in place; *size* parameters grow or shrink the data set; *structure* parameters and a new seed cross-fade to the new state (200–300 ms). |
| UX-14 | Invalid input never reaches the model. A slider cannot leave its range. A typed value outside the range is shown with an inline message stating the allowed range and the reason (for example "σ must be > 0"); the last valid state stays visible. |
| UX-15 | Parameters with coupled constraints (for example `a < b`) enforce them while dragging: the dragged handle stops at the boundary with a short visual cue. The cue stays until that slider or a parameter coupled to it changes, is referred to by the range input and is announced once per stop (DEC-187). |
| UX-16 | Every lab offers **presets**: 2–5 named parameter sets that demonstrate something specific (for example "Skewed source, n = 1" → "n = 30" in LAB03). Choosing a preset morphs to it. A "Reset to defaults" action is always available. |

### Playback

Labs that build their data over time (stochastic labs) have a playback bar. Deterministic labs (LAB11, LAB12, parts of LAB10) have no playback; they are purely live.

| ID | Requirement |
| --- | --- |
| UX-20 | Controls: Play/Pause, Step (advance one unit), Speed (nine steps: 0.25×, 0.5×, 1×, 2×, 4×, 8×, 16×, 32×, 64×; default 1×), progress scrubber, Restart (progress to 0), Run to end. Keyboard: Space = play/pause, → = step, Home = restart, End = run to end; never with Ctrl, Alt or Meta held. A shortcut does not fire while focus is on a control that uses that key (DEC-27, DEC-31): Space on a button, checkbox, link, text field, select or menu/listbox; → on a slider (the scrubber included), segmented control/radio group, select/listbox/menu or text field; Home/End on a text field, slider or select/listbox/menu. |
| UX-20a | At 1× a run with default sizes takes about 20 s; each lab states its 1× rate. Speeds above the display rate batch several units per frame. |
| UX-21 | The progress unit is lab-specific (observation, replicate, time step, point) and labelled, for example "1 240 / 5 000 observations". |
| UX-22 | The scrubber can move progress backwards and forwards. Any position shows exactly the state that playback would reach there (ENG-03). |
| UX-23 | Parameters stay live while playing, paused or completed. Changing a parameter during playback does not stop or reset playback; the data already shown morph to the new parameters and playback continues (ENG-12). |
| UX-24 | Pause takes effect within 100 ms; while paused, nothing in the view changes unless the user changes something. |

### Seed

| ID | Requirement |
| --- | --- |
| UX-30 | The seed is always visible near the playback bar as a short code (8 hex characters), with Copy and "New seed" (dice icon) actions. The user can type a seed. |
| UX-31 | "New seed" cross-fades to a new realization at the same progress. Restart keeps the seed. |

### Readouts

| ID | Requirement |
| --- | --- |
| UX-40 | Readouts appear in pairs: **empirical** value next to **theoretical** value, plus their difference where meaningful. Each is labelled ("sample mean x̄", "E[X]"). |
| UX-41 | Numbers use tabular figures and a fixed number of significant digits per readout so that they do not jitter in width while changing. |
| UX-42 | An undefined value shows "—" with a hover/focus explanation (for example "needs at least 2 observations"). The "—" and every readout name are focusable, explained on hover, focus and tap, and Escape hides the explanation with focus kept (DEC-186). |
| UX-43 | A value computed from a preview (ENG-14) is marked as provisional (dimmed, "≈" prefix) until the full computation completes. Previews come only from model slider and bins drags; which values are marked, and the hold for discrete changes, are DEC-44..46. |

### Explanation

Each lab page has four short text blocks, written for the audience in 1.2, with formulas typeset:

1. **What you see** — what is generated and what each chart shows.
2. **Theory** — the result being illustrated and its assumptions.
3. **Try this** — 3–5 guided experiments, each a one-click preset with a sentence on what to watch for.
4. **Caveats** — what the demo does not show; where the model breaks.

## 2.3 Lab page anatomy

```
┌──────────────────────────────────────────────────────────────────────┐
│ Top bar: logo · Labs ▾ · methodology · Display ▾ (theme · motion)   │
├──────────────────────────────────────────────────────────────────────┤
│ Lab title  [Share]                                                   │
├───────────────────────────────────────────────┬──────────────────────┤
│                                               │ Parameters           │
│   Stage: primary visualization                │  presets ▾  reset    │
│                                               │  ─ sliders ─         │
│                                               │                      │
│   Secondary view(s) (1–2, smaller)            │ Readouts             │
│                                               │  empirical | theory  │
├───────────────────────────────────────────────┴──────────────────────┤
│ Playback: ▶ ⏭ speed ─────●────────── 1 240 / 5 000   seed 3f9a…  🎲 │
├──────────────────────────────────────────────────────────────────────┤
│ What you see · Theory · Try this · Caveats                           │
└──────────────────────────────────────────────────────────────────────┘
```

- **Title row:** the lab title with a Share button (link icon) right of it, which copies the lab's link with the current state and progress (ENG-43); icon-only on phones. From 1200 px the title spans the left region and Share stands at the panel column's left edge, centred on the title ([DEC-201](07-decisions.md)).
- **Desktop (≥ 1200 px):** the playback bar stands directly under the stage and Readouts directly under the playback bar (under the stage on a lab without one), as wide as the stage; the parameter panel is fixed-width (360 px), stands beside the stage, the playback bar and Readouts, and scrolls independently. The explanation spans the frame in two equal, independently stacked halves - What you see then Theory on the left, Try this then Caveats on the right - each block as wide as its half, its text capped at 75ch; a display formula wider than 380 px breaks onto two lines ([DEC-597](07-decisions.md), superseding [DEC-196](07-decisions.md)'s layout). The drawing above, with Readouts under Parameters and the playback bar under both, predates DEC-597.
- **Tablet (768–1199 px):** the parameter panel collapses into a right-side drawer, readouts move under the stage.
- **Phone (< 768 px):** stage on top at full width, a compact readout strip (values at `label` 0.875rem mono; the full readouts use `readout-compact` below 768 px, DEC-43), playback bar pinned to the bottom, parameters in a bottom sheet with a handle. The stage stays visible while the sheet is half open so parameter changes are seen live.
- **Presentation mode** (for teachers): hides explanation and top bar, enlarges fonts and readouts; toggled by a button and by `F`.

## 2.4 Visual design direction

**Decided:** dark and light themes; modern, slightly futuristic; direction A "Observatory" ([DEC-41](07-decisions.md)) - its colour roles, typography and token families below are **Decided**. The concept that follows is the brief the direction was made from.

### Concept: "lab instrument"

The interface should feel like a precise scientific instrument: a dark, calm control surface where the data are the brightest objects on screen. Futurism comes from light, precision and motion, not from decoration.

- **Data glows, chrome recedes.** Panels, borders and labels are low-contrast; plotted data carry the colour and, in the dark theme, a soft glow.
- **Measured grid.** A faint background grid, like graph paper or a blueprint, ties the stage to the idea of measurement. It fades to near-invisible behind dense data.
- **Glass with restraint.** Floating panels (drawers, bottom sheet, tooltips) may use translucent surfaces with background blur. The stage itself is never behind glass.
- **Precise typography.** A geometric or grotesque sans for UI; a monospaced or tabular-figure face for numbers, seeds and code-like values. Large numeric readouts are a signature element.

**Typography (Decided, DEC-41):** Manrope for the UI and JetBrains Mono for numbers, seeds and code-like values, both under the SIL Open Font License 1.1, self-hosted (WOFF2, Latin and Cyrillic subsets); sentence case; weights 400/500, titles 600; type scale caption 0.8rem, label 0.875rem, body 1rem, readout 2rem (mono 400); readout-compact 1.5rem below 768 px (DEC-43), title 2.5rem. No text below 0.75rem; chart text included at every width (DEC-40).
- **Motion with purpose.** Morphing data is the primary animation. UI motion (panel slides, hover) is short and quiet.

Avoid: neon on text, glow on large areas, gradients behind charts, skeuomorphic knobs, sci-fi fonts that hurt legibility, motion that does not carry information.

### Themes

| ID | Requirement |
| --- | --- |
| DS-01 | Two themes: Dark and Light, plus "System" (follows the OS preference). Default is System. The choice is stored on the device and applied before first paint (no flash of the wrong theme). |
| DS-02 | Switching theme recolours everything, charts included, instantly and without recomputing data or resetting state. |
| DS-03 | Light is designed, not inverted: same hierarchy, accent colours darkened for contrast, no glow (glow is replaced by stroke weight and fill). |
| DS-04 | All colours come from design tokens (2.5). Charts use the same tokens as the UI. |

### Colour roles

Colour carries meaning consistently across all labs:

| Role | Used for | Dark | Light |
| --- | --- | --- | --- |
| `bg` | page background | `#070B14` | `#F5F7FB` |
| `surface` | panels | `#0E1524` | `#FFFFFF` |
| `border` | panel edges, dividers (decorative) | `rgba(255,255,255,0.08)` | `rgba(11,18,32,0.10)` |
| `control-boundary` | outlines that identify a control or its state (DEC-38) | `#5E6A82` | `#7C8799` |
| `text` / `text-muted` | copy, labels | `#E6EDF7` / `#8A97AD` | `#0B1220` / `#5A667A` |
| `empirical` | sampled data, estimates, paths | cyan `#22D3EE` | `#0E8FAE` |
| `theory` | theoretical curves, true values | violet `#A78BFA` | `#6D3FE0` |
| `highlight` | the selected path, current marker | magenta `#F472B6` | `#C0267A` |
| `positive` | "inside", "covers", "accept" | green `#34D399` | `#0F9F6E` |
| `negative` | "outside", "misses", "reject", invalid | rose `#FB7185` | `#D63A54` |
| `warning` | provisional, near limits | amber `#FBBF24` | `#97641A` |
| `measure-p` / `measure-q` | real-world P vs risk-neutral Q (LAB10–LAB12) | teal `#22A594` / orange `#FB923C` | `#0D6C65` / `#B3520F` |

These are the final values of direction A (DEC-41); `measure-p` / `measure-q` were set by spec Q-042 (DEC-296, DEC-313), no pair relaxed. The heatmap ramp `heat-1` .. `heat-9` (first in LAB11, DEC-352, spec Q-038) is a sequential viridis ramp of its own, not a role: light `#440154` .. `#FDE725`, dark `#316A8D` .. `#FDE725`, its low end at 3:1 against `surface` in both themes; a hatched cell uses `text-muted` lines. Contrast (A11Y-01) is checked by the token tests over the stylesheet.

**Token families (Decided, DEC-41):** spacing control 12px, panel 24px, section 3rem; radii control 8px, panel 16px, chips a pill; floating panels (popovers, drawer, bottom sheet) are glass - the surface at 72 % with `blur(20px) saturate(140%)`, shadow `0 16px 48px` at `rgba(0,0,0,0.45)` dark / `rgba(11,18,32,0.12)` light, a 1px top highlight `rgba(255,255,255,0.06)` in the dark theme - and in-page panels are solid surface with a border; glow in the dark theme only, on plotted data (the theory line, the current marker, the bars' top edges: an 8px halo at 45 % of the role colour), never on text; strokes 2px for lines and markers; a dot grid every 24px on the stage at alpha 0.06 dark / 0.07 light, fading to 0.02 under bars and areas; motion UI 180ms, morph 240ms, cross-fade 280ms, ease `cubic-bezier(0.22, 1, 0.36, 1)`.

### Page composition

| ID | Requirement |
| --- | --- |
| DS-16 | Every page has one content frame: the header content, the page title row, the lab grid or page body, and the footer content start at the frame's left edge and, where they span the full frame, end at its right edge, within 1 px, at every width; a narrower block (a reading column, a card) starts at the frame's left edge or at a grid column edge, and a background or border may run full-bleed while its content stays in the frame ([DEC-192](07-decisions.md)). The frame is at most 1440 px of content with 1rem side padding, centred, the same on every page; About, Methodology and NotFound keep their reading column at its left edge ([DEC-195](07-decisions.md)). |
| DS-17 | At 1200 px and wider, no empty horizontal strip wider than 3rem (the section spacing) lies between two blocks in the same row, measured box to box; a reading column keeps its measure (at most 75 characters per line, `max-w-prose` is fine) and is never stretched to fill width, so the layout uses the width with its own content - more columns, a block moved so that the row has no right neighbour, or a narrower frame - and space after the last block in a row or outside the frame is not a strip ([DEC-193](07-decisions.md)). |

### Chart conventions

| ID | Requirement |
| --- | --- |
| DS-10 | Empirical data: filled shapes or solid lines in `empirical`. Theoretical references: thin dashed or outline in `theory`. The difference is visible without colour too (line style, fill vs outline). |
| DS-11 | Axes are labelled with quantity and unit. Probability mass, frequency and density are never on the same axis without labelling which is shown. |
| DS-12 | Axis ranges animate when they change (same timing as UX-12) so the user can tell a data change from a rescale. |
| DS-13 | Tooltips show exact values and the unit, for example bin range, count, frequency/density. |
| DS-14 | When many items exist (paths, points, intervals), the chart draws a stated subset and says so ("showing 200 of 5 000 paths"); statistics always use all items (ENG-41). |
| DS-15 | 3D views (LAB11 surfaces) are optional enhancements; every 3D view has a 2D equivalent (heatmap + slices) that is the default on phones and with reduced motion. |
| DS-18 | Each axis range fits what the chart draws: at every parameter setting and every progress, the content that follows from the parameters (references, bands at their widest over the run, markers) - plus the data, on an axis fitted to the data - spans at least 80 % of each axis span; an axis whose domain is decided as a fixed interval ([0, 1] for a share, [0, K] for steps, a stated [min, max]) is exempt on that axis, and a spec may name a setting with no bounding reference (for example Cauchy) and give its range ([DEC-194](07-decisions.md)). A view toggle never rescales an axis, and a reference it hides still counts for the 80 % ([DEC-198](07-decisions.md)). |
| DS-19 | Nothing that follows from the parameters (reference lines, curves, bands, markers) is cut by a plot edge; empirical data may leave the plot only on an axis held fixed by its parameters, cut at the plot edge, and a single marker outside is clamped to the edge with an off-scale cue; a hard bound of the quantity (a support such as [0, ∞)) is shown by starting the axis exactly at the bound, and a band that would cross it ends at the bound with its fill, without an edge stroke along the bound ([DEC-194](07-decisions.md)). |
| DS-20 | Both ends of every numeric axis carry a tick label unless a regular labelled tick lies within 5 % of the axis length of that end; otherwise the end value is added as a tick label, and a regular label it would overlap is dropped ([DEC-194](07-decisions.md)). An added end label shows at most 3 significant digits on a real-valued axis and the exact grouped integer on a count axis, drawn at the exact end ([DEC-202](07-decisions.md)). |

## 2.5 Design deliverables

Before visual implementation of the first vertical slice, design produces:

1. **Done** ([DEC-41](07-decisions.md)): **two** alternative directions within the "lab instrument" concept, made by the agents as alternative design-token sets (typography, spacing, radii, elevation/blur, glow, motion) applied to the running LAB01 page in both themes, with screenshots for the owner to choose from (spec Q-008). No mood board and no external designer for the first slice (DEC-28). The owner chose A "Observatory".
2. After choice: design tokens (colour roles above, typography scale, spacing, radii, elevation/blur, motion durations and easings), and components (slider with value field, segmented control, readout pair, playback bar, preset menu, seed chip, chart frame, legend, tooltip, explanation blocks, bottom sheet, drawer).
3. Layouts of Home, Lab catalogue and Lab page for desktop, tablet and phone.

Direction A "Observatory" is adopted ([DEC-41](07-decisions.md)).

## 2.6 Accessibility

| ID | Requirement |
| --- | --- |
| A11Y-01 | WCAG 2.2 AA contrast for text and essential UI in both themes; data colours have ≥ 3:1 contrast against the stage background. |
| A11Y-02 | Every control is keyboard-operable with a visible focus ring. Sliders support arrow keys (fine step), Page Up/Down (coarse step), Home/End (range ends). |
| A11Y-03 | Reduced motion: if the OS requests reduced motion (or the user toggles it), morphs and cross-fades become instant updates; playback still works but advances in discrete steps: progress keeps the selected speed, but the stage and the views tied to it redraw at most every 500 ms, while Play, Pause, completion, Step, the scrubber and parameter changes redraw at once with no morph (DEC-30); no glow pulses or background animation. Static glow on plotted data stays: reduced motion removes only animated glow (DEC-39). |
| A11Y-04 | Every chart has a text alternative: a summary sentence and an accessible table of its current readouts. |
| A11Y-05 | Meaning is never carried by colour alone (DS-10; plus icons or labels for inside/outside, accept/reject). |
| A11Y-06 | Screen readers announce readout changes politely and at most once per second during playback. |
| A11Y-07 | Reflow (WCAG 2.2 SC 1.4.10): every page works at 320 CSS px wide with no horizontal page scroll, in both themes, with script on and off; only the chart plot and data tables may scroll inside their own container. 320 px is the narrowest supported and tested width (DEC-43). |

## 2.7 Language

The UI languages are English, Spanish and Ukrainian, each offered as the Quant application's settings enable it (DEC-434). The language is the URL's path prefix - English unprefixed, `/es`, `/uk` - and Quant never chooses one itself (DEC-436); a page is offered in a language only when all its copy exists there, and release 1.0 has every page in every language (DEC-437). The switcher, the translations, a card preview's text and translated chart titles follow DEC-438, DEC-440, DEC-442 and DEC-443. The number profile below is the same in every language (DEC-439).

Release 1.0 formats numbers with one fixed "en" profile, never the browser's or server's current culture (spec Q-006):

- decimal point `.`;
- integers of 4 or more digits grouped in threes, for example "100 000"; shorter integers ungrouped; the group separator follows the face (DEC-183): a narrow no-break space (U+202F) in mono (JetBrains Mono) places - readouts, tick labels, typed fields - and a no-break space of normal width (U+00A0) in sans (Manrope) running text - summaries, tooltips, messages, captions, Theory and Try this copy - never breaking there;
- minus sign `−` (U+2212), not the hyphen;
- tabular figures and a fixed number of significant digits per readout (UX-41);
- "—" for an undefined value (UX-42);
- readout values outside 0.0001-9 999 000 in magnitude in E notation, "2.972e−6" (DEC-57).

A typed numeric value accepts `.` as the decimal point and either `-` or `−` as the minus, and ignores spaces; a comma decimal is refused. A percent field takes the value in percent and one trailing "%" (DEC-396). URLs carry numbers in machine format (invariant, no grouping, ASCII `-`), independent of the display profile.
