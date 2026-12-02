// Measures the LAB01 page (/labs/distributions) - spec Q-009, Contracts > Measurement script -
// and, in the cases prefixed l2-, the LAB02 page (/labs/law-of-large-numbers) - spec Q-011, manual
// check 3 - and, in the cases prefixed l3-, the LAB03 page (/labs/central-limit-theorem) - spec
// Q-014, manual checks 3 and 4 - and, in the cases prefixed l4-, the LAB04 page
// (/labs/estimation-and-confidence-intervals) - spec Q-017, manual checks 3 and 4 - and, in the
// cases prefixed l5-, the LAB05 page (/labs/hypothesis-tests) - spec Q-020, manual checks 3 and 4 -
// and, in the cases prefixed l6-, the LAB06 page (/labs/random-walks) - spec Q-022, manual checks
// 3 and 4 - and, in the cases prefixed l7-, the LAB07 page (/labs/monte-carlo) - spec Q-024,
// manual checks 3 and 4 - and, in the cases prefixed l8-, the LAB08 page
// (/labs/bachelier-and-brownian-motion) - spec Q-029, manual check 3.
//
// A port of the method of the spike's perf/measure.mjs (branch spike/quant-lab-engine,
// FINDINGS 2) as Q-006 ran it (Results, item 3): headless system Chrome with the GPU on,
// 1280x900, CDP CPU throttling, 120 mouse moves 16 ms apart after a 20-move warm-up, and the work
// per update read from a renderer trace (input, Blazor, frame, paint and GC). It drives the real
// page through its query string and its controls; the page ships no measurement hook.
//
// Usage (see README.md):
//   node measure.mjs <baseUrl> [--throttles 1,4,6] [--cases <regex>] [--samples] [--longest]
//                    [--build "<text>"] [--json <file>] [--headed] [--l3-ns <n>x<R>,...]
//
//   <baseUrl>     the Quant BFF, for example http://localhost:5098
//   --throttles   CPU throttling rates (default 1,4,6)
//   --cases       runs only the cases whose id matches the regex (ids: node measure.mjs --list)
//   --samples     turns the V8 sampler on to split script time by source (Blazor JS, .NET, the
//                 stage module); it adds overhead, so take the p95 columns from a run without it
//   --longest     for the discrete changes, prints per click which task was the longest, when it
//                 started after the click, whether it was an animation frame, how many tasks
//                 exceeded 33 ms, and its time by category
//   --build       what was measured, printed with the results ("Release publish, Production")
//   --json        also writes every number to this file
//   --headed      a visible browser (real vsync) instead of headless
//   --l3-ns       adds LAB03 N* probes (l3-ns-{p,lambda,reps}-<n>x<R>) at these sizes

import { chromium } from 'playwright-core';
import { execSync } from 'node:child_process';
import fs from 'node:fs';

// ---------------------------------------------------------------------------------------------
// Arguments.

const argv = process.argv.slice(2);
const flag = (name) => argv.includes(name);
const option = (name, fallback) => {
    const i = argv.indexOf(name);
    return i >= 0 && i + 1 < argv.length ? argv[i + 1] : fallback;
};

const PAGE = '/labs/distributions';
const N_SMALL = 5000;
const N_LARGE = 100000;
const WARMUP_MOVES = 20;
const MEASURED_MOVES = 120;
const MOVE_GAP_MS = 16;

// Each case: how to open the page and what to do on it. The query keys are LAB01's link keys
// (docs/Quant/spec/04-labs-probability-statistics.md; Kmg.Lumini.Quant.LabEngine Lab01 and
// LabLink): dist, mu, p, lambda, n, bins, s (seed), t (progress). t = n opens a completed run.
const done = (n) => `n=${n}&t=${n}`;
const CASES = [
    { id: 'drag-mu-5k', name: 'Drag mu (Normal), n = 5 000', kind: 'drag', query: done(N_SMALL), target: '#lab01-mu-range' },
    { id: 'drag-p-5k', name: 'Drag Binomial p, n = 5 000', kind: 'drag', query: `dist=binom&${done(N_SMALL)}`, target: '#lab01-binom-p-range' },
    { id: 'drag-lambda-5k', name: 'Drag Poisson lambda, n = 5 000', kind: 'drag', query: `dist=pois&${done(N_SMALL)}`, target: '#lab01-pois-rate-range' },
    { id: 'drag-mu-100k', name: 'Drag mu (Normal), n = 100 000', kind: 'drag', query: done(N_LARGE), target: '#lab01-mu-range', release: true },
    { id: 'drag-p-100k', name: 'Drag Binomial p, n = 100 000', kind: 'drag', query: `dist=binom&${done(N_LARGE)}`, target: '#lab01-binom-p-range', release: true },
    { id: 'drag-lambda-100k', name: 'Drag Poisson lambda, n = 100 000', kind: 'drag', query: `dist=pois&${done(N_LARGE)}`, target: '#lab01-pois-rate-range', release: true },
    { id: 'drag-bins-100k', name: 'Drag bins (Normal), n = 100 000', kind: 'drag', query: done(N_LARGE), target: '#lab01-bins-range', release: true },
    { id: 'playback-64x-100k', name: 'Playback 64x near the end, n = 100 000', kind: 'playback', query: `n=${N_LARGE}&t=60000` },
    { id: 'scrub-100k', name: 'Scrub, n = 100 000 (input to draw)', kind: 'drag', query: done(N_LARGE), target: '#lab01-scrubber', latency: true },
    { id: 'step-100k', name: 'Step, n = 100 000 (click to draw)', kind: 'clicks', query: `n=${N_LARGE}&t=50000`, clicks: () => Array(25).fill('button[data-playback="step"]'), warmup: 3 },
    { id: 'seed-100k', name: 'Seed change, n = 100 000 (longest task)', kind: 'changes', query: done(N_LARGE), clicks: () => Array(6).fill('button[aria-label="New seed"]') },
    { id: 'dist-100k', name: 'Distribution change, n = 100 000 (longest task)', kind: 'changes', query: done(N_LARGE), clicks: () => [1, 2, 3, 4, 0, 1].map((c) => `[data-lab-choice="dist"] [data-choice="${c}"]`) },
    // The click's own task for every discrete change at n = 5 000 and 100 000 (manual check 2). A
    // `measure` mask leaves out the set-up clicks that bring the page back to a state the next
    // measured click changes.
    { id: 'seed-5k', name: 'Seed change, n = 5 000 (longest task)', kind: 'changes', query: done(N_SMALL), clicks: () => Array(6).fill('button[aria-label="New seed"]') },
    { id: 'dist-5k', name: 'Distribution change, n = 5 000 (longest task)', kind: 'changes', query: done(N_SMALL), clicks: () => [1, 2, 3, 4, 0, 1].map((c) => `[data-lab-choice="dist"] [data-choice="${c}"]`) },
    { id: 'preset-5k', name: 'Preset, n = 5 000 (longest task)', kind: 'changes', query: done(N_SMALL), clicks: () => PRESETS },
    { id: 'preset-100k', name: 'Preset, n = 100 000 (longest task)', kind: 'changes', query: done(N_LARGE), clicks: () => PRESETS },
    { id: 'trythis-5k', name: 'Try this, n = 5 000 (longest task)', kind: 'changes', query: `dist=binom&${done(N_SMALL)}`, clicks: () => TRY('try-shift-scale'), measure: [true, false, true, false, true] },
    { id: 'trythis-100k', name: 'Try this, n = 100 000 (longest task)', kind: 'changes', query: `dist=pois&${done(N_LARGE)}`, clicks: () => TRY('try-large-sample'), measure: [true, false, true, false, true] },
    { id: 'reset-5k', name: 'Reset, n = 5 000 (longest task)', kind: 'changes', query: `dist=binom&${done(N_SMALL)}`, clicks: () => RESET('[data-lab-choice="dist"] [data-choice="3"]'), measure: [true, false, true, false, true] },
    { id: 'reset-100k', name: 'Reset, n = 100 000 (longest task)', kind: 'changes', query: `dist=binom&${done(N_LARGE)}`, clicks: () => RESET('button[data-try-this="try-large-sample"]'), measure: [true, false, true, false, true] },
    { id: 'hydrate-100k', name: 'Load to live, n = 100 000 (longest task)', kind: 'hydrate', query: done(N_LARGE) },
    // A same-page navigation from the live defaults to the defaults with another seed (spec Q-053, M1).
    // It settles as LAB02 does, so the script can tell the final draw (`perf-draw`).
    { id: 'l1-reopen-default', name: 'LAB01 Reopen from the default to the default, another seed', kind: 'reopen', settle: true, query: '', to: 's=7' },
];

// LAB02 (/labs/law-of-large-numbers, spec Q-011, manual check 3). Its link keys
// (docs/Quant/spec/04-labs-probability-statistics.md, LAB02 URL keys): dist, mu, p, lambda, n,
// seqs (M), x (log, lin), band, s, t. The sizes n x M are 10 000 (the default, n = 2 000, M = 5),
// 100 000 (n = 2 000, M = 50), 1 M (n = 20 000, M = 50) and 5 M (n = 100 000, M = 50). A LAB02 case
// waits after every change until the stage stops asking for animation frames (`settle`), since a
// fill above one frame's cap runs over many frames.
const PAGE02 = '/labs/law-of-large-numbers';
const L2_SIZES = { '10k': [2000, 5], '100k': [2000, 50], '1m': [20000, 50], '5m': [100000, 50] };
const l2done = (size) => { const [n, m] = L2_SIZES[size]; return `n=${n}&seqs=${m}&t=${n}`; };
const L2_DIST = (d) => `[data-lab-choice="dist"] [data-choice="${d}"]`; // 0 Normal, 1 Uniform, 2 Exp, 3 Binomial, 4 Poisson
const L2_SEED = 'button[aria-label="New seed"]';
const L2_SPEED = 'select:has(option[value="64"])'; // the playback bar's speed select
const l2 = (c) => ({ page: PAGE02, settle: true, ...c });
const L2_CASES = [
    // Model drags: mu (Normal) is affine and fills nothing; Binomial p and Poisson lambda rebuild
    // the running means from the kept uniforms (the preview while moving, the refill after the
    // release).
    ...['10k', '5m'].map((s) => l2({ id: `l2-drag-mu-${s}`, name: `LAB02 drag mu (Normal), n x M = ${s}`, kind: 'drag', query: `dist=normal&${l2done(s)}`, target: '#lab02-mu-range', release: true })),
    ...Object.keys(L2_SIZES).map((s) => l2({ id: `l2-drag-p-${s}`, name: `LAB02 drag Binomial p, n x M = ${s}`, kind: 'drag', query: `dist=binom&${l2done(s)}`, target: '#lab02-binom-p-range', release: true })),
    ...Object.keys(L2_SIZES).map((s) => l2({ id: `l2-drag-lambda-${s}`, name: `LAB02 drag Poisson lambda, n x M = ${s}`, kind: 'drag', query: `dist=pois&${l2done(s)}`, target: '#lab02-pois-rate-range', release: true })),
    // n and seqs drags hold; the release fills the new items. Each starts small (n = 1 at M = 50,
    // M = 1 at n = 100 000), so the drag grows the run towards 5 M as it moves up.
    l2({ id: 'l2-drag-n-5m', name: 'LAB02 drag n (holds), up to n x M = 5m', kind: 'drag', query: 'dist=normal&n=1&seqs=50&t=1', target: '#lab02-n-range', release: true }),
    l2({ id: 'l2-drag-seqs-5m', name: 'LAB02 drag seqs (holds), up to n x M = 5m', kind: 'drag', query: 'dist=normal&n=100000&seqs=1&t=100000', target: '#lab02-seqs-range', release: true }),
    // Discrete changes: every frame of the hold until the final draw. A seed change draws new
    // uniforms; a distribution change keeps them and rebuilds the standard variates and means.
    ...Object.keys(L2_SIZES).map((s) => l2({ id: `l2-seed-normal-${s}`, name: `LAB02 seed change (Normal), n x M = ${s}`, kind: 'hold', query: `dist=normal&${l2done(s)}`, clicks: () => Array(3).fill(L2_SEED) })),
    ...['exp', 'binom', 'pois'].map((d) => l2({ id: `l2-seed-${d}-5m`, name: `LAB02 seed change (${d}), n x M = 5m`, kind: 'hold', query: `dist=${d}&${l2done('5m')}`, clicks: () => Array(3).fill(L2_SEED) })),
    // From Exponential to each target and back; the clicks back to Exponential are measured too
    // (labelled per click).
    ...Object.keys(L2_SIZES).map((s) => l2({ id: `l2-dist-${s}`, name: `LAB02 distribution change, n x M = ${s}`, kind: 'hold', query: `dist=exp&${l2done(s)}`, clicks: () => [0, 2, 3, 2, 4, 2].map(L2_DIST), labels: ['to Normal', 'to Exp', 'to Binomial', 'to Exp', 'to Poisson', 'to Exp'] })),
    // Playback 64x over a complete run (from Restart), x = Linear (two y blocks, the worst payload)
    // and Log.
    l2({ id: 'l2-playback-64x-lin-5m', name: 'LAB02 playback 64x, x = Linear, n x M = 5m', kind: 'playback', query: `x=lin&${l2done('5m')}`, restart: true }),
    l2({ id: 'l2-playback-64x-log-5m', name: 'LAB02 playback 64x, x = Log, n x M = 5m', kind: 'playback', query: l2done('5m'), restart: true }),
    l2({ id: 'l2-scrub-5m', name: 'LAB02 scrub, n x M = 5m (input to draw)', kind: 'drag', query: l2done('5m'), target: '#lab02-scrubber', latency: true }),
    l2({ id: 'l2-step-5m', name: 'LAB02 Step, n x M = 5m (click to draw)', kind: 'clicks', query: `n=100000&seqs=50&t=50000`, clicks: () => Array(25).fill('button[data-playback="step"]'), warmup: 3 }),
];
CASES.push(...L2_CASES);

// LAB02, spec Q-011 task 20 (manual checks 3 and 4): the remaining sizes of every case, the N*
// cases, the load and Reopen above the level, and memory.
const L2_OTHER = ['10k', '100k', '1m'];
const L2_TRY = ['try-more-sequences', 'try-long-run', 'try-no-noise', 'try-cauchy', 'try-one-sequence'];
// The affine families' sliders, each with a query whose range leaves the drag unconstrained.
const L2_AFFINE = [
    ['sigma', 'sigma (Normal)', 'dist=normal', '#lab02-sigma-range'],
    ['a', 'a (Uniform)', 'dist=uniform&a=-10&b=10', '#lab02-a-range'],
    ['exprate', 'lambda (Exponential)', 'dist=exp', '#lab02-exp-rate-range'],
    ['x0', 'x0 (Cauchy)', 'dist=cauchy', '#lab02-cauchy-x0-range'],
    ['gamma', 'gamma (Cauchy)', 'dist=cauchy', '#lab02-cauchy-gamma-range'],
];
const L2_SEQS_DRAG = { '10k': 200, '100k': 2000, '1m': 20000, '5m': 100000 }; // seqs dragged from 1 at this n
const L2_MORE = [
    ...L2_OTHER.filter((s) => s !== '10k').map((s) => l2({ id: `l2-drag-mu-${s}`, name: `LAB02 drag mu (Normal), n x M = ${s}`, kind: 'drag', query: `dist=normal&${l2done(s)}`, target: '#lab02-mu-range', release: true })),
    ...L2_AFFINE.flatMap(([id, label, q, target]) => Object.keys(L2_SIZES).map((s) => l2({ id: `l2-drag-${id}-${s}`, name: `LAB02 drag ${label}, n x M = ${s}`, kind: 'drag', query: `${q}&${l2done(s)}`, target, release: true }))),
    ...Object.keys(L2_SIZES).map((s) => l2({ id: `l2-drag-trials-${s}`, name: `LAB02 drag Binomial trials, n x M = ${s}`, kind: 'drag', query: `dist=binom&${l2done(s)}`, target: '#lab02-binom-trials-range', release: true })),
    ...[5].map((m) => l2({ id: `l2-drag-n-m${m}`, name: `LAB02 drag n (holds) at M = ${m}`, kind: 'drag', query: `dist=normal&n=1&seqs=${m}&t=1`, target: '#lab02-n-range', release: true })),
    ...L2_OTHER.map((s) => l2({ id: `l2-drag-seqs-${s}`, name: `LAB02 drag seqs (holds) at n = ${L2_SEQS_DRAG[s]}`, kind: 'drag', query: `dist=normal&n=${L2_SEQS_DRAG[s]}&seqs=1&t=${L2_SEQS_DRAG[s]}`, target: '#lab02-seqs-range', release: true })),
    ...['exp', 'binom', 'pois'].flatMap((d) => L2_OTHER.map((s) => l2({ id: `l2-seed-${d}-${s}`, name: `LAB02 seed change (${d}), n x M = ${s}`, kind: 'hold', query: `dist=${d}&${l2done(s)}`, clicks: () => Array(3).fill(L2_SEED) }))),
    // Presets from Exponential: every preset is another distribution than the one before it.
    ...Object.keys(L2_SIZES).map((s) => l2({ id: `l2-preset-${s}`, name: `LAB02 preset, n x M = ${s}`, kind: 'hold', query: `dist=exp&${l2done(s)}`, clicks: () => ['coin-flips', 'rare-events', 'bell-curve', 'heavy-tails', 'waiting-times', 'coin-flips'].map((p) => `button[data-preset="${p}"]`), labels: ['coin-flips', 'rare-events', 'bell-curve', 'heavy-tails', 'waiting-times', 'coin-flips'] })),
    // Try this: every experiment in turn (each sets its own n and M), from the default and from 5m.
    ...['10k', '5m'].map((s) => l2({ id: `l2-trythis-${s}`, name: `LAB02 Try this, from n x M = ${s}`, kind: 'hold', query: `dist=normal&${l2done(s)}`, clicks: () => L2_TRY.map((t) => `button[data-try-this="${t}"]`), labels: L2_TRY })),
    // Reset from each size, then a set-up click that leaves the defaults (not measured), then Reset.
    ...Object.keys(L2_SIZES).map((s) => l2({ id: `l2-reset-${s}`, name: `LAB02 Reset, from n x M = ${s}`, kind: 'hold', query: `dist=binom&${l2done(s)}`, clicks: () => ['button[data-reset]', L2_DIST(3), 'button[data-reset]'], measure: [true, false, true], labels: ['Reset from the size', 'set-up', 'Reset from Binomial at 10k'] })),
    ...L2_OTHER.flatMap((s) => [
        l2({ id: `l2-playback-64x-lin-${s}`, name: `LAB02 playback 64x, x = Linear, n x M = ${s}`, kind: 'playback', query: `x=lin&${l2done(s)}`, restart: true }),
        l2({ id: `l2-playback-64x-log-${s}`, name: `LAB02 playback 64x, x = Log, n x M = ${s}`, kind: 'playback', query: l2done(s), restart: true }),
        l2({ id: `l2-scrub-${s}`, name: `LAB02 scrub, n x M = ${s} (input to draw)`, kind: 'drag', query: l2done(s), target: '#lab02-scrubber', latency: true }),
        l2({ id: `l2-step-${s}`, name: `LAB02 Step, n x M = ${s} (click to draw)`, kind: 'clicks', query: `n=${L2_SIZES[s][0]}&seqs=${L2_SIZES[s][1]}&t=${L2_SIZES[s][0] / 2}`, clicks: () => Array(25).fill('button[data-playback="step"]'), warmup: 3 }),
    ]),
    // The load and a same-page navigation (Reopen) above and at the level.
    ...['10k', '1m', '5m'].map((s) => l2({ id: `l2-load-${s}`, name: `LAB02 load to live and to the first complete frame, n x M = ${s}`, kind: 'load', query: `dist=normal&${l2done(s)}` })),
    l2({ id: 'l2-reopen-5m', name: 'LAB02 Reopen from n x M = 10k to 5m', kind: 'reopen', query: `dist=normal&${l2done('10k')}`, to: `dist=normal&${l2done('5m')}&s=12345` }),
    // The same navigation at or below N*: the default size with another seed (is the Reopen task size-independent?).
    l2({ id: 'l2-reopen-10k', name: 'LAB02 Reopen from n x M = 10k to 10k, another seed', kind: 'reopen', query: `dist=normal&${l2done('10k')}`, to: `dist=normal&${l2done('10k')}&s=7` }),
    // A playback speed change (spec Q-012): three changes through the bar's speed select, each to
    // another speed, from a completed run at the default size; the longest task, worst change.
    l2({ id: 'l2-speed-10k', name: 'LAB02 speed change, n x M = 10k (longest task)', kind: 'changes', event: 'change', query: `dist=normal&${l2done('10k')}`, clicks: () => ['32', '0.5', '2'].map((v) => ({ select: L2_SPEED, value: v })) }),
    // Memory (manual check 4): the default (the page's baseline), the steady state at n = 100 000,
    // M = 50, and the growth path.
    l2({ id: 'l2-memory-10k', name: 'LAB02 memory, the default (the baseline)', kind: 'memory', query: `dist=normal&${l2done('10k')}` }),
    l2({ id: 'l2-memory-5m', name: 'LAB02 memory, steady state at n = 100 000, M = 50', kind: 'memory', query: `dist=normal&${l2done('5m')}` }),
    l2({ id: 'l2-memory-growth', name: 'LAB02 memory, n dragged from 1 to 100 000 at M = 50', kind: 'memory', query: 'dist=normal&n=1&seqs=50&t=1', grow: '#lab02-n-range' }),
];
CASES.push(...L2_MORE);

