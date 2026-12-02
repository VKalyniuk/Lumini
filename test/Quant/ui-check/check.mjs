// Checks the layout of the Quant pages in a real browser - spec Q-025 (LAB01-LAB05 UI and UX audit
// fixes), Contracts > Test tooling, and its Acceptance (ui-check run), extended by spec Q-027 (page
// frame, lab grid and LAB02 axis fit), Acceptance > Layout checks, by spec Q-047 (lab stage
// hand-off), Contracts > V and H, and by spec Q-073 (readouts beside the stage), Acceptance. A
// manual tool, like test/Quant/perf: nothing here runs in CI.
//
// Headless system Chrome (channel "chrome", nothing downloaded) opens the twelve lab pages, `/`,
// `/labs`, `/about`, `/methodology` and a 404 path at 320, 360, 768, 1200, 1280, 1440 and 1920 px,
// with script on (a lab waiting until its stage is live) and off (the prerender as the no-script
// view shows it). A case runs only at the widths and on the pages it names; Q-025's cases keep
// their phone and tablet widths (320, 360, 768) and run on LAB01-LAB07 and LAB10-LAB12 (LAB08 and
// LAB09: the two F01 dock checks only).
//
// Spec Q-025 (LAB01-LAB07, spec Q-047 V1, and LAB10-LAB12; 320, 360, 768 px):
//
//   F21 no-sideways-scroll   the page does not scroll sideways (scrollWidth <= clientWidth)
//   F01 focus-above-dock     with the dock pinned (script on, below 768 px), every element that
//                            takes keyboard focus (Tab through the page) ends above the dock's top
//   F01 footer-above-dock    with the dock pinned, the footer scrolls fully into view above it
//                            (both F01 checks also on LAB08 and LAB09, dockOnly in LABS)
//   F06 scrubber-width       at n=100000&t=0 (LAB06: steps=10000&t=0; script on) the scrubber is
//                            at least its minimum wide
//   F07 math-min-12px        no text inside `math` computes below 12 px (also on /methodology)
//   F08 ylabels-on-plot      every y tick label's centre lies on its plot (script off)
//   F08 ytitle-in-span       every y title lies in column 1's allowed span: from the plot's top to
//                            the bottom of the x-tick row (the plot plus 1.5rem), left of the plot
//                            (right of it for a title centred right of it: LAB11's colour scale),
//                            centred on the plot unless it is taller, then its top at the plot's
//   F08 ytitle-no-overlap    no y title's text box intersects another text box of its chart
//   F08 ytitle-width-table   every y title's measured one-line width L and the longest line of its
//                            best two- and three-line breaks W2 and W3 are at most its
//                            ChartTitleWidths entry (L, W2, W3), read from the title span's
//                            max-height ChartYTitle renders
//   F08 ytitle-scan          LAB01 at y=freq, 320 to 400 px in 2 px steps: the y title overlaps
//                            neither the y-label column nor the page gutter; LAB03 at
//                            dist=pois&n=5&t=100, 320 to 380 px: every y title in its span, no overlap
//   F08 source-min-plot      LAB03 at dist=pois&n=5&t=100: the Source plot box is at least 3rem;
//                            script on, the canvas's Source plot is also as tall as the SVG's
//                            within HANDOFF_EPS (spec Q-047 H6)
//   F03 tooltips-named       every role="tooltip" has an id that a tabindex="0" element names in
//                            aria-describedby
//
// Spec Q-027 (finding id Q027; rules 9, 11, 12; DS-16, DS-17, DS-20, DEC-195, DEC-196, DEC-201):
//
//   Q027 frame-edges         the header's and the footer's inner div (content box: border-box
//                            left + padding-left), the h1 (the title row) and the page body (main's
//                            first child; border boxes) share one left edge within 1 px, and the
//                            header, the footer and a page body that spans the frame (the labs, `/`
//                            and `/labs`) one right edge - every page, script on and off, at 320,
//                            360, 768, 1280, 1440 and 1920
//   Q027 no-dead-strip       at 1280, 1440 and 1920 on the twelve labs, `/` and `/labs`: no gap wider
//                            than 3rem between two horizontally adjacent blocks, box to box (the h1
//                            box, not its text), among the lab grid's direct children (through
//                            display: contents), or on `/` and `/labs` the page body's direct
//                            children and the children of every grid in it outside a chart; each
//                            child of the explanation wrapper (What you see, Theory) counts as its
//                            own box, so the strip beside each block is measured (spec Q-073)
//   Q027 explain-stacks-tight at 1200, 1280, 1440 and 1920 on the twelve labs, script on and off:
//                            the explanation's two columns stack tight (Review UI-1) - Theory's
//                            top equals What you see's bottom plus Theory's margin-top, and
//                            Caveats' top Try this's bottom plus Caveats' margin-top, within 1 px
//   Q027 share-at-panel-edge at 1200, 1280, 1440 and 1920 on the twelve labs, script on and off (the
//                            panel stands in the grid from 1200 px in both views):
//                            .quant-lab-share's left edge equals .quant-lab-params' within 1 px
//   Q027 formula-fits        at 1200 on the twelve labs and /methodology: every .quant-formula > math
//                            is at most FORMULA_MAX_PX (380) wide - its content, since a block math
//                            box fills its container - and every .quant-formula has scrollWidth <=
//                            clientWidth + EPS. 380 was the Theory column at 1200 px (DEC-196);
//                            from spec Q-073 Theory fills the left half of the frame, about 570 px
//                            at 1200 (DEC-597), and 380 stays the cap, well inside it
//   Q027 l2-chevron-clear    script off, LAB02 at s=00000003&t=1 (sequence 1's first draw above
//                            both charts), at 360 and 1440: every off-scale dot's chevron has its
//                            tip 2 px (+-0.5) from the dot's edge and its box does not overlap the
//                            dot's box (review round 2, UI-2)
//
// Spec Q-045 (finding id Q045; A1-A4, DS-20; Q-027's l2-axis-ends widened to LAB01-LAB07):
//
//   Q045 axis-ends           script off, LAB01-LAB07 at the states of AXIS_ENDS, at 360 and 1280:
//                            both ends of each numeric axis of each chart carry a visible tick
//                            label within 5 % of the axis length of its expected end - the plot
//                            edge, or on a discrete bar axis (A4) the outermost support value, an
//                            inset share of the axis given in the table - read from the HTML label
//                            spans' positions over the plot SVG; no label-selector span lies in
//                            the plot (an in-plot -translate-x-1/2 / -translate-y-1/2 span, such
//                            as LAB05's curve labels or a marker, is no tick label)
//
// Spec Q-047 (finding id Q047; H5):
//
//   Q047 handoff-height      LAB01-LAB12 at their default state, each `states` entry and each
//                            `handoffStates` entry (never the scrubber state; spec Q-050 G1), at
//                            320, 360, 768 and 1280: the stage's chart box, legend excluded, is as
//                            tall live as prerendered - the border-box height of
//                            `[data-lab-stage] > div:first-of-type` (the SVG wrapper) with script
//                            off equals that of `[data-lab-stage] > canvas` with script on after
//                            the first paint, within HANDOFF_EPS
//
// Spec Q-056 (finding id Q056; rules 2, 4):
//
//   Q056 dot-grid            script off, LAB01-LAB12 at their default state, at 360, 768 and 1280:
//                            every dot grid overlay ([data-dot-grid]) is followed by its plot
//                            <svg>, and the overlay's bottom-left corner moved 0.75 px left and
//                            down lands on the SVG plot's bottom-left within EPS
//
// Spec Q-066 (finding id Q066; rule 4, WCAG 2.5.7):
//
//   Q066 stage-handles-not-focusable  script on, the labs with canvas drag handles (`handles` in
//                            LABS: LAB14) at their default state, at 360 and 1280: the page has a
//                            stage canvas, none has a tabindex, and Tab from the top through the
//                            page never lands on a canvas, where the handles are drawn
//
// Spec Q-073 (finding id Q073; rules 1-4, 6; DEC-597), every lab at its default state, script on
// and off, at 1200 (x800), 1280, 1440 and 1920 - the readouts card ([grid-area:readouts]) under
// the playback bar ([grid-area:playback]) as wide as the stage ([grid-area:stage]), the panel
// (.quant-lab-params) beside them, the explanation in two halves (option b1):
//
//   Q073 readouts-under-playback  the readouts' top equals the playback bar's bottom plus the
//                            readouts' margin-top (the stage's bottom on a page that shows no
//                            playback bar), their left and right edges the stage's, within 1 px;
//                            their scrollHeight at most their clientHeight (rules 2, 6b, 6c)
//   Q073 playback-under-stage   the playback bar's top equals the stage's bottom plus the bar's
//                            margin-top, within 1 px, with no exception (rule 6a); on a page that
//                            shows no playback bar it prints nothing
//   Q073 panel-sliders-visible  the panel at least 24rem tall, its second slider's bottom within
//                            the panel's visible height with the panel unscrolled (rule 6d); after
//                            the line, pass or fail, it reports (6e) the preset row's bottom (the
//                            parent of the first [data-preset]) against the panel's visible
//                            bottom, the readouts' height and, at 1200x800, the stage's top
//   Q073 stage-width         the stage's width equals the frame (the grid's content box) less
//                            360 px and --quant-space-6, within 1 px
//   Q073 no-playback-readouts   LAB11 and LAB12 (noPlayback in LABS): no playback bar, and the
//                            readouts' top equals the stage's bottom plus their margin-top and
//                            their left and right edges the stage's, within 1 px (rules 4, 6b)
//   Q073 explain-halves      the halves are (frame - --quant-space-6) / 2 at the frame's edges:
//                            What you see and Try this start at the left edges of the two halves,
//                            What you see and Theory end at the left half's right edge, Try this
//                            and Caveats at the frame's right edge, within 1 px
//   Q073 prose-measure       every visible p, li, blockquote and dd in .quant-lab-prose is at most
//                            75 times the width of "0" in its computed font, plus 1 px
//
// The labs of MEASURED_TITLES, at their states, script off at 360 px, get a visit of their own
// (spec Q-050 G2; Q-047 V2): every y title's measured L, W2 and W3 print on a "# ytitle-measured"
// line, pass or fail, whatever dockOnly says (--filter matches "<at> ytitle-measured").
//
// On base main (before Q-027) the Q027 cases fail at desktop widths, which is what they are for;
// likewise the Q073 cases on the grid before Q-073's stylesheet.
//
// It prints one line per case and exits non-zero when a case fails. The page ships no hook for
// it: every check reads the DOM and computed styles from outside, through Playwright.
//
// Usage (see README.md):
//   node check.mjs <baseUrl> [--filter <regex>] [--headed]
//
//   <baseUrl>   the Quant BFF, for example http://localhost:5099
//   --filter    runs only the cases whose id matches the regex (ids: node check.mjs --list)
//   --headed    a visible browser instead of headless

import { chromium } from 'playwright-core';
import { execSync } from 'node:child_process';

// ---------------------------------------------------------------------------------------------
// Arguments.

const argv = process.argv.slice(2);
const flag = (name) => argv.includes(name);
const option = (name, fallback) => {
    const i = argv.indexOf(name);
    return i >= 0 && i + 1 < argv.length ? argv[i + 1] : fallback;
};