// N* (DEC-53): the releases ENG-61 binds at n x M = 100 000, 200 000, 500 000 and 1 000 000, at
// M = 50 and at a small M. A model drag (Binomial p, Poisson lambda) is the usual 140-move drag
// from a completed run, its release refilling n x M items. A seqs drag and an n drag are a flick
// (the pointer pressed on the thumb, moved to the target in one move and released at once)
// from a completed run at M = 1 and from n = 1: the worst case, since a slow drag fills while it
// moves.
const NSTAR = ['100k', '200k', '500k', '1m'];
const NSTAR_MODEL = { 50: [2000, 4000, 10000, 20000], small: [[20000, 5], [40000, 5], [100000, 5], [100000, 10]] };
const NSTAR_SEQS = { large: [[2000, 50], [5000, 40], [10000, 50], [20000, 50]], small: [[20000, 5], [20000, 10], [20000, 25], [100000, 10]] }; // [n, M']
const NSTAR_N = { 50: [[2000, 50], [5000, 40], [10000, 50], [20000, 50]], small: [[20000, 5], [50000, 4], [100000, 5], [100000, 10]] }; // [n', M]
const LADDER = [1, 2, 5, 10, 20, 50, 100, 200, 500, 1000, 2000, 5000, 10000, 20000, 50000, 100000];
const nstar = (c) => l2({ nstar: true, ...c });
const L2_NSTAR = [
    ...[['p', 'Binomial p', 'binom', '#lab02-binom-p-range'], ['lambda', 'Poisson lambda', 'pois', '#lab02-pois-rate-range']].flatMap(([id, label, d, target]) => [
        ...NSTAR_MODEL[50].map((n, i) => nstar({ id: `l2-ns-${id}-${NSTAR[i]}-m50`, name: `N* drag ${label}, n = ${n}, M = 50`, kind: 'drag', query: `dist=${d}&n=${n}&seqs=50&t=${n}`, target, release: true })),
        ...NSTAR_MODEL.small.map(([n, m], i) => nstar({ id: `l2-ns-${id}-${NSTAR[i]}-m${m}`, name: `N* drag ${label}, n = ${n}, M = ${m}`, kind: 'drag', query: `dist=${d}&n=${n}&seqs=${m}&t=${n}`, target, release: true })),
    ]),
    ...[...NSTAR_SEQS.large, ...NSTAR_SEQS.small].map(([n, m], i) => nstar({ id: `l2-ns-seqs-${NSTAR[i % 4]}-n${n}`, name: `N* flick seqs 1 -> ${m}, n = ${n}`, kind: 'flick', query: `dist=normal&n=${n}&seqs=1&t=${n}`, target: '#lab02-seqs-range', from: 1, to: m })),
    ...[...NSTAR_N[50], ...NSTAR_N.small].map(([n, m], i) => nstar({ id: `l2-ns-n-${NSTAR[i % 4]}-m${m}`, name: `N* flick n 1 -> ${n}, M = ${m}`, kind: 'flick', query: `dist=normal&n=1&seqs=${m}&t=1`, target: '#lab02-n-range', from: 0, to: LADDER.indexOf(n) })),
];
CASES.push(...L2_NSTAR);

// LAB03 (/labs/central-limit-theorem, spec Q-014, manual checks 3 and 4). Its link keys
// (docs/Quant/spec/04-labs-probability-statistics.md, LAB03 URL keys; Lab03.Definition): dist
// (normal, uniform, exp, binom, pois), mu, sigma, a, b, lambda (the Exponential or the Poisson
// rate), m (Binomial trials), p, n (observations per replicate, 1..500), reps (R, 1..20 000), show
// (z, mean), v, s, t (progress, in replicates). The defaults are Exponential, n = 1, R = 4 000;
// n x R is at most 2 000 000 (the product limit). The sizes: `default` (n = 1, R = 4 000) and `2m`
// (n = 500, R = 4 000). Every LAB03 case settles as LAB02's (`l2` above): after the load and after
// every change or release the script waits until the page has run no animation frame callback for
// 500 ms x throttle.
const PAGE03 = '/labs/central-limit-theorem';
const L3_SIZES = { default: [1, 4000], '2m': [500, 4000] };
const l3done = (n, r) => `n=${n}&reps=${r}&t=${r}`;
const l3size = (size) => l3done(...L3_SIZES[size]);
const L3_DIST = (d) => `[data-lab-choice="dist"] [data-choice="${d}"]`; // 0 Normal, 1 Uniform, 2 Exp, 3 Binomial, 4 Poisson
const L3_SHOW = (v) => `[data-lab-choice="show"] [data-choice="${v}"]`; // 0 Z, 1 Raw means
// The slider ladders (Lab03Controls): a ladder slider's value is the rung index.
const L3_N_LADDER = [...Array.from({ length: 50 }, (_, i) => i + 1), 60, 70, 80, 90, 100, 120, 150, 200, 250, 300, 400, 500];
const L3_REPS_LADDER = [1, 2, 5, 10, 20, 50, 100, 200, 500, 1000, 2000, 4000, 5000, 10000, 20000];
const l3 = (c) => ({ page: PAGE03, settle: true, ...c });
// The whole slider width, for the size drags that must reach the top of the ladder (and the
// product stop) - the other drags keep 20 % .. 80 %.
const FULL = [0.02, 0.98];
const L3_CASES = [
    // Model drags at the default size: Binomial p rebuilds the means from the kept uniforms (the
    // preview while moving, the refill after the release); the Exponential rate is affine.
    l3({ id: 'l3-drag-p-default', name: 'LAB03 drag Binomial p, n = 1, R = 4 000', kind: 'drag', query: `dist=binom&${l3size('default')}`, target: '#lab03-binom-p-range', release: true }),
    l3({ id: 'l3-drag-lambda-default', name: 'LAB03 drag Exponential lambda (affine), n = 1, R = 4 000', kind: 'drag', query: `dist=exp&${l3size('default')}`, target: '#lab03-exp-rate-range', release: true }),
    // Size drags over the whole slider (both hold): n from 1 at R = 4 000 up to 500 (n x R up to
    // 2 M); R from 1 at n = 500, which the product stop holds at 4 000 (2 M).
    l3({ id: 'l3-drag-n-2m', name: 'LAB03 drag n (holds) from 1, R = 4 000, up to n x R = 2m', kind: 'drag', query: `dist=exp&${l3done(1, 4000)}`, target: '#lab03-n-range', release: true, span: FULL }),
    l3({ id: 'l3-drag-reps-2m', name: 'LAB03 drag R (holds) from 1, n = 500, up to the stop at n x R = 2m', kind: 'drag', query: `dist=exp&${l3done(500, 1)}`, target: '#lab03-reps-range', release: true, span: FULL }),
    // Playback 64x from Restart over a complete run. At the default R = 4 000 a 64x run (200
    // replicates a second at 1x) lasts about 0.3 s, too few frames for a p95, so it runs at the
    // default source and n = 1 with R = 20 000 (about 1.6 s, some 90 frames at x1); the per-frame
    // work does not grow with R (the frame adds the replicates of its time step).
    l3({ id: 'l3-playback-64x-default', name: 'LAB03 playback 64x, n = 1, R = 20 000', kind: 'playback', query: `dist=exp&${l3done(1, 20000)}`, restart: true }),
    // Discrete changes at the default size, every frame of the hold until the final draw.
    l3({ id: 'l3-seed-default', name: 'LAB03 seed change, n = 1, R = 4 000', kind: 'hold', query: `dist=exp&${l3size('default')}`, clicks: () => Array(3).fill(L2_SEED) }),
    l3({ id: 'l3-dist-default', name: 'LAB03 distribution change, n = 1, R = 4 000', kind: 'hold', query: `dist=exp&${l3size('default')}`, clicks: () => [0, 2, 3, 2, 4, 2].map(L3_DIST), labels: ['to Normal', 'to Exp', 'to Binomial', 'to Exp', 'to Poisson', 'to Exp'] }),
    l3({ id: 'l3-show-default', name: 'LAB03 Show change (Z <-> Raw means), n = 1, R = 4 000', kind: 'hold', query: `dist=exp&${l3size('default')}`, clicks: () => [1, 0, 1, 0, 1, 0].map(L3_SHOW), labels: ['to Raw means', 'to Z', 'to Raw means', 'to Z', 'to Raw means', 'to Z'] }),
    // Three playback speed changes through the bar's speed select (as l2-speed-10k).
    l3({ id: 'l3-speed-default', name: 'LAB03 speed change, n = 1, R = 4 000 (longest task)', kind: 'changes', event: 'change', query: `dist=exp&${l3size('default')}`, clicks: () => ['32', '0.5', '2'].map((v) => ({ select: L2_SPEED, value: v })) }),
    l3({ id: 'l3-step-2m', name: 'LAB03 Step, n x R = 2m (click to draw)', kind: 'clicks', query: `dist=exp&n=500&reps=4000&t=2000`, clicks: () => Array(25).fill('button[data-playback="step"]'), warmup: 3 }),
    // A same-page navigation from a live default page to the default size with another seed.
    l3({ id: 'l3-reopen-default', name: 'LAB03 Reopen from the default to the default, another seed', kind: 'reopen', query: `dist=exp&${l3size('default')}`, to: `dist=exp&${l3size('default')}&s=7` }),
    // The menu's own entry (spec Q-053, B2): the bare path, a New seed click, then the Labs menu's
    // LAB03 link back to the defaults; and Back from there to the seed (B3).
    l3({ id: 'l3-reopen-menu', name: 'LAB03 Reopen through the Labs menu from another seed to the defaults', kind: 'reopen', via: 'menu', change: L2_SEED }),
    l3({ id: 'l3-reopen-back', name: 'LAB03 Reopen through Back from the defaults to the seed before the menu', kind: 'reopen', via: 'back', change: L2_SEED }),
    // Memory (manual check 4; run at x1, --throttles 1): the default (the baseline), the steady
    // state at n = 500, R = 4 000, the retained case (n = 500, R = 4 000, then a same-page
    // navigation to n = 100, R = 20 000), and n dragged from 1 to 500 at R = 4 000 over the 1-2-5
    // rungs of its ladder, each held until the stage settles.
    l3({ id: 'l3-memory-default', name: 'LAB03 memory, the default (the baseline)', kind: 'memory', query: `dist=exp&${l3size('default')}` }),
    l3({ id: 'l3-memory-2m', name: 'LAB03 memory, steady state at n = 500, R = 4 000', kind: 'memory', query: `dist=exp&${l3size('2m')}` }),
    l3({ id: 'l3-memory-retained', name: 'LAB03 memory, n = 500, R = 4 000, then n = 100, R = 20 000', kind: 'memory', query: `dist=exp&${l3done(500, 4000)}`, then: `dist=exp&${l3done(100, 20000)}` }),
    l3({ id: 'l3-memory-growth', name: 'LAB03 memory, n dragged from 1 to 500 at R = 4 000', kind: 'memory', query: `dist=exp&${l3done(1, 4000)}`, grow: '#lab03-n-range', rungs: [1, 2, 5, 10, 20, 50, 100, 200, 500].map((n) => L3_N_LADDER.indexOf(n)) }),
];
CASES.push(...L3_CASES);

// LAB03's N* (spec Q-014, manual check 3): the releases at n x R in {100k, 200k, 500k, 1m, 2m},
// every probe as a size `<n>x<R>`: a Binomial p and a Poisson lambda model drag (the 140-move drag
// from a completed run; the release refills n x R draws) and an R drag released at once (a flick
// from R = 1 to R at n, completed: every new replicate fills after the drag stops). Read "release
// to final draw" (and "last input to final draw") at x6. The sizes below use ladder rungs only
// (n on 1..50, 60, .., 500; R on the 1-2-5 ladder with 4 000); `--l3-ns 125x4000,40x5000` adds
// probes at other sizes (an R off its ladder gets no flick).
const L3_NSTAR = { '100k': [25, 4000], '200k': [50, 4000], '500k': [100, 5000], '1m': [250, 4000], '2m': [500, 4000] };
const l3nstar = (label, n, r) => [
    ...[['p', 'Binomial p', 'binom', '#lab03-binom-p-range'], ['lambda', 'Poisson lambda', 'pois', '#lab03-pois-rate-range']].map(([id, what, d, target]) =>
        l3({ nstar: true, id: `l3-ns-${id}-${label}`, name: `LAB03 N* drag ${what}, n = ${n}, R = ${r}`, kind: 'drag', query: `dist=${d}&${l3done(n, r)}`, target, release: true })),
    ...(L3_REPS_LADDER.includes(r)
        ? [l3({ nstar: true, id: `l3-ns-reps-${label}`, name: `LAB03 N* flick R 1 -> ${r}, n = ${n}`, kind: 'flick', query: `dist=exp&${l3done(n, 1)}`, target: '#lab03-reps-range', from: 0, to: L3_REPS_LADDER.indexOf(r) })]
        : []),
];
CASES.push(...Object.entries(L3_NSTAR).flatMap(([label, [n, r]]) => l3nstar(label, n, r)));
for (const size of (option('--l3-ns', '') ?? '').split(',').filter(Boolean)) {
    const m = /^(\d+)x(\d+)$/.exec(size.trim());
    if (!m) { console.error(`--l3-ns: '${size}' is not <n>x<R>`); process.exit(2); }
    const [n, r] = [Number(m[1]), Number(m[2])];
    if (n < 1 || n > 500 || r < 1 || r > 20000 || n * r > 2000000) { console.error(`--l3-ns: ${size} is outside n 1..500, R 1..20 000, n x R <= 2 000 000`); process.exit(2); }
    if (!L3_REPS_LADDER.includes(r)) console.error(`--l3-ns: R = ${r} is not on the R ladder; ${size} gets no R flick`);
    CASES.push(...l3nstar(`${n}x${r}`, n, r));
}

// LAB04 (/labs/estimation-and-confidence-intervals, spec Q-017, manual checks 3 and 4). Its link
// keys (Lab04.Definition): mu, sigma, n (observations per replicate, 2..200), conf (confidence
// 1 - alpha, 0.50..0.999), method (t, z), reps (R, 1..2 000), s, t (progress, in replicates). The
// defaults are n = 10, conf = 0.95, Student t, R = 200; LAB04 has no product limit. Every LAB04
// case settles as LAB03's (`l3` above).
const PAGE04 = '/labs/estimation-and-confidence-intervals';
const l4done = (n, r) => `n=${n}&reps=${r}&t=${r}`;
const L4_DEFAULT = l4done(10, 200);
const L4_MAX = l4done(200, 2000);
const L4_METHOD = (v) => `[data-lab-choice="method"] [data-choice="${v}"]`; // 0 Student t, 1 Naive z
// The observations ladder (Lab04Controls.ObservationsLadder): a ladder slider's value is the rung
// index; rung 0 is n = 2.
const L4_N_LADDER = [...Array.from({ length: 29 }, (_, i) => i + 2), 35, 40, 45, 50, 60, 70, 80, 90, 100, 120, 150, 200];
const l4 = (c) => ({ page: PAGE04, settle: true, ...c });
const L4_CASES = [
    // The confidence drag draws exact every frame and fills nothing (R2): at the default and at the
    // largest size.
    l4({ id: 'l4-drag-conf-default', name: 'LAB04 drag confidence, n = 10, R = 200', kind: 'drag', query: L4_DEFAULT, target: '#lab04-conf-range', release: true }),
    l4({ id: 'l4-drag-conf-max', name: 'LAB04 drag confidence, n = 200, R = 2 000', kind: 'drag', query: L4_MAX, target: '#lab04-conf-range', release: true }),
    // The n drag holds: from n = 2 at R = 2 000 over the whole slider, up to 200.
    l4({ id: 'l4-drag-n-max', name: 'LAB04 drag n (holds) from 2, R = 2 000, up to n = 200', kind: 'drag', query: l4done(2, 2000), target: '#lab04-n-range', release: true, span: FULL }),
    // Playback 64x from Restart over a complete run (10 replicates a second at 1x: 640 a second,
    // about 3 s for R = 2 000); read the p95 against 33 ms.
    l4({ id: 'l4-playback-64x-default', name: 'LAB04 playback 64x, n = 10, R = 2 000', kind: 'playback', query: l4done(10, 2000), restart: true }),
    // Discrete changes at the default size, every frame of the hold until the final draw.
    l4({ id: 'l4-seed-default', name: 'LAB04 seed change, n = 10, R = 200', kind: 'hold', query: L4_DEFAULT, clicks: () => Array(3).fill(L2_SEED) }),
    l4({ id: 'l4-method-default', name: 'LAB04 method change (Student t <-> Naive z), n = 10, R = 200', kind: 'hold', query: L4_DEFAULT, clicks: () => [1, 0, 1, 0, 1, 0].map(L4_METHOD), labels: ['to z', 'to t', 'to z', 'to t', 'to z', 'to t'] }),
    l4({ id: 'l4-step-max', name: 'LAB04 Step, n = 200, R = 2 000 (click to draw)', kind: 'clicks', query: 'n=200&reps=2000&t=1000', clicks: () => Array(25).fill('button[data-playback="step"]'), warmup: 3 }),
    // A same-page navigation from a live default page to the default with another seed.
    l4({ id: 'l4-reopen-default', name: 'LAB04 Reopen from the default to the default, another seed', kind: 'reopen', query: L4_DEFAULT, to: `${L4_DEFAULT}&s=7` }),
    // N* (R1): one release per probe - an n flick from rung 0 (n = 2) to the probe's rung at
    // R = 2 000, from t = 2 000, so the n change sets Ready to 0 while progress stays 2 000 and the
    // release fills to the final draw. A reps flick fills nothing (progress stays at the old value)
    // and is not a probe.
    ...[['100k', 50], ['200k', 100], ['400k', 200]].map(([label, n]) => l4({ nstar: true, id: `l4-ns-n-${label}`, name: `LAB04 N* flick n 2 -> ${n}, R = 2 000`, kind: 'flick', query: l4done(2, 2000), target: '#lab04-n-range', from: 0, to: L4_N_LADDER.indexOf(n) })),
    // Memory (manual check 4; run at x1, --throttles 1): the default (the baseline), and n dragged
    // from 2 to 200 at R = 2 000, stopping at n = 2, 5, 10, 20, 50, 100, 200, each held until the
    // stage settles.
    l4({ id: 'l4-memory-default', name: 'LAB04 memory, the default (the baseline)', kind: 'memory', query: L4_DEFAULT }),
    l4({ id: 'l4-memory-growth', name: 'LAB04 memory, n dragged from 2 to 200 at R = 2 000', kind: 'memory', query: l4done(2, 2000), grow: '#lab04-n-range', rungs: [2, 5, 10, 20, 50, 100, 200].map((n) => L4_N_LADDER.indexOf(n)) }),
];
CASES.push(...L4_CASES);

// LAB05 (/labs/hypothesis-tests, spec Q-020, manual checks 3 and 4). Its link keys
// (Lab05.Definition): mu0, mu, sigma, n (observations per replicate, 1..500), alpha (0.001..0.5),
// reps (R, 1..10 000), family (m, 1..100), s, t (progress, in replicates). The defaults are
// n = 25, alpha = 0.05, R = 1 000, m = 20; the product limit is n x R <= 2 000 000 (the n and reps
// sliders stop at it). Every LAB05 case settles as LAB03's (`l3` above).
const PAGE05 = '/labs/hypothesis-tests';
const l5done = (n, r) => `n=${n}&reps=${r}&t=${r}`;
const L5_DEFAULT = l5done(25, 1000);
// The ladders (Lab05Controls): n on LAB03's observations ladder, reps on 1-2-5 with 4 000, up to
// 10 000; a ladder slider's value is the rung index.
const L5_N_LADDER = L3_N_LADDER;
const L5_REPS_LADDER = [1, 2, 5, 10, 20, 50, 100, 200, 500, 1000, 2000, 4000, 5000, 10000];
const l5 = (c) => ({ page: PAGE05, settle: true, ...c });
const L5_CASES = [
    // Model drags draw the exact result every input and fill nothing (R2): mu at the default and
    // at n = 200, R = 10 000 with m = 1 (R1's mu drag at R = 10 000); alpha recounts.
    l5({ id: 'l5-drag-mu-default', name: 'LAB05 drag mu, n = 25, R = 1 000', kind: 'drag', query: L5_DEFAULT, target: '#lab05-mu-range', release: true }),
    l5({ id: 'l5-drag-mu-max', name: 'LAB05 drag mu, n = 200, R = 10 000, m = 1', kind: 'drag', query: `${l5done(200, 10000)}&family=1`, target: '#lab05-mu-range', release: true }),
    l5({ id: 'l5-drag-alpha-default', name: 'LAB05 drag alpha (the recount), n = 25, R = 1 000', kind: 'drag', query: L5_DEFAULT, target: '#lab05-alpha-range', release: true }),
    // The n drag holds: from n = 1 at R = 10 000 over the whole slider, up to the product stop at
    // n = 200.
    l5({ id: 'l5-drag-n-max', name: 'LAB05 drag n (holds) from 1, R = 10 000, up to the stop at n = 200', kind: 'drag', query: l5done(1, 10000), target: '#lab05-n-range', release: true, span: FULL }),
    // Playback 64x from Restart over a complete run at the default n. At R = 1 000 a 64x run (50
    // replicates a second at 1x) lasts about 0.3 s, too few frames for a p95, so it runs at
    // R = 10 000 (about 3 s), as LAB03's and LAB04's do; the per-frame work does not grow with R.
    l5({ id: 'l5-playback-64x-default', name: 'LAB05 playback 64x, n = 25, R = 10 000', kind: 'playback', query: l5done(25, 10000), restart: true }),
    // The seed change at the default, every frame of the hold until the final draw; its `later`
    // is read against the same session's l4-seed-default (run both in one invocation).
    l5({ id: 'l5-seed-default', name: 'LAB05 seed change, n = 25, R = 1 000', kind: 'hold', query: L5_DEFAULT, clicks: () => Array(3).fill(L2_SEED) }),
    l5({ id: 'l5-step-max', name: 'LAB05 Step, n = 200, R = 10 000 (click to draw)', kind: 'clicks', query: 'n=200&reps=10000&t=5000', clicks: () => Array(25).fill('button[data-playback="step"]'), warmup: 3 }),
    // A same-page navigation from a live default page to the default with another seed.
    l5({ id: 'l5-reopen-default', name: 'LAB05 Reopen from the default to the default, another seed', kind: 'reopen', query: L5_DEFAULT, to: `${L5_DEFAULT}&s=7` }),
    // N* (R1): one n flick per probe from rung 0 (n = 1) to the probe's rung at R = 10 000, from
    // t = 10 000 (the n change sets Ready to 0 while progress stays 10 000, so the release fills to
    // the final draw), read from the last input to the final draw, pass at <= 500 ms. Start at
    // 200 000; on a pass probe 500 000, then 1 000 000; on a fail the one fallback, 100 000. At most
    // three probes, so 2 000 000 is never probed and has no case. No reps flick (it measures no fill).
    ...[['100k', 10], ['200k', 20], ['500k', 50], ['1m', 100]].map(([label, n]) => l5({ nstar: true, id: `l5-ns-n-${label}`, name: `LAB05 N* flick n 1 -> ${n}, R = 10 000`, kind: 'flick', query: l5done(1, 10000), target: '#lab05-n-range', from: 0, to: L5_N_LADDER.indexOf(n) })),
    // Memory (manual check 4; run at x1, --throttles 1, one repeat each): the default (the
    // baseline), and a two-step growth - n through its rungs 1 -> 500 at R = 4 000, then n set to
    // 200, then reps from 4 000 to 10 000 (n x R = 2 000 000 at both peaks) - each stop held until
    // the stage settles.
    l5({ id: 'l5-memory-default', name: 'LAB05 memory, the default (the baseline)', kind: 'memory', query: L5_DEFAULT }),
    l5({
        id: 'l5-memory-growth', name: 'LAB05 memory, n 1 -> 500 -> 200 at R = 4 000, then R -> 10 000', kind: 'memory', query: l5done(1, 4000),
        steps: [
            { grow: '#lab05-n-range', rungs: [1, 2, 5, 10, 20, 50, 100, 200, 500, 200].map((n) => L5_N_LADDER.indexOf(n)) },
            { grow: '#lab05-reps-range', rungs: [4000, 10000].map((r) => L5_REPS_LADDER.indexOf(r)) },
        ],
    }),
];
CASES.push(...L5_CASES);