// The twelve labs. LAB08 and LAB09 (dockOnly) share the dock and the Theory formula boxes (spec
// Q-025, Open questions 25): of Q-025's checks only the two F01 dock checks run on them. LAB06 and
// LAB07 run Q-025's checks like LAB01-LAB05 (spec Q-047 V1); LAB06 has no n, so its scrubber state
// sets the steps. Q-027's cases run on all twelve.
const LABS = [
    { id: 'lab01', path: '/labs/distributions' },
    { id: 'lab02', path: '/labs/law-of-large-numbers' },
    { id: 'lab03', path: '/labs/central-limit-theorem' },
    { id: 'lab04', path: '/labs/estimation-and-confidence-intervals' },
    // reps=5: the families caption with R < m, the longest note (F21, at 768 px in the audit).
    { id: 'lab05', path: '/labs/hypothesis-tests', states: ['reps=5'] },
    { id: 'lab06', path: '/labs/random-walks', scrubberState: 'steps=10000&t=0' },
    { id: 'lab07', path: '/labs/monte-carlo', states: ['est=mean'] },
    // handoffStates: states only handoff-height opens (spec Q-050 G1); LAB08 and LAB09 stay dockOnly.
    { id: 'lab08', path: '/labs/bachelier-and-brownian-motion', dockOnly: true, handoffStates: ['incr=on'] },
    { id: 'lab09', path: '/labs/sharpe-and-the-capm', dockOnly: true, handoffStates: ['raw=on'] },
    // Both tabs (spec Q-035): the default state is the Price tab, the extra state the Monte Carlo tab.
    { id: 'lab10', path: '/labs/black-scholes-and-replication', states: ['tab=monte-carlo', 'tab=hedging', 'tab=hedging&maturity=0'], scrubberState: 'tab=monte-carlo&paths=200000&t=0', liveFor: (state) => (state?.includes('maturity=0') ? LAB10_PRICE_LIVE : state?.includes('tab=monte-carlo') || state?.includes('tab=hedging') ? LIVE : LAB10_PRICE_LIVE) },
    // The surface selector's two other states (spec Q-038): implied (the held surface) and error (the
    // colour scale of the error). LAB11 has no playback bar and no scrubber.
    // noPlayback: no-playback-readouts runs on it (spec Q-073 rule 4).
    { id: 'lab11', path: '/labs/dupire-and-local-volatility', states: ['surface=implied', 'surface=error'], noScrubber: true, noPlayback: true, liveFor: () => LAB11_LIVE },
    // The node subset caption at N = 65 536 (spec Q-040). LAB12 has no playback bar and no scrubber.
    { id: 'lab12', path: '/labs/carr-madan-and-fft-pricing', states: ['n=16'], noScrubber: true, noPlayback: true, liveFor: () => LAB12_LIVE },
    // LAB13 (spec Q-064).
    { id: 'lab13', path: '/labs/joint-distributions-covariance-and-correlation' },
    // LAB14 (spec Q-066): its stage canvas has drag handles (stage-handles-not-focusable); its
    // scrubber state is its largest n, 1 000.
    { id: 'lab14', path: '/labs/linear-regression-and-least-squares', scrubberState: 'n=1000&t=0', handles: true },
    // LAB15 (specs Q-069, Q-070): Smile and, as the extra state tab=paths, Paths; no scrubber state; the other extra state the
    // masked surface cells (xi 1.5, T 0.1). Not listed until Q-070 (DEC-33).
    { id: 'lab15', path: '/labs/heston-and-stochastic-volatility', states: ['xi=1.5&maturity=0.1', 'tab=paths'], noScrubber: true, liveFor: () => LAB15_LIVE },
].map((lab) => ({ ...lab, lab: true, spans: true, deadStrip: true, formulas: true }));
const DOCK_CHECKS = ['focus-above-dock', 'footer-above-dock'];

// Q-025's checks of one lab page visit, by view.
const Q025_SCRIPT = ['no-sideways-scroll', 'tooltips-named', 'focus-above-dock', 'footer-above-dock'];
const Q025_NOSCRIPT = ['no-sideways-scroll', 'tooltips-named', 'math-min-12px', 'ylabels-on-plot', 'ytitle-in-span', 'ytitle-no-overlap', 'ytitle-width-table'];

// The other pages (spec Q-027): spans - the page body spans the frame, so its right edge is
// checked too (About, Methodology and the 404 keep a 65ch measure at the frame's left edge);
// deadStrip - no-dead-strip runs on it; formulas - formula-fits runs on it. Any unknown path
// answers the 404 page.
const PAGES = [
    ...LABS,
    { id: 'home', path: '/', spans: true, deadStrip: true },
    { id: 'catalogue', path: '/labs', spans: true, deadStrip: true },
    { id: 'about', path: '/about' },
    { id: 'methodology', path: '/methodology', formulas: true },
    { id: 'notfound', path: '/ui-check-no-such-page' },
];

// Each width with a phone, a larger phone, a tablet and desktop heights. Below 768 px the dock is
// pinned; from 1200 px the lab grid has its desktop columns.
const VIEWPORTS = [
    { width: 320, height: 640 },
    { width: 360, height: 740 },
    { width: 768, height: 1024 },
    { width: 1200, height: 800 },
    { width: 1280, height: 800 },
    { width: 1440, height: 900 },
    { width: 1920, height: 1080 },
];

// The widths of each group of cases: Q-025's checks keep the phone and tablet widths; Q-027's
// cases run at the widths its Acceptance (Layout checks) names.
const Q025_WIDTHS = [320, 360, 768];
const FRAME_WIDTHS = [320, 360, 768, 1280, 1440, 1920];
const DEAD_STRIP_WIDTHS = [1280, 1440, 1920];
const SHARE_WIDTHS = [1200, 1280, 1440, 1920];
const EXPLAIN_WIDTHS = [1200, 1280, 1440, 1920];
const FORMULA_WIDTHS = [1200];
// Spec Q-073's cases: every desktop width (its Acceptance).
const Q073_WIDTHS = [1200, 1280, 1440, 1920];
const Q073_CASES = ['readouts-under-playback', 'playback-under-stage', 'panel-sliders-visible', 'stage-width', 'no-playback-readouts', 'explain-halves', 'prose-measure'];

// The frame and the share bar line up within 1 px (spec Q-027, Acceptance > Layout checks).
const EDGE_PX = 1;

// The widest gap between two horizontally adjacent blocks of one row (DS-17, spec Q-027 rule 11).
const DEAD_STRIP_REM = 3;

// The widest Theory formula (spec Q-027 rule 12): Theory's column at 1200 px when two equal
// explanation tracks stood beside Readouts (DEC-196). From spec Q-073 Theory fills the left half of
// the frame, about 570 px at 1200 (DEC-597); 380 stays the cap, well inside that half.
const FORMULA_MAX_PX = 380;

// The desktop lab grid of spec Q-073: the parameter panel's least height (rule 2, its min-height
// in app.css), the panel column (rule 1), the viewport at which panel-sliders-visible reports the
// stage's top (rule 6e; reported, not gated) and the prose measure in "0" widths (rule 3, DS-17).
const PANEL_MIN_REM = 24;
const PANEL_TRACK_PX = 360;
const STAGE_TOP_VIEWPORT = { width: 1200, height: 800 };
const PROSE_MEASURE_CH = 75;

// The axis ends of LAB01-LAB07 (spec Q-027 rule 9, DS-20; spec Q-045, A1-A4): script off, at each
// lab's default and the states of its L-rules, at a phone and a desktop width; an end is labelled
// when a visible label lies within 5 % of the axis length of the expected end. Per chart
// (data-chart) its numeric axes, each with its expected end as an inset share of the axis from
// each plot edge: 0 is the plot edge; a discrete bar axis (A4) ends at its outermost support
// values, h / (last - first + 2h) inside it (h the bar half-width). insets overrides a chart's
// axes in one state. A chart without y labels (LAB04's stack) lists x only.
//   LAB01 dist=pois (lambda 4): DisplayRange 0..12, x over [-0.5, 12.5], h 0.5 -> 0.5 / 13.
//   LAB06 (K 500): Lab06ChartModel.AxesFor p 0.5 (-55, 55) -> 1 / 110; p 0.7 (-51, 251) -> 1 / 302,
//   on the paths y and the positions x (h 1).
const AXIS_ENDS = {
    widths: [360, 1280], share: 0.05,
    labs: [
        {
            id: 'lab01', path: '/labs/distributions', states: [null, 'dist=exp', 'dist=pois'],
            charts: { histogram: { x: 0, y: 0 } },
            insets: { 'dist=pois': { histogram: { x: 0.5 / 13 } } },
        },
        {
            id: 'lab02', path: '/labs/law-of-large-numbers', states: [null, 'x=lin', 'dist=normal', 'n=1'],
            charts: { running: { x: 0, y: 0 }, error: { x: 0, y: 0 } },
        },
        {
            id: 'lab03', path: '/labs/central-limit-theorem', states: [null, 'show=mean&n=5'],
            charts: { histogram: { x: 0, y: 0 }, source: { x: 0, y: 0 } },
        },
        {
            id: 'lab04', path: '/labs/estimation-and-confidence-intervals', states: [null, 'sigma=0.7'],
            charts: { stack: { x: 0 }, coverage: { x: 0, y: 0 }, bias: { x: 0, y: 0 } },
        },
        {
            // mu=2: Delta 10 (n 25, sigma 1), the true curve cut at the axis; mu=2.6: Delta 13, beyond it.
            id: 'lab05', path: '/labs/hypothesis-tests', states: [null, 'mu=2', 'mu=2.6'],
            charts: { tests: { x: 0, y: 0 }, power: { x: 0, y: 0 } },
        },
        {
            id: 'lab06', path: '/labs/random-walks', states: [null, 'p=0.7'],
            charts: { paths: { x: 0, y: 1 / 110 }, positions: { x: 1 / 110, y: 0 }, time: { x: 0, y: 0 } },
            insets: { 'p=0.7': { paths: { y: 1 / 302 }, positions: { x: 1 / 302 } } },
        },
        {
            id: 'lab07', path: '/labs/monte-carlo', states: [null, 'est=mean'],
            charts: { square: { x: 0, y: 0 }, convergence: { x: 0, y: 0 }, spread: { x: 0, y: 0 } },
        },
    ],
};

// One axis-ends lab's charts in one state: its axes with that state's insets applied.
function axisEndsCharts(lab, state) {
    const over = (state && lab.insets?.[state]) ?? {};
    return Object.fromEntries(Object.entries(lab.charts).map(([chart, axes]) => [chart, { ...axes, ...(over[chart] ?? {}) }]));
}

// LAB02's off-scale dots (spec Q-027 rule 7, DEC-205; review round 2, UI-2): script off, at a
// seed whose sequence 1 is clamped to the top of both charts, at a phone and a desktop width; the
// chevron's tip stands gapPx from the dot's edge, within tol.
const CHEVRON = {
    id: 'lab02', path: '/labs/law-of-large-numbers', state: 's=00000003&t=1',
    widths: [360, 1440], charts: ['running', 'error'], gapPx: 2, tol: 0.5,
};

// The scrubber's state: the progress label's width depends on n only, so t = 0 shows the widest
// label of n = 100 000 without computing a run (spec Q-025, Contracts > Test tooling).
const SCRUBBER_STATE = 'n=100000&t=0';

// The scrubber's minimum when its CSS sets none (min-width 0 or auto): 10rem, enough to aim at a
// step with a finger or a pointer. The audit measured 16 px at 320 px (F06).
const SCRUBBER_MIN_PX = 160;

// The LAB01 y-title scan: the frequency title (y=freq) at every width from 320 to 400 px in 2 px
// steps, script off, against the y-label column and the page gutter (spec Q-025, Open
// questions 22).
const SCAN = { query: 'y=freq', from: 320, to: 400, step: 2, height: 640 };

// LAB03 with a discrete source: "Probability" (one word, 4.9em) on the flat 800 x 200 Source
// chart, whose plot box is at least Lab03ChartModel.SourceMinPlotRem (3rem) tall so the word fits
// its span (spec Q-025, Open questions 24). At 320 and 360 px, script on and off, and scanned from
// 320 to 380 px in 2 px steps (script off).
const SOURCE = {
    id: 'lab03', path: '/labs/central-limit-theorem', query: 'dist=pois&n=5&t=100',
    widths: [320, 360], minPlotRem: 3, scan: { from: 320, to: 380, step: 2, height: 640 },
};

// The text floor inside formulas (DEC-41: no text below 0.75rem).
const MATH_MIN_PX = 12;

// The x-tick row under every plot: mt-2 plus h-4, 1.5rem in both views (spec Q-025, ChartYTitle).
const TICK_ROW_REM = 1.5;

// Rounding slack for rectangles, in CSS px.
const EPS = 0.5;

// The stage hand-off (spec Q-047 H5, H6; Q-050 G1): the live canvas's chart box, and LAB03's canvas
// Source plot, are as tall as the SVG prerender's within 1 px, at every hand-off state of every lab.
const HANDOFF_EPS = 1;
const HANDOFF_WIDTHS = [320, 360, 768, 1280];

// The SVG stand-in's dot grid (spec Q-056, rule 2): each overlay's box, widened back by half a dot
// (DOT_GRID_INSET_PX), sits on its plot's bottom-left corner within EPS.
const DOT_GRID_WIDTHS = [360, 768, 1280];
const DOT_GRID_INSET_PX = 0.75;

// stage-handles-not-focusable (spec Q-066, rule 4): a phone and a desktop width, script on.
const HANDLE_WIDTHS = [360, 1280];

// The labs whose ChartTitleWidths entries are pinned to the browser's measurement (spec Q-047 V2,
// Q-050 G2), with the states each is measured at (null: the default): their y titles' measured L,
// W2 and W3 print on every run, script off at MEASURED_TITLES_WIDTH, on a visit of their own.
const MEASURED_TITLES = [
    { id: 'lab06', states: [null] },
    { id: 'lab07', states: [null, 'est=mean'] },
    { id: 'lab08', states: [null, 'incr=on'] },
    { id: 'lab09', states: [null, 'raw=on'] },
];
const MEASURED_TITLES_WIDTH = 360;

// The stage is live once the playback bar's Play button is enabled (LabPlaybackBar: Live).
const LIVE = 'button[data-playback="play"]:not([disabled])';
const LAB10_PRICE_LIVE = 'body:has([data-stage-live]):has(#lab10-maturity-range:not([disabled]))'; // maturity 0 and the Price tab: no playback bar
const LAB11_LIVE = 'body:has([data-stage-live]):has(#lab11-skew-range:not([disabled]))'; // LAB11 has no playback bar
const LAB12_LIVE = 'body:has([data-stage-live]):has(#lab12-s0-range:not([disabled]))'; // LAB12 has no playback bar
const LAB15_LIVE = 'body:has([data-stage-live]):has(#lab15-s0-range:not([disabled]))'; // LAB15 has no playback bar

const MAX_TABS = 400;

if (flag('--list')) {
    for (const id of caseIds()) console.log(id);
    process.exit(0);
}

const base = argv.find((a) => !a.startsWith('--') && argv[argv.indexOf(a) - 1] !== '--filter')?.replace(/\/$/, '');
if (!base) {
    console.error('usage: node check.mjs <baseUrl> [--filter <regex>] [--headed]');
    process.exit(2);
}
const filter = option('--filter', null);
const headless = !flag('--headed');
const wanted = (id) => !filter || new RegExp(filter).test(id);

// The page visits of one page: its default state, its extra states, and the scrubber state on
// every lab with a scrubber outside dockOnly.
function statesFor(page) {
    return [null, ...(page.states ?? []), ...(page.lab && !page.dockOnly && !page.noScrubber ? [page.scrubberState ?? SCRUBBER_STATE] : [])];
}

// The cases one page visit can print: the page, its state (null: the default), the width and the
// view. One visit runs them all.
function casesFor(page, state, width, script) {
    const cases = [];
    if (Q025_WIDTHS.includes(width)) {
        if (page.lab && page.dockOnly) {
            if (script && state === null) cases.push(...DOCK_CHECKS);
        } else if (page.lab && state === (page.scrubberState ?? SCRUBBER_STATE)) {
            if (script) cases.push('scrubber-width');
        } else if (page.lab) {
            cases.push(...(script ? Q025_SCRIPT : Q025_NOSCRIPT));
        } else if (page.id === 'methodology' && !script) {
            cases.push('math-min-12px');
        }
    }
    if (state === null) {
        if (FRAME_WIDTHS.includes(width)) cases.push('frame-edges');
        if (page.deadStrip && DEAD_STRIP_WIDTHS.includes(width)) cases.push('no-dead-strip');
        if (page.lab && SHARE_WIDTHS.includes(width)) cases.push('share-at-panel-edge');
        if (page.lab && EXPLAIN_WIDTHS.includes(width)) cases.push('explain-stacks-tight');
        if (page.formulas && FORMULA_WIDTHS.includes(width)) cases.push('formula-fits');
        if (page.lab && Q073_WIDTHS.includes(width)) cases.push(...Q073_CASES.filter((c) => (c === 'no-playback-readouts' ? page.noPlayback : c !== 'playback-under-stage' || !page.noPlayback)));
        if (page.handles && script && HANDLE_WIDTHS.includes(width)) cases.push('stage-handles-not-focusable');
    }
    return cases;
}

// The id prefix of one page visit: page, state, width and view.
function atOf(page, state, width, script) {
    return `${page.id}${state ? `?${state}` : ''}@${width}/${script ? 'script' : 'noscript'}`;
}

// Every case id the run can print, for --list and --filter (a case that does not apply in a view,
// such as the dock at 768 px or a y title while the canvas is live, prints nothing).
function caseIds() {
    const ids = [];
    for (const v of VIEWPORTS) {
        for (const script of [true, false]) {
            for (const page of PAGES) {
                for (const state of statesFor(page)) {
                    const at = atOf(page, state, v.width, script);
                    for (const c of casesFor(page, state, v.width, script)) ids.push(`${at} ${c}`);
                }
            }
        }
    }
    for (const width of AXIS_ENDS.widths) {
        for (const lab of AXIS_ENDS.labs) for (const state of lab.states) ids.push(`${atOf(lab, state, width, false)} axis-ends`);
    }
    for (const width of CHEVRON.widths) ids.push(`${atOf(CHEVRON, CHEVRON.state, width, false)} l2-chevron-clear`);
    ids.push(`lab01?${SCAN.query}@${SCAN.from}-${SCAN.to}/noscript ytitle-scan`);
    for (const width of SOURCE.widths) {
        const at = `${SOURCE.id}?${SOURCE.query}@${width}`;
        for (const c of ['ylabels-on-plot', 'ytitle-in-span', 'ytitle-no-overlap', 'ytitle-width-table', 'source-min-plot']) ids.push(`${at}/noscript ${c}`);
        for (const c of ['source-min-plot']) ids.push(`${at}/script ${c}`);
    }
    ids.push(`${SOURCE.id}?${SOURCE.query}@${SOURCE.scan.from}-${SOURCE.scan.to}/noscript ytitle-scan`);
    for (const width of HANDOFF_WIDTHS) {
        for (const lab of LABS) for (const state of handoffStatesFor(lab)) ids.push(`${handoffAt(lab, state, width)} handoff-height`);
    }
    for (const width of DOT_GRID_WIDTHS) {
        for (const lab of LABS) ids.push(`${atOf(lab, null, width, false)} dot-grid`);
    }
    return ids;
}

// The states handoff-height opens a lab at (spec Q-050 G1): the default, each `states` entry and
// each `handoffStates` entry, never the scrubber state.
function handoffStatesFor(lab) {
    return [null, ...(lab.states ?? []), ...(lab.handoffStates ?? [])];
}

// The id prefix of one hand-off comparison: the lab, its state (atOf's form) and the width, both views.
function handoffAt(lab, state, width) {
    return `${lab.id}${state ? `?${state}` : ''}@${width}/noscript-script`;
}

// ---------------------------------------------------------------------------------------------
// Reporting.

const FINDING = {
    'no-sideways-scroll': 'F21',
    'focus-above-dock': 'F01',
    'footer-above-dock': 'F01',
    'scrubber-width': 'F06',
    'math-min-12px': 'F07',
    'ylabels-on-plot': 'F08',
    'ytitle-in-span': 'F08',
    'ytitle-no-overlap': 'F08',
    'ytitle-width-table': 'F08',
    'ytitle-scan': 'F08',
    'source-min-plot': 'F08',
    'tooltips-named': 'F03',
    'frame-edges': 'Q027',
    'no-dead-strip': 'Q027',
    'share-at-panel-edge': 'Q027',
    'explain-stacks-tight': 'Q027',
    'formula-fits': 'Q027',
    'l2-chevron-clear': 'Q027',
    'axis-ends': 'Q045',
    'handoff-height': 'Q047',
    'dot-grid': 'Q056',
    'stage-handles-not-focusable': 'Q066',
    'readouts-under-playback': 'Q073',
    'playback-under-stage': 'Q073',
    'panel-sliders-visible': 'Q073',
    'stage-width': 'Q073',
    'no-playback-readouts': 'Q073',
    'explain-halves': 'Q073',
    'prose-measure': 'Q073',
};

const results = [];

// One case line. notes print after it, pass or fail (measures the case reports without gating).
function report(at, check, failures, notes = []) {
    const id = `${at} ${check}`;
    if (!wanted(id)) return;
    const pass = failures.length === 0;
    results.push({ id, check, pass });
    const failed = pass ? '' : ` - ${failures.slice(0, 4).join('; ')}${failures.length > 4 ? `; and ${failures.length - 4} more` : ''}`;
    const detail = `${failed}${notes.length > 0 ? ` - ${notes.join('; ')}` : ''}`;
    console.log(`${pass ? 'PASS' : 'FAIL'} ${FINDING[check]} ${id}${detail}`);
}

function commit() {
    try {
        const sha = execSync('git rev-parse --short HEAD', { encoding: 'utf8' }).trim();
        const dirty = execSync('git status --porcelain', { encoding: 'utf8' }).trim().length > 0;
        return dirty ? `${sha} (the working tree has changes)` : sha;
    } catch {
        return 'unknown';
    }
}

// ---------------------------------------------------------------------------------------------
// In-page checks. Each runs through page.evaluate (the DevTools protocol, outside the page's CSP)
// and returns a list of failure texts; none changes the page except the y-title measurement,
// which adds and removes one off-screen span.

function sidewaysScroll() {
    const root = document.documentElement;
    return root.scrollWidth <= root.clientWidth ? [] : [`scrollWidth ${root.scrollWidth} > clientWidth ${root.clientWidth}`];
}

function tooltipsNamed() {
    const failures = [];
    const describedBy = new Set();
    for (const e of document.querySelectorAll('[tabindex="0"][aria-describedby]')) {
        for (const id of e.getAttribute('aria-describedby').split(/\s+/)) if (id) describedBy.add(id);
    }
    for (const tip of document.querySelectorAll('[role="tooltip"]')) {
        const text = tip.textContent.trim().slice(0, 40);
        if (!tip.id) failures.push(`no id: "${text}"`);
        else if (!describedBy.has(tip.id)) failures.push(`#${tip.id} named by no tabindex="0" trigger`);
    }
    return failures;
}

function mathFloor(minPx) {
    const failures = [];
    for (const e of document.querySelectorAll('math *')) {
        const ownText = [...e.childNodes].some((n) => n.nodeType === Node.TEXT_NODE && n.textContent.trim() !== '');
        if (!ownText) continue;
        const size = parseFloat(getComputedStyle(e).fontSize);
        if (size < minPx - 0.01) failures.push(`<${e.localName}> "${e.textContent.trim().slice(0, 12)}" ${size.toFixed(2)}px`);
    }
    return failures;
}

function dockPinned() {
    const dock = document.querySelector('.quant-lab-dock');
    return dock !== null && getComputedStyle(dock).position === 'fixed';
}

function footerAboveDock(eps) {
    window.scrollTo(0, document.documentElement.scrollHeight);
    const dockTop = document.querySelector('.quant-lab-dock').getBoundingClientRect().top;
    const footer = document.querySelector('footer');
    if (!footer) return ['no footer'];
    const r = footer.getBoundingClientRect();
    return r.bottom <= dockTop + eps ? [] : [`footer bottom ${r.bottom.toFixed(1)} below the dock's top ${dockTop.toFixed(1)}`];
}