// LAB06 (/labs/random-walks, spec Q-022, manual checks 3 and 4). Its link keys (Lab06.Definition):
// p (the up probability, 0..1 on a 0.01 grid), steps (K, 1..10 000), paths (M, 1..5 000), s, t
// (progress, in steps). The defaults are p = 0.5, K = 500, M = 200 (DEC-151); the product limit is
// K x M <= 5 000 000 (the steps and paths sliders stop at it). A steps change leaves the progress
// where it was (it is only clamped down), so every p-drag, release and N* case opens at t = K
// through `l6done` (as l2done, l3done, l4done). Every LAB06 case settles as LAB03's (`l3` above).
const PAGE06 = '/labs/random-walks';
const l6done = (k, m) => `steps=${k}&paths=${m}&t=${k}`;
const L6_DEFAULT = l6done(500, 200);
// The ladders (Lab06Controls): a ladder slider's value is the rung index.
const L6_STEPS_LADDER = [...Array.from({ length: 20 }, (_, i) => i + 1), 25, 30, 40, 50, 60, 70, 80, 90, 100, 120, 150, 200, 250, 300, 400, 500, 600, 700, 800, 900, 1000, 1200, 1500, 2000, 2500, 3000, 4000, 5000, 6000, 7000, 8000, 9000, 10000];
const L6_PATHS_LADDER = [...Array.from({ length: 10 }, (_, i) => i + 1), 20, 30, 40, 50, 60, 70, 80, 90, 100, 120, 150, 200, 250, 300, 400, 500, 600, 700, 800, 1000, 1200, 1500, 2000, 2500, 3000, 4000, 5000];
const l6 = (c) => ({ page: PAGE06, settle: true, ...c });
// The N* probes (R1): K x 500 at K = 200, 500, 1 000, 2 000 and 4 000.
const L6_NSTAR = [['100k', 200], ['250k', 500], ['500k', 1000], ['1m', 2000], ['2m', 4000]];
const L6_CASES = [
    // A p drag previews (rule 1: at most PreviewItemsPerFrame items a frame) and its release
    // refills: at the defaults (p95 <= 82.1 ms, LAB02's recorded Binomial p drag; a miss is DEC-68's
    // residual), the same drag read for its release (final draw <= 500 ms, ENG-61), and at K = 10 000.
    l6({ id: 'l6-drag-p-default', name: 'LAB06 drag p, K = 500, M = 200', kind: 'drag', query: L6_DEFAULT, target: '#lab06-p-range', release: true }),
    l6({ id: 'l6-release-p-default', name: 'LAB06 drag p, K = 500, M = 200 (release to final draw)', kind: 'drag', query: L6_DEFAULT, target: '#lab06-p-range', release: true, valueKey: 'releaseToFinal' }),
    l6({ id: 'l6-drag-p-max', name: 'LAB06 drag p, K = 10 000, M = 500', kind: 'drag', query: l6done(10000, 500), target: '#lab06-p-range', release: true }),
    // The steps drag holds: from K = 1 at M = 500 over the whole slider, up to K = 10 000 (the
    // product stop). The progress stays at t = 1, so it measures the per-input re-layout, no fill.
    l6({ id: 'l6-drag-steps-max', name: 'LAB06 drag steps (holds) from 1, M = 500, up to K = 10 000', kind: 'drag', query: 'steps=1&paths=500&t=1', target: '#lab06-steps-range', release: true, span: FULL }),
    // Playback 64x from Restart at the default p and M = 500 (the default M is 200 since DEC-151).
    // At K = 500 a 64x run (25 steps a second at 1x: 1 600 a second) lasts about 0.3 s, too few
    // frames for a p95, so it runs at K = 2 000 (about 1.25 s); a hold frame's advance (64x x 25/s
    // x the frame time, x M = 500) is the hold cap's floor, and above GridMaxPoints (800 points) it
    // draws the paths on the grid whose choice is read from this case. It reports the items per hold frame (the progress reached x M over the
    // draws after Play) and the hold frame's .NET share (run with --samples for a .NET column).
    l6({ id: 'l6-playback-64x-default', name: 'LAB06 playback 64x, p = 0.5, K = 2 000, M = 500', kind: 'playback', query: l6done(2000, 500), restart: true, items: 500, scrubber: '#lab06-scrubber' }),
    // The seed change at the default, every frame of the hold until the final draw; its `later`
    // is read against the same session's l5-seed-default (run both in one invocation).
    l6({ id: 'l6-seed-default', name: 'LAB06 seed change, K = 500, M = 200', kind: 'hold', query: L6_DEFAULT, clicks: () => Array(3).fill(L2_SEED) }),
    // Step at the largest K (reported against 100 ms, ENG-62); the .NET share of the snapshot and
    // the theory is read from the breakdown (with --samples).
    l6({ id: 'l6-step-max', name: 'LAB06 Step, K = 10 000, M = 500 (click to draw)', kind: 'clicks', query: 'steps=10000&paths=500&t=5000', clicks: () => Array(25).fill('button[data-playback="step"]'), warmup: 3 }),
    // A same-page navigation from a live default page to the default with another seed.
    l6({ id: 'l6-reopen-default', name: 'LAB06 Reopen from the default to the default, another seed', kind: 'reopen', query: L6_DEFAULT, to: `${L6_DEFAULT}&s=7` }),
    // N* (R1): two cases per probe, both at t = K, pass at <= 500 ms to the final draw - the paths
    // flick read from the last input, the p case from the release (`valueKey: 'releaseToFinal'`;
    // tech-lead, Q-022 task 11); N* is the largest size at which both pass, the worse deciding. A paths flick
    // from 1 to 500 (`steps=K&paths=1&t=K`: every new walk is filled to the progress) and a short p
    // drag 0.5 -> 0.55 with its release (`l6done(K, 500)`; a flick: one move, then the release).
    // Start at 500 000; on a pass 1 000 000, then 2 000 000; on a fail the fallbacks 250 000, then
    // 100 000 if 250 000 fails. At most three probes, so 5 000 000 is never probed and has no case.
    ...L6_NSTAR.flatMap(([label, k]) => [
        l6({ nstar: true, id: `l6-ns-paths-${label}`, name: `LAB06 N* flick paths 1 -> 500, K = ${k}`, kind: 'flick', query: `steps=${k}&paths=1&t=${k}`, target: '#lab06-paths-range', from: 0, to: L6_PATHS_LADDER.indexOf(500) }),
        l6({ nstar: true, id: `l6-ns-p-${label}`, name: `LAB06 N* p 0.5 -> 0.55 and release, K = ${k}, M = 500`, kind: 'flick', query: l6done(k, 500), target: '#lab06-p-range', from: 0.5, to: 0.55, valueKey: 'releaseToFinal' }),
    ]),
    // Memory (manual check 4; run at x1, --throttles 1, one repeat each): the default (the
    // baseline), and the four-step growth - K through its rungs 1 -> 10 000 at M = 500, then
    // (K 5 000, M 1 000), (K 2 500, M 2 000), (K 1 000, M 5 000), K lowered before M is raised (the
    // product stop), each stop held until the stage settles. A K raise leaves the progress where it
    // was, so the first step runs to the end (`end`) at every stop; a K cut clamps the progress to
    // K and an M raise fills the new walks to it, so the run stays complete after it.
    l6({ id: 'l6-memory-default', name: 'LAB06 memory, the default (the baseline)', kind: 'memory', query: L6_DEFAULT }),
    l6({
        id: 'l6-memory-growth', name: 'LAB06 memory, K 1 -> 10 000 at M = 500, then (5 000, 1 000), (2 500, 2 000), (1 000, 5 000)', kind: 'memory', query: l6done(1, 500),
        steps: [
            { grow: '#lab06-steps-range', rungs: [1, 2, 5, 10, 20, 50, 100, 200, 500, 1000, 2000, 5000, 10000, 5000].map((k) => L6_STEPS_LADDER.indexOf(k)), end: true },
            { grow: '#lab06-paths-range', rungs: [500, 1000].map((m) => L6_PATHS_LADDER.indexOf(m)) },
            { grow: '#lab06-steps-range', rungs: [5000, 2500].map((k) => L6_STEPS_LADDER.indexOf(k)) },
            { grow: '#lab06-paths-range', rungs: [1000, 2000].map((m) => L6_PATHS_LADDER.indexOf(m)) },
            { grow: '#lab06-steps-range', rungs: [2500, 1000].map((k) => L6_STEPS_LADDER.indexOf(k)) },
            { grow: '#lab06-paths-range', rungs: [2000, 5000].map((m) => L6_PATHS_LADDER.indexOf(m)) },
        ],
    }),
];
CASES.push(...L6_CASES);

// LAB07 (/labs/monte-carlo, spec Q-024, manual checks 3 and 4). Its link keys (Lab07.Definition):
// n (N, the points, 1..1 000 000), est (hit, mean), reps (R, the replicates, 1..1 000), s, t
// (progress, in points). The defaults are N = 20 000, hit or miss, R = 5; the product limit is
// N x R <= 5 000 000 (the n and reps sliders stop at it). A query without t opens at progress 0,
// so every case sets t (tech-lead), most at t = N through `l7done`. Every LAB07 case settles as
// LAB03's (`l3` above).
const PAGE07 = '/labs/monte-carlo';
const l7done = (n, r) => `n=${n}&reps=${r}&t=${n}`;
// The default reps of R1's row for the level (Q-023 R1; task 12 retunes it with the level): 5 at
// the initial 100 000.
const L7_DEFAULT_REPS = 5;
const L7_DEFAULT = l7done(20000, L7_DEFAULT_REPS);
// The ladders (Lab07Controls): a ladder slider's value is the rung index.
const L7_N_LADDER = [1, 2, 5, 10, 20, 50, 100, 200, 500, 1000, 2000, 5000, 10000, 20000, 50000, 100000, 200000, 500000, 1000000];
const L7_REPS_LADDER = [1, 2, 5, 10, 20, 50, 100, 200, 500, 1000];
const L7_EST = (v) => `[data-lab-choice="est"] [data-choice="${v}"]`; // 0 hit or miss, 1 mean value
const l7 = (c) => ({ page: PAGE07, settle: true, ...c });
// The N* probes (R1): P = N x 1 000 at N = 100, 200, 500 and 1 000, with P as a case name writes it.
const L7_NSTAR = [['100k', 100, '100 000'], ['200k', 200, '200 000'], ['500k', 500, '500 000'], ['1m', 1000, '1 000 000']];
const L7_CASES = [
    // The estimator switch at the default, t = N: it fills nothing (R2) and morphs the dots, the
    // trace, the band and the spread; the hold frames are the morph frames (p95 <= 70.3 ms; a miss
    // is DEC-68's residual).
    l7({ id: 'l7-switch-estimator-default', name: 'LAB07 estimator change (hit or miss <-> mean value), N = 20 000', kind: 'hold', query: L7_DEFAULT, clicks: () => [1, 0, 1, 0, 1, 0].map(L7_EST), labels: ['to mean value', 'to hit or miss', 'to mean value', 'to hit or miss', 'to mean value', 'to hit or miss'] }),
    // The n drag holds: from about n = 1 000 (the slider's middle, rung 9 of 18) at R = 1 000 up
    // to the product stop at n = 5 000, back and forth (p95 <= 82.1 ms; a miss is DEC-68's
    // residual). The progress stays at t = 1 000, so it measures the per-input re-layout.
    l7({ id: 'l7-drag-n-max', name: 'LAB07 drag n (holds) from 1 000, R = 1 000, up to the stop at n = 5 000', kind: 'drag', query: l7done(1000, 1000), target: '#lab07-n-range', release: true, span: [0.5, 0.98] }),
    // Playback from Restart at the default sizes: 1x (1 000 points a second; p95 <= 33 ms) and 16x
    // (reported, with the items per hold frame - the progress reached x R over the draws after
    // Play - and the hold frame's .NET share; above 33 ms it is rule 2's named residual).
    l7({ id: 'l7-playback-1x-default', name: 'LAB07 playback 1x, N = 20 000', kind: 'playback', query: L7_DEFAULT, restart: true, speed: 1 }),
    l7({ id: 'l7-playback-16x-default', name: 'LAB07 playback 16x, N = 20 000', kind: 'playback', query: L7_DEFAULT, restart: true, speed: 16, items: L7_DEFAULT_REPS, scrubber: '#lab07-scrubber' }),
    // The scrubber flicked back from t = 1 000 000 to about 100 000 at R = 1 (the raster rebuilt
    // from its checkpoint), read from the last input to the final draw (reported against 100 ms,
    // ENG-62). A scrubber pixel is over 1 000 points, so the target is reached within `near`.
    l7({ id: 'l7-scrub-back-long', name: 'LAB07 scrub back, N = 1 000 000, R = 1, t 1 000 000 -> 100 000', kind: 'flick', query: l7done(1000000, 1), target: '#lab07-scrubber', from: 1000000, to: 100000, near: 5000, fromEnd: true }),
    // The seed change at the default, every frame of the hold until the final draw; its `later`
    // is read against the same session's l5-seed-default (run both in one invocation).
    l7({ id: 'l7-seed-default', name: 'LAB07 seed change, N = 20 000', kind: 'hold', query: L7_DEFAULT, clicks: () => Array(3).fill(L2_SEED) }),
    // R1's check: a seed change at N = 1 000 000, R = 5, read from the click to the final draw
    // (within 500 ms of the input, ENG-61, else a finding; `valueKey: 'toFinal'`). With `items`
    // (the N x R items the seed change refills) it reports the items per hold frame and the hold
    // frame's .NET share (rule 2's R 5 hold reading).
    l7({ id: 'l7-seed-long', name: 'LAB07 seed change, N = 1 000 000, R = 5', kind: 'hold', query: l7done(1000000, 5), clicks: () => Array(3).fill(L2_SEED), items: 1000000 * 5, valueKey: 'toFinal' }),
    // The hold at R = 1: a seed change at n = P, reps = 1, t = P for each N* probe P - rule 2's
    // R 1 hold reading (at 100 000) and the try-long-run state's hold at the level found (R1).
    ...L7_NSTAR.map(([label, n, p]) => l7({ id: `l7-seed-r1-${label}`, name: `LAB07 seed change, N = ${p}, R = 1`, kind: 'hold', query: l7done(n * 1000, 1), clicks: () => Array(3).fill(L2_SEED), items: n * 1000, valueKey: 'toFinal' })),
    // A same-page navigation from a live default page to the default with another seed, at t = N
    // (<= 1 100 ms to the final draw, <= 950 ms longest task; read with the same session's
    // l5-reopen-default as the control).
    l7({ id: 'l7-reopen-default', name: 'LAB07 Reopen from the default to the default, another seed', kind: 'reopen', query: L7_DEFAULT, to: `${L7_DEFAULT}&s=7` }),
    // N* (R1, tech-lead): one reps flick per probe from rung 0 (R = 1) to R = 1 000 at t = N (an n
    // flick fills nothing in LAB07), from `n=<P/1000>&reps=1&t=<P/1000>`, read from the last input
    // to the final draw, pass at <= 500 ms. Start at 200 000; on a pass 500 000, then 1 000 000;
    // on a fail the one fallback, 100 000. At most three probes.
    ...L7_NSTAR.map(([label, n, p]) => l7({ nstar: true, id: `l7-ns-reps-${label}`, name: `LAB07 N* flick reps 1 -> 1 000, N = ${p.replace(/ 000$/, '')} (P = ${p})`, kind: 'flick', query: l7done(n, 1), target: '#lab07-reps-range', from: 0, to: L7_REPS_LADDER.indexOf(1000) })),
    // Memory (manual check 4; run at x1, --throttles 1, one repeat each): the default (the
    // baseline), and the two-step growth - n 5 000 at R = 1 000 (filled to t = N), then R lowered
    // to 5, and n raised to 1 000 000 and run to its end (`end`): R is lowered before n is raised
    // (the product stop). The n step is calibrated at `l7done(5000, 5)` (its `query`), since at
    // R = 1 000 the n slider stops at 5 000.
    l7({ id: 'l7-memory-default', name: 'LAB07 memory, the default (the baseline)', kind: 'memory', query: L7_DEFAULT }),
    l7({
        id: 'l7-memory-growth', name: 'LAB07 memory, n 5 000 at R = 1 000, then R 5 and n 1 000 000', kind: 'memory', query: l7done(5000, 1000),
        steps: [
            { grow: '#lab07-reps-range', rungs: [1000, 5].map((r) => L7_REPS_LADDER.indexOf(r)) },
            { grow: '#lab07-n-range', rungs: [5000, 1000000].map((n) => L7_N_LADDER.indexOf(n)), end: true, query: l7done(5000, 5) },
        ],
    }),
];
CASES.push(...L7_CASES);

// LAB08 (/labs/bachelier-and-brownian-motion, spec Q-029, manual check 3). Its link keys
// (Lab08.Definition): s0, sigma, nu, horizon, steps (K, 10..1 000), paths (M, 1..5 000), gbm, incr,
// s, t (progress, in steps). The defaults are K = 250, M = 400 (DEC-232). A query without t opens at
// progress 0, so every case but the playback one sets t = K through `l8done`. Every LAB08 case
// settles as LAB03's (`l3` above). The paths slider is LAB06's ladder (`L6_PATHS_LADDER`).
const PAGE08 = '/labs/bachelier-and-brownian-motion';
const l8done = (k, m) => `steps=${k}&paths=${m}&t=${k}`;
const L8_DEFAULT = l8done(250, 400);
const l8 = (c) => ({ page: PAGE08, settle: true, ...c });
// The N* probes (R1, tech-lead): 100 000 (K 250, M 400), 250 000 (K 250, M 1 000), 500 000 (K 500,
// M 1 000).
const L8_NSTAR = [['100k', 250, 400], ['250k', 250, 1000], ['500k', 500, 1000]];
const L8_CASES = [
    // Model drags over a complete run draw nothing new from the engine (R2): every frame
    // re-transforms the packed sums (p95 <= 33 ms; a miss is DEC-68's residual, accepted, DEC-180;
    // the canvas draw share of a frame is recorded).
    l8({ id: 'l8-drag-sigma-default', name: 'LAB08 drag sigma, K = 250, M = 400', kind: 'drag', query: L8_DEFAULT, target: '#lab08-sigma-range', release: true }),
    l8({ id: 'l8-drag-horizon-default', name: 'LAB08 drag horizon, K = 250, M = 400', kind: 'drag', query: L8_DEFAULT, target: '#lab08-horizon-range', release: true }),
    // The same drag with the GBM twins on (reported; the draw share is recorded).
    l8({ id: 'l8-drag-sigma-gbm-default', name: 'LAB08 drag sigma with the GBM overlay, K = 250, M = 400', kind: 'drag', query: `${L8_DEFAULT}&gbm=on`, target: '#lab08-sigma-range', release: true }),
    // Playback 64x from Restart at t = 0 (reported, with the items per hold frame and the .NET share).
    l8({ id: 'l8-playback-64x-default', name: 'LAB08 playback 64x, K = 250, M = 400, from t = 0', kind: 'playback', query: 'steps=250&paths=400&t=0', restart: true, items: 400, scrubber: '#lab08-scrubber' }),
    // The seed change at the default, every frame of the hold until the final draw (<= 500 ms, ENG-61).
    l8({ id: 'l8-seed-default', name: 'LAB08 seed change, K = 250, M = 400', kind: 'hold', query: L8_DEFAULT, clicks: () => Array(3).fill(L2_SEED) }),
    // Step at the largest sizes (reported against 100 ms, ENG-62).
    l8({ id: 'l8-step-max', name: 'LAB08 Step, K = 1 000, M = 5 000 (click to draw)', kind: 'clicks', query: 'steps=1000&paths=5000&t=500', clicks: () => Array(25).fill('button[data-playback="step"]'), warmup: 3 }),
    // A same-page navigation from a live default page to the default with another seed.
    l8({ id: 'l8-reopen-default', name: 'LAB08 Reopen from the default to the default, another seed', kind: 'reopen', query: L8_DEFAULT, to: `${L8_DEFAULT}&s=7` }),
    // N* (R1, tech-lead): three cases per probe at t = K, read from the last input to the final
    // draw, pass at <= 500 ms, the worst deciding - a paths flick 1 -> M, a seed change, and a paths
    // shrink M -> M/2 (it re-folds). Probe 250 000 first; on a pass 500 000, on a fail 100 000.
    ...L8_NSTAR.flatMap(([label, k, m]) => [
        l8({ nstar: true, id: `l8-ns-paths-${label}`, name: `LAB08 N* flick paths 1 -> ${m}, K = ${k}`, kind: 'flick', query: `steps=${k}&paths=1&t=${k}`, target: '#lab08-paths-range', from: 0, to: L6_PATHS_LADDER.indexOf(m) }),
        l8({ nstar: true, id: `l8-ns-seed-${label}`, name: `LAB08 N* seed change, K = ${k}, M = ${m}`, kind: 'hold', query: l8done(k, m), clicks: () => Array(3).fill(L2_SEED), items: k * m, valueKey: 'toFinal' }),
        l8({ nstar: true, id: `l8-ns-shrink-${label}`, name: `LAB08 N* shrink paths ${m} -> ${m / 2}, K = ${k}`, kind: 'flick', query: l8done(k, m), target: '#lab08-paths-range', from: L6_PATHS_LADDER.indexOf(m), to: L6_PATHS_LADDER.indexOf(m / 2) }),
    ]),
    // Memory (run at x1, --throttles 1, one repeat each; ENG-65, heap < 256 MB): the largest run,
    // K = 1 000, M = 5 000, filled to t = K.
    l8({ id: 'l8-memory-max', name: 'LAB08 memory, K = 1 000, M = 5 000', kind: 'memory', query: l8done(1000, 5000) }),
];
CASES.push(...L8_CASES);

// LAB09 (/labs/sharpe-and-the-capm, spec Q-031, manual check 3). Its link keys (Lab09.Definition):
// mx, sx, beta, alpha, se, rf, n (periods, 3..2 000), raw, s, t (progress, in periods). The default
// is n = 120. A query without t opens at progress 0, so every case but the playback one sets t = n
// through `l9done`. Every LAB09 case settles as LAB03's (`l3` above). The n slider is the panel's
// ladder (`L9_N_LADDER`); its value is the rung index. The reference is `l8-drag-sigma-default`.
const PAGE09 = '/labs/sharpe-and-the-capm';
const l9done = (n) => `n=${n}&t=${n}`;
const L9_DEFAULT = l9done(120);
const L9_N_LADDER = [3, 6, 12, 24, 36, 60, 120, 240, 360, 600, 1200, 2000];
const l9 = (c) => ({ page: PAGE09, settle: true, ...c });
// The N* probes (R1): the n rungs below the 2 000 maximum, bisected downwards on a fail.
const L9_NSTAR = [1200, 600, 360];
const L9_CASES = [
    // Model drags over a complete run draw nothing new from the engine (R2): every frame
    // re-transforms the packed sums (p95 <= 33 ms; a miss is DEC-68's residual, DEC-180).
    l9({ id: 'l9-drag-beta-default', name: 'LAB09 drag beta, n = 120', kind: 'drag', query: L9_DEFAULT, target: '#lab09-beta-range', release: true }),
    l9({ id: 'l9-drag-se-default', name: 'LAB09 drag s_eps, n = 120', kind: 'drag', query: L9_DEFAULT, target: '#lab09-se-range', release: true }),
    // The same drag at the largest n (reported).
    l9({ id: 'l9-drag-beta-max', name: 'LAB09 drag beta, n = 2 000', kind: 'drag', query: l9done(2000), target: '#lab09-beta-range', release: true }),
    // n 3 -> 2 000 at t = n: the last input to the final draw (<= 500 ms, ENG-61; R1).
    l9({ id: 'l9-flick-n-max', name: 'LAB09 flick n 3 -> 2 000', kind: 'flick', query: l9done(3), target: '#lab09-n-range', from: 0, to: L9_N_LADDER.indexOf(2000) }),
    // The seed change at the largest n, every frame of the hold until the final draw (<= 500 ms).
    l9({ id: 'l9-seed-max', name: 'LAB09 seed change, n = 2 000', kind: 'hold', query: l9done(2000), clicks: () => Array(3).fill(L2_SEED) }),
    // Playback 64x from Restart at t = 0 (reported).
    l9({ id: 'l9-playback-64x-default', name: 'LAB09 playback 64x, n = 120, from t = 0', kind: 'playback', query: 'n=120&t=0', restart: true, items: 120, scrubber: '#lab09-scrubber' }),
    // Step at the largest n (reported against 100 ms, ENG-62).
    l9({ id: 'l9-step-max', name: 'LAB09 Step, n = 2 000 (click to draw)', kind: 'clicks', query: 'n=2000&t=1000', clicks: () => Array(25).fill('button[data-playback="step"]'), warmup: 3 }),
    // A same-page navigation from a live default page to the default with another seed.
    l9({ id: 'l9-reopen-default', name: 'LAB09 Reopen from the default to the default, another seed', kind: 'reopen', query: L9_DEFAULT, to: `${L9_DEFAULT}&s=7` }),
    // N* (R1): per probe at t = n, the last input to the final draw, pass at <= 500 ms, the worst
    // deciding - an n flick 3 -> n and a seed change.
    ...L9_NSTAR.flatMap((n) => [
        l9({ nstar: true, id: `l9-ns-n-${n}`, name: `LAB09 N* flick n 3 -> ${n}`, kind: 'flick', query: l9done(3), target: '#lab09-n-range', from: 0, to: L9_N_LADDER.indexOf(n) }),
        l9({ nstar: true, id: `l9-ns-seed-${n}`, name: `LAB09 N* seed change, n = ${n}`, kind: 'hold', query: l9done(n), clicks: () => Array(3).fill(L2_SEED), items: n, valueKey: 'toFinal' }),
    ]),
    // Memory (run at x1, --throttles 1, one repeat; ENG-65, heap < 256 MB): the largest run.
    l9({ id: 'l9-memory-max', name: 'LAB09 memory, n = 2 000', kind: 'memory', query: l9done(2000) }),
];
CASES.push(...L9_CASES);

// LAB10 (/labs/black-scholes-and-replication, spec Q-035, Performance). Its link keys (Lab10): tab
// (price, monte-carlo, hedging), type, s0, strike, maturity, rate, sigma, mu, paths (1..200 000,
// default 20 000), measure, s, t (progress, in paths on the Monte Carlo tab). The Price tab runs
// nothing (l10a-); the Monte Carlo tab (l10b-) is a run to t = N, so every l10b- case but the tab
// switch sets t = N through `l10done`. Every LAB10 case settles as LAB03's (`l3` above). The paths
// slider is on the 1-2-5 ladder (`L10_PATHS_LADDER`); its value is the rung index.
const PAGE10 = '/labs/black-scholes-and-replication';
const l10done = (n) => `tab=monte-carlo&paths=${n}&t=${n}`;
const L10_DEFAULT = l10done(20000);
const L10_PATHS_LADDER = [1, 2, 5, 10, 20, 50, 100, 200, 500, 1000, 2000, 5000, 10000, 20000, 50000, 100000, 200000];
const l10 = (c) => ({ page: PAGE10, settle: true, ...c });
const L10_PRICE_LIVE = 'body:has([data-stage-live]):has(#lab10-maturity-range:not([disabled]))'; // the Price tab has no playback bar
// The N* probes (R1): paths on the 1-2-5 ladder from 20 000, upwards on a pass, downwards on a fail.
const L10_NSTAR = [20000, 50000, 100000, 200000];
const L10_CASES = [
    // The Price tab: a maturity drag re-prices the curve, nothing is drawn from the engine
    // (p95 <= 33 ms; a miss is DEC-68's residual, DEC-180).
    l10({ id: 'l10a-drag-maturity-default', name: 'LAB10 Price, drag maturity', kind: 'drag', query: 'tab=price', target: '#lab10-maturity-range', release: true, live: L10_PRICE_LIVE }),
    // A sigma drag over a complete Monte Carlo run re-transforms the packed sums (p95 <= 33 ms).
    l10({ id: 'l10b-drag-sigma-default', name: 'LAB10 Monte Carlo, drag sigma, N = 20 000', kind: 'drag', query: L10_DEFAULT, target: '#lab10-sigma-range', release: true }),
    // The seed change, every frame of the hold until the final draw (<= 500 ms, ENG-61).
    l10({ id: 'l10b-seed-default', name: 'LAB10 Monte Carlo, seed change, N = 20 000', kind: 'hold', query: L10_DEFAULT, clicks: () => Array(3).fill(L2_SEED) }),
    // Price to Monte Carlo and back on the tab strip, click to final draw (<= 500 ms).
    l10({ id: 'l10b-tab-switch-default', name: 'LAB10 tab switch Price <-> Monte Carlo (click to draw)', kind: 'clicks', query: 'tab=price', clicks: () => ['#lab10-tab-monte-carlo', '#lab10-tab-price', '#lab10-tab-monte-carlo', '#lab10-tab-price', '#lab10-tab-monte-carlo'], warmup: 1, live: L10_PRICE_LIVE }),
    // A same-page navigation from a live default page to the default with another seed;
    // read against `l4-reopen-default` in the same invocation.
    l10({ id: 'l10b-reopen-default', name: 'LAB10 Reopen from the default to the default, another seed', kind: 'reopen', query: L10_DEFAULT, to: `${L10_DEFAULT}&s=7` }),
    // N* (R1): per probe at t = N, the last input to the final draw, pass at <= 500 ms, the worst
    // deciding - a paths flick 1 -> N, a seed change and a sigma release.
    ...L10_NSTAR.flatMap((n) => [
        l10({ nstar: true, id: `l10b-ns-paths-${n}`, name: `LAB10 N* flick paths 1 -> ${n}`, kind: 'flick', query: l10done(1), target: '#lab10-paths-range', from: 0, to: L10_PATHS_LADDER.indexOf(n) }),
        l10({ nstar: true, id: `l10b-ns-seed-${n}`, name: `LAB10 N* seed change, N = ${n}`, kind: 'hold', query: l10done(n), clicks: () => Array(3).fill(L2_SEED), items: n, valueKey: 'toFinal' }),
        l10({ nstar: true, id: `l10b-ns-sigma-${n}`, name: `LAB10 N* sigma release, N = ${n}`, kind: 'drag', query: l10done(n), target: '#lab10-sigma-range', release: true, valueKey: 'releaseToFinal' }),
    ]),
    // Memory (run at x1, --throttles 1, one repeat; ENG-65, heap < 256 MB): the largest run.
    l10({ id: 'l10b-memory-max', name: 'LAB10 memory, N = 200 000', kind: 'memory', query: l10done(200000) }),
];
CASES.push(...L10_CASES);

// The Hedging tab (l10c-, spec Q-036, Performance): `l10cdone(M)` is a run at the defaults (T = 1,
// 252 steps) to t = 252 with M paths; `hvol=own` frees sigmah. The hpaths slider is the first
// eleven rungs of the 1-2-5 ladder (`L10_HPATHS_LADDER`, 1..2 000); its value is the rung index.
const l10cdone = (m) => `tab=hedging&hpaths=${m}&t=252`;
const L10_HPATHS_LADDER = L10_PATHS_LADDER.slice(0, 11);
const L10C_MAX = 'tab=hedging&hpaths=2000&maturity=3'; // M 2 000, T 3 (756 steps)
// The N* probes (R1): M x 252 on the hpaths ladder from 500 (126 000); upwards on a pass,
// downwards on a fail.
const L10C_DEFAULT_M = 100; // the default M of the Hedging tab: the -default cases run at it
const L10C_NSTAR = [100, 200, 500, 1000, 2000];
const L10C_CASES = [
    // A sigma_h drag over a complete run (p95 <= 33 ms; a miss is DEC-68's residual, DEC-180).
    l10({ id: 'l10c-drag-sigmah-default', name: `LAB10 Hedging, drag sigma_h, M = ${L10C_DEFAULT_M}`, kind: 'drag', query: `${l10cdone(L10C_DEFAULT_M)}&hvol=own`, target: '#lab10-sigmah-range', release: true }),
    // Rebalancing switches morph with nothing computed: click to the first draw (<= 100 ms, ENG-62).
    l10({ id: 'l10c-rebal-switch-default', name: 'LAB10 Hedging, rebalancing switch (click to draw)', kind: 'clicks', query: l10cdone(L10C_DEFAULT_M), clicks: () => [0, 2, 3, 1, 0].map((c) => `[data-lab-choice="rebal"] [data-choice="${c}"]`), warmup: 1 }),
    // The same clicks, read to the morph's final draw (<= 100 ms + MorphMs = 300 ms, MorphMs = 200 in core.js).
    l10({ id: 'l10c-rebal-final-default', name: 'LAB10 Hedging, rebalancing switch (click to final draw)', kind: 'hold', query: l10cdone(L10C_DEFAULT_M), clicks: () => [0, 2, 3, 1, 0].map((c) => `[data-lab-choice="rebal"] [data-choice="${c}"]`), warmup: 1, valueKey: 'toFinal' }),
    // The seed change, every frame of the hold until the final draw (<= 500 ms, ENG-61).
    l10({ id: 'l10c-seed-default', name: `LAB10 Hedging, seed change, M = ${L10C_DEFAULT_M}`, kind: 'hold', query: l10cdone(L10C_DEFAULT_M), clicks: () => Array(3).fill(L2_SEED), valueKey: 'toFinal' }),
    l10({ id: 'l10c-playback-1x-default', name: `LAB10 Hedging playback 1x, M = ${L10C_DEFAULT_M}, from t = 0`, kind: 'playback', query: `tab=hedging&hpaths=${L10C_DEFAULT_M}&t=0`, restart: true, speed: 1 }),
    l10({ id: 'l10c-playback-64x-max', name: 'LAB10 Hedging playback 64x, M = 2 000, from t = 0', kind: 'playback', query: 'tab=hedging&hpaths=2000&t=0', restart: true, items: 2000, scrubber: '#lab10-scrubber' }),
    l10({ id: 'l10c-step-max', name: 'LAB10 Hedging Step, M = 2 000, T = 3 (click to draw)', kind: 'clicks', query: `${L10C_MAX}&t=378`, clicks: () => Array(25).fill('button[data-playback="step"]'), warmup: 3 }),
    // N* (R1): at t = steps (T = 1), the last input to the final draw, pass at <= 500 ms, the
    // worst deciding - an hpaths flick 1 -> M, a seed change and a sigma_h release (hvol=own).
    ...L10C_NSTAR.flatMap((m) => [
        l10({ nstar: true, id: `l10c-ns-hpaths-${m}`, name: `LAB10 N* flick hpaths 1 -> ${m}`, kind: 'flick', query: l10cdone(1), target: '#lab10-hpaths-range', from: 0, to: L10_HPATHS_LADDER.indexOf(m) }),
        l10({ nstar: true, id: `l10c-ns-seed-${m}`, name: `LAB10 N* hedging seed change, M = ${m}`, kind: 'hold', query: l10cdone(m), clicks: () => Array(3).fill(L2_SEED), items: m * 252, valueKey: 'toFinal' }),
        l10({ nstar: true, id: `l10c-ns-sigmah-${m}`, name: `LAB10 N* sigma_h release, M = ${m}`, kind: 'drag', query: `${l10cdone(m)}&hvol=own`, target: '#lab10-sigmah-range', release: true, valueKey: 'releaseToFinal' }),
    ]),
    // Memory (x1, --throttles 1, one repeat; ENG-65, heap < 256 MB): tab B's largest run retained,
    // then a same-page navigation to tab C at M 2 000, T 3, t = 756 (as l3-memory-retained).
    l10({ id: 'l10c-memory-max', name: 'LAB10 memory, Monte Carlo N = 200 000, then Hedging M = 2 000, T = 3', kind: 'memory', query: l10done(200000), then: `${L10C_MAX}&t=756` }),
];
CASES.push(...L10C_CASES);

// LAB11 (/labs/dupire-and-local-volatility, spec Q-038, Performance). Its link keys (Lab11): sigma0,
// skew, curv, slope, noise, smooth, tstar, surface (local, price, implied, recovered, error; the
// default is recovered), s. LAB11 has no progress and no playback bar: the done-condition is the
// stage live with the panel's skew slider enabled (`L11_LIVE`), then settled (the fill of the
// stages and, for a noise or smoothing change, the restart at the quotes), so every case settles
// as LAB03's (`l3` above) and the default is the page without a query. The surface selector is a
// LabSegmented, its options in `Lab11Surface` order.
const PAGE11 = '/labs/dupire-and-local-volatility';
const L11_DEFAULT = '';
const L11_LIVE = 'body:has([data-stage-live]):has(#lab11-skew-range:not([disabled]))';
const l11 = (c) => ({ page: PAGE11, settle: true, live: L11_LIVE, ...c });
const L11_SURFACE = (i) => `[data-lab-choice="surface"] [data-choice="${i}"]`;
const L11_CASES = [
    // Load to live and to the final draw: the longest task before live, load to the final draw (recorded).
    l11({ id: 'l11-load-default', name: 'LAB11 load to live and to the final draw, defaults', kind: 'load', query: L11_DEFAULT }),
    // Model drags (p95 <= 33 ms; a miss is DEC-68's residual, accepted, DEC-180).
    l11({ id: 'l11-drag-skew-default', name: 'LAB11 drag skew, defaults', kind: 'drag', query: L11_DEFAULT, target: '#lab11-skew-range', release: true }),
    l11({ id: 'l11-drag-sigma0-default', name: 'LAB11 drag sigma0, defaults', kind: 'drag', query: L11_DEFAULT, target: '#lab11-sigma0-range', release: true }),
    l11({ id: 'l11-drag-noise-default', name: 'LAB11 drag skew, noise = 0.01', kind: 'drag', query: 'noise=0.01', target: '#lab11-skew-range', release: true }),
    // The one held surface: the Implied surface stays on screen while the skew drag recomputes it.
    l11({ id: 'l11-drag-implied-surface', name: 'LAB11 drag skew on the Implied surface', kind: 'drag', query: 'surface=implied', target: '#lab11-skew-range', release: true }),
    // The T* drag: a view change, no new fill (p95 <= 33 ms; allocation and GC recorded).
    l11({ id: 'l11-drag-tstar-default', name: 'LAB11 drag T*, defaults', kind: 'drag', query: L11_DEFAULT, target: '#lab11-tstar-range', release: true }),
    // The skew release, last input to the final draw (<= 500 ms, ENG-61).
    l11({ id: 'l11-release-skew-default', name: 'LAB11 skew release, defaults (last input to final draw)', kind: 'drag', query: L11_DEFAULT, target: '#lab11-skew-range', release: true, valueKey: 'releaseToFinal' }),
    // The surface selector, click to the final draw (<= 500 ms): every surface in turn from the default (Recovered).
    l11({ id: 'l11-surface-switch', name: 'LAB11 surface switch (click to final draw)', kind: 'hold', query: L11_DEFAULT, clicks: () => [2, 0, 1, 4, 3].map(L11_SURFACE), warmup: 1, valueKey: 'toFinal' }),
    // A same-page navigation from the defaults to noise = 0.01 (the restart at the quotes).
    l11({ id: 'l11-reopen-default', name: 'LAB11 Reopen from the defaults to noise = 0.01', kind: 'reopen', query: L11_DEFAULT, to: 'noise=0.01' }),
    // The menu's own entry (spec Q-053, B2): the bare path, the Implied surface, then the Labs menu's
    // LAB11 link back to the defaults.
    l11({ id: 'l11-reopen-menu', name: 'LAB11 Reopen through the Labs menu from the Implied surface to the defaults', kind: 'reopen', via: 'menu', change: L11_SURFACE(2) }),
    // Memory (x1, --throttles 1, one repeat; ENG-65, heap < 256 MB): the defaults at the steady state.
    l11({ id: 'l11-memory', name: 'LAB11 memory, defaults', kind: 'memory', query: L11_DEFAULT }),
];
CASES.push(...L11_CASES);

// LAB12 (/labs/carr-madan-and-fft-pricing, spec Q-043, Performance). Its link keys (Lab12): s0, rate,
// sigma, maturity, n (grid exponent 6..16, default 12), eta, damping, quad, interp, paths (1 000..200 000,
// default 50 000), kstar, s - no `t`: LAB12 has no progress and no playback bar. The done-condition is
// the stage live with the sigma slider enabled (`L12_LIVE`), then settled, so every case settles as
// LAB03's (`l3` above) and the default is the page without a query. The controls are
// `#lab12-<id>-range`; the n slider moves on rungs 6..16 (the rung index is n - 6) and the paths slider
// on `L12_PATHS_LADDER` (the rung index). LAB12 has no seed control, so there is no seed case: a link's
// seed is measured by `l12-reopen-default`. The reference for the sigma drag is `l8-drag-sigma-default`.
const PAGE12 = '/labs/carr-madan-and-fft-pricing';
const L12_DEFAULT = '';
const L12_LIVE = 'body:has([data-stage-live]):has(#lab12-sigma-range:not([disabled]))';
const L12_PATHS_LADDER = [1000, 2000, 5000, 10000, 20000, 50000, 100000, 200000];
const L12_N_MIN = 6;
const l12 = (c) => ({ page: PAGE12, settle: true, live: L12_LIVE, ...c });
// The timing readouts have been measured: none still shows "—" with the before-measurement reason
// (Lab12Text.TimingBrowserReason); a timing left unmeasured shows the settle reason instead.
const L12_TIMINGS_SHOWN = () => {
    const readouts = [...document.querySelectorAll('[data-readout^="timing-"]')];
    return readouts.length > 0
        && readouts.every((r) => !(r.querySelector('[role="tooltip"]')?.textContent ?? '').includes('Measured in your browser.'));
};
const l12paths = (p) => { const i = L12_PATHS_LADDER.indexOf(p); if (i < 0) throw new Error(`paths ${p} is not on LAB12's ladder`); return i; };
// The N* probes (R1): paths from the top of the ladder, downwards on a fail to the 50 000 floor.
const L12_NSTAR = [50000, 100000, 200000];
// The grid probes: n 16 first, then 14, then 15 or 13 (at most three); the sigma drag reported at each.
const L12_GRID_PROBES = [13, 14, 15, 16];
// The corner probe (tech-lead): at (paths = WorkWarningLevel, n = GridWarningExponent). The values come
// from the environment once N* is measured; the defaults are Q-039's starting levels.
const L12_CORNER_PATHS = Number(process.env.L12_CORNER_PATHS ?? 200000);
const L12_CORNER_N = Number(process.env.L12_CORNER_N ?? 16);
const L12_CASES = [
    // Model drags at the defaults, n 12 (p95 <= 33 ms; a miss is DEC-68's residual, DEC-180).
    l12({ id: 'l12-drag-sigma-n12', name: 'LAB12 drag sigma, defaults (n 12)', kind: 'drag', query: L12_DEFAULT, target: '#lab12-sigma-range', release: true }),
    l12({ id: 'l12-drag-damping-default', name: 'LAB12 drag damping, defaults', kind: 'drag', query: L12_DEFAULT, target: '#lab12-damping-range', release: true }),
    l12({ id: 'l12-drag-kstar-default', name: 'LAB12 drag K*, defaults', kind: 'drag', query: L12_DEFAULT, target: '#lab12-kstar-range', release: true }),
    // At n 16 (reported: a drag above GridWarningExponent rebuilds the strip each frame).
    l12({ id: 'l12-drag-sigma-n16', name: 'LAB12 drag sigma, n 16', kind: 'drag', query: 'n=16', target: '#lab12-sigma-range', release: true }),
    l12({ id: 'l12-drag-damping-n16', name: 'LAB12 drag damping, n 16', kind: 'drag', query: 'n=16', target: '#lab12-damping-range', release: true }),
    // The sigma drag at the passing paths N* (reported; set L12_PATHS_MAX, default 200 000), n 12.
    l12({ id: 'l12-drag-sigma-paths-max', name: 'LAB12 drag sigma, paths at N* (n 12)', kind: 'drag', query: `paths=${Number(process.env.L12_PATHS_MAX ?? 200000)}`, target: '#lab12-sigma-range', release: true }),
    // n 12 -> 16, the last input to the final draw (reported against 500 ms).
    l12({ id: 'l12-grid-change', name: 'LAB12 flick n 12 -> 16', kind: 'flick', query: L12_DEFAULT, target: '#lab12-n-range', from: 12 - L12_N_MIN, to: 16 - L12_N_MIN }),
    // Load at n 16 and settle until the timing readouts show their measurement: the measurement frames
    // follow the final draw and draw nothing, so the longest of them (ENG-62) is the longest task
    // after the final draw (`until`), not the hydration task after live.
    l12({ id: 'l12-timings-n16', name: 'LAB12 load and settle with the timings, n 16', kind: 'load', query: 'n=16', until: L12_TIMINGS_SHOWN }),
    // A same-page navigation from the defaults to the defaults with another seed (<= 1 100 ms).
    l12({ id: 'l12-reopen-default', name: 'LAB12 Reopen from the default to the default, another seed', kind: 'reopen', query: L12_DEFAULT, to: 's=7' }),
    // N* paths (R1): at n 12, a paths flick 1 000 -> P and a sigma release at P, each <= 500 ms to the final draw.
    ...L12_NSTAR.flatMap((p) => [
        l12({ nstar: true, id: `l12-ns-paths-${p}`, name: `LAB12 N* flick paths 1 000 -> ${p}`, kind: 'flick', query: 'paths=1000', target: '#lab12-paths-range', from: 0, to: l12paths(p) }),
        l12({ nstar: true, id: `l12-ns-sigma-${p}`, name: `LAB12 N* sigma release, paths ${p}`, kind: 'drag', query: `paths=${p}`, target: '#lab12-sigma-range', release: true, valueKey: 'releaseToFinal' }),
    ]),
    // N* grid (R1): at the default paths, an n flick 12 -> n (<= 500 ms), and the sigma drag at that n (reported).
    ...L12_GRID_PROBES.flatMap((n) => [
        l12({ nstar: true, id: `l12-ns-n-${n}`, name: `LAB12 N* flick n 12 -> ${n}`, kind: 'flick', query: L12_DEFAULT, target: '#lab12-n-range', from: 12 - L12_N_MIN, to: n - L12_N_MIN }),
        l12({ id: `l12-ns-ndrag-sigma-${n}`, name: `LAB12 drag sigma, n ${n}`, kind: 'drag', query: `n=${n}`, target: '#lab12-sigma-range', release: true }),
    ]),
    // Corner (tech-lead): at (L12_CORNER_PATHS, L12_CORNER_N), a paths flick 1 000 -> paths and a sigma release, each <= 500 ms.
    l12({ nstar: true, id: 'l12-ns-corner-paths', name: `LAB12 N* corner: flick paths 1 000 -> ${L12_CORNER_PATHS}, n ${L12_CORNER_N}`, kind: 'flick', query: `n=${L12_CORNER_N}&paths=1000`, target: '#lab12-paths-range', from: 0, to: l12paths(L12_CORNER_PATHS) }),
    l12({ nstar: true, id: 'l12-ns-corner-sigma', name: `LAB12 N* corner: sigma release, paths ${L12_CORNER_PATHS}, n ${L12_CORNER_N}`, kind: 'drag', query: `n=${L12_CORNER_N}&paths=${L12_CORNER_PATHS}`, target: '#lab12-sigma-range', release: true, valueKey: 'releaseToFinal' }),
    // Memory (x1, --throttles 1, one repeat; ENG-65, heap < 256 MB): n 16, paths 200 000.
    l12({ id: 'l12-memory-max', name: 'LAB12 memory, n 16, paths 200 000', kind: 'memory', query: 'n=16&paths=200000' }),
];
CASES.push(...L12_CASES);