// The focused element after a Tab: its description and whether it ends above the dock. Elements
// inside the dock are the dock itself and are not checked.
function focusedAgainstDock(eps) {
    const e = document.activeElement;
    if (!e || e === document.body || e === document.documentElement) return { done: true };
    window.__uiCheckSeen ??= new Set();
    if (window.__uiCheckSeen.has(e)) return { done: true };
    window.__uiCheckSeen.add(e);
    const dock = document.querySelector('.quant-lab-dock');
    if (dock.contains(e)) return { done: false };
    const r = e.getBoundingClientRect();
    if (r.width === 0 && r.height === 0) return { done: false };
    const dockTop = dock.getBoundingClientRect().top;
    if (r.bottom <= dockTop + eps) return { done: false };
    const name = e.id ? `#${e.id}` : `<${e.localName}> "${(e.getAttribute('aria-label') ?? e.textContent).replace(/\s+/g, ' ').trim().slice(0, 30)}"`;
    return { done: false, failure: `${name} ends at ${r.bottom.toFixed(1)}, dock top ${dockTop.toFixed(1)}` };
}

// The stage's canvases before the Tab walk (spec Q-066, rule 4): the drag handles are drawn on a
// canvas, so the page has at least one stage canvas and none of them takes keyboard focus.
function stageCanvases() {
    const canvases = [...document.querySelectorAll('[data-lab-stage] canvas')];
    if (canvases.length === 0) return ['no stage canvas'];
    return canvases.filter((c) => c.tabIndex >= 0).map((c) => `a stage canvas has tabindex ${c.getAttribute('tabindex')}`);
}

// The focused element after a Tab: whether it is a canvas (where the handles are drawn).
function focusedOnCanvas() {
    const e = document.activeElement;
    if (!e || e === document.body || e === document.documentElement) return { done: true };
    window.__uiCheckSeen ??= new Set();
    if (window.__uiCheckSeen.has(e)) return { done: true };
    window.__uiCheckSeen.add(e);
    if (e.localName !== 'canvas') return { done: false };
    return { done: false, failure: `Tab landed on a canvas${e.closest('[data-lab-stage]') ? ' in the stage' : ''}` };
}

function scrubberWidth({ minPx, eps }) {
    const scrubber = document.querySelector('input[type="range"][id$="-scrubber"]');
    if (!scrubber) return ['no scrubber'];
    const css = parseFloat(getComputedStyle(scrubber).minWidth);
    const min = Number.isFinite(css) && css > 0 ? css : minPx;
    const width = scrubber.getBoundingClientRect().width;
    return width + eps >= min ? [] : [`#${scrubber.id} ${width.toFixed(1)}px < ${min}px`];
}

// The y-title checks over every visible chart frame: a role="img" wrapper holding a vertical
// title, the plot (its largest visible SVG outside aria-hidden parts), its y tick labels (the
// -translate-y-1/2 spans left of the plot) and its other text.
function yTitles({ eps, tickRowRem }) {
    const out = { labels: [], span: [], overlap: [], widths: [], measured: [], frames: 0 };
    const rem = parseFloat(getComputedStyle(document.documentElement).fontSize);
    const shown = (e) => {
        const r = e.getBoundingClientRect();
        return r.width > 0 && r.height > 0 && getComputedStyle(e).visibility === 'visible';
    };
    const textRects = (root, skip) => {
        const rects = [];
        const walker = document.createTreeWalker(root, NodeFilter.SHOW_TEXT);
        for (let n = walker.nextNode(); n; n = walker.nextNode()) {
            if (n.textContent.trim() === '' || (skip && skip.contains(n)) || !shown(n.parentElement)) continue;
            const range = document.createRange();
            range.selectNodeContents(n);
            for (const r of range.getClientRects()) if (r.width > 0 && r.height > 0) rects.push({ r, text: n.textContent.trim().slice(0, 20) });
        }
        return rects;
    };
    const union = (rects) => rects.reduce((u, { r }) => ({
        top: Math.min(u.top, r.top), bottom: Math.max(u.bottom, r.bottom),
        left: Math.min(u.left, r.left), right: Math.max(u.right, r.right),
    }), { top: Infinity, bottom: -Infinity, left: Infinity, right: -Infinity });
    const f = (x) => x.toFixed(1);

    for (const frame of document.querySelectorAll('[role="img"]')) {
        if (!shown(frame)) continue;
        const titles = [...frame.querySelectorAll('*')].filter((e) =>
            getComputedStyle(e).writingMode.startsWith('vertical') && shown(e)
            && [...e.childNodes].some((n) => n.nodeType === Node.TEXT_NODE && n.textContent.trim() !== ''));
        if (titles.length === 0) continue;
        const svgs = [...frame.querySelectorAll('svg')].filter((s) =>
            shown(s) && !s.closest('[aria-hidden="true"]') && !s.parentElement.closest('svg'));
        if (svgs.length === 0) continue;
        const area = (s) => { const r = s.getBoundingClientRect(); return r.width * r.height; };
        const plot = svgs.reduce((a, b) => (area(b) > area(a) ? b : a)).getBoundingClientRect();
        const name = frame.getAttribute('data-chart') ?? (frame.getAttribute('aria-label') ?? '').slice(0, 24);
        out.frames++;

        // The y tick labels sit on the plot.
        for (const label of frame.querySelectorAll('span.-translate-y-1\\/2')) {
            if (!shown(label)) continue;
            const r = label.getBoundingClientRect();
            if (r.right > plot.left + eps) continue;
            const mid = (r.top + r.bottom) / 2;
            if (mid < plot.top - eps || mid > plot.bottom + eps) {
                out.labels.push(`${name}: "${label.textContent.trim()}" centre ${f(mid)} off the plot ${f(plot.top)}..${f(plot.bottom)}`);
            }
        }

        for (const title of titles) {
            const text = title.textContent.trim();
            const own = textRects(title, null);
            if (own.length === 0) continue;
            const box = union(own);
            const height = box.bottom - box.top;

            // Column 1's span: the plot's top to the bottom of the x-tick row, left of the plot,
            // centred on the plot while it fits, else its top at the plot's top.
            const spanBottom = plot.bottom + tickRowRem * rem;
            const where = [];
            if (box.top < plot.top - eps) where.push(`top ${f(box.top)} above the plot's ${f(plot.top)}`);
            if (box.bottom > spanBottom + eps) where.push(`bottom ${f(box.bottom)} below the tick row's ${f(spanBottom)}`);
            // A title right of the plot (LAB11's colour scale title) is checked on that side.
            const right = (box.left + box.right) / 2 > (plot.left + plot.right) / 2;
            if (!right && box.right > plot.left + eps) where.push(`right ${f(box.right)} into the plot at ${f(plot.left)}`);
            if (!right && box.left < frame.getBoundingClientRect().left - eps) where.push(`left ${f(box.left)} outside the chart`);
            if (right && box.left < plot.right - eps) where.push(`left ${f(box.left)} into the plot at ${f(plot.right)}`);
            if (right && box.right > frame.getBoundingClientRect().right + eps) where.push(`right ${f(box.right)} outside the chart`);
            if (height <= plot.height + eps) {
                const off = (box.top + box.bottom) / 2 - (plot.top + plot.bottom) / 2;
                if (Math.abs(off) > 1) where.push(`centre ${f(off)}px off the plot's`);
            } else if (Math.abs(box.top - plot.top) > 1) {
                where.push(`taller than the plot but top ${f(box.top)} not at its ${f(plot.top)}`);
            }
            if (where.length > 0) out.span.push(`${name} "${text}": ${where.join(', ')}`);

            // No other text box of the chart intersects the title's.
            for (const { r, text: other } of textRects(frame, title)) {
                for (const { r: t } of own) {
                    const w = Math.min(r.right, t.right) - Math.max(r.left, t.left);
                    const h = Math.min(r.bottom, t.bottom) - Math.max(r.top, t.top);
                    if (w > eps && h > eps) {
                        out.overlap.push(`${name} "${text}" over "${other}"`);
                        break;
                    }
                }
            }

            // The width table: ChartYTitle renders the entry (L, W2, W3) - L the title's one-line
            // width in em, W2 and W3 the longer line of its best two- and three-line break - in the
            // title span's own max-height, calc(L - clamp(0em, (L - 100%) * 1000, L - W2) -
            // clamp(0em, (W2 - 100%) * 1000, W2 - W3)) (spec Q-025, open question 23): L is its
            // first em value, W2 the em value before the second "- 100%", W3 that W2 less the last
            // em value.
            let entry = null;
            let entry2 = null;
            let entry3 = null;
            const extent = (title.getAttribute('style') ?? '').match(
                /max-height:\s*calc\(([\d.]+)em - clamp\(0em, \([\d.]+em - 100%\) \* 1000, [\d.]+em\) - clamp\(0em, \(([\d.]+)em - 100%\) \* 1000, ([\d.]+)em\)\)/);
            if (extent) {
                entry = parseFloat(extent[1]);
                entry2 = parseFloat(extent[2]);
                entry3 = Math.round((entry2 - parseFloat(extent[3])) * 1e4) / 1e4;
            }
            const cs = getComputedStyle(title);
            const em = (t) => {
                const probe = document.createElement('span');
                probe.textContent = t;
                Object.assign(probe.style, {
                    position: 'absolute', left: '-10000px', top: '0', whiteSpace: 'nowrap', writingMode: 'horizontal-tb',
                    fontFamily: cs.fontFamily, fontSize: cs.fontSize, fontWeight: cs.fontWeight, fontStyle: cs.fontStyle,
                    letterSpacing: cs.letterSpacing, fontFeatureSettings: cs.fontFeatureSettings,
                });
                document.body.appendChild(probe);
                const width = probe.getBoundingClientRect().width / parseFloat(cs.fontSize);
                probe.remove();
                return width;
            };
            const measured = em(text);
            // The best two-line break at a space: the split whose longer line is shortest (one
            // word: the title itself).
            const words = text.split(/ +/);
            let measured2 = measured;
            for (let i = 1; i < words.length; i++) {
                measured2 = Math.min(measured2, Math.max(em(words.slice(0, i).join(' ')), em(words.slice(i).join(' '))));
            }
            // The best three-line break at spaces (fewer than three words: the two-line one).
            let measured3 = measured2;
            for (let i = 1; i < words.length - 1; i++) {
                for (let j = i + 1; j < words.length; j++) {
                    measured3 = Math.min(measured3, Math.max(
                        em(words.slice(0, i).join(' ')), em(words.slice(i, j).join(' ')), em(words.slice(j).join(' '))));
                }
            }
            out.measured.push(`${name} "${text}": L ${measured.toFixed(3)}em, W2 ${measured2.toFixed(3)}em, W3 ${measured3.toFixed(3)}em`
                + (entry === null ? '' : ` (entry ${entry}, ${entry2}, ${entry3})`));
            if (entry === null) out.widths.push(`${name} "${text}": no ChartTitleWidths entry in its span's max-height (measured ${measured.toFixed(3)}em)`);
            else if (measured > entry + 0.001) out.widths.push(`${name} "${text}": measured ${measured.toFixed(3)}em > entry ${entry}em`);
            if (entry2 !== null && measured2 > entry2 + 0.001) out.widths.push(`${name} "${text}": two-line break measured ${measured2.toFixed(3)}em > W2 entry ${entry2}em`);
            if (entry3 !== null && measured3 > entry3 + 0.001) out.widths.push(`${name} "${text}": three-line break measured ${measured3.toFixed(3)}em > W3 entry ${entry3}em`);
        }
    }
    return out;
}