// LAB13 (/labs/joint-distributions-covariance-and-correlation, spec Q-064, manual check 3). Its link
// keys (Lab13.Definition): family, rho, sx, sy, n (points, 2..5 000, default 500), x0, z, ellipse, s,
// t (progress, in points). A query without t opens at progress 0, so every case but the playback one
// sets t = n through `l13done`. Every LAB13 case settles as LAB03's (`l3` above). The n slider is the
// panel's ladder (`L13_N_LADDER`); its value is the rung index. The z switch is the checkbox `#lab13-z`.
// The references are `l9-drag-beta-default` and `l8-drag-sigma-default`.
const PAGE13 = '/labs/joint-distributions-covariance-and-correlation';
const l13done = (n) => `n=${n}&t=${n}`;
const L13_DEFAULT = l13done(500);
const L13_N_LADDER = [2, 5, 10, 20, 50, 100, 200, 500, 1000, 2000, 5000];
const L13_LIVE = 'body:has([data-stage-live]):has(#lab13-rho-range:not([disabled]))';
const l13 = (c) => ({ page: PAGE13, settle: true, live: L13_LIVE, ...c });
// The N* probes (R1): the n rungs below the 5 000 maximum, bisected downwards on a fail.
const L13_NSTAR = [2000, 1000, 500];
const L13_CASES = [
    // Model drags over a complete run draw nothing new from the engine: every frame re-transforms
    // the stored points (p95 <= 33 ms; a miss is DEC-68's residual, DEC-180).
    l13({ id: 'l13-drag-rho-default', name: 'LAB13 drag rho, n = 500', kind: 'drag', query: L13_DEFAULT, target: '#lab13-rho-range', release: true }),
    l13({ id: 'l13-drag-sx-default', name: 'LAB13 drag sigma_x, n = 500', kind: 'drag', query: L13_DEFAULT, target: '#lab13-sx-range', release: true }),
    // The rho drag at the largest n (reported; if its p95 exceeds about 2x the default's, the profile
    // splits fold from packing and a lower ENG-64 MaxPoints is a finding for tech-lead).
    l13({ id: 'l13-drag-rho-max', name: 'LAB13 drag rho, n = 5 000', kind: 'drag', query: l13done(5000), target: '#lab13-rho-range', release: true }),
    // n 2 -> 5 000 at t = n: the last input to the final draw (<= 500 ms, ENG-61; R1).
    l13({ id: 'l13-flick-n-max', name: 'LAB13 flick n 2 -> 5 000', kind: 'flick', query: l13done(2), target: '#lab13-n-range', from: 0, to: L13_N_LADDER.indexOf(5000) }),
    // The seed change at the largest n, every frame of the hold until the final draw (<= 500 ms).
    l13({ id: 'l13-seed-max', name: 'LAB13 seed change, n = 5 000', kind: 'hold', query: l13done(5000), clicks: () => Array(3).fill(L2_SEED) }),
    // Playback 64x from Restart at t = 0 (reported).
    l13({ id: 'l13-playback-64x-default', name: 'LAB13 playback 64x, n = 500, from t = 0', kind: 'playback', query: 'n=500&t=0', restart: true, items: 500, scrubber: '#lab13-scrubber' }),
    // The independent-pair switch at the largest n: the morph of the same points (reported).
    l13({ id: 'l13-toggle-z-max', name: 'LAB13 toggle z, n = 5 000', kind: 'hold', query: l13done(5000), clicks: () => ['#lab13-z', '#lab13-z', '#lab13-z'] }),
    // Step at the largest n (reported against 100 ms, ENG-62).
    l13({ id: 'l13-step-max', name: 'LAB13 Step, n = 5 000 (click to draw)', kind: 'clicks', query: 'n=5000&t=2500', clicks: () => Array(25).fill('button[data-playback="step"]'), warmup: 3 }),
    // A same-page navigation from a live default page to the default with another seed.
    l13({ id: 'l13-reopen-default', name: 'LAB13 Reopen from the default to the default, another seed', kind: 'reopen', query: L13_DEFAULT, to: `${L13_DEFAULT}&s=7` }),
    // N* (R1): per probe at t = n, the last input to the final draw, pass at <= 500 ms, the worst
    // deciding - an n flick 2 -> n and a seed change.
    ...L13_NSTAR.flatMap((n) => [
        l13({ nstar: true, id: `l13-ns-n-${n}`, name: `LAB13 N* flick n 2 -> ${n}`, kind: 'flick', query: l13done(2), target: '#lab13-n-range', from: 0, to: L13_N_LADDER.indexOf(n) }),
        l13({ nstar: true, id: `l13-ns-seed-${n}`, name: `LAB13 N* seed change, n = ${n}`, kind: 'hold', query: l13done(n), clicks: () => Array(3).fill(L2_SEED), items: n, valueKey: 'toFinal' }),
    ]),
    // Memory (run at x1, --throttles 1, one repeat; ENG-65, heap < 256 MB): the largest run.
    l13({ id: 'l13-memory-max', name: 'LAB13 memory, n = 5 000', kind: 'memory', query: l13done(5000) }),
];
CASES.push(...L13_CASES);

// LAB14 (/labs/linear-regression-and-least-squares, spec Q-066, Acceptance). Its link keys
// (Lab14.Definition): b0, b1, noise, h, n (points, 3..1 000, default 50), c0, c1, extra, xo, yo,
// squares, reverse, s, t (progress, in points). A query without t opens at progress 0, so every case
// sets t = n through `l14done`. Every LAB14 case settles as LAB03's (`l3` above). The n slider is the
// panel's ladder (`L14_N_LADDER`, Lab14Controls.PointsLadder); its value is the rung index. The
// canvas drags (`kind: 'canvasDrag'`) press at a data point of the stage canvas's data-plot-box:
// the right trial handle at (2, c0 + 2 c1) on the scatter, moved vertically, and the trial point
// (c0, c1) on the SSE map, moved in 2D, both at the default trial line (`L14_TRIAL`, c0 = c1 = 0).
const PAGE14 = '/labs/linear-regression-and-least-squares';
const l14done = (n) => `n=${n}&t=${n}`;
const L14_DEFAULT = l14done(50);
const L14_MAX = l14done(1000);
const L14_N_LADDER = [3, 5, 10, 20, 30, 50, 100, 200, 500, 1000];
const L14_LIVE = 'body:has([data-stage-live]):has(#lab14-b1-range:not([disabled]))';
const L14_TRIAL = { c0: 0, c1: 0 };
const L14_HANDLE = { box: 'scatter', at: [2, L14_TRIAL.c0 + 2 * L14_TRIAL.c1], path: 'vertical' };
const L14_MAP_POINT = { box: 'map', at: [L14_TRIAL.c0, L14_TRIAL.c1], path: 'eight' };
const l14 = (c) => ({ page: PAGE14, settle: true, live: L14_LIVE, ...c });
// The N* probes (R1): the n rungs below the 1 000 maximum, bisected downwards on a fail.
const L14_NSTAR = [500, 200, 100];
const L14_CASES = [
    // A trial-line, extra-point or map drag never refills the run (rule 2): every frame re-packs the
    // shown fit (p95 <= 33 ms; a miss is DEC-68/DEC-180's residual).
    l14({ id: 'l14-drag-c1-default', name: 'LAB14 drag c1 (slider), n = 50', kind: 'drag', query: L14_DEFAULT, target: '#lab14-c1-range', release: true }),
    // The right trial handle on the scatter; the default case also records StageDrag calls per frame.
    l14({ id: 'l14-drag-handle-default', name: 'LAB14 drag the right trial handle, n = 50', kind: 'canvasDrag', query: L14_DEFAULT, press: L14_HANDLE, release: true, countDrags: true }),
    l14({ id: 'l14-drag-handle-max', name: 'LAB14 drag the right trial handle, n = 1 000', kind: 'canvasDrag', query: L14_MAX, press: L14_HANDLE, release: true }),
    // The trial point on the SSE map.
    l14({ id: 'l14-drag-map-default', name: 'LAB14 drag the SSE map point, n = 50', kind: 'canvasDrag', query: L14_DEFAULT, press: L14_MAP_POINT, release: true }),
    l14({ id: 'l14-drag-map-max', name: 'LAB14 drag the SSE map point, n = 1 000', kind: 'canvasDrag', query: L14_MAX, press: L14_MAP_POINT, release: true }),
    // The extra point's y_o at the largest n (Q-065 R1): a model drag that refits the run's points.
    l14({ id: 'l14-drag-yo-max', name: 'LAB14 drag y_o (slider), extra on, n = 1 000', kind: 'drag', query: `extra=on&${L14_MAX}`, target: '#lab14-yo-range', release: true }),
    // n 3 -> 1 000 at t = n: the last input to the final draw (<= 500 ms, ENG-61; R1).
    l14({ id: 'l14-flick-n-max', name: 'LAB14 flick n 3 -> 1 000', kind: 'flick', query: l14done(3), target: '#lab14-n-range', from: 0, to: L14_N_LADDER.indexOf(1000) }),
    // The seed change at the largest n, every frame of the hold until the final draw (<= 500 ms).
    l14({ id: 'l14-seed-max', name: 'LAB14 seed change, n = 1 000', kind: 'hold', query: L14_MAX, clicks: () => Array(3).fill(L2_SEED) }),
    // N* (R1): per probe at t = n, the last input to the final draw, pass at <= 500 ms, the worst
    // deciding - an n flick 3 -> n and a seed change.
    ...L14_NSTAR.flatMap((n) => [
        l14({ nstar: true, id: `l14-ns-n-${n}`, name: `LAB14 N* flick n 3 -> ${n}`, kind: 'flick', query: l14done(3), target: '#lab14-n-range', from: 0, to: L14_N_LADDER.indexOf(n) }),
        l14({ nstar: true, id: `l14-ns-seed-${n}`, name: `LAB14 N* seed change, n = ${n}`, kind: 'hold', query: l14done(n), clicks: () => Array(3).fill(L2_SEED), items: n, valueKey: 'toFinal' }),
    ]),
];
CASES.push(...L14_CASES);

// LAB15 (/labs/heston-and-stochastic-volatility, spec Q-069, Review-round measurement; TL-10). Its
// link keys (Lab15.Definition): tab, s0, rate, v0, theta, kappa, xi, rho, maturity, kstar, paths,
// steps, s - no `t`: LAB15 has no progress and no playback bar. The done-condition is the stage live
// with the s0 slider enabled (`L15_LIVE`), then settled, as LAB12's (`l12` above); the default is the
// page without a query. The controls are `#lab15-<id>-range`. The page ships no hook, so no work item
// is timed alone: a model drag frame fills the 40 maturity items up to
// SmileCharacteristicFunctionsPerFrame (rule 1) and never the surface; the release fills the rest
// and the surface. The s0 drag fills nothing on Smile and is the frame's other work. The xi drags
// stay near their state (`span`), so the parameters stay at the defaults or at the corner; xi's step
// (0.01 over 0.01..1.5) gives every move of the span a new value, where rho's 0.05 gives too few
// input events for the warm-up and the measured moves.
const PAGE15 = '/labs/heston-and-stochastic-volatility';
const L15_DEFAULT = '';
const L15_LIVE = 'body:has([data-stage-live]):has(#lab15-s0-range:not([disabled]))';
// The worst capped corner (spec Q-069, TL-10): v0 = theta 0.0025, kappa 0.1, xi 1.5, rho -0.95.
const l15corner = (maturity) => `v0=0.0025&theta=0.0025&kappa=0.1&xi=1.5&rho=-0.95&maturity=${maturity}`;
// xi 0.01..1.5: 10 %..30 % of the slider is about 0.16..0.46 (the default 0.3 inside), 80 %..100 % about 1.2..1.5.
const L15_SPAN_DEFAULT = [0.1, 0.3];
const L15_SPAN_CORNER = [0.8, 1.0];
const l15 = (c) => ({ page: PAGE15, settle: true, live: L15_LIVE, release: true, frameWork: true, ...c });
const L15_CASES = [
    // The frame's other work: an s0 drag fills nothing on Smile.
    l15({ id: 'l15-drag-s0-default', name: 'LAB15 drag s0, defaults (no fill)', kind: 'drag', query: L15_DEFAULT, target: '#lab15-s0-range' }),
    // A model drag at the defaults: each frame fills the 40 maturity items (7 973 phi); the release fills the surface.
    l15({ id: 'l15-drag-xi-default', name: 'LAB15 drag xi, defaults', kind: 'drag', query: L15_DEFAULT, target: '#lab15-xi-range', span: L15_SPAN_DEFAULT }),
    // At the corner, T 3 and T 0.1: each frame fills the maturity items up to the ceiling (the smile
    // and term structure held); the release fills the rest, then the surface.
    l15({ id: 'l15-drag-xi-corner-t3', name: 'LAB15 drag xi, corner, T 3', kind: 'drag', query: l15corner(3), target: '#lab15-xi-range', span: L15_SPAN_CORNER }),
    l15({ id: 'l15-drag-xi-corner-t01', name: 'LAB15 drag xi, corner, T 0.1', kind: 'drag', query: l15corner(0.1), target: '#lab15-xi-range', span: L15_SPAN_CORNER }),
];
CASES.push(...L15_CASES);

// LAB15 Paths tab (spec Q-070, rule 7; Q-029's method at x6): the `l15p-` cases. Link keys as above
// plus `tab=paths`; on Paths the progress `t` counts paths, so a settled run opens at t = paths.
// A seed change at the default 100 paths, a seed change, a model release at the end (xi) and a model
// drag at 20 000 paths, at steps per year 252 and 504 and maturity 1 and 3 (252..1 512 steps), decide
// the three caps and `SmileItemWeight` (ENG-61/62); the seed change, cold click included, decides
// `PathsWorkWarningLevel` (no paths flick: on Paths `t` counts paths and a flick fills none). Memory
// is measured once, at the maximum sizes (20 000 paths x 1 512 steps, ENG-65; run at x1,
// --throttles 1, one repeat).
const l15pdone = (paths, steps, maturity) => `tab=paths&paths=${paths}&steps=${steps}&maturity=${maturity}&t=${paths}`;
const L15P_CORNERS = [[252, 1], [252, 3], [504, 1], [504, 3]];
const L15P_CASES = L15P_CORNERS.flatMap(([steps, maturity]) => {
    const tag = `s${steps}-t${maturity}`;
    const where = `steps ${steps}, T ${maturity}`;
    return [
        l15({ id: `l15p-seed-default-${tag}`, name: `LAB15 Paths seed change, 100 paths, ${where}`, kind: 'hold', query: l15pdone(100, steps, maturity), clicks: () => Array(3).fill(L2_SEED), valueKey: 'toFinal' }),
        l15({ id: `l15p-seed-${tag}`, name: `LAB15 Paths seed change, 20 000 paths, ${where}`, kind: 'hold', query: l15pdone(20000, steps, maturity), clicks: () => Array(3).fill(L2_SEED), valueKey: 'toFinal' }),
        l15({ id: `l15p-release-xi-${tag}`, name: `LAB15 Paths xi release, 20 000 paths, ${where}`, kind: 'drag', query: l15pdone(20000, steps, maturity), target: '#lab15-xi-range', span: L15_SPAN_DEFAULT, valueKey: 'releaseToFinal' }),
        l15({ id: `l15p-drag-xi-${tag}`, name: `LAB15 Paths drag xi, 20 000 paths, ${where}`, kind: 'drag', query: l15pdone(20000, steps, maturity), target: '#lab15-xi-range', span: L15_SPAN_DEFAULT }),
    ];
});
// The defaults' Paths drag (spec Q-071, rule 17): 100 paths, 252 steps, T 1; frame p95 at most 33 ms.
L15P_CASES.push(
    l15({ id: 'l15p-drag-xi-default', name: 'LAB15 Paths drag xi, defaults (100 paths, 252 steps)', kind: 'drag', query: l15pdone(100, 252, 1), target: '#lab15-xi-range', span: L15_SPAN_DEFAULT }),
    l15({ id: 'l15p-drag-s0-default', name: 'LAB15 Paths drag s0, defaults (100 paths, 252 steps)', kind: 'drag', query: l15pdone(100, 252, 1), target: '#lab15-s0-range' }),
);
L15P_CASES.push(l15({ id: 'l15p-memory-max', name: 'LAB15 Paths memory, 20 000 paths x 1 512 steps (the worst corner)', kind: 'memory', query: l15pdone(20000, 504, 3) }));
CASES.push(...L15P_CASES);

const PRESETS = ['coin-flips', 'rare-events', 'bell-curve', 'flat', 'waiting-times', 'coin-flips'].map((p) => `button[data-preset="${p}"]`);
// Try this from a different distribution each time: the experiment, then a distribution click.
const TRY = (id) => [`button[data-try-this="${id}"]`, '[data-lab-choice="dist"] [data-choice="4"]', `button[data-try-this="${id}"]`, '[data-lab-choice="dist"] [data-choice="3"]', `button[data-try-this="${id}"]`];
// Reset, then a set-up click that leaves the defaults again.
const RESET = (away) => ['button[data-reset]', away, 'button[data-reset]', away, 'button[data-reset]'];

if (flag('--list')) {
    for (const c of CASES) console.log(`${c.id.padEnd(20)} ${c.name}`);
    process.exit(0);
}

const base = argv[0]?.startsWith('http') ? argv[0].replace(/\/$/, '') : null;
if (!base) {
    console.error('usage: node measure.mjs <baseUrl> [--throttles 1,4,6] [--cases <regex>] [--samples] [--longest] [--build "<text>"] [--json <file>] [--headed] [--l3-ns <n>x<R>,...]');
    process.exit(2);
}

const throttles = option('--throttles', '1,4,6').split(',').map(Number);
const caseFilter = option('--cases', null);
const samples = flag('--samples');
const longestDetail = flag('--longest');
const headless = !flag('--headed');
const buildLabel = option('--build', 'unspecified (pass --build)');
const jsonFile = option('--json', null);
const cases = CASES.filter((c) => !caseFilter || new RegExp(caseFilter).test(c.id));

// ---------------------------------------------------------------------------------------------
// The browser.

const TRACE_CATEGORIES = [
    'toplevel',
    'devtools.timeline',
    'disabled-by-default-devtools.timeline',
    'disabled-by-default-devtools.timeline.frame',
    'v8',
    'v8.execute',
    'blink.user_timing',
    'disabled-by-default-v8.gc',
    ...(samples ? ['disabled-by-default-v8.cpu_profiler'] : []),
];

async function launch() {
    return chromium.launch({
        channel: 'chrome',
        headless,
        args: ['--disable-renderer-backgrounding', '--disable-background-timer-throttling', '--disable-backgrounding-occluded-windows', '--ignore-gpu-blocklist', '--enable-gpu-rasterization'],
    });
}

// Every context a case opened and has not closed yet: run() closes them when the case throws.
const openContexts = new Set();

async function newPage(browser, throttle, c) {
    // No bypassCSP: the page runs under its own enforced CSP; nothing below evaluates strings.
    const context = await browser.newContext({ viewport: { width: 1280, height: 900 } });
    openContexts.add(context);
    context.on('close', () => openContexts.delete(context));
    const page = await context.newPage();
    // A settling case (LAB02) records when the page last ran an animation frame callback, so the
    // script can wait until the stage stops asking for frames. It wraps requestAnimationFrame
    // from an init script; the page itself ships no hook. LAB01's cases run without it.
    if (c?.settle) {
        // It also marks (performance.mark 'perf-draw', which the trace carries) the end of every
        // animation frame callback that drew on a canvas (a clearRect: lab-stage/core.js clears before
        // it paints), so the script can tell the final draw from the hold frames that draw
        // nothing (spec Q-011, task 20).
        await page.addInitScript(() => {
            const raf = window.requestAnimationFrame.bind(window);
            const clear = CanvasRenderingContext2D.prototype.clearRect;
            let drawn = false;
            CanvasRenderingContext2D.prototype.clearRect = function (...args) { drawn = true; return clear.apply(this, args); };
            window.__perfLastRaf = 0;
            window.requestAnimationFrame = (cb) => raf((t) => {
                window.__perfLastRaf = performance.now();
                drawn = false;
                try { cb(t); } finally { if (drawn) performance.mark('perf-draw'); }
            });
        });
    }
    const cdp = await context.newCDPSession(page);
    await cdp.send('Emulation.setCPUThrottlingRate', { rate: throttle });
    const errors = [];
    page.on('console', (m) => { if (m.type() === 'error') errors.push(m.text()); });
    page.on('pageerror', (e) => errors.push(e.message));
    return { context, page, errors };
}

// The stage is live once the playback bar's Play button is enabled (LabPlaybackBar: Live).
const LIVE = 'button[data-playback="play"]:not([disabled])';

async function openLive(page, c, throttle, url = `${base}${c.page ?? PAGE}?${c.query}`) {
    await page.goto(url);
    await page.waitForSelector(c.live ?? LIVE, { timeout: 120000 * throttle });
    if (c.settle) await waitSettled(page, throttle); // above one frame's cap the fill takes many frames
    await page.waitForTimeout(1500 * throttle); // the first frames, JIT and tiering settle
}

// Until the page has run no animation frame callback for 500 ms x throttle (settling cases only).
async function waitSettled(page, throttle, timeoutMs = 900000) {
    await page.waitForTimeout(300 * throttle);
    const quiet = 500 * throttle;
    const start = Date.now();
    while (Date.now() - start < timeoutMs) {
        const idle = await page.evaluate(() => performance.now() - (window.__perfLastRaf ?? 0));
        if (idle > quiet) return;
        await page.waitForTimeout(100 * throttle);
    }
    throw new Error('the stage did not settle');
}

// The work of each animation frame in `frames` (main-thread self time from one frame's start to
// the next one's), the last frame's up to `end`.
function frameWork(segments, frames, end) {
    return frames.map((f, i) => sum(breakdown(segments, f.ts, frames[i + 1]?.ts ?? end)));
}

async function traced(browser, page, action) {
    await browser.startTracing(page, { categories: TRACE_CATEGORIES });
    await action();
    const buffer = await browser.stopTracing();
    return buffer.length < TRACE_STRING_MAX ? JSON.parse(buffer.toString('utf8')) : parseLargeTrace(buffer);
}

// V8 cannot hold a string over 0x1fffffe8 characters, so a larger trace (a long drag at x6, a
// hold with the sampler on) cannot go through one JSON.parse. Its events are read one by one
// from the buffer instead: the same events, so the numbers do not change.
const TRACE_STRING_MAX = 0x10000000;

function parseLargeTrace(buffer) {
    const key = buffer.indexOf('"traceEvents"');
    if (key < 0) throw new Error('the trace has no traceEvents');
    const events = [];
    let depth = 0;
    let inString = false;
    let escaped = false;
    let start = -1;
    for (let i = buffer.indexOf(0x5b, key) + 1; i < buffer.length; i++) {
        const b = buffer[i];
        if (inString) {
            if (escaped) escaped = false;
            else if (b === 0x5c) escaped = true; // backslash
            else if (b === 0x22) inString = false;
            continue;
        }
        if (b === 0x22) inString = true;
        else if (b === 0x7b || b === 0x5b) { if (depth++ === 0) start = i; } // { [
        else if (b === 0x7d || b === 0x5d) { // } ]
            if (depth === 0) break; // the end of traceEvents
            if (--depth === 0) events.push(JSON.parse(buffer.toString('utf8', start, i + 1)));
        }
    }
    return { traceEvents: events };
}

// ---------------------------------------------------------------------------------------------
// Trace reading: the renderer main thread as non-overlapping self-time segments by category.

const CATEGORY_ORDER = ['input', 'blazor-js', 'dotnet', 'dotnet-gc', 'stage-js', 'frame-callback', 'script-other', 'render', 'gc', 'other'];
const CATEGORY_LABEL = {
    'input': 'input dispatch',
    'blazor-js': 'Blazor JS (events, render batches)',
    'dotnet': '.NET (Blazor render, engine, chart model, Pack)',
    'dotnet-gc': '.NET GC (sgen)',
    'stage-js': 'interop and draw (lab-stage.js, lab-stage/core.js, lab-stage/kinds/*.js)',
    'frame-callback': 'animation frame (Frame, draw)',
    'script-other': 'other script (timers, tasks)',
    'render': 'style, layout, paint, composite',
    'gc': 'V8 GC',
    'other': 'other (task overhead)',
};

const RENDER_EVENTS = new Set(['UpdateLayoutTree', 'RecalculateStyles', 'Layout', 'PrePaint', 'Paint', 'PaintImage', 'Layerize', 'UpdateLayer', 'UpdateLayerTree', 'CompositeLayers', 'Commit', 'HitTest', 'ScrollLayer', 'IntersectionObserverController::computeIntersections', 'ParseHTML', 'ParseAuthorStyleSheet', 'Decode Image', 'Rasterize']);
const SCRIPT_EVENTS = new Set(['FunctionCall', 'TimerFire', 'EvaluateScript', 'v8.compile', 'v8.compileModule', 'RunMicrotasks', 'v8.run', 'v8.callFunction', 'FireIdleCallback', 'V8.Execute', 'v8.evaluateModule', 'XHRReadyStateChange', 'XHRLoad']);
const GC_EVENT = /^(MinorGC|MajorGC|V8\.GC|BlinkGC|ThreadState::|CppGC|V8\.GCScavenger|V8\.GCIncrementalMarking|V8\.GCFinalizeMC|V8\.GCCompactor)/;

function categoryOf(e) {
    if (e.name === 'EventDispatch') return 'input';
    if (e.name === 'FireAnimationFrame') return 'frame-callback';
    if (GC_EVENT.test(e.name)) return 'gc';
    if (RENDER_EVENTS.has(e.name)) return 'render';
    if (SCRIPT_EVENTS.has(e.name)) return 'script-other';
    return null;
}

function isTopLevel(e) {
    return e.name === 'RunTask' || e.name === 'ThreadControllerImpl::RunTask' || (e.cat ?? '').split(',').includes('toplevel');
}

function readTrace(trace) {
    const events = Array.isArray(trace) ? trace : trace.traceEvents;
    // The renderer main thread with the most top-level work is the page's.
    const mains = events.filter((e) => e.ph === 'M' && e.name === 'thread_name' && e.args?.name === 'CrRendererMain').map((e) => `${e.pid}:${e.tid}`);
    const busy = new Map(mains.map((k) => [k, 0]));
    for (const e of events) {
        const k = `${e.pid}:${e.tid}`;
        if (e.ph === 'X' && busy.has(k) && isTopLevel(e)) busy.set(k, busy.get(k) + (e.dur ?? 0));
    }
    const main = [...busy.entries()].sort((a, b) => b[1] - a[1])[0]?.[0];
    if (!main) throw new Error('no renderer main thread in the trace');
    const [pid, tid] = main.split(':').map(Number);
    const own = events.filter((e) => e.pid === pid && e.tid === tid);

    // Complete events (B/E pairs folded into X), in microseconds.
    const spans = [];
    const open = [];
    for (const e of own) {
        if (e.ph === 'X' && e.dur > 0) spans.push({ name: e.name, cat: e.cat, ts: e.ts, end: e.ts + e.dur, args: e.args });
        else if (e.ph === 'B') open.push(e);
        else if (e.ph === 'E') {
            for (let i = open.length - 1; i >= 0; i--) {
                if (open[i].name === e.name) {
                    const b = open.splice(i, 1)[0];
                    if (e.ts > b.ts) spans.push({ name: b.name, cat: b.cat, ts: b.ts, end: e.ts, args: b.args });
                    break;
                }
            }
        }
    }
    spans.sort((a, b) => a.ts - b.ts || b.end - a.end);

    // Top-level tasks: the outermost RunTask spans.
    const tasks = [];
    for (const s of spans) {
        if (!isTopLevel(s)) continue;
        if (tasks.length && s.ts < tasks[tasks.length - 1].end) continue;
        tasks.push({ ts: s.ts, end: s.end });
    }

    // Self-time segments: each span's time outside its children, labelled by its own category or
    // its nearest labelled ancestor's; only time inside a top-level task counts.
    const segments = [];
    const stack = [];
    const emit = (from, to, node) => { if (to > from && node.inTask) segments.push({ ts: from, end: to, cat: node.cat ?? 'other' }); };
    const close = (until) => {
        while (stack.length && stack[stack.length - 1].end <= until) {
            const n = stack.pop();
            emit(n.cursor, n.end, n);
            if (stack.length) stack[stack.length - 1].cursor = n.end;
        }
    };
    for (const s of spans) {
        close(s.ts);
        const parent = stack[stack.length - 1];
        const end = parent ? Math.min(s.end, parent.end) : s.end;
        if (end <= s.ts) continue;
        if (parent) { emit(parent.cursor, s.ts, parent); }
        const inTask = parent?.inTask || isTopLevel(s);
        // Script inside an input dispatch or an animation frame stays with it.
        const own = categoryOf(s);
        const cat = own === 'script-other' && parent?.cat ? parent.cat : own ?? parent?.cat ?? null;
        stack.push({ ts: s.ts, end, cursor: s.ts, inTask, cat });
    }
    close(Infinity);
    segments.sort((a, b) => a.ts - b.ts);

    if (samples) applySamples(own, events, pid, tid, segments);

    const dispatches = spans.filter((s) => s.name === 'EventDispatch').map((s) => ({ type: s.args?.data?.type, ts: s.ts, end: s.end }));
    const frames = spans.filter((s) => s.name === 'FireAnimationFrame').map((s) => ({ ts: s.ts, end: s.end }));
    // The init script's draw marks (settling cases), in trace time, from any thread of the page.
    const draws = [...new Set(events.filter((e) => e.name === 'perf-draw' && e.pid === pid).map((e) => e.ts))].sort((a, b) => a - b);
    const navMarks = events.filter((e) => e.name === 'perf-nav' && e.pid === pid).map((e) => e.ts).sort((a, b) => a - b);
    // canvasDrag's StageDrag marks (`countDrags`), as the draw marks.
    const stageDrags = [...new Set(events.filter((e) => e.name === 'perf-stage-drag' && e.pid === pid).map((e) => e.ts))].sort((a, b) => a - b);
    return { tasks, segments, dispatches, frames, draws, navMarks, stageDrags };
}

// With --samples: script self time is split by the source the V8 sampler saw on top of the stack.
function sampleCategory(frame) {
    const url = frame.url ?? '';
    const fn = frame.functionName ?? '';
    if (/\/js\/lab-stage[./]/.test(url)) return 'stage-js';
    if (/blazor\.(web|webassembly)[^/]*\.js/.test(url)) return 'blazor-js';
    if (url.startsWith('wasm://') || /\.wasm(\?|$)/.test(url) || fn.startsWith('$') || fn.startsWith('wasm-function')) {
        return /sgen|mono_gc|gc_mark|major_|minor_/i.test(fn) ? 'dotnet-gc' : 'dotnet';
    }
    if (/_framework\/dotnet[^/]*\.js/.test(url)) return 'dotnet';
    return null; // (program), (idle), (garbage collector), (root) or another script: left as traced
}

function applySamples(own, events, pid, tid, segments) {
    const nodes = new Map();
    const points = [];
    const clocks = new Map();
    for (const e of events) {
        if (e.pid !== pid || e.ph !== 'P') continue;
        if (e.name === 'Profile') clocks.set(e.id, e.args.data.startTime);
        if (e.name !== 'ProfileChunk') continue;
        const data = e.args.data;
        for (const n of data.cpuProfile?.nodes ?? []) nodes.set(`${e.id}:${n.id}`, n.callFrame);
        let t = clocks.get(e.id) ?? e.ts;
        const ids = data.cpuProfile?.samples ?? [];
        const deltas = data.timeDeltas ?? [];
        for (let i = 0; i < ids.length; i++) {
            t += deltas[i] ?? 0;
            points.push({ ts: t, node: `${e.id}:${ids[i]}` });
        }
        clocks.set(e.id, t);
    }
    if (!points.length) return;
    points.sort((a, b) => a.ts - b.ts);
    // Each sample stands for the time until the next one (capped at 2 ms).
    const moved = [];
    for (let i = 0; i < points.length; i++) {
        const p = points[i];
        const next = points[i + 1]?.ts ?? p.ts + 100;
        const cat = sampleCategory(nodes.get(p.node) ?? {});
        if (cat) moved.push({ ts: p.ts, end: Math.min(next, p.ts + 2000), cat });
    }
    // Relabel the script parts of the traced segments that a sample covers.
    const scripty = new Set(['input', 'frame-callback', 'script-other']);
    const out = [];
    let j = 0;
    for (const s of segments) {
        if (!scripty.has(s.cat)) { out.push(s); continue; }
        while (j < moved.length && moved[j].end <= s.ts) j++;
        let cursor = s.ts;
        for (let k = j; k < moved.length && moved[k].ts < s.end; k++) {
            const from = Math.max(cursor, moved[k].ts);
            const to = Math.min(s.end, moved[k].end);
            if (to <= from) continue;
            if (from > cursor) out.push({ ts: cursor, end: from, cat: s.cat });
            out.push({ ts: from, end: to, cat: moved[k].cat });
            cursor = to;
        }
        if (cursor < s.end) out.push({ ts: cursor, end: s.end, cat: s.cat });
    }
    segments.length = 0;
    segments.push(...out);
}

// Self time by category inside [from, to), in milliseconds.
function breakdown(segments, from, to) {
    const out = {};
    for (const s of segments) {
        if (s.end <= from) continue;
        if (s.ts >= to) break;
        const d = Math.min(s.end, to) - Math.max(s.ts, from);
        if (d > 0) out[s.cat] = (out[s.cat] ?? 0) + d / 1000;
    }
    return out;
}

const sum = (o) => Object.values(o).reduce((a, b) => a + b, 0);
const pct = (a, p) => { if (!a.length) return NaN; const s = [...a].sort((x, y) => x - y); return s[Math.min(s.length - 1, Math.ceil(s.length * p) - 1)]; };
const r1 = (x) => (Number.isFinite(x) ? Math.round(x * 10) / 10 : NaN);

function longestTask(tasks, from, to) {
    let max = 0;
    for (const t of tasks) if (t.ts >= from && t.ts < to) max = Math.max(max, (t.end - t.ts) / 1000);
    return max;
}

const median = (a) => { if (!a.length) return NaN; const s = [...a].sort((x, y) => x - y); const m = s.length >> 1; return s.length % 2 ? s[m] : (s[m - 1] + s[m]) / 2; };

// The click's own task: the top-level task that holds its dispatch.
function ownTask(tasks, hit) {
    return tasks.find((k) => k.ts <= hit.ts && k.end >= hit.end);
}

// A discrete change's window for its longest task (spec Q-016, task 7): from the start of the
// click's own task (fallback: its dispatch) to the start of the next click's own task (fallback:
// the next dispatch, then `end`), so the click's own task counts and the next click's never does.
function clickWindow(tasks, hits, i, end) {
    const own = ownTask(tasks, hits[i]);
    const next = hits[i + 1];
    const nextOwn = next ? ownTask(tasks, next) : undefined;
    const to = nextOwn && nextOwn !== own ? nextOwn.ts : next?.ts ?? end;
    return { from: own?.ts ?? hits[i].ts, to, own, start: own ? 'own task' : 'dispatch' };
}

// The end of the first animation frame that starts after `ts` (the draw that shows the change).
function drawAfter(frames, ts) {
    return frames.find((f) => f.ts >= ts)?.end;
}

// Mean breakdown over windows.
function meanBreakdown(list) {
    const out = {};
    for (const b of list) for (const [k, v] of Object.entries(b)) out[k] = (out[k] ?? 0) + v / list.length;
    return out;
}

// ---------------------------------------------------------------------------------------------
// The cases.

async function drag(browser, c, throttle) {
    const { context, page, errors } = await newPage(browser, throttle, c);
    await openLive(page, c, throttle);
    const target = page.locator(c.target);
    await target.scrollIntoViewIfNeeded();
    const box = await target.boundingBox();
    const y = box.y + box.height / 2;
    const [s0, s1] = c.span ?? [0.2, 0.8];
    const x0 = box.x + box.width * s0;
    const x1 = box.x + box.width * s1;
    const total = WARMUP_MOVES + MEASURED_MOVES;
    const trace = await traced(browser, page, async () => {
        await page.mouse.move(x0, y);
        await page.mouse.down();
        for (let i = 1; i <= total; i++) {
            const phase = (i % 120) / 60; // back and forth between 20 % and 80 % (or c.span), 120 moves a period
            const f = phase <= 1 ? phase : 2 - phase;
            await page.mouse.move(x0 + (x1 - x0) * f, y);
            await page.waitForTimeout(MOVE_GAP_MS);
        }
        await page.mouse.up();
        if (c.settle) await waitSettled(page, throttle);
        else await page.waitForTimeout(1000 * throttle);
    });
    await context.close();
    const t = readTrace(trace);
    const inputs = t.dispatches.filter((d) => d.type === 'input');
    const release = t.dispatches.find((d) => d.type === 'mouseup' && d.ts > (inputs[inputs.length - 1]?.ts ?? 0));
    return dragResult(c, t, inputs, release, errors);
}

// The numbers of a drag (`drag`, `canvasDrag`) from its trace: the work per update between one
// input event and the next after the warm-up, input to draw, and with `c.release` what follows the
// release.
function dragResult(c, t, inputs, release, errors) {
    const measured = inputs.slice(WARMUP_MOVES);
    const work = [];
    const latency = [];
    const parts = [];
    for (let i = 0; i < measured.length; i++) {
        const from = measured[i].ts;
        const to = measured[i + 1]?.ts ?? release?.ts ?? measured[i].end;
        const b = breakdown(t.segments, from, to);
        work.push(sum(b));
        parts.push(b);
        const drawn = drawAfter(t.frames, from);
        if (drawn) latency.push((drawn - from) / 1000);
    }
    const result = {
        updates: measured.length,
        p50: r1(pct(work, 0.5)), p95: r1(pct(work, 0.95)), max: r1(Math.max(...work)),
        latencyP95: r1(pct(latency, 0.95)), latencyMax: r1(Math.max(...latency)),
        breakdown: meanBreakdown(parts),
        errors,
    };
    if (c.frameWork && measured.length) {
        // The work of each animation frame of the measured moves (`frameWork` above), for a page
        // whose frame is longer than the moves' gap, where an update spans several frames (LAB15).
        const end = release?.ts ?? measured[measured.length - 1].end;
        const frames = t.frames.filter((f) => f.ts >= measured[0].ts && f.ts < end);
        const work = frameWork(t.segments, frames, end);
        Object.assign(result, { frames: work.length, frameP50: r1(pct(work, 0.5)), frameP95: r1(pct(work, 0.95)), frameMax: r1(Math.max(...work)) });
    }
    if (c.release && release) {
        // Settled: the end of the last animation frame within 3 s of the release; the stage
        // module stops asking for frames once the stage is settled.
        const after = t.frames.filter((f) => f.ts >= release.ts && (c.settle || f.ts <= release.ts + 3e6));
        const last = after[after.length - 1];
        result.releaseToSettled = last ? r1((last.end - release.ts) / 1000) : NaN;
        if (c.settle) {
            // The frames that fill after the release, the final draw left out: the per-frame cost
            // of the refill (a model drag) or of the held fill (n, seqs).
            const work = frameWork(t.segments, after, after[after.length - 1]?.end ?? release.end).slice(0, -1);
            result.releaseFrames = work.length;
            result.releaseFrameP50 = r1(pct(work, 0.5));
            result.releaseFrameP95 = r1(pct(work, 0.95));
            Object.assign(result, finalDraw(t, release, inputs));
            // The longest top-level task from the release to the final draw: the release's own fill
            // frame (LAB15: the surface item, spec Q-069).
            if (t.draws.length) result.releaseLongest = r1(longestTask(t.tasks, release.ts, t.draws[t.draws.length - 1]));
            if (longestDetail && t.draws.length) {
                // --longest: what the main thread did from the last input to the final draw.
                const from = inputs[inputs.length - 1]?.ts ?? release.ts;
                const to = t.draws[t.draws.length - 1];
                const window = t.tasks.filter((k) => k.end > from && k.ts < to);
                const b = breakdown(t.segments, from, to);
                console.log(`  ${c.id} x${throttle} last input to final draw ${r1((to - from) / 1000)} ms: release at +${r1((release.ts - from) / 1000)}, ${t.frames.filter((f) => f.ts >= from && f.ts <= to).length} frames, tasks ${window.map((k) => r1((k.end - k.ts) / 1000)).join(' ')}; ${Object.entries(b).map(([k, v]) => `${k} ${r1(v)}`).join(', ')}`);
            }
        }
    }
    // `valueKey` (LAB06's release case, spec Q-022) reports another of the drag's numbers as its value.
    result.value = c.valueKey ? result[c.valueKey] : c.latency ? result.latencyP95 : result.p95;
    return result;
}

// A drag on the stage canvas (spec Q-066, Acceptance): the pointer pressed at a data point of the
// canvas's data-plot-box - `c.press`: its box (`scatter` or `map`), the point `at` in that box's
// data units and the `path` - then WARMUP_MOVES + MEASURED_MOVES moves MOVE_GAP_MS apart and the
// release. The box is JSON in CSS px from the canvas's top-left corner, a data point (u, v) at
// (x + w (u - xMin) / (xMax - xMin), y + h (yMax - v) / (yMax - yMin)) (lab-stage/kinds/regression.js).
// The page is first scrolled so the point sits mid-viewport. `vertical` moves up and down by
// CANVAS_DRAG_SPAN of the box's height; `eight` traces a figure of eight, CANVAS_DRAG_SPAN of the
// box's width and height, both through the press point, 120 moves a period. A press that misses
// the handle (the canvas's cursor is not `grabbing` after it) fails the case. The numbers are
// `drag`'s, read between pointermove dispatches. With `c.countDrags` every LabStageBridge.StageDrag
// call leaves a `perf-stage-drag` mark (the bridge's export wrapped from outside, through the
// protocol), and the calls per animation frame over the measured moves are reported.
const CANVAS_DRAG_SPAN = 0.2;
async function canvasDrag(browser, c, throttle) {
    const { context, page, errors } = await newPage(browser, throttle, c);
    await openLive(page, c, throttle);
    const canvas = page.locator('canvas[data-plot-box]').first();
    await canvas.waitFor({ timeout: 10000 * throttle });
    const point = () => canvas.evaluate((el, [name, u, v]) => {
        const box = JSON.parse(el.dataset.plotBox)[name];
        if (!box) return null;
        const r = el.getBoundingClientRect();
        return {
            x: r.left + box.x + (box.w * (u - box.xMin)) / (box.xMax - box.xMin),
            y: r.top + box.y + (box.h * (box.yMax - v)) / (box.yMax - box.yMin),
            w: box.w,
            h: box.h,
        };
    }, [c.press.box, ...c.press.at]);
    let p = await point();
    if (!p) throw new Error(`data-plot-box has no ${c.press.box} box`);
    await page.evaluate((y) => window.scrollBy(0, y - window.innerHeight / 2), p.y);
    await page.waitForTimeout(200 * throttle);
    p = await point();
    const wrapped = c.countDrags && await page.evaluate(async () => {
        try {
            const exports = await globalThis.getDotnetRuntime(0).getAssemblyExports('Kmg.Lumini.Quant.Web.dll');
            const bridge = exports.Kmg.Lumini.Quant.Web.Labs.LabStageBridge;
            const call = bridge.StageDrag;
            bridge.StageDrag = (...args) => { performance.mark('perf-stage-drag'); return call(...args); };
            return bridge.StageDrag !== call;
        } catch {
            return false;
        }
    });
    const offset = (i) => {
        const a = (2 * Math.PI * (i % 120)) / 120;
        return c.press.path === 'eight'
            ? [p.w * CANVAS_DRAG_SPAN * Math.sin(a), p.h * CANVAS_DRAG_SPAN * Math.sin(2 * a)]
            : [0, -p.h * CANVAS_DRAG_SPAN * Math.sin(a)];
    };
    const total = WARMUP_MOVES + MEASURED_MOVES;
    let cursor = '';
    const trace = await traced(browser, page, async () => {
        await page.mouse.move(p.x, p.y);
        await page.mouse.down();
        cursor = await canvas.evaluate((el) => el.style.cursor);
        for (let i = 1; i <= total; i++) {
            const [dx, dy] = offset(i);
            await page.mouse.move(p.x + dx, p.y + dy);
            await page.waitForTimeout(MOVE_GAP_MS);
        }
        await page.mouse.up();
        if (c.settle) await waitSettled(page, throttle);
        else await page.waitForTimeout(1000 * throttle);
    });
    await context.close();
    const t = readTrace(trace);
    const down = t.dispatches.find((d) => d.type === 'pointerdown');
    const inputs = t.dispatches.filter((d) => d.type === 'pointermove' && d.ts > (down?.ts ?? 0));
    const release = t.dispatches.find((d) => d.type === 'pointerup' && d.ts > (inputs[inputs.length - 1]?.ts ?? 0));
    const result = dragResult(c, t, inputs, release, errors);
    if (cursor !== 'grabbing') result.error = `the press at (${r1(p.x)}, ${r1(p.y)}) missed the ${c.press.box} handle`;
    if (c.countDrags) {
        // StageDrag calls per animation frame, from the first measured move to the release. A frame
        // runs every rAF callback back to back, one FireAnimationFrame each: callbacks less than
        // 2 ms apart are one frame.
        const from = inputs[WARMUP_MOVES]?.ts ?? Infinity;
        const to = release?.ts ?? -Infinity;
        const frames = [];
        for (const f of t.frames.filter((f) => f.ts >= from && f.ts < to)) {
            const last = frames[frames.length - 1];
            if (last && f.ts - last.end < 2000) last.end = Math.max(last.end, f.end);
            else frames.push({ ts: f.ts, end: f.end });
        }
        const calls = t.stageDrags.filter((m) => m >= from && m < to);
        const perFrame = frames.map((f, i) => calls.filter((m) => m >= f.ts && m < (frames[i + 1]?.ts ?? to)).length);
        result.dragCalls = calls.length;
        result.dragFrames = frames.length;
        result.dragsPerFrame = frames.length ? Math.round((calls.length / frames.length) * 100) / 100 : NaN;
        result.dragsPerFrameMax = perFrame.length ? Math.max(...perFrame) : NaN;
        if (!wrapped || calls.length === 0) result.error = [result.error, 'no StageDrag call was counted (the bridge was not wrapped)'].filter(Boolean).join('; ');
    }
    return result;
}