// One step of the LAB01 scan: the y title's text boxes against its y-label column (the parent of
// the -translate-y-1/2 labels) and the page gutter (left of the content box of <main>, or of the
// chart when the chart starts further left than that).
function yTitleClear(eps) {
    const failures = [];
    const frame = [...document.querySelectorAll('[role="img"]')].find((f) => f.getBoundingClientRect().width > 0
        && [...f.querySelectorAll('*')].some((e) => getComputedStyle(e).writingMode.startsWith('vertical')));
    if (!frame) return ['no chart with a y title'];
    const title = [...frame.querySelectorAll('*')].find((e) => getComputedStyle(e).writingMode.startsWith('vertical')
        && [...e.childNodes].some((n) => n.nodeType === Node.TEXT_NODE && n.textContent.trim() !== ''));
    const range = document.createRange();
    range.selectNodeContents(title);
    const rects = [...range.getClientRects()].filter((r) => r.width > 0 && r.height > 0);
    const column = frame.querySelector('span.-translate-y-1\\/2')?.parentElement?.getBoundingClientRect();
    const main = document.querySelector('main') ?? document.body;
    const ms = getComputedStyle(main);
    const gutter = main.getBoundingClientRect().left + parseFloat(ms.borderLeftWidth) + parseFloat(ms.paddingLeft);
    for (const r of rects) {
        if (r.left < gutter - eps) failures.push(`title left ${r.left.toFixed(1)} in the page gutter (content starts at ${gutter.toFixed(1)})`);
        if (column) {
            const w = Math.min(r.right, column.right) - Math.max(r.left, column.left);
            const h = Math.min(r.bottom, column.bottom) - Math.max(r.top, column.top);
            if (w > eps && h > eps) failures.push(`title (right ${r.right.toFixed(1)}) over the y-label column (left ${column.left.toFixed(1)})`);
        }
    }
    return [...new Set(failures)];
}

// The Source chart's plot box in the SVG prerender ([data-chart="source"]): its rect relative to
// the stage (the figure), and its height against the least height. With script on the SVG is
// hidden behind data-stage-live; the attribute is lifted for the measurement and put back in the
// same task, so nothing renders in between.
function sourceSvgPlot({ minPlotRem, eps }) {
    const figure = document.querySelector('[data-lab-stage]');
    if (!figure) return { failures: ['no stage'] };
    const live = figure.hasAttribute('data-stage-live');
    const value = figure.getAttribute('data-stage-live');
    if (live) figure.removeAttribute('data-stage-live');
    try {
        const frame = figure.querySelector('[data-chart="source"]');
        const svg = frame?.querySelector('svg');
        if (!svg) return { failures: ['no Source chart in the prerender'] };
        const r = svg.getBoundingClientRect();
        const f = figure.getBoundingClientRect();
        const rem = parseFloat(getComputedStyle(document.documentElement).fontSize);
        const failures = r.height + eps >= minPlotRem * rem
            ? []
            : [`Source plot ${r.height.toFixed(1)}px < ${minPlotRem}rem (${(minPlotRem * rem).toFixed(1)}px)`];
        return { failures, plot: { left: r.left - f.left, top: r.top - f.top, width: r.width, height: r.height } };
    } finally {
        if (live) figure.setAttribute('data-stage-live', value ?? '');
    }
}

// The Source chart's plot on the live canvas, read from its pixels (the page ships no hook): near
// the SVG plot's left edge the column with the longest vertical run of ink below the histogram is
// the y axis, and its run's top the plot's top; the lowest row whose ink runs across 90 % of the
// plot's width from that column is the x axis, the plot's bottom. Ink is any pixel unlike the
// canvas's corner. Returned relative to the stage, in CSS px, to compare with sourceSvgPlot.
function sourceCanvasPlot(svgPlot) {
    const figure = document.querySelector('[data-lab-stage]');
    const canvas = figure?.querySelector('canvas');
    if (!canvas || canvas.getBoundingClientRect().height === 0) return { failures: ['no live canvas'] };
    const c = canvas.getBoundingClientRect();
    const f = figure.getBoundingClientRect();
    const scale = canvas.width / c.width;
    const data = canvas.getContext('2d').getImageData(0, 0, canvas.width, canvas.height).data;
    const at = (x, y) => (y * canvas.width + x) * 4;
    const bg = data.slice(at(1, 1), at(1, 1) + 4);
    const ink = (x, y) => {
        const i = at(x, y);
        if (bg[3] === 0) return data[i + 3] > 64;
        return Math.abs(data[i] - bg[0]) + Math.abs(data[i + 1] - bg[1]) + Math.abs(data[i + 2] - bg[2]) > 60;
    };
    // The expected plot in canvas pixels.
    const left = Math.round((svgPlot.left - (c.left - f.left)) * scale);
    const top = Math.round((svgPlot.top - (c.top - f.top)) * scale);
    // The canvas's gutter may differ from the SVG's (its title column is its own), so the y axis
    // is the rightmost column up to the SVG plot's left edge whose longest run of ink near the
    // Source chart is at least 60 % of the SVG plot's height (the y title's letters and the
    // y labels break into short runs; the plot's inner vertical lines lie right of that edge).
    const from = Math.max(0, top - Math.round(24 * scale));
    const to = Math.min(canvas.height, Math.round((svgPlot.top + svgPlot.height + 24 - (c.top - f.top)) * scale));
    const least = svgPlot.height * scale * 0.6;
    let best = { x: -1, start: 0, length: 0 };
    for (let x = 0; x <= Math.min(canvas.width - 1, left + Math.round(6 * scale)); x++) {
        let run = { start: 0, length: 0 };
        let start = -1;
        for (let y = from; y <= to; y++) {
            const on = y < to && ink(x, y);
            if (on && start < 0) start = y;
            if (!on && start >= 0) {
                if (y - start > run.length) run = { start, length: y - start };
                start = -1;
            }
        }
        if (run.length >= least) best = { x, ...run };
    }
    if (best.x < 0) return { failures: ['no y axis found on the canvas near the Source plot'] };
    const width = Math.round(svgPlot.width * scale * 0.9);
    let bottom = -1;
    for (let y = best.start; y < Math.min(canvas.height, best.start + best.length + Math.round(8 * scale)); y++) {
        let run = 0;
        while (best.x + run < canvas.width && ink(best.x + run, y)) run++;
        if (run >= width) bottom = y + 1;
    }
    if (bottom < 0) return { failures: ['no x axis found on the canvas under the Source plot'] };
    // `bottom` is one past the x axis's last ink row, so bottom - 1 - start leaves out the axis stroke
    // the SVG plot's edges do not count either (spec Q-047 H6).
    return {
        failures: [],
        plot: { top: best.start / scale + (c.top - f.top), height: (bottom - 1 - best.start) / scale },
    };
}

// The frame (spec Q-027 rule 11, DS-16): the content box of the layout's header and footer inner
// div (border-box left + padding-left, right likewise), and the border boxes of the h1 and the
// page body (main's first element child with a box) share one left edge within tol; the header,
// the footer and, when spans, the page body share one right edge. The layout's header and footer
// are the ones outside <main> (the catalogue has a <header> of its own).
function frameEdges({ tol, spans }) {
    const failures = [];
    const outside = (selector) => [...document.querySelectorAll(selector)].find((e) => !e.closest('main'));
    const content = (e) => {
        const r = e.getBoundingClientRect();
        const s = getComputedStyle(e);
        return {
            left: r.left + parseFloat(s.borderLeftWidth) + parseFloat(s.paddingLeft),
            right: r.right - parseFloat(s.borderRightWidth) - parseFloat(s.paddingRight),
        };
    };
    const hasBox = (e) => { const r = e.getBoundingClientRect(); return r.width > 0 && r.height > 0; };
    const header = outside('header')?.firstElementChild;
    const footer = outside('footer')?.firstElementChild;
    const main = document.querySelector('main');
    const body = main ? [...main.children].find(hasBox) : null;
    const title = main?.querySelector('h1');
    if (!header) failures.push('no header inner div');
    if (!footer) failures.push('no footer inner div');
    if (!body) failures.push('no page body in <main>');
    if (!title) failures.push('no h1');
    if (failures.length > 0) return failures;

    const f = (x) => x.toFixed(1);
    const h = content(header);
    const lefts = [['footer', content(footer).left], ['h1', title.getBoundingClientRect().left], ['page body', body.getBoundingClientRect().left]];
    for (const [name, left] of lefts) {
        if (Math.abs(left - h.left) > tol) failures.push(`${name} left ${f(left)} != header content left ${f(h.left)}`);
    }
    const rights = [['footer', content(footer).right], ...(spans ? [['page body', body.getBoundingClientRect().right]] : [])];
    for (const [name, right] of rights) {
        if (Math.abs(right - h.right) > tol) failures.push(`${name} right ${f(right)} != header content right ${f(h.right)}`);
    }
    return failures;
}

// No dead strip (spec Q-027 rule 11, DS-17): among the blocks of a row - the lab grid's direct
// children (an element with display: contents, such as the dock, stands for its children, and so
// does the explanation wrapper .quant-lab-explain, a block from 1200 px, so that What you see and
// Theory are measured each against its neighbour; spec Q-073), or on
// another page the page body's direct children and the children of every grid in it outside a
// chart (role="img") - no two horizontally adjacent blocks are more than maxRem apart, box to box.
// Two blocks are adjacent when their vertical extents overlap and the right one is the nearest
// block starting at or right of the left one's right edge.
function deadStrips({ maxRem, eps }) {
    const rem = parseFloat(getComputedStyle(document.documentElement).fontSize);
    const max = maxRem * rem;
    const failures = [];
    const flat = (parent) => [...parent.children].flatMap((e) => (getComputedStyle(e).display === 'contents' || e.classList.contains('quant-lab-explain') ? flat(e) : [e]));
    const boxes = (parent) => flat(parent)
        .filter((e) => getComputedStyle(e).position !== 'fixed')
        .map((e) => ({ e, r: e.getBoundingClientRect() }))
        .filter(({ r }) => r.width > 0 && r.height > 0);
    const name = (e) => `<${e.localName}${e.id ? `#${e.id}` : ''}${e.classList.length ? `.${[...e.classList].filter((c) => c.startsWith('quant-') || /^\[grid-area/.test(c))[0] ?? e.classList[0]}` : ''}>`;

    const grid = document.querySelector('.quant-lab-grid');
    const main = document.querySelector('main');
    const body = main ? [...main.children].find((e) => e.getBoundingClientRect().width > 0) : null;
    if (!grid && !body) return ['no page body'];
    const rows = grid
        ? [grid]
        : [body, ...[...body.querySelectorAll('*')].filter((e) => getComputedStyle(e).display === 'grid' && !e.closest('[role="img"]'))];

    for (const row of rows) {
        const items = boxes(row);
        for (const a of items) {
            let nearest = null;
            for (const b of items) {
                if (b === a || b.r.left < a.r.right - eps) continue;
                const overlap = Math.min(a.r.bottom, b.r.bottom) - Math.max(a.r.top, b.r.top);
                if (overlap <= 1) continue;
                if (!nearest || b.r.left < nearest.r.left) nearest = b;
            }
            if (!nearest) continue;
            const gap = nearest.r.left - a.r.right;
            if (gap > max + eps) failures.push(`${name(a.e)} .. ${name(nearest.e)}: gap ${gap.toFixed(1)}px > ${maxRem}rem (${max}px)`);
        }
    }
    return failures;
}

// Share at the panel's edge (spec Q-027 rule 11, DEC-201): from 1200 px .quant-lab-share's left
// edge equals the parameter panel's (.quant-lab-params) within tol.
function shareAtPanelEdge(tol) {
    const share = document.querySelector('.quant-lab-share');
    const panel = document.querySelector('.quant-lab-params');
    if (!share) return ['no .quant-lab-share'];
    if (!panel) return ['no .quant-lab-params'];
    const s = share.getBoundingClientRect().left;
    const p = panel.getBoundingClientRect().left;
    return Math.abs(s - p) <= tol ? [] : [`share left ${s.toFixed(1)} != panel left ${p.toFixed(1)}`];
}