// ENG-61 for a settling drag (spec Q-011, task 20): the last draw mark after the drag, measured
// from the release and from the last input event (the drag stopping; never later than the
// release, so the stricter of the two); zero when the drag's last draw came before it.
function finalDraw(t, release, inputs) {
    const last = t.draws[t.draws.length - 1];
    const lastInput = inputs[inputs.length - 1];
    if (last === undefined || !release) return {};
    return {
        releaseToFinal: r1(Math.max(0, last - release.ts) / 1000),
        inputToFinal: lastInput ? r1(Math.max(0, last - lastInput.ts) / 1000) : NaN,
        drawsAfterRelease: t.draws.filter((d) => d >= release.ts).length,
    };
}

// A flick on a slider (spec Q-011, task 20, N*): the pointer pressed on the thumb at `from`,
// moved to `to` in one move and released at once, so nothing fills before the drag stops (slider units: the rung index on a ladder).
// The x of each value is calibrated first on a throwaway page by pressing the slider and reading
// its value (the same viewport and query, so the same layout).
const sliderXs = new Map();
async function sliderX(browser, c, value) {
    const key = `${c.query}|${c.target}|${value}`;
    if (sliderXs.has(key)) return sliderXs.get(key);
    const { context, page } = await newPage(browser, 1, { ...c, settle: false });
    await page.goto(`${base}${c.page ?? PAGE}?${c.query}`);
    await page.waitForSelector(c.live ?? LIVE, { timeout: 120000 });
    const el = page.locator(c.target);
    await el.scrollIntoViewIfNeeded();
    const box = await el.boundingBox();
    // A press on the thumb grabs it where it is, so each press first parks the thumb at the end
    // away from x (a press on the track there), then presses x on the track.
    const at = async (x) => {
        const b = await el.boundingBox();
        const park = x < b.x + b.width / 2 ? b.x + b.width - 1 : b.x + 1;
        await page.mouse.move(park, b.y + b.height / 2);
        await page.mouse.down();
        await page.mouse.up();
        await page.mouse.move(x, b.y + b.height / 2);
        await page.mouse.down();
        await page.mouse.up();
        await page.waitForTimeout(60); // the island's render of the slider settles first
        return Number(await el.evaluate((e) => e.value));
    };
    // From the linear estimate, a pixel at a time onto the value, then the middle of its span.
    const min = Number(await el.evaluate((e) => e.min));
    const max = Number(await el.evaluate((e) => e.max));
    let x = Math.round(box.x + 8 + ((value - min) / (max - min)) * (box.width - 16));
    // `near` (LAB07's scrubber, spec Q-024: a pixel spans many values) accepts a value within it.
    const near = c.near ?? 0;
    let got = await at(x);
    for (let i = 0; i < 60 && Math.abs(got - value) > near; i++) { x += got > value ? -1 : 1; got = await at(x); }
    if (got === value) {
        let lo = x;
        let hi = x;
        while (lo > box.x && (await at(lo - 1)) === value) lo--;
        while (hi < box.x + box.width && (await at(hi + 1)) === value) hi++;
        x = (lo + hi) / 2;
        got = await at(x);
    }
    await context.close();
    if (Math.abs(got - value) > near) throw new Error(`slider calibration: x ${x} gives ${got}, not ${value}`);
    sliderXs.set(key, x);
    return x;
}

async function flick(browser, c, throttle) {
    const xs = await sliderX(browser, c, c.from);
    const xt = await sliderX(browser, c, c.to);
    const { context, page, errors } = await newPage(browser, throttle, c);
    await openLive(page, c, throttle);
    const target = page.locator(c.target);
    await target.scrollIntoViewIfNeeded();
    const box = await target.boundingBox();
    const y = box.y + box.height / 2;
    // LAB07's scrubber (spec Q-024): its width follows the progress label's, so a flick from the
    // end presses the thumb where it sits on this page, not at the calibrated x.
    const xFrom = c.fromEnd ? box.x + box.width - 8 : xs;
    const trace = await traced(browser, page, async () => {
        await page.mouse.move(xFrom, y);
        await page.mouse.down();
        await page.mouse.move(xt, y); // one move: every new item is filled after the drag stops
        await page.mouse.up();
        await waitSettled(page, throttle);
    });
    const reached = Number(await target.evaluate((e) => e.value));
    const text = await target.evaluate((e) => e.getAttribute('aria-valuetext'));
    await context.close();
    const t = readTrace(trace);
    const inputs = t.dispatches.filter((d) => d.type === 'input');
    const release = t.dispatches.find((d) => d.type === 'mouseup');
    const result = { updates: inputs.length, reached: text, errors };
    if (Math.abs(reached - c.to) > (c.near ?? 0)) result.error = `the flick reached ${reached}, not ${c.to}`;
    Object.assign(result, finalDraw(t, release, inputs));
    if (release) {
        // The frames from the release to the final draw: their work, the final frame's included.
        const last = t.draws[t.draws.length - 1] ?? release.ts;
        const frames = t.frames.filter((f) => f.ts >= release.ts && f.ts <= last);
        const work = frameWork(t.segments, frames, last);
        result.releaseFrames = frames.length;
        result.releaseFrameP50 = r1(pct(work, 0.5));
        result.releaseFrameP95 = r1(pct(work, 0.95));
        result.longest = r1(longestTask(t.tasks, inputs[0]?.ts ?? release.ts, last + 1));
        result.breakdown = breakdown(t.segments, release.ts, last);
    }
    // `valueKey` (LAB06's p release, spec Q-022 task 11) reports another of the flick's numbers as its value.
    result.value = c.valueKey ? result[c.valueKey] : result.inputToFinal;
    result.p50 = result.releaseFrameP50;
    result.p95 = result.releaseFrameP95;
    result.max = result.longest;
    return result;
}

// --longest: the longest task in [from, to) with its time by category.
function printLongest(label, t, from, to) {
    const inWindow = t.tasks.filter((k) => k.ts >= from && k.ts < to);
    if (!inWindow.length) return;
    const big = inWindow.reduce((a, b) => (b.end - b.ts > a.end - a.ts ? b : a), inWindow[0]);
    const b = breakdown(t.segments, big.ts, big.end);
    console.log(`  ${label}: longest ${r1((big.end - big.ts) / 1000)} ms at +${r1((big.ts - from) / 1000)} ms, ${t.frames.some((f) => f.ts >= big.ts && f.ts < big.end) ? 'animation frame' : 'other task'}; ${Object.entries(b).map(([k, v]) => `${k} ${r1(v)}`).join(', ')}`);
}

// A warm load of a LAB02 page (spec Q-011, task 20): the longest task until the stage's first
// draw (boot and hydrate; above the level the island computes nothing before live, DEC-54), then
// the frames to the last draw (the hold to the first complete frame), with the times from the
// navigation. With `c.until` (a page predicate; LAB12's timings, spec Q-043) the trace runs on
// until it holds and the page settles again, and the case reports the longest task after the
// final draw (`longestAfterFinal`, its `max`): the frames that draw nothing after it.
async function load(browser, c, throttle) {
    const { context, page, errors } = await newPage(browser, throttle, c);
    await openLive(page, c, throttle);
    await page.goto('about:blank');
    const trace = await traced(browser, page, async () => {
        await page.goto(`${base}${c.page ?? PAGE}?${c.query}`);
        await page.waitForSelector(c.live ?? LIVE, { timeout: 120000 * throttle });
        await waitSettled(page, throttle);
        if (c.until) {
            await page.waitForFunction(c.until, null, { timeout: 120000 * throttle });
            await waitSettled(page, throttle);
        }
    });
    const marks = await page.evaluate(() => performance.getEntriesByName('perf-draw').map((e) => e.startTime));
    await context.close();
    const t = readTrace(trace);
    const from = t.tasks[0]?.ts ?? 0;
    const first = t.draws[0];
    const last = t.draws[t.draws.length - 1];
    const before = r1(longestTask(t.tasks, from, first ?? Infinity));
    const after = first === undefined ? NaN : r1(longestTask(t.tasks, first, last + 1));
    const frames = first === undefined ? [] : t.frames.filter((f) => f.ts >= first && f.ts <= last);
    const work = frameWork(t.segments, frames, last).slice(0, -1);
    const end = t.tasks.reduce((a, k) => Math.max(a, k.end), 0) + 1;
    const afterFinal = c.until && last !== undefined ? r1(longestTask(t.tasks, last + 1, end)) : undefined;
    if (longestDetail) {
        printLongest(`${c.id} x${throttle} before live`, t, from, first ?? Infinity);
        if (first !== undefined) printLongest(`${c.id} x${throttle} after live`, t, first, last + 1);
        if (afterFinal !== undefined) printLongest(`${c.id} x${throttle} after the final draw`, t, last + 1, end);
    }
    return {
        updates: t.tasks.length, value: before, p50: r1(pct(work, 0.5)), p95: r1(pct(work, 0.95)), max: afterFinal ?? after,
        loadToFirstDraw: r1(marks[0]), loadToFinalDraw: r1(marks[marks.length - 1]), draws: marks.length,
        longestBeforeLive: before, longestAfterLive: after, longestAfterFinal: afterFinal, holdFrames: work.length,
        breakdown: breakdown(t.segments, from, first ?? Infinity), errors,
    };
}

// A same-page navigation (Blazor's enhanced navigation) from a live page to `c.to`. The island is
// keyed per lab (spec Q-053), so the navigation keeps it and reaches the retained island's
// OnParametersSet, which re-opens its session (Reopen). Above the level nothing is computed before
// the hold; the script reports the navigation to the final draw, the hold frames and the longest
// task, and counts the paths in the HTML the navigation fetched (none above the level, DEC-54).
// An empty `to` is the bare path, without a `?`.
//
// With `via` (spec Q-053, M1) the case opens the bare path, makes one settled change through the
// control `c.change` and waits until the address bar has the changed query (replaceState); then
// `via: 'menu'` measures a click on the lab's own link in the Labs menu (B2), and `via: 'back'`
// makes that click unmeasured and measures Back from it to the changed state (B3, `page.goBack()`).
const labUrl = (c, query) => `${base}${c.page ?? PAGE}${query ? `?${query}` : ''}`;
const MENU_BUTTON = 'button[popovertarget="quant-labs-menu"]';
const menuLink = (c) => `#quant-labs-menu a[href="${c.page ?? PAGE}"]`;

async function reopen(browser, c, throttle) {
    const { context, page, errors } = await newPage(browser, throttle, c);
    let url;
    let navigate;
    if (c.via) {
        await openLive(page, c, throttle, labUrl(c, ''));
        const before = await page.evaluate(() => location.search);
        await page.click(c.change);
        await page.waitForFunction((b) => location.search !== b, before, { timeout: 120000 * throttle });
        await waitSettled(page, throttle);
        const changed = await page.evaluate(() => location.href);
        const link = menuLink(c);
        await page.click(MENU_BUTTON);
        await page.waitForSelector(link, { state: 'visible' });
        const clickMenu = () => page.evaluate((s) => { performance.mark('perf-nav'); document.querySelector(s).click(); }, link);
        if (c.via === 'menu') {
            url = labUrl(c, '');
            navigate = clickMenu;
        } else {
            await clickMenu();
            await page.waitForTimeout(300 * throttle);
            await waitSettled(page, throttle);
            url = changed;
            navigate = async () => { await page.evaluate(() => performance.mark('perf-nav')); await page.goBack(); };
        }
    } else {
        await openLive(page, c, throttle);
        url = labUrl(c, c.to);
        navigate = () => page.evaluate((u) => { performance.mark('perf-nav'); window.Blazor.navigateTo(u); }, url);
    }
    let html = null;
    page.on('response', async (r) => { if (r.url() === url) { try { html = await r.text(); } catch { /* left null */ } } });
    const trace = await traced(browser, page, async () => {
        await navigate();
        await page.waitForTimeout(300 * throttle);
        await waitSettled(page, throttle);
    });
    const at = await page.evaluate(() => location.search);
    await context.close();
    const t = readTrace(trace);
    const from = t.navMarks[0];
    const last = t.draws[t.draws.length - 1];
    const frames = t.frames.filter((f) => f.ts >= from && f.ts <= last);
    const work = frameWork(t.segments, frames, last).slice(0, -1);
    if (longestDetail) printLongest(`${c.id} x${throttle}`, t, from, last + 1);
    const count = (s) => (html ? (html.match(new RegExp(s, 'g')) ?? []).length : NaN);
    const result = {
        updates: work.length, p50: r1(pct(work, 0.5)), p95: r1(pct(work, 0.95)),
        navToFinal: r1((last - from) / 1000), longest: r1(longestTask(t.tasks, from, last + 1)),
        htmlPaths: count('data-path'), htmlErrorPaths: count('data-error-path'), htmlCaptions: count('data-caption'), at,
        breakdown: breakdown(t.segments, from, last), errors,
    };
    result.value = result.navToFinal;
    result.max = result.longest;
    return result;
}

// Memory (spec Q-011, manual check 4; ENG-65): at x1, samples every 250 ms the JS heap
// (Performance.getMetrics), the .NET runtime's WebAssembly memory (its HEAPU8 length: linear
// memory only grows, so its last value is its peak) and, every second, the renderer process's
// private bytes and working set (Windows, Get-Process), through the load and the fill to the
// steady state - or, with `grow`, a drag of that slider from its lowest to its highest rung, a
// rung at a time, each held until the stage settles; or, with `steps` (LAB05's two-step growth,
// spec Q-020), one such drag per step in order, each `{ grow, rungs }` pressed at its first rung
// (the slider's value when the step starts); a step with `end` (LAB06's four-step growth, spec
// Q-022) runs the run to its end at every stop.
async function memory(browser, c, throttle) {
    // The grow drags' rung positions, calibrated before the measured page opens (on `c.query`).
    // `rungs` names the slider values to stop at (LAB03); by default every rung of LAB02's ladder.
    const steps = c.steps ?? (c.grow ? [{ grow: c.grow, rungs: c.rungs }] : []);
    const drags = [];
    for (const step of steps) {
        const xs = [];
        // A step's own `query` (LAB07, spec Q-024) calibrates it where the case's query would stop
        // the slider short (the product stop).
        for (const v of step.rungs ?? LADDER.map((_, i) => i)) xs.push(await sliderX(browser, { ...c, target: step.grow, query: step.query ?? c.query }, v));
        drags.push({ target: step.grow, xs, end: step.end });
    }
    const { context, page, errors } = await newPage(browser, throttle, c);
    const cdp = await context.newCDPSession(page);
    await cdp.send('Performance.enable');
    const bcdp = await browser.newBrowserCDPSession();
    const renderers = async () => (await bcdp.send('SystemInfo.getProcessInfo')).processInfo.filter((p) => p.type === 'renderer').map((p) => p.id);
    await page.goto(`${base}${c.page ?? PAGE}?${c.query}`);
    await page.waitForSelector(c.live ?? LIVE, { timeout: 120000 });
    const pids = await renderers();
    const peak = { jsUsed: 0, jsTotal: 0, wasm: 0, privateBytes: 0, workingSet: 0 };
    // The page's renderer is the renderer process with the most private bytes (the only page open).
    const os = () => {
        try {
            const out = execSync(`powershell -NoProfile -Command "Get-Process -Id ${pids.join(',')} | Sort-Object PrivateMemorySize64 -Descending | Select-Object -First 1 | ForEach-Object { '' + $_.PrivateMemorySize64 + ' ' + $_.WorkingSet64 + ' ' + $_.PeakWorkingSet64 }"`, { encoding: 'utf8' }).trim().split(' ').map(Number);
            return { privateBytes: out[0], workingSet: out[1], peakWorkingSet: out[2] };
        } catch { return {}; }
    };
    let last = {};
    let ticks = 0;
    const sample = async () => {
        const m = Object.fromEntries((await cdp.send('Performance.getMetrics')).metrics.map((x) => [x.name, x.value]));
        const wasm = await page.evaluate(() => { try { return globalThis.getDotnetRuntime?.(0)?.Module?.HEAPU8?.length ?? 0; } catch { return 0; } });
        peak.jsUsed = Math.max(peak.jsUsed, m.JSHeapUsedSize ?? 0);
        peak.jsTotal = Math.max(peak.jsTotal, m.JSHeapTotalSize ?? 0);
        peak.wasm = Math.max(peak.wasm, wasm);
        if (ticks++ % 4 === 0) {
            last = os();
            peak.privateBytes = Math.max(peak.privateBytes, last.privateBytes ?? 0);
            peak.workingSet = Math.max(peak.workingSet, last.workingSet ?? 0);
        }
        return { js: m.JSHeapUsedSize, wasm };
    };
    const settleSampling = async (timeoutMs = 900000) => {
        await page.waitForTimeout(300);
        const start = Date.now();
        while (Date.now() - start < timeoutMs) {
            await sample();
            const idle = await page.evaluate(() => performance.now() - (window.__perfLastRaf ?? 0));
            if (idle > 500) return;
            await page.waitForTimeout(250);
        }
    };
    await settleSampling();
    for (const { target, xs, end } of drags) {
        const el = page.locator(target);
        await el.scrollIntoViewIfNeeded();
        const b = await el.boundingBox();
        let y = b.y + b.height / 2;
        await page.mouse.move(xs[0], y);
        await page.mouse.down();
        for (const x of xs.slice(1)) {
            await page.mouse.move(x, y, { steps: 2 });
            await settleSampling();
            if (end) {
                // `end` (LAB06, spec Q-022): a size raise that leaves the progress where it was;
                // at every stop the drag is released, the run is run to its end (the bar's End
                // button) and settled, and the thumb is pressed again where it stands.
                await page.mouse.up();
                await settleSampling();
                await page.click('button[data-playback="end"]');
                await settleSampling();
                await el.scrollIntoViewIfNeeded();
                const bb = await el.boundingBox();
                y = bb.y + bb.height / 2;
                await page.mouse.move(x, y);
                await page.mouse.down();
            }
        }
        await page.mouse.up();
        await settleSampling();
        if (drags.length > 1) console.log(`  ${c.id}: ${target} at ${await el.evaluate((e) => e.getAttribute('aria-valuetext'))}`);
    }
    if (c.then) {
        // The retained case (LAB03): a same-page navigation (enhanced navigation) to `c.then`, so
        // the retained island re-opens at the second size; sampled until the stage settles again.
        const url = `${base}${c.page ?? PAGE}?${c.then}`;
        await page.evaluate((u) => window.Blazor.navigateTo(u), url);
        await page.waitForTimeout(300);
        await settleSampling();
        const at = await page.evaluate(() => location.search);
        console.log(`  ${c.id}: navigated to ${at}`);
    }
    for (let i = 0; i < 8; i++) { await sample(); await page.waitForTimeout(250); }
    const steady = await sample();
    await cdp.send('HeapProfiler.collectGarbage');
    await page.waitForTimeout(500);
    const afterGc = await sample();
    const final = os();
    await context.close();
    const mb = (x) => r1((x ?? NaN) / 1048576);
    const result = {
        updates: ticks, value: mb(peak.wasm + peak.jsUsed),
        peakJsUsedMb: mb(peak.jsUsed), peakJsTotalMb: mb(peak.jsTotal), wasmMb: mb(peak.wasm),
        steadyJsUsedMb: mb(steady.js), afterGcJsUsedMb: mb(afterGc.js),
        peakPrivateMb: mb(peak.privateBytes), peakWorkingSetMb: mb(Math.max(peak.workingSet, final.peakWorkingSet ?? 0)), finalPrivateMb: mb(final.privateBytes),
        breakdown: {}, errors,
    };
    console.log(`  ${c.id}: JS heap used peak ${result.peakJsUsedMb} MB (total ${result.peakJsTotalMb}), steady ${result.steadyJsUsedMb}, after GC ${result.afterGcJsUsedMb}; WebAssembly memory ${result.wasmMb} MB; renderer private bytes peak ${result.peakPrivateMb} MB (final ${result.finalPrivateMb}), working set peak ${result.peakWorkingSetMb} MB`);
    return result;
}

async function playback(browser, c, throttle) {
    const { context, page, errors } = await newPage(browser, throttle, c);
    await openLive(page, c, throttle);
    if (c.restart) await page.click('button[data-playback="restart"]');
    // The speed: 64x unless the case names another (`speed`, LAB07's 1x and 16x, spec Q-024).
    await page.locator('select').filter({ has: page.locator('option[value="64"]') }).selectOption(String(c.speed ?? 64));
    await page.waitForTimeout(300 * throttle);
    let progress;
    const trace = await traced(browser, page, async () => {
        await page.click('button[data-playback="play"]');
        await page.waitForTimeout(Math.max(3000, 1500 * throttle));
        if (c.scrubber) progress = Number(await page.locator(c.scrubber).evaluate((e) => e.value));
    });
    await context.close();
    const t = readTrace(trace);
    const click = t.dispatches.find((d) => d.type === 'click');
    const frames = t.frames.filter((f) => !click || f.ts > click.end).slice(5); // drop the first frames
    const work = [];
    const parts = [];
    for (let i = 0; i + 1 < frames.length; i++) {
        const b = breakdown(t.segments, frames[i].ts, frames[i + 1].ts);
        work.push(sum(b));
        parts.push(b);
    }
    const mean = meanBreakdown(parts);
    const result = { updates: work.length, p50: r1(pct(work, 0.5)), p95: r1(pct(work, 0.95)), max: r1(Math.max(...work)), value: r1(pct(work, 0.95)), breakdown: mean, errors };
    // LAB06 (spec Q-022): the items per hold frame - the progress reached from Restart (read from
    // `c.scrubber` at the end of the trace) times `c.items` (M), over the draws after Play - and
    // the hold frame's .NET share (.NET and its GC over the mean frame; split out with --samples).
    if (c.items) {
        const draws = t.draws.filter((d) => !click || d > click.end).length;
        result.itemsPerFrame = draws ? Math.round((progress * c.items) / draws) : NaN;
        result.dotnetShare = sum(mean) ? r1((100 * ((mean.dotnet ?? 0) + (mean['dotnet-gc'] ?? 0))) / sum(mean)) : NaN;
    }
    return result;
}

async function clicks(browser, c, throttle, longest) {
    const { context, page, errors } = await newPage(browser, throttle, c);
    await openLive(page, c, throttle);
    const selectors = c.clicks();
    const gap = longest ? 1500 * throttle : 150 * throttle;
    const trace = await traced(browser, page, async () => {
        for (const s of selectors) {
            // A step is a selector to click, or { select, value }: an option chosen in a select.
            if (typeof s === 'string') await page.click(s);
            else await page.selectOption(s.select, s.value);
            await page.waitForTimeout(gap);
        }
    });
    await context.close();
    const t = readTrace(trace);
    const hits = t.dispatches.filter((d) => d.type === (c.event ?? 'click')).slice(c.warmup ?? 0);
    const values = [];
    const parts = [];
    const own = [];
    const ownParts = [];
    for (let i = 0; i < hits.length; i++) {
        if (c.measure && !c.measure[i + (c.warmup ?? 0)]) continue;
        if (longest) {
            // From the click's own task to the next click's own task (spec Q-016, task 7).
            const w = clickWindow(t.tasks, hits, i, hits[i].ts + gap * 1000);
            const { from, to } = w;
            values.push(longestTask(t.tasks, from, to));
            if (longestDetail) {
                // --longest: which task is the longest in this click's window, when, and what it spent.
                const inWindow = t.tasks.filter((k) => k.ts >= from && k.ts < to);
                const big = inWindow.reduce((a, b) => (b.end - b.ts > a.end - a.ts ? b : a), inWindow[0]);
                const frame = t.frames.some((f) => f.ts >= big.ts && f.ts < big.end);
                const tasksOver = inWindow.filter((k) => (k.end - k.ts) / 1000 > 33).length;
                const b = breakdown(t.segments, big.ts, big.end);
                console.log(`  ${c.id} x${throttle} click ${i}: window from ${w.start}, ${r1((hits[i].ts - from) / 1000)} ms before the dispatch; longest ${r1((big.end - big.ts) / 1000)} ms at +${r1((big.ts - from) / 1000)} ms, ${frame ? 'animation frame' : 'other task'}, tasks > 33 ms: ${tasksOver}; ${Object.entries(b).map(([k, v]) => `${k} ${r1(v)}`).join(', ')}`);
            }
            if (w.own) { own.push((w.own.end - w.own.ts) / 1000); ownParts.push(breakdown(t.segments, w.own.ts, w.own.end)); }
            parts.push(breakdown(t.segments, from, to));
        } else {
            const from = hits[i].ts;
            const to = hits[i + 1]?.ts ?? from + gap * 1000;
            const drawn = drawAfter(t.frames, from);
            if (drawn) values.push((drawn - from) / 1000);
            parts.push(breakdown(t.segments, from, drawn ?? to));
            // The click's own task, as the hold and changes kinds report it.
            const task = ownTask(t.tasks, hits[i]);
            if (task) { own.push((task.end - task.ts) / 1000); ownParts.push(breakdown(t.segments, task.ts, task.end)); }
        }
    }
    const p95 = r1(pct(values, 0.95));
    const max = r1(Math.max(...values));
    const clickTask = own.length ? r1(Math.max(...own)) : undefined;
    // A discrete change: click 1's longest task and the median of the later clicks' (spec Q-016).
    const firstLater = longest ? { click1: r1(values[0]), later: r1(median(values.slice(1))) } : {};
    return { updates: values.length, p50: r1(pct(values, 0.5)), p95, max, value: longest ? max : p95, ...firstLater, clickTask, clickBreakdown: ownParts.length ? meanBreakdown(ownParts) : undefined, breakdown: meanBreakdown(parts), errors };
}

// A discrete change above one frame's cap (LAB02): each click, then every animation frame until
// the stage settles. The hold frames are every frame after the click but the last (the final
// draw); per click the script reports their p50/p95, the frames, click to final draw and the
// longest task.
async function hold(browser, c, throttle) {
    const { context, page, errors } = await newPage(browser, throttle, c);
    await openLive(page, c, throttle);
    const selectors = c.clicks();
    const trace = await traced(browser, page, async () => {
        for (const s of selectors) {
            await page.click(s);
            await waitSettled(page, throttle);
        }
    });
    await context.close();
    const t = readTrace(trace);
    const hits = t.dispatches.filter((d) => d.type === 'click');
    const all = [];
    const perClick = [];
    const parts = [];
    const clickParts = [];
    for (let i = 0; i < hits.length; i++) {
        // A warm-up click (`warmup`, as the clicks kind) and a click the mask leaves out are not measured.
        if (i < (c.warmup ?? 0) || (c.measure && !c.measure[i])) continue;
        const from = hits[i].ts;
        const to = hits[i + 1]?.ts ?? Infinity;
        // The fill's frames: the unbroken chain of frames from the click, up to the first idle gap
        // over 500 ms (a later frame, a readout's or the Updating tag's, is not the fill's).
        const frames = [];
        for (const f of t.frames) {
            if (f.ts < from || f.ts >= to) continue;
            if (frames.length && f.ts - frames[frames.length - 1].end > 500e3) break;
            frames.push(f);
        }
        if (!frames.length) continue;
        const last = frames[frames.length - 1];
        const work = frameWork(t.segments, frames, last.end).slice(0, -1);
        all.push(...work);
        for (let k = 0; k + 1 < frames.length; k++) parts.push(breakdown(t.segments, frames[k].ts, frames[k + 1].ts));
        const label = c.labels?.[i] ?? `click ${i}`;
        // The click's own task: the top-level task that holds its dispatch (spec Q-011, task 20).
        // The longest task's window runs from it to the next click's own task (spec Q-016, task 7).
        const w = clickWindow(t.tasks, hits, i, last.end);
        const task = w.own;
        const clickTask = task ? r1((task.end - task.ts) / 1000) : NaN;
        if (task) clickParts.push(breakdown(t.segments, task.ts, task.end));
        const one = { label, frames: frames.length, p50: r1(pct(work, 0.5)), p95: r1(pct(work, 0.95)), toFinal: r1((last.end - from) / 1000), longest: r1(longestTask(t.tasks, w.from, w.to)), finalFrame: r1(frameWork(t.segments, [last], last.end)[0]), clickTask };
        // The last frame of the chain that drew (perf-draw): a later frame may only tick a readout.
        const lastDraw = t.draws.filter((d) => d >= from && d <= last.end).pop();
        one.toLastDraw = lastDraw === undefined ? NaN : r1((lastDraw - from) / 1000);
        perClick.push(one);
        console.log(`  ${c.id} x${throttle} ${label}: ${one.frames} frames, hold frame p50 ${one.p50} p95 ${one.p95}, final frame ${one.finalFrame}, click to final ${one.toFinal} (to last draw ${one.toLastDraw}), longest task ${one.longest}, click task ${one.clickTask}`);
        if (longestDetail) {
            const inWindow = t.tasks.filter((k) => k.ts >= w.from && k.ts < w.to);
            const big = inWindow.reduce((a, b) => (b.end - b.ts > a.end - a.ts ? b : a), inWindow[0]);
            const index = frames.findIndex((f) => f.ts >= big.ts && f.ts < big.end);
            const b = breakdown(t.segments, big.ts, big.end);
            console.log(`    window from ${w.start}, ${r1((from - w.from) / 1000)} ms before the dispatch; longest ${r1((big.end - big.ts) / 1000)} ms at +${r1((big.ts - w.from) / 1000)} ms, ${index >= 0 ? `animation frame ${index + 1} of ${frames.length}` : 'other task'}; ${Object.entries(b).map(([k, v]) => `${k} ${r1(v)}`).join(', ')}`);
        }
    }
    const p95 = r1(pct(all, 0.95));
    const result = {
        updates: all.length, p50: r1(pct(all, 0.5)), p95, max: r1(Math.max(...all)),
        toFinal: r1(Math.max(...perClick.map((p) => p.toFinal))), longest: r1(Math.max(...perClick.map((p) => p.longest))),
        click1: perClick[0]?.longest, later: r1(median(perClick.slice(1).map((p) => p.longest))),
        clickTask: r1(Math.max(...perClick.map((p) => p.clickTask))), clickBreakdown: clickParts.length ? meanBreakdown(clickParts) : undefined,
        perClick, breakdown: meanBreakdown(parts), errors,
    };
    // LAB07 (spec Q-024, rule 2): the items per hold frame - `c.items` (the items each click
    // refills, N x R for a seed change at t = N) over the fill's frames, the final draw included,
    // per click and then their median - and the hold frame's .NET share (.NET and its GC over the
    // mean hold frame; split out with --samples).
    if (c.items) {
        const mean = result.breakdown;
        result.itemsPerFrame = Math.round(median(perClick.map((p) => c.items / p.frames)));
        result.dotnetShare = sum(mean) ? r1((100 * ((mean.dotnet ?? 0) + (mean['dotnet-gc'] ?? 0))) / sum(mean)) : NaN;
    }
    // `valueKey` (LAB07's seed changes, spec Q-024) reports another of the hold's numbers as its value.
    result.value = c.valueKey ? result[c.valueKey] : p95;
    return result;
}

async function hydrate(browser, c, throttle) {
    // A warm load: the first one fills the HTTP cache, so the traced one measures the CPU work
    // (boot, hydrate and the synchronous fill), not the network.
    const { context, page, errors } = await newPage(browser, throttle, c);
    await openLive(page, c, throttle);
    await page.goto('about:blank');
    const trace = await traced(browser, page, async () => {
        await page.goto(`${base}${c.page ?? PAGE}?${c.query}`);
        await page.waitForSelector(LIVE, { timeout: 120000 * throttle });
        await page.waitForTimeout(500 * throttle);
    });
    await context.close();
    const t = readTrace(trace);
    const from = t.tasks[0]?.ts ?? 0;
    const to = t.tasks[t.tasks.length - 1]?.end ?? 0;
    const max = r1(longestTask(t.tasks, from, to + 1));
    const b = breakdown(t.segments, from, to);
    return { updates: t.tasks.length, p50: NaN, p95: max, max, value: max, total: r1(sum(b)), breakdown: b, errors };
}

async function run(browser, c, throttle) {
    try {
        return await runCase(browser, c, throttle);
    } finally {
        // A case that threw before its own close leaves its page open; nothing else is open here.
        await Promise.all([...openContexts].map((context) => context.close().catch(() => {})));
    }
}

async function runCase(browser, c, throttle) {
    switch (c.kind) {
        case 'drag': return drag(browser, c, throttle);
        case 'canvasDrag': return canvasDrag(browser, c, throttle);
        case 'playback': return playback(browser, c, throttle);
        case 'clicks': return clicks(browser, c, throttle, false);
        case 'changes': return clicks(browser, c, throttle, true);
        case 'hold': return hold(browser, c, throttle);
        case 'hydrate': return hydrate(browser, c, throttle);
        case 'flick': return flick(browser, c, throttle);
        case 'load': return load(browser, c, throttle);
        case 'reopen': return reopen(browser, c, throttle);
        case 'memory': return memory(browser, c, throttle);
        default: throw new Error(`unknown case kind ${c.kind}`);
    }
}

// ---------------------------------------------------------------------------------------------
// The environment, then every case at every throttle, then the tables.

function commit() {
    try {
        const sha = execSync('git rev-parse --short HEAD', { encoding: 'utf8' }).trim();
        const dirty = execSync('git status --porcelain --untracked-files=no', { encoding: 'utf8' }).trim() ? ' (with uncommitted changes)' : '';
        return sha + dirty;
    } catch {
        return 'unknown (not a git checkout)';
    }
}

async function environment(browser) {
    const { context, page } = await newPage(browser, 1);
    await page.goto(`${base}${PAGE}`);
    const env = await page.evaluate(() => new Promise((resolve) => {
        let gpu = 'no WebGL';
        try {
            const gl = document.createElement('canvas').getContext('webgl');
            const info = gl?.getExtension('WEBGL_debug_renderer_info');
            gpu = info ? gl.getParameter(info.UNMASKED_RENDERER_WEBGL) : gl ? gl.getParameter(gl.RENDERER) : gpu;
        } catch { /* left as no WebGL */ }
        const ts = [];
        const f = (t) => {
            ts.push(t);
            if (ts.length < 61) requestAnimationFrame(f);
            else {
                const d = ts.slice(1).map((x, i) => x - ts[i]).sort((a, b) => a - b);
                resolve({ gpu, interval: d[30] });
            }
        };
        requestAnimationFrame(f);
    }));
    await context.close();
    return env;
}

const browser = await launch();
const env = await environment(browser);
const header = {
    when: new Date().toISOString(),
    commit: commit(),
    build: buildLabel,
    baseUrl: base,
    browser: `Chrome ${browser.version()} (system, ${headless ? 'headless' : 'headed'})`,
    gpu: env.gpu,
    rafInterval: r1(env.interval),
    viewport: '1280x900',
    sampler: samples,
};
console.log(`commit ${header.commit}; build ${header.build}; ${header.browser}; GPU ${header.gpu}; idle rAF ${header.rafInterval} ms; viewport ${header.viewport}; sampler ${samples ? 'on' : 'off'}`);

const results = [];
for (const c of cases) {
    for (const throttle of throttles) {
        let r;
        try {
            r = await run(browser, c, throttle);
        } catch (error) {
            r = { value: NaN, error: String(error?.message ?? error), breakdown: {}, errors: [] };
        }
        results.push({ case: c.id, name: c.name, throttle, ...r });
        const extra = (r.releaseToSettled !== undefined ? `, release to settled ${r.releaseToSettled}` : '') + (r.clickTask !== undefined ? `, click task ${r.clickTask}` : '')
            + (r.click1 !== undefined ? `, longest task click 1 ${r.click1}, later (median) ${r.later}` : '')
            + (r.inputToFinal !== undefined ? `, last input to final draw ${r.inputToFinal}, release to final draw ${r.releaseToFinal} (draws after release ${r.drawsAfterRelease})${r.releaseLongest !== undefined ? `, release frames ${r.releaseFrames} (p50 ${r.releaseFrameP50} p95 ${r.releaseFrameP95}), longest task release to final ${r.releaseLongest}` : ''}` : '')
            + (r.releaseFrames !== undefined && c.kind === 'flick' ? `, frames release to final ${r.releaseFrames} (p50 ${r.releaseFrameP50} p95 ${r.releaseFrameP95}), longest task ${r.longest}, reached ${r.reached}` : '')
            + (c.kind === 'load' ? `, load to first draw ${r.loadToFirstDraw}, to final draw ${r.loadToFinalDraw} (${r.draws} draws), longest task before live ${r.longestBeforeLive}, after live ${r.longestAfterLive}${r.longestAfterFinal !== undefined ? `, after the final draw ${r.longestAfterFinal}` : ''}, hold frames ${r.holdFrames}` : '')
            + (c.kind === 'reopen' ? `, navigation to final draw ${r.navToFinal}, longest task ${r.longest}, hold frames ${r.updates}; fetched HTML: ${r.htmlPaths} paths, ${r.htmlErrorPaths} error paths, ${r.htmlCaptions} captions; at ${r.at}` : '')
            + (r.frameP95 !== undefined ? `, frames ${r.frames} (p50 ${r.frameP50} p95 ${r.frameP95} max ${r.frameMax})` : '')
            + (r.itemsPerFrame !== undefined ? `, items per hold frame ${r.itemsPerFrame}, .NET share ${r.dotnetShare} %` : '')
            + (r.dragsPerFrame !== undefined ? `, StageDrag calls per frame ${r.dragsPerFrame} (max ${r.dragsPerFrameMax}; ${r.dragCalls} calls, ${r.dragFrames} frames)` : '');
        const errs = [...(r.error ? [r.error] : []), ...(r.errors ?? []).slice(0, 2)].join(' | ');
        console.log(`${c.id.padEnd(20)} x${throttle}  value ${r.value} (p50 ${r.p50} p95 ${r.p95} max ${r.max}, n ${r.updates}${extra}) ${errs}`);
    }
}
await browser.close();

// The table to paste into the spec: p95 per update in ms (latency for scrub and step, the
// longest main-thread task for the changes and the load).
const row = (cells) => `| ${cells.join(' | ')} |`;
const value = (id, th, key = 'value') => results.find((r) => r.case === id && r.throttle === th)?.[key];
console.log('');
console.log(`Measured from ${header.commit}, ${header.build}; ${header.browser}, GPU ${header.gpu}, ${header.viewport}; CDP CPU throttling; ${MEASURED_MOVES} moves ${MOVE_GAP_MS} ms apart after ${WARMUP_MOVES}; ${header.when}.`);
console.log('');
console.log(row(['Case', ...throttles.map((t) => `x${t}`)]));
console.log(row(['---', ...throttles.map(() => '---')]));
for (const c of cases) {
    console.log(row([c.name, ...throttles.map((t) => value(c.id, t) ?? '-')]));
    if (c.release) console.log(row([`Release to settled, ${c.name.replace(/^Drag /, '')}`, ...throttles.map((t) => value(c.id, t, 'releaseToSettled') ?? '-')]));
    if (c.release && c.settle) console.log(row([`Frames after the release, p50 / p95 (frames), ${c.name}`, ...throttles.map((t) => `${value(c.id, t, 'releaseFrameP50') ?? '-'} / ${value(c.id, t, 'releaseFrameP95') ?? '-'} (${value(c.id, t, 'releaseFrames') ?? '-'})`)]));
    if ((c.release && c.settle) || c.kind === 'flick') console.log(row([`Last input / release to final draw, ${c.name}`, ...throttles.map((t) => `${value(c.id, t, 'inputToFinal') ?? '-'} / ${value(c.id, t, 'releaseToFinal') ?? '-'}`)]));
    if (c.countDrags) console.log(row([`StageDrag calls per frame, mean / max, ${c.name}`, ...throttles.map((t) => `${value(c.id, t, 'dragsPerFrame') ?? '-'} / ${value(c.id, t, 'dragsPerFrameMax') ?? '-'}`)]));
    if (c.kind === 'load') console.log(row([`Load to first / final draw; longest task after ${c.until ? 'the final draw' : 'live'}, ${c.name}`, ...throttles.map((t) => `${value(c.id, t, 'loadToFirstDraw') ?? '-'} / ${value(c.id, t, 'loadToFinalDraw') ?? '-'}; ${value(c.id, t, c.until ? 'longestAfterFinal' : 'longestAfterLive') ?? '-'}`)]));
    if (c.kind === 'reopen') console.log(row([`Longest task; hold frame p95, ${c.name}`, ...throttles.map((t) => `${value(c.id, t, 'longest') ?? '-'}; ${value(c.id, t, 'p95') ?? '-'}`)]));
    if ((c.kind === 'playback' || c.kind === 'hold') && c.items) console.log(row([`Items per hold frame; .NET share (%), ${c.name}`, ...throttles.map((t) => `${value(c.id, t, 'itemsPerFrame') ?? '-'}; ${value(c.id, t, 'dotnetShare') ?? '-'}`)]));
    if (c.kind === 'hold') {
        console.log(row([`Click's own task (worst), ${c.name}`, ...throttles.map((t) => value(c.id, t, 'clickTask') ?? '-')]));
        console.log(row([`Hold frame p50, ${c.name}`, ...throttles.map((t) => value(c.id, t, 'p50') ?? '-')]));
        console.log(row([`Click to final draw (worst), ${c.name}`, ...throttles.map((t) => value(c.id, t, 'toFinal') ?? '-')]));
        console.log(row([`Longest task (worst), ${c.name}`, ...throttles.map((t) => value(c.id, t, 'longest') ?? '-')]));
    }
    if (c.kind === 'changes') console.log(row([`Click's own task (worst), ${c.name.replace(/ \(longest task\)$/, '')}`, ...throttles.map((t) => value(c.id, t, 'clickTask') ?? '-')]));
    if (c.kind === 'changes' || c.kind === 'hold') console.log(row([`Longest task, click 1 / later (median), ${c.name.replace(/ \(longest task\)$/, '')}`, ...throttles.map((t) => `${value(c.id, t, 'click1') ?? '-'} / ${value(c.id, t, 'later') ?? '-'}`)]));
}

// The breakdown: mean ms per update by category.
for (const throttle of throttles) {
    const used = CATEGORY_ORDER.filter((k) => results.some((r) => r.throttle === throttle && (r.breakdown?.[k] ?? 0) >= 0.05));
    if (!used.length) continue;
    console.log('');
    console.log(`Breakdown at x${throttle}, mean ms per update (whole load for the load case)${samples ? '' : '; script split by trace context - rerun with --samples to split it by source'}:`);
    console.log('');
    console.log(row(['Case', ...used.map((k) => CATEGORY_LABEL[k]), 'total']));
    console.log(row(['---', ...used.map(() => '---'), '---']));
    for (const c of cases) {
        const b = results.find((r) => r.case === c.id && r.throttle === throttle)?.breakdown ?? {};
        console.log(row([c.name, ...used.map((k) => r1(b[k] ?? 0)), r1(sum(b))]));
    }
}

// The click's own task by category (the discrete changes): mean ms per click.
for (const throttle of throttles) {
    const rows = results.filter((r) => r.throttle === throttle && r.clickBreakdown);
    if (!rows.length) continue;
    const used = CATEGORY_ORDER.filter((k) => rows.some((r) => (r.clickBreakdown[k] ?? 0) >= 0.05));
    console.log('');
    console.log(`Click's own task at x${throttle}, mean ms per click:`);
    console.log('');
    console.log(row(['Case', ...used.map((k) => CATEGORY_LABEL[k]), 'total']));
    console.log(row(['---', ...used.map(() => '---'), '---']));
    for (const r of rows) console.log(row([r.name.replace(/ \(longest task\)$/, ''), ...used.map((k) => r1(r.clickBreakdown[k] ?? 0)), r1(sum(r.clickBreakdown))]));
}

if (jsonFile) {
    fs.writeFileSync(jsonFile, JSON.stringify({ header, results }, null, 1));
    console.log(`\nwrote ${jsonFile}`);
}