// The explanation's columns stack tight (spec Q-027 rule 11, Review UI-1): from 1200 px What you
// see and Theory stack in the explain area and Try this and Caveats in theirs, each column on its
// own, so Theory's border-box top is What you see's bottom plus Theory's margin-top, and Caveats'
// top Try this's bottom plus Caveats' margin-top, within tol. The sections are found by their
// headings' ids (<prefix>-<block>-heading).
function explainStacksTight(tol) {
    const failures = [];
    const section = (block) => document.querySelector(`section[aria-labelledby$="-${block}-heading"]`);
    for (const [upper, lower] of [['whatyousee', 'theory'], ['trythis', 'caveats']]) {
        const a = section(upper);
        const b = section(lower);
        if (!a || !b) { failures.push(`no ${a ? lower : upper} section`); continue; }
        const expected = a.getBoundingClientRect().bottom + parseFloat(getComputedStyle(b).marginTop);
        const top = b.getBoundingClientRect().top;
        if (Math.abs(top - expected) > tol) {
            failures.push(`${lower} top ${top.toFixed(1)} != ${upper} bottom + margin-top ${expected.toFixed(1)} (gap ${(top - expected).toFixed(1)}px)`);
        }
    }
    return failures;
}

// Formulas fit their column (spec Q-027 rule 12, DEC-196): every visible .quant-formula > math is
// at most maxPx wide - measured on its content (the union of its children's boxes), so the
// measure does not depend on how the math box itself is sized - and no .quant-formula box scrolls
// sideways. /methodology sets its formula boxes without the class (an overflow-x-auto div), so the
// parent of every block <math> counts as a formula box too.
function formulaFits({ maxPx, eps }) {
    const failures = [];
    const boxes = [...new Set([
        ...document.querySelectorAll('.quant-formula'),
        ...[...document.querySelectorAll('math[display="block"]')].map((m) => m.parentElement),
    ])].filter((e) => e.getBoundingClientRect().width > 0);
    if (boxes.length === 0) return ['no visible formula box'];
    for (const box of boxes) {
        for (const math of box.querySelectorAll(':scope > math')) {
            const range = document.createRange();
            range.selectNodeContents(math);
            const width = range.getBoundingClientRect().width;
            if (width > maxPx + eps) failures.push(`math "${math.textContent.replace(/\s+/g, ' ').trim().slice(0, 24)}" ${width.toFixed(1)}px > ${maxPx}px`);
        }
        if (box.scrollWidth > box.clientWidth + eps) {
            failures.push(`.quant-formula "${box.textContent.replace(/\s+/g, ' ').trim().slice(0, 24)}" scrollWidth ${box.scrollWidth} > clientWidth ${box.clientWidth}`);
        }
    }
    return failures;
}

// The desktop lab grid of spec Q-073 (rules 1-4, 6; DEC-597; option b1), one measure for all its
// cases: the failures of each, panel-sliders-visible's notes (rule 6e, reported, not gated), and
// playback null on a page that shows no playback bar. A grid item is found by its grid-area class
// ([grid-area:<name>]), the explanation sections by their headings' ids. The frame is the lab grid's
// content box; a half of it is (frame - --quant-space-6) / 2, the left one at the frame's left edge,
// the right one at its right.
function readoutsLayout({ tol, eps, panelMinRem, panelTrackPx, stageTop, measureCh }) {
    const root = getComputedStyle(document.documentElement);
    const rem = parseFloat(root.fontSize);
    const length = (v) => (v.trim().endsWith('rem') ? parseFloat(v) * rem : parseFloat(v));
    const f = (x) => x.toFixed(1);
    const hasBox = (e) => { const r = e.getBoundingClientRect(); return r.width > 0 && r.height > 0; };
    const area = (name) => [...document.querySelectorAll(`[class~="[grid-area:${name}]"]`)].find(hasBox) ?? null;
    const section = (block) => document.querySelector(`section[aria-labelledby$="-${block}-heading"]`);
    const marginTop = (e) => parseFloat(getComputedStyle(e).marginTop);
    const out = { under: [], playback: [], panel: [], panelNotes: [], width: [], noPlayback: [], halves: [], measure: [] };

    const grid = document.querySelector('.quant-lab-grid');
    const stage = area('stage');
    const panel = area('panel');
    const readouts = area('readouts');
    const bar = area('playback');
    const missing = [['.quant-lab-grid', grid], ['stage', stage], ['panel', panel], ['readouts', readouts]].filter(([, e]) => !e).map(([n]) => `no ${n}`);
    if (missing.length > 0) {
        for (const key of ['under', 'playback', 'panel', 'width', 'noPlayback', 'halves']) out[key].push(...missing);
    } else {
        const s = stage.getBoundingClientRect();
        const p = panel.getBoundingClientRect();
        const r = readouts.getBoundingClientRect();
        const gs = getComputedStyle(grid);
        const g = grid.getBoundingClientRect();
        const frameLeft = g.left + grid.clientLeft + parseFloat(gs.paddingLeft);
        const frame = grid.clientWidth - parseFloat(gs.paddingLeft) - parseFloat(gs.paddingRight);
        const gap = length(root.getPropertyValue('--quant-space-6'));
        const panelMin = panelMinRem * rem;
        // The readouts' top, left and right edges against the stage's (rules 2, 4, 6b, 6c), with the
        // box they stand under: the playback bar, or the stage on a page that shows none.
        const above = bar ? ['playback bar', bar.getBoundingClientRect()] : ['stage', s];
        const underTop = above[1].bottom + marginTop(readouts);
        const underStage = (list) => {
            if (Math.abs(r.top - underTop) > tol) list.push(`readouts top ${f(r.top)} != ${above[0]} bottom + margin-top ${f(underTop)} (gap ${f(r.top - underTop)}px)`);
            if (Math.abs(r.left - s.left) > tol) list.push(`readouts left ${f(r.left)} != stage left ${f(s.left)}`);
            if (Math.abs(r.right - s.right) > tol) list.push(`readouts right ${f(r.right)} != stage right ${f(s.right)}`);
        };

        // readouts-under-playback
        underStage(out.under);
        if (readouts.scrollHeight > readouts.clientHeight) out.under.push(`readouts scroll: scrollHeight ${readouts.scrollHeight} > clientHeight ${readouts.clientHeight}`);

        // playback-under-stage: no growth exception (rule 6a).
        if (!bar) {
            out.playback = null;
        } else {
            const b = bar.getBoundingClientRect();
            const expected = s.bottom + marginTop(bar);
            if (Math.abs(b.top - expected) > tol) out.playback.push(`playback top ${f(b.top)} != stage bottom + margin-top ${f(expected)} (gap ${f(b.top - expected)}px)`);
        }

        // panel-sliders-visible: the panel's visible bottom is its padding box's, and a control's
        // bottom is taken as it lies with the panel unscrolled (rule 6d); the notes are rule 6e's.
        if (p.height < panelMin - tol) out.panel.push(`panel height ${f(p.height)} < ${panelMinRem}rem (${f(panelMin)}px)`);
        const visibleBottom = p.top + panel.clientTop + panel.clientHeight;
        const unscrolled = (e) => e.getBoundingClientRect().bottom + panel.scrollTop;
        const slider = panel.querySelectorAll('input[type="range"]')[1] ?? null;
        if (!slider) out.panel.push('fewer than two sliders in the panel');
        else if (unscrolled(slider) > visibleBottom + eps) out.panel.push(`second slider bottom ${f(unscrolled(slider) - p.top)} below the panel's visible height ${f(visibleBottom - p.top)} without scrolling`);
        const preset = panel.querySelector('[data-preset]')?.parentElement ?? null;
        out.panelNotes.push(preset
            ? `preset row bottom ${f(unscrolled(preset) - p.top)} against the panel's visible height ${f(visibleBottom - p.top)} (${unscrolled(preset) > visibleBottom + eps ? 'below' : 'within'})`
            : 'no preset row in the panel');
        out.panelNotes.push(`readouts height ${f(r.height)}px`);
        if (stageTop) out.panelNotes.push(`stage top ${f(s.top + window.scrollY)}px`);

        // stage-width
        const stageWidth = frame - panelTrackPx - gap;
        if (Math.abs(s.width - stageWidth) > tol) out.width.push(`stage width ${f(s.width)} != frame ${f(frame)} - ${panelTrackPx} - ${f(gap)} = ${f(stageWidth)}`);

        // no-playback-readouts
        if (bar) out.noPlayback.push('a playback bar is shown');
        else underStage(out.noPlayback);

        // explain-halves
        const half = (frame - gap) / 2;
        const leftEnd = frameLeft + half;
        const rightStart = frameLeft + frame - half;
        const rightEnd = frameLeft + frame;
        const edges = [['whatyousee', frameLeft, leftEnd], ['theory', null, leftEnd], ['trythis', rightStart, rightEnd], ['caveats', null, rightEnd]];
        for (const [block, left, right] of edges) {
            const e = section(block);
            if (!e) { out.halves.push(`no ${block} section`); continue; }
            const b = e.getBoundingClientRect();
            if (left !== null && Math.abs(b.left - left) > tol) out.halves.push(`${block} left ${f(b.left)} != its half's left ${f(left)}`);
            if (Math.abs(b.right - right) > tol) out.halves.push(`${block} right ${f(b.right)} != its half's right ${f(right)}`);
        }
    }

    // prose-measure: "0" measured in each element's computed font, as the ch unit is.
    const context = document.createElement('canvas').getContext('2d');
    const elements = [...document.querySelectorAll('.quant-lab-prose')].flatMap((e) => [...e.querySelectorAll('p, li, blockquote, dd')]).filter(hasBox);
    if (elements.length === 0) out.measure.push('no visible prose text');
    for (const e of elements) {
        const cs = getComputedStyle(e);
        context.font = `${cs.fontStyle} ${cs.fontWeight} ${cs.fontSize} ${cs.fontFamily}`;
        const max = measureCh * context.measureText('0').width + tol;
        const width = e.getBoundingClientRect().width;
        if (width > max) out.measure.push(`<${e.localName}> "${e.textContent.replace(/\s+/g, ' ').trim().slice(0, 24)}" ${f(width)}px > ${measureCh}ch + ${tol} (${f(max)}px)`);
    }
    return out;
}

// The axis ends (spec Q-027 rule 9, DS-20; spec Q-045, A1-A4), in the SVG prerender: for each
// chart ([data-chart="<name>"]) the plot is its largest visible <svg> outside aria-hidden parts
// and the tick labels the HTML spans around it (the StageSvgs: x labels -translate-x-1/2 text-xs
// in the row under the plot, y labels -translate-y-1/2 text-xs in the label column), placed by a
// percentage of the plot. charts maps each chart to its axes and each axis to its expected end's
// inset share from both plot edges (0 the edge, A4 a support value inside it). Each end of each
// listed axis needs a visible label (not hidden by the thinning classes) whose centre lies within
// share of the axis length of it; on a log axis the screen distance is the log10 distance. A span
// the selectors match must lie outside the plot (F3): below it for x, left of it for y - an
// in-plot span such as LAB05's curve labels (text-caption) or a marker is not a tick label.
function axisEnds({ charts, share, eps }) {
    const failures = [];
    const visible = (e) => {
        const r = e.getBoundingClientRect();
        return r.width > 0 && r.height > 0 && getComputedStyle(e).visibility === 'visible';
    };
    const area = (s) => { const r = s.getBoundingClientRect(); return r.width * r.height; };
    for (const [chart, ends] of Object.entries(charts)) {
        const frame = document.querySelector(`[data-chart="${chart}"]`);
        if (!frame) { failures.push(`no ${chart} chart`); continue; }
        const svgs = [...frame.querySelectorAll('svg')].filter((s) =>
            visible(s) && !s.closest('[aria-hidden="true"]') && !s.parentElement.closest('svg'));
        if (svgs.length === 0) { failures.push(`${chart}: no plot`); continue; }
        const plot = svgs.reduce((a, b) => (area(b) > area(a) ? b : a)).getBoundingClientRect();
        const axes = {
            x: { selector: 'span.-translate-x-1\\/2.text-xs', length: plot.width, at: (r) => ((r.left + r.right) / 2 - plot.left) / plot.width, outside: (r) => r.top >= plot.bottom - eps },
            y: { selector: 'span.-translate-y-1\\/2.text-xs', length: plot.height, at: (r) => (plot.bottom - (r.top + r.bottom) / 2) / plot.height, outside: (r) => r.right <= plot.left + eps },
        };
        for (const [axis, { selector, length, at, outside }] of Object.entries(axes)) {
            const spans = [...frame.querySelectorAll(selector)].filter(visible);
            for (const s of spans) {
                if (!outside(s.getBoundingClientRect())) failures.push(`${chart} ${axis}: in-plot span "${s.textContent.trim().slice(0, 20)}" matches the label selector`);
            }
            if (!(axis in ends)) continue;
            const positions = spans.map((s) => ({ text: s.textContent.trim(), p: at(s.getBoundingClientRect()) }));
            if (positions.length === 0) { failures.push(`${chart} ${axis}: no visible labels`); continue; }
            const inset = ends[axis];
            const slack = share + eps / length;
            const low = positions.reduce((a, b) => (b.p < a.p ? b : a));
            const high = positions.reduce((a, b) => (b.p > a.p ? b : a));
            const pct = (p) => `${(p * 100).toFixed(1)} %`;
            if (Math.abs(low.p - inset) > slack) failures.push(`${chart} ${axis}: low end at ${pct(inset)} unlabelled, nearest "${low.text}" at ${pct(low.p)}`);
            if (Math.abs(high.p - (1 - inset)) > slack) failures.push(`${chart} ${axis}: high end at ${pct(1 - inset)} unlabelled, nearest "${high.text}" at ${pct(high.p)}`);
        }
    }
    return failures;
}

// LAB02's off-scale dots' chevrons in the SVG prerender (script off). In each chart a chevron is
// any [data-dot-chevron] / [data-error-dot-chevron] element; its box is its client rect (the
// stroke's geometry, a 6 x 3 px box), its tip the box edge nearer the dot. Its dot is the dot
// subpath (an "M x y h0" of the [data-dot] / [data-error-dot] path with the same data-highlight)
// nearest it on screen, its centre mapped through the plot's screen CTM and its radius half its
// computed stroke width (a non-scaling round cap). The tip must lie gapPx from the dot's edge on
// the chevron's side, within tol, and the two boxes must not overlap. A chart with no chevron fails:
// the state is chosen so that both have one.
function chevronsClear({ charts, gapPx, tol }) {
    const failures = [];
    for (const chart of charts) {
        const frame = document.querySelector(`[data-chart="${chart}"]`);
        if (!frame) { failures.push(`no ${chart} chart`); continue; }
        const plot = [...frame.querySelectorAll('svg')].find((s) => !s.parentElement.closest('svg') && s.getBoundingClientRect().width > 0);
        if (!plot) { failures.push(`${chart}: no plot`); continue; }
        const dotAttr = chart === 'error' ? 'data-error-dot' : 'data-dot';
        const chevrons = [...frame.querySelectorAll(`[${dotAttr}-chevron]`)];
        if (chevrons.length === 0) { failures.push(`${chart}: no chevron`); continue; }
        const ctm = plot.getScreenCTM();
        const dots = [...plot.querySelectorAll(`path[${dotAttr}]`)].flatMap((path) => {
            const r = parseFloat(getComputedStyle(path).strokeWidth) / 2;
            const highlight = path.hasAttribute('data-highlight');
            return [...path.getAttribute('d').matchAll(/M\s*(-?[\d.]+)[ ,](-?[\d.]+)\s*h0/g)].map((m) => {
                const p = new DOMPoint(parseFloat(m[1]), parseFloat(m[2])).matrixTransform(ctm);
                return { x: p.x, y: p.y, r, highlight };
            });
        });
        for (const chevron of chevrons) {
            const highlight = chevron.hasAttribute('data-highlight');
            const box = chevron.getBoundingClientRect();
            const cx = (box.left + box.right) / 2;
            const cy = (box.top + box.bottom) / 2;
            const name = `${chart} ${highlight ? 'sequence 1' : 'other'}`;
            const candidates = dots.filter((d) => d.highlight === highlight);
            if (candidates.length === 0) { failures.push(`${name}: chevron without a dot`); continue; }
            const dot = candidates.reduce((a, b) => (Math.hypot(b.x - cx, b.y - cy) < Math.hypot(a.x - cx, a.y - cy) ? b : a));
            const below = cy > dot.y;
            const gap = below ? box.top - (dot.y + dot.r) : (dot.y - dot.r) - box.bottom;
            if (Math.abs(gap - gapPx) > tol) failures.push(`${name}: tip ${gap.toFixed(2)}px from the dot's edge, not ${gapPx}px`);
            const overlapX = Math.min(box.right, dot.x + dot.r) - Math.max(box.left, dot.x - dot.r);
            const overlapY = Math.min(box.bottom, dot.y + dot.r) - Math.max(box.top, dot.y - dot.r);
            if (overlapX > 0 && overlapY > 0) failures.push(`${name}: chevron box overlaps the dot by ${overlapX.toFixed(2)} x ${overlapY.toFixed(2)}px`);
        }
    }
    return failures;
}

// ---------------------------------------------------------------------------------------------
// The run.

async function settle(page) {
    await page.evaluate(() => document.fonts.ready.then(() => true));
    await page.evaluate(() => new Promise((resolve) => requestAnimationFrame(() => requestAnimationFrame(resolve))));
}

// Opens a page. With script a lab waits until its stage is live (live); any other page waits the
// same 500 ms, for its islands (the home and catalogue previews) to start.
async function open(page, path, query, script, live = true) {
    await page.goto(`${base}${path}${query ? `?${query}` : ''}`, { waitUntil: 'load' });
    if (script) {
        if (live) await page.waitForSelector(typeof live === 'string' ? live : LIVE, { timeout: 120000 });
        await page.waitForTimeout(500); // the dock's observer and the first frames
        await settle(page);
    } else {
        // Without script page.evaluate still runs (the protocol's own world), but no rAF fires on
        // a page that runs no script of its own, so wait on the fonts only.
        await page.evaluate(() => document.fonts.ready.then(() => true));
    }
}

async function tabAgainstDock(page) {
    await page.evaluate(() => {
        window.scrollTo(0, 0);
        document.activeElement?.blur?.();
        window.__uiCheckSeen = new Set();
    });
    const failures = [];
    for (let i = 0; i < MAX_TABS; i++) {
        await page.keyboard.press('Tab');
        const r = await page.evaluate(focusedAgainstDock, EPS);
        if (r.done) break;
        if (r.failure) failures.push(r.failure);
    }
    return failures;
}

// Tab from the top through the whole page (spec Q-066, rule 4): focus never lands on a stage
// canvas, where the drag handles are drawn.
async function tabOverHandles(page) {
    const failures = await page.evaluate(stageCanvases);
    await page.evaluate(() => {
        window.scrollTo(0, 0);
        document.activeElement?.blur?.();
        window.__uiCheckSeen = new Set();
    });
    for (let i = 0; i < MAX_TABS; i++) {
        await page.keyboard.press('Tab');
        const r = await page.evaluate(focusedOnCanvas);
        if (r.done) break;
        if (r.failure) failures.push(r.failure);
    }
    return failures;
}

// One page visit: every case of `cases` the page shows. A Q-025 check that does not apply in
// the view (the dock not pinned, no chart with a y title) prints nothing.
async function visit(page, at, cases, p) {
    const has = (c) => cases.includes(c);
    if (has('no-sideways-scroll')) report(at, 'no-sideways-scroll', await page.evaluate(sidewaysScroll));
    if (has('tooltips-named')) report(at, 'tooltips-named', await page.evaluate(tooltipsNamed));
    if (has('scrubber-width')) report(at, 'scrubber-width', await page.evaluate(scrubberWidth, { minPx: SCRUBBER_MIN_PX, eps: EPS }));
    if (has('math-min-12px')) report(at, 'math-min-12px', await page.evaluate(mathFloor, MATH_MIN_PX));
    if (has('ylabels-on-plot') || has('ytitle-in-span') || has('ytitle-no-overlap') || has('ytitle-width-table')) {
        const y = await page.evaluate(yTitles, { eps: EPS, tickRowRem: TICK_ROW_REM });
        if (y.frames > 0) {
            if (has('ylabels-on-plot')) report(at, 'ylabels-on-plot', y.labels);
            if (has('ytitle-in-span')) report(at, 'ytitle-in-span', y.span);
            if (has('ytitle-no-overlap')) report(at, 'ytitle-no-overlap', y.overlap);
            if (has('ytitle-width-table')) report(at, 'ytitle-width-table', y.widths);
        }
    }

    // Q-027's cases before the dock's, which scroll and move the focus.
    if (has('frame-edges')) report(at, 'frame-edges', await page.evaluate(frameEdges, { tol: EDGE_PX, spans: !!p.spans }));
    if (has('no-dead-strip')) report(at, 'no-dead-strip', await page.evaluate(deadStrips, { maxRem: DEAD_STRIP_REM, eps: EPS }));
    if (has('share-at-panel-edge')) report(at, 'share-at-panel-edge', await page.evaluate(shareAtPanelEdge, EDGE_PX));
    if (has('explain-stacks-tight')) report(at, 'explain-stacks-tight', await page.evaluate(explainStacksTight, EDGE_PX));
    if (has('formula-fits')) report(at, 'formula-fits', await page.evaluate(formulaFits, { maxPx: FORMULA_MAX_PX, eps: EPS }));
    if (Q073_CASES.some(has)) {
        const stageTop = page.viewportSize()?.width === STAGE_TOP_VIEWPORT.width && page.viewportSize()?.height === STAGE_TOP_VIEWPORT.height;
        const q = await page.evaluate(readoutsLayout, { tol: EDGE_PX, eps: EPS, panelMinRem: PANEL_MIN_REM, panelTrackPx: PANEL_TRACK_PX, stageTop, measureCh: PROSE_MEASURE_CH });
        if (has('readouts-under-playback')) report(at, 'readouts-under-playback', q.under);
        if (has('playback-under-stage') && q.playback) report(at, 'playback-under-stage', q.playback);
        if (has('panel-sliders-visible')) report(at, 'panel-sliders-visible', q.panel, q.panelNotes);
        if (has('stage-width')) report(at, 'stage-width', q.width);
        if (has('no-playback-readouts')) report(at, 'no-playback-readouts', q.noPlayback);
        if (has('explain-halves')) report(at, 'explain-halves', q.halves);
        if (has('prose-measure')) report(at, 'prose-measure', q.measure);
    }

    if ((has('focus-above-dock') || has('footer-above-dock')) && await page.evaluate(dockPinned)) {
        if (has('focus-above-dock')) report(at, 'focus-above-dock', await tabAgainstDock(page));
        if (has('footer-above-dock')) report(at, 'footer-above-dock', await page.evaluate(footerAboveDock, EPS));
    }
    if (has('stage-handles-not-focusable')) report(at, 'stage-handles-not-focusable', await tabOverHandles(page));
}

async function main() {
    const browser = await chromium.launch({ channel: 'chrome', headless });
    console.log(`# Quant ui-check (specs Q-025, Q-027, Q-047) - ${base} - commit ${commit()} - Chrome ${browser.version()}`);
    let errors = 0;

    for (const v of VIEWPORTS) {
        for (const script of [true, false]) {
            const context = await browser.newContext({ viewport: v, javaScriptEnabled: script });
            const page = await context.newPage();
            page.on('pageerror', (e) => { errors++; console.log(`# page error: ${e.message}`); });

            for (const p of PAGES) {
                for (const state of statesFor(p)) {
                    const at = atOf(p, state, v.width, script);
                    const cases = casesFor(p, state, v.width, script).filter((c) => wanted(`${at} ${c}`));
                    if (cases.length === 0) continue;
                    await open(page, p.path, state, script, p.liveFor ? p.liveFor(state) : !!p.lab);
                    await visit(page, at, cases, p);
                }
            }
            await context.close();
        }
    }

    // LAB01-LAB07's axis ends in the SVG prerender (script off), at each lab's states, at a phone
    // and a desktop width.
    for (const width of AXIS_ENDS.widths) {
        const visits = AXIS_ENDS.labs.flatMap((lab) => lab.states.map((state) => ({ lab, state, at: atOf(lab, state, width, false) })))
            .filter(({ at }) => wanted(`${at} axis-ends`));
        if (visits.length === 0) continue;
        const viewport = VIEWPORTS.find((v) => v.width === width) ?? { width, height: 800 };
        const context = await browser.newContext({ viewport, javaScriptEnabled: false });
        const page = await context.newPage();
        for (const { lab, state, at } of visits) {
            await open(page, lab.path, state, false);
            report(at, 'axis-ends', await page.evaluate(axisEnds, { charts: axisEndsCharts(lab, state), share: AXIS_ENDS.share, eps: EPS }));
        }
        await context.close();
    }

    // LAB02's off-scale dots' chevrons in the SVG prerender (script off), at a phone and a desktop width.
    for (const width of CHEVRON.widths) {
        const at = atOf(CHEVRON, CHEVRON.state, width, false);
        if (!wanted(`${at} l2-chevron-clear`)) continue;
        const viewport = VIEWPORTS.find((v) => v.width === width) ?? { width, height: 800 };
        const context = await browser.newContext({ viewport, javaScriptEnabled: false });
        const page = await context.newPage();
        await open(page, CHEVRON.path, CHEVRON.state, false);
        report(at, 'l2-chevron-clear', await page.evaluate(chevronsClear, { charts: CHEVRON.charts, gapPx: CHEVRON.gapPx, tol: CHEVRON.tol }));
        await context.close();
    }

    // LAB01 with the frequency y title, the longest LAB01 title, scanned across phone widths in
    // 2 px steps: the step from two to three lines rests on the width table (spec Q-025, Open
    // questions 22), so a gap in it shows as an overlap at some width in between.
    const scanAt = `lab01?${SCAN.query}@${SCAN.from}-${SCAN.to}/noscript`;
    if (wanted(`${scanAt} ytitle-scan`)) {
        const context = await browser.newContext({ viewport: { width: SCAN.from, height: SCAN.height }, javaScriptEnabled: false });
        const page = await context.newPage();
        await open(page, LABS[0].path, SCAN.query, false);
        const failures = [];
        for (let width = SCAN.from; width <= SCAN.to; width += SCAN.step) {
            await page.setViewportSize({ width, height: SCAN.height });
            for (const f of await page.evaluate(yTitleClear, EPS)) failures.push(`${width}px: ${f}`);
        }
        report(scanAt, 'ytitle-scan', failures);
        await context.close();
    }

    await sourceCases(browser);
    await measuredTitles(browser);
    await handoffCases(browser);
    await dotGridCases(browser);

    await browser.close();

    const failed = results.filter((r) => !r.pass);
    const findings = [...new Set(failed.map((r) => FINDING[r.check]))].sort();
    console.log(`# ${results.length} cases, ${failed.length} failed${findings.length ? ` (${findings.join(', ')})` : ''}${errors ? `, ${errors} page errors` : ''}`);
    process.exitCode = failed.length > 0 || errors > 0 ? 1 : 0;
}

// LAB03 with a discrete source (SOURCE): script off, the DEC-190 checks and the Source plot's
// least height; script on, the canvas's Source plot is at least SourceMinPlotRem tall (the stage
// module's measure() copies it) and as tall as the SVG's within HANDOFF_EPS (spec Q-047 H6, which
// removes the offset Q-025 OQ 24 left); then the 320-380 px scan, script off.
async function sourceCases(browser) {
    for (const width of SOURCE.widths) {
        for (const script of [false, true]) {
            const view = script ? 'script' : 'noscript';
            const at = `${SOURCE.id}?${SOURCE.query}@${width}/${view}`;
            const checks = script ? ['source-min-plot'] : ['ylabels-on-plot', 'ytitle-in-span', 'ytitle-no-overlap', 'ytitle-width-table', 'source-min-plot'];
            if (!checks.some((c) => wanted(`${at} ${c}`))) continue;
            const viewport = VIEWPORTS.find((v) => v.width === width) ?? { width, height: 740 };
            const context = await browser.newContext({ viewport, javaScriptEnabled: script });
            const page = await context.newPage();
            await open(page, SOURCE.path, SOURCE.query, script);
            const svg = await page.evaluate(sourceSvgPlot, { minPlotRem: SOURCE.minPlotRem, eps: EPS });
            if (!script) {
                const y = await page.evaluate(yTitles, { eps: EPS, tickRowRem: TICK_ROW_REM });
                report(at, 'ylabels-on-plot', y.labels);
                report(at, 'ytitle-in-span', y.span);
                report(at, 'ytitle-no-overlap', y.overlap);
                report(at, 'ytitle-width-table', y.widths);
                report(at, 'source-min-plot', svg.failures);
            } else if (svg.plot) {
                const canvas = await page.evaluate(sourceCanvasPlot, svg.plot);
                if (!canvas.plot) {
                    report(at, 'source-min-plot', canvas.failures);
                } else {
                    const rem = await page.evaluate(() => parseFloat(getComputedStyle(document.documentElement).fontSize));
                    const failures = [];
                    if (canvas.plot.height + EPS < SOURCE.minPlotRem * rem) failures.push(`canvas Source plot ${canvas.plot.height.toFixed(1)}px < ${SOURCE.minPlotRem}rem`);
                    // Spec Q-047 H6: the canvas's Source plot as tall as the SVG's.
                    if (Math.abs(canvas.plot.height - svg.plot.height) > HANDOFF_EPS) {
                        failures.push(`canvas Source plot ${canvas.plot.height.toFixed(1)}px, SVG ${svg.plot.height.toFixed(1)}px (more than ${HANDOFF_EPS}px apart)`);
                    }
                    report(at, 'source-min-plot', failures);
                }
            } else {
                report(at, 'source-min-plot', svg.failures);
            }
            await context.close();
        }
    }

    const scanAt = `${SOURCE.id}?${SOURCE.query}@${SOURCE.scan.from}-${SOURCE.scan.to}/noscript`;
    if (wanted(`${scanAt} ytitle-scan`)) {
        const context = await browser.newContext({ viewport: { width: SOURCE.scan.from, height: SOURCE.scan.height }, javaScriptEnabled: false });
        const page = await context.newPage();
        await open(page, SOURCE.path, SOURCE.query, false);
        const failures = [];
        for (let width = SOURCE.scan.from; width <= SOURCE.scan.to; width += SOURCE.scan.step) {
            await page.setViewportSize({ width, height: SOURCE.scan.height });
            const y = await page.evaluate(yTitles, { eps: EPS, tickRowRem: TICK_ROW_REM });
            for (const f of [...y.span, ...y.overlap]) failures.push(`${width}px: ${f}`);
        }
        report(scanAt, 'ytitle-scan', failures);
        await context.close();
    }
}

// The stage's chart box in one view (spec Q-047 H5), legend excluded: script off the SVG wrapper,
// the stage's first child (hidden once the stage is live); script on the live canvas. Its
// border-box height, or null when the element is missing or has no box.
function stageChartHeight(script) {
    const box = document.querySelector(script ? '[data-lab-stage] > canvas' : '[data-lab-stage] > div:first-of-type');
    if (!box) return null;
    const height = box.getBoundingClientRect().height;
    return height > 0 ? height : null;
}

// Spec Q-050 G2 (Q-047 V2): the measured widths the ChartTitleWidths entries of MEASURED_TITLES'
// labs are pinned to, script off at MEASURED_TITLES_WIDTH, on a visit of their own whatever
// dockOnly says, printed pass or fail (ytitle-width-table prints them only on a miss).
async function measuredTitles(browser) {
    const visits = MEASURED_TITLES.flatMap(({ id, states }) => {
        const lab = LABS.find((l) => l.id === id);
        return states.map((state) => ({ lab, state, at: atOf(lab, state, MEASURED_TITLES_WIDTH, false) }));
    }).filter(({ at }) => wanted(`${at} ytitle-measured`));
    if (visits.length === 0) return;
    const viewport = VIEWPORTS.find((v) => v.width === MEASURED_TITLES_WIDTH) ?? { width: MEASURED_TITLES_WIDTH, height: 800 };
    const context = await browser.newContext({ viewport, javaScriptEnabled: false });
    const page = await context.newPage();
    for (const { lab, state, at } of visits) {
        await open(page, lab.path, state, false);
        const y = await page.evaluate(yTitles, { eps: EPS, tickRowRem: TICK_ROW_REM });
        for (const line of y.measured) console.log(`# ytitle-measured ${at} ${line}`);
    }
    await context.close();
}

// Spec Q-047 H5, Q-050 G1: every lab at each of its hand-off states, at each hand-off width,
// opened once without script and once with it; the two chart boxes' heights agree within
// HANDOFF_EPS.
async function handoffCases(browser) {
    for (const width of HANDOFF_WIDTHS) {
        const visits = LABS.flatMap((lab) => handoffStatesFor(lab).map((state) => ({ lab, state, at: handoffAt(lab, state, width) })))
            .filter(({ at }) => wanted(`${at} handoff-height`));
        if (visits.length === 0) continue;
        const viewport = VIEWPORTS.find((v) => v.width === width) ?? { width, height: 800 };
        const heights = new Map();
        for (const script of [false, true]) {
            const context = await browser.newContext({ viewport, javaScriptEnabled: script });
            const page = await context.newPage();
            for (const { lab, state, at } of visits) {
                await open(page, lab.path, state, script, lab.liveFor ? lab.liveFor(state) : true);
                heights.set(`${at}/${script}`, await page.evaluate(stageChartHeight, script));
            }
            await context.close();
        }
        for (const { at } of visits) {
            const svg = heights.get(`${at}/false`);
            const canvas = heights.get(`${at}/true`);
            const failures = [];
            if (svg === null) failures.push('no SVG chart box ([data-lab-stage] > div:first-of-type) without script');
            if (canvas === null) failures.push('no live canvas ([data-lab-stage] > canvas) with script');
            if (svg !== null && canvas !== null && Math.abs(svg - canvas) > HANDOFF_EPS) {
                failures.push(`SVG ${svg.toFixed(1)}px, canvas ${canvas.toFixed(1)}px (more than ${HANDOFF_EPS}px apart)`);
            }
            report(at, 'handoff-height', failures);
        }
    }
}

// Spec Q-056 rule 2: every dot grid overlay of a stage in the SVG prerender, and the plot <svg>
// that follows it. The overlay's box with its bottom-left corner moved back by insetPx lands on
// the plot's bottom-left corner within eps.
function dotGridOnPlot({ insetPx, eps }) {
    const failures = [];
    const overlays = [...document.querySelectorAll('[data-lab-stage] [data-dot-grid]')];
    overlays.forEach((overlay, i) => {
        const svg = overlay.nextElementSibling;
        if (!svg || svg.localName !== 'svg') {
            failures.push(`overlay ${i + 1}: no plot <svg> right after it`);
            return;
        }
        const grid = overlay.getBoundingClientRect();
        const plot = svg.getBoundingClientRect();
        const dx = grid.left - insetPx - plot.left;
        const dy = grid.bottom + insetPx - plot.bottom;
        if (Math.abs(dx) > eps || Math.abs(dy) > eps) {
            failures.push(`overlay ${i + 1}: bottom-left off the plot's by ${dx.toFixed(2)}px, ${dy.toFixed(2)}px`);
        }
    });
    return failures;
}

async function dotGridCases(browser) {
    for (const width of DOT_GRID_WIDTHS) {
        const visits = LABS.map((lab) => ({ lab, at: atOf(lab, null, width, false) }))
            .filter(({ at }) => wanted(`${at} dot-grid`));
        if (visits.length === 0) continue;
        const viewport = VIEWPORTS.find((v) => v.width === width) ?? { width, height: 800 };
        const context = await browser.newContext({ viewport, javaScriptEnabled: false });
        const page = await context.newPage();
        for (const { lab, at } of visits) {
            await open(page, lab.path, null, false);
            report(at, 'dot-grid', await page.evaluate(dotGridOnPlot, { insetPx: DOT_GRID_INSET_PX, eps: EPS }));
        }
        await context.close();
    }
}

main().catch((e) => {
    console.error(e);
    process.exit(2);
});
