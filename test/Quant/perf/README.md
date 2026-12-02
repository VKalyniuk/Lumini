# LAB01 to LAB15 performance measurement

`measure.mjs` measures the LAB01 page (`/labs/distributions`), the LAB02 page
(`/labs/law-of-large-numbers`, its cases prefixed `l2-`, see *LAB02 cases*), the LAB03 page
(`/labs/central-limit-theorem`, `l3-`, see *LAB03 cases*), the LAB04 page
(`/labs/estimation-and-confidence-intervals`, `l4-`, see *LAB04 cases*), the LAB05 page
(`/labs/hypothesis-tests`, `l5-`, see *LAB05 cases*), the LAB06 page
(`/labs/random-walks`, `l6-`, see *LAB06 cases*) and the LAB07 page
(`/labs/monte-carlo`, `l7-`, see *LAB07 cases*) and the LAB08 page
(`/labs/bachelier-and-brownian-motion`, `l8-`, see *LAB08 cases*) and the LAB09 page
(`/labs/sharpe-and-the-capm`, `l9-`, see *LAB09 cases*) and the LAB12 page
(`/labs/carr-madan-and-fft-pricing`, `l12-`, see *LAB12 cases*) and the LAB13 page
(`/labs/joint-distributions-covariance-and-correlation`, `l13-`, see *LAB13 cases*) and the LAB14 page
(`/labs/linear-regression-and-least-squares`, `l14-`, see *LAB14 cases*) against ENG-61/ENG-62
(`docs/Quant/spec/03-lab-engine.md`). It is the committed form of the method Q-006 ran
(`docs/Specs/archive/quant/Q-006-lab01-page.md`, *Results*, item 3), itself a port of the spike's
`perf/measure.mjs` (branch `spike/quant-lab-engine`, FINDINGS 2), and it is the tool of spec
Q-009 (*Contracts > Measurement script*, *Acceptance > Manual verification 2*).

It is a manual tool: no `.csproj`, so `dotnet test` ignores it, and nothing here runs in CI.

## Method

- Playwright (`playwright-core` 1.56.1, the only dependency) drives the **system Chrome**
  (`channel: "chrome"`); nothing is downloaded. Headless by default, GPU on, viewport 1280x900.
  The header line records the Chrome version, the WebGL renderer (to confirm the GPU) and the
  idle `requestAnimationFrame` interval.
- CPU throttling through CDP (`Emulation.setCPUThrottlingRate`), x1, x4 and x6 by default. x6 is
  the assumed proxy for the ENG-60 reference phone (O-08 stays open).
- The page is driven through its query string (LAB01's link keys: `dist`, `mu`, `p`, `lambda`,
  `n`, `bins`, `s`, `t`) and its own controls. It ships no measurement hook: every number comes
  from a Chrome renderer trace (`devtools.timeline`, `toplevel`, `v8`, GC categories).
- Each case opens the page, waits until the stage is live (the Play button enabled) and lets it
  settle for 1.5 s x throttle.
- A drag is a mouse drag on the slider: 20 warm-up moves, then 120 moves 16 ms apart, back and
  forth between 20 % and 80 % of its width, then the release.
- **Work per update** is the main-thread time of the renderer between one `input` event and the
  next: input dispatch, Blazor, the animation frame, style/layout/paint and GC (conservative:
  everything the main thread did in that window counts). Reported as p95 over the updates.

## Cases

| Case id | What | Reported |
|---|---|---|
| `drag-mu-5k`, `drag-p-5k`, `drag-lambda-5k` | drag mu (Normal), Binomial p, Poisson lambda at n = 5 000 | work per update, p95 |
| `drag-mu-100k`, `drag-p-100k`, `drag-lambda-100k` | the same at n = 100 000 | work per update, p95; release to settled |
| `drag-bins-100k` | drag bins (Normal) at n = 100 000 | work per update, p95; release to settled |
| `playback-64x-100k` | 64x playback from t = 60 000 at n = 100 000 | work per frame, p95 |
| `scrub-100k` | drag the scrubber at n = 100 000 | input to draw, p95 |
| `step-100k` | 25 Step clicks from t = 50 000 at n = 100 000 (3 warm-up) | click to draw, p95 |
| `seed-100k` | 6 New seed clicks at n = 100 000 | longest main-thread task, worst click |
| `dist-100k` | 6 distribution changes at n = 100 000 | longest main-thread task, worst click |
| `seed-5k` | 6 New seed clicks at n = 5 000 | longest main-thread task, worst click; the click's own task |
| `dist-5k` | 6 distribution changes at n = 5 000 | longest main-thread task, worst click; the click's own task |
| `preset-5k`, `preset-100k` | 6 preset clicks, each to another distribution, at n = 5 000 and 100 000 | longest main-thread task, worst click; the click's own task |
| `trythis-5k`, `trythis-100k` | 3 Try this clicks (`try-shift-scale` at n = 5 000, `try-large-sample` at n = 100 000), each after a distribution click that is not measured | longest main-thread task, worst click; the click's own task |
| `reset-5k`, `reset-100k` | 3 Reset clicks, each after a click that is not measured and leaves the defaults (a distribution at n = 5 000, `try-large-sample` at n = 100 000) | longest main-thread task, worst click; the click's own task |
| `hydrate-100k` | a warm-cache load of the page at n = 100 000 until live | longest main-thread task |
| `l1-reopen-default` | a same-page navigation from the live defaults to the defaults with `s=7` (spec Q-053; it settles, as the LAB02 cases) | as `l2-reopen-*` |

Every drag starts from a completed run (`t = n`). *Release to settled* runs from the release to
the end of the last animation frame within 3 s (the stage module stops asking for frames once the
stage is settled). *To draw* ends with the first animation frame after the click or input.
`node measure.mjs --list` prints the ids.

For every discrete change (`seed-*`, `dist-*`, `preset-*`, `trythis-*`, `reset-*`) the script also
reports **the click's own task**: the top-level task that holds the click's dispatch (the handler
and the render of the control that shows the new input), worst click per case, as an extra table
row and, by category, in its own table after the breakdown. A case can carry a `measure` mask:
the clicks it marks `false` only bring the page back to a state the next measured click changes,
and are left out of every number. The `clicks` kind (click to draw) reports its click's own task
too, and a `hold` case honours `warmup` as the `clicks` kind does: its first clicks are not
measured. Per click a hold case also prints the time to its last draw (`to last draw`).

**The longest task of a discrete change** (spec Q-016, task 7; every `changes` case and the
longest task of every hold case, LAB01, LAB02 and LAB03): each click's window starts at the start
of the click's own task (falling back to the click's dispatch when no top-level task holds it) and
ends at the start of the next click's own task (falling back to the next click's dispatch, then to
the case's own end: the gap after the last click, or a hold's final draw). The longest top-level
task starting in that window is the click's number, so the click's own task - the cold part of a
first click - counts, and the next click's own task never does. The case reports `value`, the
maximum over its clicks (for a hold case `value` stays the hold frame p95 and `longest` is that
maximum), `click1`, click 1's longest task, and `later`, the median of the other clicks' longest
tasks, as a table row *Longest task, click 1 / later (median)*. Before Q-016 the window ran from the
click's dispatch to the next click's dispatch: it missed the click's own task and could take the
next click's, so **discrete-change tables measured before Q-016 are not comparable** with this
reading; drags, playback, Step, loads and reopens are read as before.

## LAB02 cases

The `l2-` cases (spec Q-011, manual check 3) drive `/labs/law-of-large-numbers` through LAB02's
link keys (`dist`, `mu`, `p`, `lambda`, `n`, `seqs`, `x`, `band`, `s`, `t`) at four sizes n x M:
`10k` (the default, n = 2 000, M = 5), `100k` (n = 2 000, M = 50), `1m` (n = 20 000, M = 50) and
`5m` (n = 100 000, M = 50). Above one frame's cap a LAB02 fill runs over many frames, so these
cases **settle**: after the load and after every change or release the script waits until the
page has run no animation frame callback for 500 ms x throttle. It learns that from an init script
that wraps `requestAnimationFrame` and records the time of the last callback; the page ships no
hook, and LAB01's cases run without the wrapper.

| Case id | What | Reported |
|---|---|---|
| `l2-drag-mu-10k`, `l2-drag-mu-5m` | drag mu (Normal, affine: fills nothing) | work per update, p95; release to settled |
| `l2-drag-p-<size>`, `l2-drag-lambda-<size>` | drag Binomial p, Poisson lambda at every size (the preview while moving) | work per update, p95; release to settled; the frames after the release (the refill), p50/p95 and count |
| `l2-drag-n-5m`, `l2-drag-seqs-5m` | drag n from 1 at M = 50, seqs from 1 at n = 100 000 (both hold) | as above |
| `l2-seed-normal-<size>`, `l2-seed-{exp,binom,pois}-5m` | 3 New seed clicks | hold frames p95 and p50, click to final draw, longest task |
| `l2-dist-<size>` | 6 distribution clicks from Exponential: to Normal, back, to Binomial, back, to Poisson, back | as above, and per click (labelled) |
| `l2-playback-64x-lin-5m`, `l2-playback-64x-log-5m` | 64x playback from Restart over a complete run, x = Linear (two y blocks, the worst payload) and Log | work per frame, p95 (chart model, `Pack` and draw included) |
| `l2-scrub-5m` | drag the scrubber | input to draw, p95 |
| `l2-step-5m` | 25 Step clicks from t = 50 000 (3 warm-up) | click to draw, p95 |

The **hold frames** of a discrete change are every animation frame after the click but the last
(the final draw), each one's work from its start to the next frame's start; the script prints
them per click as well (`<case> x<throttle> <label>: ...`). During a hold a frame fills one cap of
items and draws nothing, so a hold frame's work is a fixed part plus the cap times the per-item
cost of the change; the frames after a Binomial/Poisson model-drag release are the refill's the
same way. The per-item cost of a cap is read from two builds that differ only in that cap (the
difference of the hold frame p50 over the difference of the caps), which is how spec Q-011
(task 19) set `Lab02Session`'s three caps.

### LAB02 cases of spec Q-011, task 20 (manual checks 3 and 4)

The settling init script also marks (`performance.mark('perf-draw')`, carried by the trace) the
end of every animation frame callback that drew on a canvas: `lab-stage/core.js` clears the canvas
before it paints, so the script wraps `CanvasRenderingContext2D.clearRect` and tells the final
draw from the hold frames that draw nothing. Every settling drag then also reports **last input
to final draw** and **release to final draw**: the last draw mark after the drag, from the last
`input` event (the drag stopping; the stricter of the two, since a busy main thread can dispatch
the release late) and from the release.

| Case id | What | Reported |
|---|---|---|
| `l2-drag-mu-<size>`, `l2-drag-{sigma,a,exprate,x0,gamma}-<size>` | the affine families' drags (Normal mu and sigma, Uniform a, Exponential lambda, Cauchy x0 and gamma) at every size | as the other drags |
| `l2-drag-trials-<size>` | drag Binomial trials (a model drag that refills) | as the other drags |
| `l2-drag-n-m5`, `l2-drag-seqs-{10k,100k,1m}` | drag n from 1 at M = 5; drag seqs from 1 at n = 200, 2 000, 20 000 | as the other drags |
| `l2-seed-{exp,binom,pois}-{10k,100k,1m}` | 3 New seed clicks | as `l2-seed-*`, and the click's own task |
| `l2-preset-<size>` | 6 preset clicks from Exponential, each to another distribution | as `l2-dist-*` |
| `l2-trythis-10k`, `l2-trythis-5m` | the five Try this experiments in turn (each sets its own n and M), from the default and from 5m | as `l2-dist-*` |
| `l2-reset-<size>` | Reset from the size, a set-up click (not measured), Reset from Binomial at the defaults | as `l2-dist-*` |
| `l2-playback-64x-{lin,log}-<size>`, `l2-scrub-<size>`, `l2-step-<size>` | the 5m cases at the other sizes | as the 5m cases |
| `l2-load-{10k,1m,5m}` | a warm load until the stage settles | the longest task before the first draw (boot and hydrate; above the level the island computes nothing before live, DEC-54), the longest task after it (the hold), the hold frames' p50/p95, the times from the navigation to the first and to the final draw |
| `l2-reopen-5m`, `l2-reopen-10k` | a same-page navigation (`Blazor.navigateTo`, enhanced navigation) from a live default page to 5m, and to the default size with another seed: the retained island re-opens | navigation to final draw, the longest task, the hold frames, and the paths and captions in the HTML the navigation fetched |
| `l2-speed-10k` | 3 playback speed changes through the bar's speed select (to 32x, 0.5x, 2x), each to another speed, from a completed run at the default size (spec Q-012) | longest main-thread task, worst change; the change's own task |
| `l2-ns-{p,lambda}-<n x M>-m<M>` | N* (DEC-53): the 140-move model drag at n x M = 100k, 200k, 500k, 1m, at M = 50 and at a small M | last input / release to final draw |
| `l2-ns-seqs-<n x M>-n<n>`, `l2-ns-n-<n x M>-m<M>` | N*: a flick of seqs from 1 to M' at n (completed), and of n from 1 to n' at M - the pointer pressed on the thumb, one move to the target, released at once, so every new item fills after the drag stops (the worst case; a slow drag fills while it moves) | last input / release to final draw, the frames between, the longest task |
| `l2-memory-{10k,5m,growth}` | memory (ENG-65), run at x1 (`--throttles 1`): the default (the page's baseline), the steady state at n = 100 000, M = 50, and n dragged from 1 to 100 000 at M = 50 a rung at a time, each held until the stage settles | the peak JS heap (CDP `Performance.getMetrics`), the .NET WebAssembly memory (the runtime's `HEAPU8` length; linear memory only grows, so it is the peak), the renderer process's peak private bytes and working set (Windows `Get-Process`) |

A flick's target is a slider value (the rung index on the n ladder); its x is calibrated first on
a throwaway page with the same query, by pressing the slider's track and reading its value (each
press first parks the thumb at the far end, since a press on the thumb grabs it where it is).

With `--longest` the settling drags print what the main thread did from the last input to the
final draw (the release's offset, the frames, every task, the time by category), and the load
and Reopen cases print their longest task by category.

**Reopen** (spec Q-053): every lab's island carries a constant per-lab key, so a same-page
navigation keeps the island and its live stage and reaches the retained island's `OnParametersSet`,
which re-opens the session. Before Q-053 the island had no key and its start gate (G1) found it
re-created on every same-page navigation of every lab (the `window` survived, the stage canvas was
replaced), so **reopen numbers measured before Q-053 are not comparable** with this reading. A
reopen to an empty query opens the bare path, without a `?`. The `*-reopen-menu` cases open the
bare path, make one settled change through a control, wait until the address bar has the changed
query, then click the lab's own link in the Labs menu (B2, back to the defaults); `l3-reopen-back`
makes that click unmeasured and measures Back (`page.goBack()`) to the changed state (B3).

Headless Chrome's idle `requestAnimationFrame` interval is not stable between sessions on the
same machine (about 18 ms or about 32 ms); a fill's frame count bounds its duration, so compare
release-to-final numbers only between runs whose header shows the same idle rAF.

## LAB03 cases

The `l3-` cases (spec Q-014, manual checks 3 and 4) drive `/labs/central-limit-theorem` through
LAB03's link keys (`dist`, `mu`, `sigma`, `a`, `b`, `lambda`, `m`, `p`, `n`, `reps`, `show`, `v`,
`s`, `t`; `t` counts replicates) at two sizes n x R: `default` (Exponential, n = 1, R = 4 000) and
`2m` (n = 500, R = 4 000, the product limit). They settle as the LAB02 cases do (the init script,
the 500 ms x throttle quiet rule and the draw marks), so every settling drag reports last input /
release to final draw. The `n` and `reps` sliders move on ladders (`Lab03Controls`): their value
is the rung index.

| Case id | What | Reported |
|---|---|---|
| `l3-drag-p-default` | drag Binomial p (a model drag that refills) | as the LAB02 drags: work per update, p95; release to settled; the frames after the release; last input / release to final draw |
| `l3-drag-lambda-default` | drag the Exponential rate (affine: fills nothing) | as above |
| `l3-drag-n-2m` | drag n from 1 at R = 4 000 over the whole slider (2 % .. 98 %), up to 500 | as above |
| `l3-drag-reps-2m` | drag R from 1 at n = 500 over the whole slider; the product stop holds it at 4 000 | as above |
| `l3-playback-64x-default` | 64x playback from Restart over a complete run at n = 1, R = 20 000 (at R = 4 000 a 64x run lasts about 0.3 s, too few frames for a p95; R = 20 000 lasts about 1.6 s) | work per frame, p95 |
| `l3-seed-default` | 3 New seed clicks | as `l2-seed-*`: hold frames, click to final draw, longest task, the click's own task |
| `l3-dist-default` | 6 distribution clicks from Exponential: to Normal, back, to Binomial, back, to Poisson, back | as above, per click (labelled) |
| `l3-show-default` | 6 Show clicks, Z -> Raw means -> Z, three times (the morph) | as above, per click (labelled) |
| `l3-speed-default` | 3 playback speed changes through the bar's speed select (to 32x, 0.5x, 2x) from a completed run | longest main-thread task, worst change; the change's own task |
| `l3-step-2m` | 25 Step clicks from t = 2 000 at n = 500, R = 4 000 (3 warm-up) | click to draw, p95 |
| `l3-reopen-default` | a same-page navigation from a live default page to the default with another seed | navigation to final draw, the longest task, the hold frames |
| `l3-reopen-menu` | the bare path, a New seed click, then the Labs menu's LAB03 link (back to the defaults, spec Q-053 B2) | as `l3-reopen-default`, from the click |
| `l3-reopen-back` | `l3-reopen-menu`'s steps unmeasured, then Back to the seed (B3) | as `l3-reopen-default`, from Back |
| `l3-memory-default`, `l3-memory-2m` | memory at x1: the default (the baseline), the steady state at n = 500, R = 4 000 | as `l2-memory-*`: peak JS heap, .NET WebAssembly memory, the renderer's private bytes and working set |
| `l3-memory-retained` | n = 500, R = 4 000, then a same-page navigation (the retained island re-opens) to n = 100, R = 20 000 | as above, the peak over both |
| `l3-memory-growth` | n dragged from 1 to 500 at R = 4 000, stopping at n = 1, 2, 5, .., 500 (rungs calibrated as a flick's), each held until the stage settles | as above |
| `l3-ns-{p,lambda}-<size>` | N*: the 140-move Binomial p and Poisson lambda model drag from a completed run at `<size>` | last input / release to final draw |
| `l3-ns-reps-<size>` | N*: a flick of R from 1 to R at n (completed) | last input / release to final draw, the frames between, the longest task |

The N* sizes are `100k` (n = 25, R = 4 000), `200k` (50, 4 000), `500k` (100, 5 000), `1m` (250,
4 000) and `2m` (500, 4 000), ladder rungs only. `--l3-ns <n>x<R>[,<n>x<R>...]` adds the same three
probes at other sizes (`l3-ns-p-125x4000`, ...; an R off its ladder gets no flick). N* is read at
x6 from the release to final draw of every probe at a size, bisected from 200 000, for example:

```
node measure.mjs http://localhost:5099 --build "Release publish, Production" --throttles 6 --cases "^l3-ns-.*-200k$"
node measure.mjs http://localhost:5099 --throttles 1 --cases "^l3-memory-"
```

## LAB04 cases

The `l4-` cases (spec Q-017, manual checks 3 and 4) drive `/labs/estimation-and-confidence-intervals`
through LAB04's link keys (`mu`, `sigma`, `n`, `conf`, `method` (`t`, `z`), `reps`, `s`, `t`; `t`
counts replicates). The defaults are n = 10, conf = 0.95, Student t, R = 200; the largest size is
n = 200, R = 2 000 (no product limit). They settle as the LAB02 and LAB03 cases do, so every
settling drag reports last input / release to final draw. The `n`, `conf` and `reps` sliders move on
ladders (`Lab04Controls`): their value is the rung index (`n`: rung 0 is n = 2, 50 is rung 32, 100
rung 37, 200 rung 40).

| Case id | What | Reported |
|---|---|---|
| `l4-drag-conf-default`, `l4-drag-conf-max` | drag the confidence at n = 10, R = 200 and at n = 200, R = 2 000 (exact every frame, fills nothing) | as the LAB02 drags: work per update, p95; release to settled; last input / release to final draw |
| `l4-drag-n-max` | drag n from 2 at R = 2 000 over the whole slider (2 % .. 98 %), up to 200 (holds) | as above |
| `l4-playback-64x-default` | 64x playback from Restart over a complete run at n = 10, R = 2 000 (about 3 s) | work per frame, p95 (read against 33 ms) |
| `l4-seed-default` | 3 New seed clicks at the default | as `l3-seed-default`: hold frames, click to final draw, longest task, the click's own task |
| `l4-method-default` | 6 method clicks, Student t -> Naive z -> Student t, three times (the morph) | as above, per click (labelled) |
| `l4-step-max` | 25 Step clicks from t = 1 000 at n = 200, R = 2 000 (3 warm-up) | click to draw, p95 (read against 100 ms, ENG-62) |
| `l4-reopen-default` | a same-page navigation from a live default page to the default with `s=7` | navigation to final draw, the longest task, the hold frames |
| `l4-ns-n-{100k,200k,400k}` | N*: a flick of n from rung 0 (n = 2) to 50, 100, 200 from `n=2&reps=2000&t=2000`: the n change sets Ready to 0 while progress stays 2 000, so the release fills to the final draw | last input / release to final draw, the frames between, the longest task |
| `l4-memory-default` | memory at x1: the default (the baseline) | as `l2-memory-*`: peak JS heap, .NET WebAssembly memory, the renderer's private bytes and working set |
| `l4-memory-growth` | n dragged from 2 to 200 at R = 2 000, stopping at n = 2, 5, 10, 20, 50, 100, 200 (rungs calibrated as a flick's), each held until the stage settles | as above |

A reps flick is not an N* probe: progress stays at the old value and the fill behind it draws
nothing, so it measures no fill. N* is read at x6 from the n flick's last input to final draw
(pass within 500 ms, ENG-61), bisected from 200 000, for example:

```
node measure.mjs http://localhost:5099 --build "Release publish, Production" --throttles 6 --cases "^l4-ns-n-200k$"
node measure.mjs http://localhost:5099 --throttles 1 --cases "^l4-memory-"
```

## LAB05 cases

The `l5-` cases (spec Q-020, manual checks 3 and 4) drive `/labs/hypothesis-tests` through LAB05's
link keys (`mu0`, `mu`, `sigma`, `n`, `alpha`, `reps`, `family` (m), `s`, `t`; `t` counts
replicates). The defaults are n = 25, alpha = 0.05, R = 1 000, m = 20; the product limit is
n x R <= 2 000 000, at which the n and reps sliders stop. They settle as the LAB02 to LAB04 cases
do. The `n`, `alpha` and `reps` sliders move on ladders (`Lab05Controls`): their value is the rung
index (`n` on LAB03's ladder: rung 0 is n = 1, 10 is rung 9, 20 rung 19, 50 rung 49, 100 rung 54,
200 rung 57, 500 rung 61; `reps`: 4 000 is rung 11, 10 000 rung 13).

| Case id | What | Reported (gate, manual check 3) |
|---|---|---|
| `l5-drag-mu-default` | drag mu at n = 25, R = 1 000 (exact every input, fills nothing) | as the LAB02 drags: work per update, p95 (<= 70.3 ms; a miss is DEC-68's residual); release to settled; last input / release to final draw |
| `l5-drag-mu-max` | drag mu at n = 200, R = 10 000, m = 1 (R1's mu drag at R = 10 000) | as above (p95 <= 70.3 ms) |
| `l5-drag-alpha-default` | drag alpha at the default (the recount path) | as above (p95 <= 70.3 ms) |
| `l5-drag-n-max` | drag n from 1 at R = 10 000 over the whole slider (2 % .. 98 %), up to the product stop at n = 200 (holds) | as above (p95 <= 82.1 ms); its hold frames give the ms per item for the caps' preview estimate (rule 2) |
| `l5-playback-64x-default` | 64x playback from Restart over a complete run at n = 25, R = 10 000 (about 3 s; at R = 1 000 a run lasts 0.3 s) | work per frame, p95 (reported); its hold frames give the ms per item as above |
| `l5-seed-default` | 3 New seed clicks at the default (`kind: 'hold'`) | as `l4-seed-default`; `later` read against the same session's `l4-seed-default` (run both in one invocation) |
| `l5-step-max` | 25 Step clicks from t = 5 000 at n = 200, R = 10 000 (3 warm-up) | click to draw, p95 (reported against 100 ms, ENG-62) |
| `l5-reopen-default` | a same-page navigation from a live default page to the default with `s=7` | navigation to final draw (<= 1 100 ms), the longest task (<= 950 ms), the hold frames |
| `l5-ns-n-{100k,200k,500k,1m}` | N*: a flick of n from rung 0 (n = 1) to 10, 20, 50, 100 from `n=1&reps=10000&t=10000`: the n change sets Ready to 0 while progress stays 10 000, so the release fills to the final draw | last input to final draw (pass at <= 500 ms), the frames between, the longest task |
| `l5-memory-default` | memory at x1: the default (the baseline) | as `l2-memory-*`: peak JS heap, .NET WebAssembly memory, the renderer's private bytes and working set; JS heap plus .NET linear memory <= 256 MB (ENG-65) |
| `l5-memory-growth` | the two-step growth: n dragged from 1 to 500 at R = 4 000, stopping at n = 1, 2, 5, .., 500, then set to 200 in the same drag; then reps dragged from 4 000 to 10 000 (`steps`: one drag per step, rungs calibrated as a flick's, each stop held until the stage settles) | as above, the peak over both steps |

N* is probed at x6 in this order, at most three probes: 200 000 (`l5-ns-n-200k`) first; on a pass
500 000, then 1 000 000; on a fail the one fallback, 100 000 (`l5-ns-n-100k`, still above every
curated item). 2 000 000 is never probed (no case); a fail at 100 000 is a finding.
`Lab05.WorkWarningLevel` is the largest passing size. A reps flick is not a probe (it measures no
fill). For example:

```
node measure.mjs http://localhost:5099 --build "Release publish, Production" --throttles 6 --cases "^l5-ns-n-200k$"
node measure.mjs http://localhost:5099 --build "Release publish, Production" --throttles 6 --cases "^l[45]-seed-default$"
node measure.mjs http://localhost:5099 --throttles 1 --cases "^l5-memory-"
```

A `memory` case takes either `grow` (one slider) with its `rungs`, or `steps`, a list of
`{ grow, rungs }` dragged in order, each pressed at its first rung (the slider's value when the step
starts); the rung positions are calibrated on the case's `query`. A step with `end: true` (LAB06)
is released at every stop, run to its end through the bar's End button, settled, and pressed again.

## LAB06 cases

The `l6-` cases (spec Q-022, manual checks 3 and 4) drive `/labs/random-walks` through LAB06's
link keys (`p`, `steps` (K), `paths` (M), `s`, `t`; `t` counts steps). The defaults are p = 0.5,
K = 500, M = 200 (DEC-151); the product limit is K x M <= 5 000 000, at which the steps and paths sliders
stop. They settle as the LAB02 to LAB05 cases do. A steps change leaves the progress where it was,
so every p-drag, release and N* case opens at t = K through `l6done(K, M)` =
`steps=K&paths=M&t=K`. The `steps` and `paths` sliders move on ladders (`Lab06Controls`): their
value is the rung index (`paths` 1 is rung 0, 500 rung 25).

| Case id | What | Reported (gate, manual check 3) |
|---|---|---|
| `l6-drag-p-default` | drag p at `l6done(500, 200)` (the preview, rule 1) | work per update, p95 (<= 82.1 ms, LAB02's recorded Binomial p drag; a miss is DEC-68's residual); release to settled; last input / release to final draw |
| `l6-release-p-default` | the same drag, its value the release to the final draw (the refill) | release to final draw (<= 500 ms, ENG-61) |
| `l6-drag-p-max` | drag p at `l6done(10 000, 500)` | as `l6-drag-p-default` (p95 <= 82.1 ms) |
| `l6-drag-steps-max` | drag steps (holds) from K = 1 at M = 500 over the whole slider, up to K = 10 000 (t stays 1) | as above (p95 <= 82.1 ms) |
| `l6-playback-64x-default` | 64x playback from Restart at p = 0.5, M = 500, K = 2 000 (at K = 500 a 64x run lasts 0.3 s; the hold frame's advance is the defaults') | work per frame, p95 (reported; above 33 ms it is rule 2's named residual); the items per hold frame (progress reached x M over the draws after Play) and the hold frame's .NET share (with `--samples`); the `GridMaxPoints` choice is read from its draw share |
| `l6-seed-default` | 3 New seed clicks at the default (`kind: 'hold'`) | as `l5-seed-default`; `later` read against the same session's `l5-seed-default` (run both in one invocation) |
| `l6-step-max` | 25 Step clicks from t = 5 000 at K = 10 000, M = 500 (3 warm-up) | click to draw, p95 (reported against 100 ms, ENG-62); the .NET share of the snapshot and theory from the breakdown (with `--samples`) |
| `l6-reopen-default` | a same-page navigation from a live default page to the default with `s=7` | navigation to final draw (<= 1 100 ms), the longest task (<= 950 ms) |
| `l6-ns-paths-{100k,250k,500k,1m,2m}` | N*: a paths flick from 1 to 500 from `steps=K&paths=1&t=K`, K = 200, 500, 1 000, 2 000, 4 000 (every new walk filled to the progress) | last input to final draw (pass at <= 500 ms), the frames between, the longest task |
| `l6-ns-p-{100k,250k,500k,1m,2m}` | N*: a short p drag 0.5 -> 0.55 with its release (a flick) from `l6done(K, 500)` at the same K | release to final draw (pass at <= 500 ms; the input's own preview frame is drag cost, gated by `l6-drag-p-*`), the frames between, the longest task |
| `l6-memory-default` | memory at x1: the default (the baseline) | as `l2-memory-*`; JS heap plus .NET linear memory <= 256 MB (ENG-65) |
| `l6-memory-growth` | the four-step growth: K through its rungs 1 -> 10 000 at M = 500 (run to the end at every stop), then (K 5 000, M 1 000), (K 2 500, M 2 000), (K 1 000, M 5 000), K lowered before M is raised | as above, the peak over all steps |

N* is probed at x6, both cases per probe, the worse deciding, at most three probes: 500 000
(`l6-ns-*-500k`) first; on a pass 1 000 000, then 2 000 000; on a fail the fallbacks 250 000, then
100 000 if 250 000 fails. 5 000 000 is never probed (no case); a fail at 100 000 is a finding
(the level is then 100 000, DEC-53's floor). `Lab06.WorkWarningLevel` is the largest passing size.
For example:

```
node measure.mjs http://localhost:5099 --build "Release publish, Production" --throttles 6 --cases "^l6-ns-(paths|p)-500k$"
node measure.mjs http://localhost:5099 --build "Release publish, Production" --throttles 6 --cases "^l[56]-seed-default$"
node measure.mjs http://localhost:5099 --throttles 1 --cases "^l6-memory-"
```

## LAB07 cases

The `l7-` cases (spec Q-024, manual checks 3 and 4) drive `/labs/monte-carlo` through LAB07's
link keys (`n` (N, the points), `est` (`hit`, `mean`), `reps` (R, the replicates), `s`, `t`; `t`
counts points). The defaults are N = 20 000, hit or miss, R = 5; the product limit is
N x R <= 5 000 000, at which the n and reps sliders stop. They settle as the LAB02 to LAB06 cases
do. A query without `t` opens at progress 0, so every case sets `t`, most at t = N through
`l7done(N, R)` = `n=N&reps=R&t=N`; `L7_DEFAULT` is `l7done(20 000, <the default reps of Q-023 R1's
row for the level>)`, 5 at the initial level 100 000 (`L7_DEFAULT_REPS`, retuned with the level).
The `n` and `reps` sliders move on 1-2-5 ladders (`Lab07Controls`): their value is the rung index
(`reps` 1 is rung 0, 1 000 rung 9).

| Case id | What | Reported (gate, manual check 3) |
|---|---|---|
| `l7-switch-estimator-default` | 6 estimator clicks (hit or miss <-> mean value) at the default, t = N (`kind: 'hold'`; it fills nothing, R2) | the morph frames, p95 (<= 70.3 ms; a miss is DEC-68's residual) |
| `l7-drag-n-max` | drag n (holds) from about 1 000 (the slider's middle) at R = 1 000 up to the product stop at 5 000, t = 1 000 | work per update, p95 (<= 82.1 ms; a miss is DEC-68's residual); release to settled |
| `l7-playback-1x-default` | 1x playback from Restart at the default (`speed: 1`) | work per frame, p95 (<= 33 ms) |
| `l7-playback-16x-default` | 16x playback from Restart at the default (`speed: 16`) | work per frame, p95 (reported); the items per hold frame (progress reached x R over the draws after Play) and the hold frame's .NET share (with `--samples`); a hold frame above 33 ms is rule 2's named residual |
| `l7-scrub-back-long` | the scrubber flicked from t = 1 000 000 back to about 100 000 at `n=1000000&reps=1` (within `near`, 5 000 points: a pixel spans over 1 000 points); the raster rebuilt from its checkpoint. The scrubber's width follows its progress label, so the flick presses the thumb at the end of the measured page's scrubber (`fromEnd`: `box.x + box.width - 8`), not at the calibrated x | last input to final draw (reported against 100 ms, ENG-62), the frames between, the longest task |
| `l7-seed-default` | 3 New seed clicks at the default (`kind: 'hold'`) | as `l5-seed-default`; `later` read against the same session's `l5-seed-default` (run both in one invocation) |
| `l7-seed-long` | 3 New seed clicks at `n=1000000&reps=5&t=1000000` (R1's check) | click to final draw (`valueKey: 'toFinal'`; within 500 ms of the input, ENG-61, else a finding); the items per hold frame (N x R over the fill's frames, the median click) and the hold frame's .NET share (rule 2's R 5 reading) |
| `l7-seed-r1-{100k,200k,500k,1m}` | 3 New seed clicks at `n=P&reps=1&t=P` | as `l7-seed-long`: at 100 000 rule 2's R 1 hold reading; at the level found, the `try-long-run` state's hold (R1; on a miss `try-long-run`'s n and `many-points` go down one rung) |
| `l7-reopen-default` | a same-page navigation from a live default page to the default with `s=7` | navigation to final draw (<= 1 100 ms), the longest task (<= 950 ms), the hold frames; on a miss the pre-agreed `StandInMaxDots` fallback is re-measured once; read with the same session's `l5-reopen-default` as the control |
| `l7-ns-reps-{100k,200k,500k,1m}` | N*: a reps flick from 1 to 1 000 from `n=P/1000&reps=1&t=P/1000`, P = 100 000, 200 000, 500 000, 1 000 000 (every new replicate filled to the progress; an n flick fills nothing in LAB07) | last input to final draw (pass at <= 500 ms), the frames between, the longest task |
| `l7-memory-default` | memory at x1: the default (the baseline) | as `l2-memory-*`; JS heap plus .NET linear memory <= 256 MB (ENG-65) |
| `l7-memory-growth` | the two-step growth: n 5 000 at R = 1 000 (filled to t = N), then R lowered to 5, then n raised to 1 000 000 and run to its end; R lowered before n is raised (the product stop); the n step calibrated at `l7done(5 000, 5)` | as above, the peak over all steps |

N* is probed at x6, at most three probes, 3 repeats: 200 000 (`l7-ns-reps-200k`) first; on a pass
500 000, then 1 000 000; on a fail the one fallback, 100 000. `Lab07.WorkWarningLevel` is the
largest passing probe; a fail at 100 000 is a finding. For example:

```
node measure.mjs http://localhost:5099 --build "Release publish, Production" --throttles 6 --cases "^l7-ns-reps-200k$"
node measure.mjs http://localhost:5099 --build "Release publish, Production" --throttles 6 --cases "^l[57]-(seed-default|reopen-default)$"
node measure.mjs http://localhost:5099 --build "Release publish, Production" --throttles 6 --cases "^l7-seed-(long|r1-100k)$" --samples
node measure.mjs http://localhost:5099 --throttles 1 --cases "^l7-memory-"
```

## LAB08 cases

The `l8-` cases (spec Q-029, manual check 3) drive `/labs/bachelier-and-brownian-motion` through
LAB08's link keys (`s0`, `sigma`, `nu`, `horizon`, `steps` (K), `paths` (M), `gbm`, `incr`, `s`,
`t`; `t` counts steps). The defaults are K = 250, M = 1 000. They settle as the LAB02 to LAB07 cases
do. A query without `t` opens at progress 0, so every case but the playback one sets `t`, most at
t = K through `l8done(K, M)` = `steps=K&paths=M&t=K`; `L8_DEFAULT` is `l8done(250, 1000)`. The
`paths` slider moves on LAB06's ladder (`L6_PATHS_LADDER`): its value is the rung index.

| Case id | What | Reported (gate, manual check 3) |
|---|---|---|
| `l8-drag-sigma-default` | drag sigma at `l8done(250, 1000)` | work per update, p95 (<= 33 ms; a miss is DEC-68's residual, accepted, DEC-180); the canvas draw share of a frame; release to settled |
| `l8-drag-horizon-default` | drag the horizon T at `l8done(250, 1000)` | as above |
| `l8-drag-sigma-gbm-default` | the sigma drag with `gbm=on` | reported; the draw share recorded |
| `l8-playback-64x-default` | 64x playback from Restart at `steps=250&paths=1000&t=0` | work per frame (reported); the items per hold frame and the hold frame's .NET share (with `--samples`) |
| `l8-seed-default` | 3 New seed clicks at the default (`kind: 'hold'`) | the hold frames; final draw <= 500 ms (ENG-61) |
| `l8-step-max` | 25 Step clicks at `steps=1000&paths=5000&t=500` | click to draw, reported against 100 ms (ENG-62) |
| `l8-reopen-default` | a same-page navigation from a live default page to the default with `s=7` | navigation to final draw (<= 1 100 ms), the longest task (<= 950 ms), as `l4-reopen-default` |
| `l8-ns-{paths,seed,shrink}-{100k,250k,500k}` | N*: at t = K, a paths flick 1 -> M, 3 New seed clicks, and a paths shrink M -> M/2 (it re-folds), for 100 000 (K 250, M 400), 250 000 (K 250, M 1 000) and 500 000 (K 500, M 1 000) | last input to final draw (pass at <= 500 ms), the worst of the three deciding |
| `l8-memory-max` | memory at x1: K = 1 000, M = 5 000, t = K | as `l2-memory-*`; JS heap plus .NET linear memory < 256 MB (ENG-65) |

The reference `l6-drag-p-default` is run in the same invocation as the LAB08 drags.

N* is probed at x6, median of 3, at most two probes: 250 000 first; on a pass 500 000, on a fail
100 000. `Lab08.WorkWarningLevel` is the largest passing size; a fail at both is a finding (DEC-53's
floor, 100 000). For example:

```
node measure.mjs http://localhost:5099 --build "Release publish, Production" --throttles 6 --cases "^l8-ns-.*-250k$"
node measure.mjs http://localhost:5099 --build "Release publish, Production" --throttles 6 --cases "^l8-drag-|^l6-drag-p-default$"
node measure.mjs http://localhost:5099 --throttles 1 --cases "^l8-memory-"
```

## LAB09 cases

The `l9-` cases (spec Q-031, manual check 3) drive `/labs/sharpe-and-the-capm` through LAB09's link
keys (`mx`, `sx`, `beta`, `alpha`, `se`, `rf`, `n`, `raw`, `s`, `t`; `t` counts periods). The default
is n = 120. A query without `t` opens at progress 0, so every case but the playback one sets `t = n`
through `l9done(n)` = `n=n&t=n`. The `n` slider moves on the panel's ladder (`L9_N_LADDER`): its value
is the rung index.

| Case id | What | Reported (gate, manual check 3) |
|---|---|---|
| `l9-drag-beta-default` | drag beta at `l9done(120)` | work per update, p95 (<= 33 ms; a miss is DEC-68's residual, DEC-180) |
| `l9-drag-se-default` | drag s_eps at `l9done(120)` | as above |
| `l9-drag-beta-max` | drag beta at `l9done(2000)` | reported |
| `l9-flick-n-max` | an n flick 3 -> 2 000 at t = n | last input to final draw (<= 500 ms, ENG-61; R1) |
| `l9-seed-max` | 3 New seed clicks at `l9done(2000)` (`kind: 'hold'`) | final draw <= 500 ms (ENG-61; R1) |
| `l9-playback-64x-default` | 64x playback from Restart at `n=120&t=0` | work per frame (reported) |
| `l9-step-max` | 25 Step clicks at `n=2000&t=1000` | click to draw, reported against 100 ms (ENG-62) |
| `l9-reopen-default` | a same-page navigation from a live default page to the default with `s=7` | reported against `l4-reopen-default` |
| `l9-ns-{n,seed}-{1200,600,360}` | N* probes below 2 000: an n flick 3 -> n and 3 New seed clicks at t = n | last input to final draw (pass at <= 500 ms) |
| `l9-memory-max` | memory at x1: n = 2 000, t = n | as `l8-memory-max`; JS heap plus .NET linear memory < 256 MB (ENG-65) |

The reference `l8-drag-sigma-default` is run in the same invocation as the LAB09 drags. If both
2 000 cases (`l9-flick-n-max`, `l9-seed-max`) pass, `Lab09.WorkWarningLevel` stays 2 000; on a fail the
N* probes are bisected downwards on the `n` ladder. For example:

```
node measure.mjs http://localhost:5099 --build "Release publish, Production" --throttles 6 --cases "^l9-drag-|^l8-drag-sigma-default$"
node measure.mjs http://localhost:5099 --build "Release publish, Production" --throttles 6 --cases "^l9-(flick|seed)-"
node measure.mjs http://localhost:5099 --throttles 1 --cases "^l9-memory-"
```

## LAB10 cases

The `l10a-` (Price tab) and `l10b-` (Monte Carlo tab) cases (spec Q-035, Performance) drive
`/labs/black-scholes-and-replication` (`PAGE10`) through LAB10's link keys (`tab`, `maturity`, `sigma`,
`paths`, `s`, `t`; on the Monte Carlo tab `t` counts paths). The default is N = 20 000; every `l10b-` case
but the tab switch sets `t = N` through `l10done(N)` = `tab=monte-carlo&paths=N&t=N`. The `paths` slider
moves on the 1-2-5 ladder (`L10_PATHS_LADDER`): its value is the rung index.

| Case | Setup | Measures |
|---|---|---|
| `l10a-drag-maturity-default` | drag maturity on the Price tab (`tab=price`) | work per update, p95 (<= 33 ms; a miss is DEC-68's residual, DEC-180) |
| `l10b-drag-sigma-default` | drag sigma at `l10done(20000)` | as above |
| `l10b-seed-default` | 3 New seed clicks at `l10done(20000)` (`kind: 'hold'`) | final draw <= 500 ms (ENG-61) |
| `l10b-tab-switch-default` | clicks on `#lab10-tab-monte-carlo` and `#lab10-tab-price` from the defaults | click to final draw <= 500 ms |
| `l10b-reopen-default` | a same-page navigation from the default to the default with `s=7` | reported against `l4-reopen-default` in the same session |
| `l10b-ns-{paths,seed,sigma}-{20000,50000,100000,200000}` | N* probes: a `paths` flick 1 -> N, 3 New seed clicks, a sigma release, at t = N | last input to final draw (pass at <= 500 ms) |
| `l10b-memory-max` | memory at x1: N = 200 000, t = N | JS heap plus .NET linear memory < 256 MB (ENG-65) |

N* follows Q-029's method on the 1-2-5 ladder from 20 000 (DEC-53's floor rule applied to paths): the
worst of the three probes decides. For example:

```
node measure.mjs http://localhost:5099 --build "Release publish, Production" --throttles 6 --cases "^l10[ab]-drag-|^l10b-seed-|^l10b-tab-"
node measure.mjs http://localhost:5099 --build "Release publish, Production" --throttles 6 --cases "^l10b-reopen-|^l4-reopen-default$"
node measure.mjs http://localhost:5099 --build "Release publish, Production" --throttles 6 --cases "^l10b-ns-.*-20000$"
node measure.mjs http://localhost:5099 --throttles 1 --cases "^l10b-memory-"
```

### LAB10 Hedging cases

The `l10c-` cases (spec Q-036, Performance) drive the Hedging tab. `l10cdone(M)` =
`tab=hedging&hpaths=M&t=252` is a run at T = 1 (252 steps) with M paths; `hvol=own` frees `sigmah`. The
`hpaths` slider is the first eleven rungs of the 1-2-5 ladder (`L10_HPATHS_LADDER`, 1..2 000): its value is
the rung index. Before the N* probes the ms per 10 000 hedge path-steps at x6 is reported and sets
`HedgeItemWeight`.

| Case | Setup | Measures |
|---|---|---|
| `l10c-drag-sigmah-default` | drag sigma_h at `l10cdone(100)&hvol=own` (M 100, the default; `L10C_DEFAULT_M`) | work per update, p95 (<= 33 ms; a miss is DEC-68's residual, DEC-180); release to final draw <= 500 ms (ENG-61) |
| `l10c-rebal-switch-default` | clicks on the Rebalancing choice at `l10cdone(100)` | first draw of the morph <= 100 ms after the click (ENG-62) |
| `l10c-rebal-final-default` | the same clicks at `l10cdone(100)`, the first a warm-up (`kind: 'hold'`, `valueKey: 'toFinal'`) | final draw of the morph <= 100 ms + `MorphMs` = 300 ms (`MorphMs` = 200, `wwwroot/js/lab-stage/core.js`) |
| `l10c-seed-default` | 3 New seed clicks at `l10cdone(100)` (`kind: 'hold'`) | final draw <= 500 ms (ENG-61) |
| `l10c-playback-1x-default` | 1x playback from Restart at `tab=hedging&hpaths=100&t=0` | work per frame, p95 <= 33 ms |
| `l10c-playback-64x-max` | 64x playback from Restart at M 2 000, t = 0 | reported; the items per hold frame |
| `l10c-step-max` | 25 Step clicks at M 2 000, T 3, t = 378 | click to draw, reported against 100 ms (ENG-62) |
| `l10c-ns-{hpaths,seed,sigmah}-{100,200,500,1000,2000}` | N* probes at t = 252 (T = 1): an `hpaths` flick 1 -> M, 3 New seed clicks, a sigma_h release with `hvol=own` | last input to final draw (pass at <= 500 ms), the worst of the three deciding; from M 500, then 1 000 and 2 000 on a pass, 200 and 100 on a fail |
| `l10c-memory-max` | memory at x1, one repeat: tab B at N 200 000, t = N, then a same-page navigation to tab C at M 2 000, T 3, t = 756 | JS heap plus .NET linear memory < 256 MB (ENG-65) |

```
node measure.mjs http://localhost:5099 --build "Release publish, Production" --throttles 6 --cases "^l10c-(drag|rebal|seed|playback|step)-"
node measure.mjs http://localhost:5099 --build "Release publish, Production" --throttles 6 --cases "^l10c-ns-.*-500$"
node measure.mjs http://localhost:5099 --throttles 1 --cases "^l10c-memory-"
```

## LAB11 cases

The `l11-` cases (spec Q-038, Performance) drive `/labs/dupire-and-local-volatility` (`PAGE11`) through
LAB11's link keys (`sigma0`, `skew`, `curv`, `slope`, `noise`, `smooth`, `tstar`, `surface`, `s`; the
surface is `local`, `price`, `implied`, `recovered` (the default) or `error`). LAB11 has no progress and no
playback bar, so its done-condition is the stage live with the skew slider enabled
(`body:has([data-stage-live]):has(#lab11-skew-range:not([disabled]))`, `L11_LIVE`) and then settled, and the
default is the page without a query. Release, Production, x6, median of 3; no timing is asserted before
measurement.

| Case | Setup, what it does | Reported / gate |
|---|---|---|
| `l11-load-default` | load at the defaults | longest task before live, load to final draw: recorded |
| `l11-drag-skew-default` | drag skew at the defaults | work per update, p95 (<= 33 ms; a miss is DEC-68's residual, DEC-180) |
| `l11-drag-sigma0-default` | drag sigma0 at the defaults | as above |
| `l11-drag-noise-default` | drag skew at `noise=0.01` | as above |
| `l11-drag-implied-surface` | drag skew at `surface=implied` (the one held surface) | as above |
| `l11-drag-tstar-default` | drag T* at the defaults | p95 <= 33 ms; allocation and GC recorded (a miss: Q-037 amendment, shared arrays) |
| `l11-release-skew-default` | skew release at the defaults | last input to final draw <= 500 ms (ENG-61; a miss is a finding for tech-lead) |
| `l11-surface-switch` | clicks on the surface selector (`kind: 'hold'`, `valueKey: 'toFinal'`): Implied, Local, Prices, Error, Recovered | click to final draw <= 500 ms |
| `l11-reopen-default` | a same-page navigation from the defaults to `noise=0.01` | navigation to final draw <= 1 100 ms |
| `l11-reopen-menu` | the bare path, the Implied surface, then the Labs menu's LAB11 link (back to the defaults, spec Q-053 B2) | as `l11-reopen-default`, from the click |
| `l11-memory` | memory at x1 at the defaults | JS heap plus .NET linear memory < 256 MB (ENG-65) |

```
node measure.mjs http://localhost:5099 --build "Release publish, Production" --throttles 6 --cases "^l11-(load|drag|release|surface|reopen)-"
node measure.mjs http://localhost:5099 --throttles 1 --cases "^l11-memory$"
```

## LAB12 cases

The `l12-` cases (spec Q-043, Performance) drive `/labs/carr-madan-and-fft-pricing` (`PAGE12`) through
LAB12's link keys (`s0`, `rate`, `sigma`, `maturity`, `n`, `eta`, `damping`, `quad`, `interp`, `paths`, `kstar`, `s`;
no `t`). LAB12 has no progress and no playback bar, so its done-condition is the stage live with the sigma
slider enabled (`body:has([data-stage-live]):has(#lab12-sigma-range:not([disabled]))`, `L12_LIVE`) and then
settled (the settle includes the timing measurement frames), and the default is the page without a query.
The controls are `#lab12-<id>-range`; the n slider moves on rungs 6..16 (rung = n - 6), the paths slider on
1 000, 2 000, 5 000, 10 000, 20 000, 50 000, 100 000, 200 000 (the value is the rung index). LAB12 has no
seed control, so there is no seed case. Release, Production, x6, median of 3; no timing is asserted before
measurement. The reference for the sigma drag is `l8-drag-sigma-default`.

| Case | Setup, what it does | Reported / gate |
|---|---|---|
| `l12-drag-sigma-n12`, `l12-drag-damping-default`, `l12-drag-kstar-default` | drag at the defaults | work per update, p95 (<= 33 ms; a miss is DEC-68's residual, DEC-180) |
| `l12-drag-sigma-n16`, `l12-drag-damping-n16` | drag at `n=16` | reported (a drag above `GridWarningExponent` rebuilds the strip each frame) |
| `l12-drag-sigma-paths-max` | sigma drag at `paths=` env `L12_PATHS_MAX` (default 200 000), n 12 | reported |
| `l12-grid-change` | flick n 12 -> 16 | last input to final draw, reported against 500 ms |
| `l12-timings-n16` | load at `n=16`, settle, then wait until the timing readouts show their measurement and settle again | longest task after the final draw (the measurement frames, which draw nothing), against ENG-62 |
| `l12-reopen-default` | a same-page navigation from the defaults to `s=7` | navigation to final draw <= 1 100 ms |
| `l12-ns-paths-{50000,100000,200000}` | at n 12, a `paths` flick 1 000 -> P | last input to final draw <= 500 ms; `WorkWarningLevel` = the largest passing P |
| `l12-ns-sigma-{50000,100000,200000}` | at n 12 and paths P, a sigma release | as above |
| `l12-ns-n-{13,14,15,16}` | an `n` flick 12 -> n at the default paths | <= 500 ms; `GridWarningExponent` = the largest passing n |
| `l12-ns-ndrag-sigma-{13,14,15,16}` | sigma drag at `n=<n>` | reported at each probed n |
| `l12-ns-corner-paths`, `l12-ns-corner-sigma` | at (paths, n) = env `L12_CORNER_PATHS`, `L12_CORNER_N` (default 200 000, 16): a `paths` flick 1 000 -> paths, and a sigma release | each <= 500 ms; on a fail the paths level is lowered first |
| `l12-memory-max` | memory at x1, `n=16&paths=200000` | JS heap plus .NET linear memory < 256 MB (ENG-65) |

```
node measure.mjs http://localhost:5099 --build "Release publish, Production" --throttles 6 --cases "^l12-(drag|grid|timings|reopen)-|^l8-drag-sigma-default$"
node measure.mjs http://localhost:5099 --build "Release publish, Production" --throttles 6 --cases "^l12-ns-(paths|sigma)-"
node measure.mjs http://localhost:5099 --build "Release publish, Production" --throttles 6 --cases "^l12-ns-(n|ndrag-sigma)-"
L12_CORNER_PATHS=100000 L12_CORNER_N=15 node measure.mjs http://localhost:5099 --throttles 6 --cases "^l12-ns-corner-"
node measure.mjs http://localhost:5099 --throttles 1 --cases "^l12-memory-max$"
```

## Breakdown

After the table the script prints, per throttle, the mean main-thread time per update by
category: input dispatch, animation frame (`Frame` and the draw), other script, style/layout/
paint/composite, V8 GC and task overhead. With `--samples` the V8 sampler is on and script time is
split by its source: Blazor's JS (event dispatch, applying render batches), .NET (wasm and
`dotnet.*.js`), the stage module (`lab-stage.js`, `lab-stage/core.js` and `lab-stage/kinds/*.js`: interop and canvas draw), and .NET GC when the
wasm carries function names. The sampler adds overhead: take the p95 columns from a run without
it, the breakdown from a run with it. A trace too large for one string (V8's limit, about 512 MB:
a long drag at x6, a hold with the sampler) is read event by event from its buffer, with the same
events, so its numbers do not change. A case that throws still closes its page.

With `--longest` the script also prints, for every click of a discrete change, the start of the
window it used (the click's own task or, without one, the dispatch, and how far before the dispatch
it lies) and which task was the longest in that window: its duration, when it started after the
window start, whether it ran an animation frame, how many tasks in the window exceeded 33 ms (one x6
frame), and its time by category.

.NET time is one bucket: the interpreted runtime runs every managed method inside the same
interpreter functions, so neither the sampler nor the trace can tell Blazor's render of one
component from the engine's `Retarget`/`Fill`/`Snapshot`, the chart model or `Pack` without a
hook in the page, and the page has none. The split by component is read from where the time
falls (input dispatch is Blazor's event and render; the animation frame is `Frame`) and from
which components the change renders.

## Running it

Once, in this folder: `npm ci` (needs network access; `node_modules/` is git-ignored).

1. Start the system: `dotnet run --project src/Host/Kmg.Lumini.AppHost`. In the Aspire dashboard
   (its URL is printed at start) the `quantbff` resource lists its endpoint, for example
   `http://localhost:5098`; that is `<baseUrl>`. Quant.Bff references only the shared cache (it
   reads the offered languages there since Q-058, and does not wait for it), so
   `dotnet run --project src/Quant/Kmg.Lumini.Quant.Bff --launch-profile http` with
   `ConnectionStrings__cache` set, as in step 2, alone serves the same page on
   `http://localhost:5098`.
2. For the numbers that go into a spec, measure a Release publish (interpreted, no AOT) on
   Production, as Q-006 did: `dotnet publish src/Quant/Kmg.Lumini.Quant.Bff -c Release -o <dir>`,
   then run `<dir>/Kmg.Lumini.Quant.Bff.exe --urls http://localhost:5099 --contentRoot <dir>`
   with `ASPNETCORE_ENVIRONMENT=Production` and the cache's connection string,
   `ConnectionStrings__cache="localhost:6379,abortConnect=false"` (a Redis or Valkey there; with
   none, `abortConnect=false` lets it start, serving English only). Start it with `--contentRoot <dir>` or from inside
   `<dir>`: started from any other folder it serves every static asset with 0 bytes, the browser's
   SRI check blocks `theme.js` and `motion.js`, and the page never goes live. In a fresh worktree `dotnet publish` alone leaves
   `css/app.css` out of the static web assets endpoints: the page then gets a 404 for its
   stylesheet and runs unstyled, which invalidates the measurement. So run `dotnet build
   src/Quant/Kmg.Lumini.Quant.Bff -c Release` before the publish, and before measuring check that
   `<url>/css/app.css` returns 200, for example `curl -sI http://localhost:5099/css/app.css`.
3. In this folder:

   ```
   node measure.mjs http://localhost:5099 --build "Release publish, Production"
   node measure.mjs http://localhost:5099 --build "Release publish, Production" --samples --throttles 1,6
   ```

   `--longest` adds the longest-task detail per click (see *Breakdown*); `--cases <regex>` runs a subset (for example `--cases "drag-.*-100k"`), `--throttles 1,6`
   other rates, `--json <file>` keeps every number, `--headed` uses a visible window (real
   vsync).

A full LAB01 run (21 cases x 3 throttles) takes several minutes, most of it at x6; the LAB02 cases
(`--cases "^l2-"`) take longer, since each 5 M fill takes hundreds of frames.

## Results

The script prints the commit it ran from (with a note when the working tree has changes), the
build label, the browser and the GPU, then a Markdown table of every case at every throttle and
the breakdown tables. Those go into the spec that asked for the measurement (Q-009: *Acceptance*,
manual check 2), with the commit; nothing is committed here.

## LAB13 cases

The `l13-` cases (spec Q-064, manual check 3) drive `/labs/joint-distributions-covariance-and-correlation`
(`PAGE13`) through LAB13's link keys (`family`, `rho`, `sx`, `sy`, `n`, `x0`, `z`, `ellipse`, `s`, `t`; `t`
counts points). The default is n = 500. A query without `t` opens at progress 0, so every case but the
playback one sets `t = n` through `l13done(n)` = `n=n&t=n`. The `n` slider moves on the panel's ladder
(`L13_N_LADDER`, 2 to 5 000): its value is the rung index. The independent-pair switch is `#lab13-z`.
The done-condition is the stage live with the rho slider enabled (`L13_LIVE`), then settled.

| Case id | What | Reported (gate, manual check 3) |
|---|---|---|
| `l13-drag-rho-default`, `l13-drag-sx-default` | drag rho, sigma_x at `l13done(500)` | work per update, p95 (<= 33 ms; a miss is DEC-68's residual, DEC-180) |
| `l13-drag-rho-max` | drag rho at `l13done(5000)` | reported; above about 2x `l13-drag-rho-default` the profile splits fold from packing and a lower ENG-64 `MaxPoints` is a finding for tech-lead |
| `l13-flick-n-max` | an n flick 2 -> 5 000 at t = n | last input to final draw (<= 500 ms, ENG-61; R1) |
| `l13-seed-max` | 3 New seed clicks at `l13done(5000)` (`kind: 'hold'`) | final draw <= 500 ms; with `l13-flick-n-max` decides `WorkWarningLevel` (both pass: 5 000 stays) |
| `l13-playback-64x-default` | 64x playback from Restart at `n=500&t=0` | work per frame (reported) |
| `l13-toggle-z-max` | 3 clicks of the z switch at `l13done(5000)` | reported (the morph of the same points) |
| `l13-step-max` | 25 Step clicks at `n=5000&t=2500` | click to draw, reported against 100 ms (ENG-62) |
| `l13-reopen-default` | a same-page navigation from a live default page to the default with `s=7` | reported against `l9-reopen-default` |
| `l13-ns-{n,seed}-{2000,1000,500}` | N* probes below 5 000: an n flick 2 -> n and 3 New seed clicks at t = n | last input to final draw (pass at <= 500 ms); N* by bisection on the ladder |
| `l13-memory-max` | memory at x1: n = 5 000, t = n | as `l9-memory-max`; JS heap plus .NET linear memory < 256 MB (ENG-65) |

## LAB14 cases

The `l14-` cases (spec Q-066, *Acceptance*) drive `/labs/linear-regression-and-least-squares`
(`PAGE14`) through LAB14's link keys (`b0`, `b1`, `noise`, `h`, `n`, `c0`, `c1`, `extra`, `xo`, `yo`,
`squares`, `reverse`, `s`, `t`; `t` counts points). The default is n = 50. Every case sets `t = n`
through `l14done(n)` = `n=n&t=n`. The `n` slider moves on the panel's ladder (`L14_N_LADDER`, 3 to
1 000, `Lab14Controls.PointsLadder`): its value is the rung index. The done-condition is the stage
live with the b1 slider enabled (`L14_LIVE`), then settled.

The canvas drags are the scenario kind `canvasDrag`: the pointer is pressed at a data point of the
stage canvas's `data-plot-box`, which the regression kind writes for this script only (JSON in CSS
px from the canvas's top-left corner, `{scatter: {x, y, w, h, xMin, xMax, yMin, yMax}, map: {...}
or null}`), after the page is scrolled to put that point mid-viewport, then moved 20 warm-up and
120 measured steps 16 ms apart and released. The right trial handle is pressed at (2, c0 + 2 c1) on
the scatter and moved vertically by 20 % of the plot's height; the SSE map's trial point at (c0, c1)
on the map, moved in a figure of eight over 20 % of the map's width and height; both at the default
trial line c0 = c1 = 0 (`L14_TRIAL`). A press that misses the handle (the canvas's cursor is not
`grabbing`) fails the case. The numbers are a slider drag's, read between `pointermove` dispatches.
With `countDrags` the script wraps `LabStageBridge.StageDrag` from outside (through the protocol, as
it reads memory) so that every call leaves a `perf-stage-drag` mark, and reports the calls per
animation frame of the measured moves, mean and max (core.js coalesces the moves to one per frame).

| Case id | What | Reported (gate, spec Q-066 *Acceptance*) |
|---|---|---|
| `l14-drag-c1-default` | drag the c1 slider at `l14done(50)` | work per update, p95 (<= 33 ms; a miss is DEC-68/DEC-180's residual) |
| `l14-drag-handle-default` | `canvasDrag` of the right trial handle at `l14done(50)` | as above; StageDrag calls per frame, mean / max |
| `l14-drag-handle-max` | `canvasDrag` of the right trial handle at `l14done(1000)` | as above |
| `l14-drag-map-default`, `l14-drag-map-max` | `canvasDrag` of the SSE map's trial point at `l14done(50)`, `l14done(1000)` | as above |
| `l14-drag-yo-max` | drag the y_o slider at `extra=on&n=1000&t=1000` (Q-065 R1) | as above |
| `l14-flick-n-max` | an n flick 3 -> 1 000 at t = n | last input to final draw (<= 500 ms, ENG-61; R1) |
| `l14-seed-max` | 3 New seed clicks at `l14done(1000)` (`kind: 'hold'`) | final draw <= 500 ms; with `l14-flick-n-max` decides `WorkWarningLevel` (both pass: 1 000 stays) |
| `l14-ns-{n,seed}-{500,200,100}` | N* probes below 1 000: an n flick 3 -> n and 3 New seed clicks at t = n | last input to final draw (pass at <= 500 ms); N* by bisection on the ladder |

For example:

```
node measure.mjs http://localhost:5099 --build "Release publish, Production" --throttles 6 --cases "^l14-drag-"
node measure.mjs http://localhost:5099 --build "Release publish, Production" --throttles 6 --cases "^l14-(flick|seed)-"
```

## LAB15 cases

The `l15-` cases (spec Q-069, *Review-round measurement*; TL-10) drive
`/labs/heston-and-stochastic-volatility` (`PAGE15`) through LAB15's link keys (`tab`, `s0`, `rate`,
`v0`, `theta`, `kappa`, `xi`, `rho`, `maturity`, `kstar`, `paths`, `steps`, `s`; no `t`). LAB15 has
no progress and no playback bar, so its done-condition is the stage live with the s0 slider enabled
(`L15_LIVE`), then settled, as LAB12's; the default is the page without a query. The controls are
`#lab15-<id>-range`. The corner is `v0=0.0025&theta=0.0025&kappa=0.1&xi=1.5&rho=-0.95` at
`maturity=3` and `maturity=0.1` (`l15corner`). The page ships no hook, so no work item is timed
alone: a model drag frame fills the 40 maturity items up to `SmileCharacteristicFunctionsPerFrame`
and never the surface, and the release fills the rest and then the surface. The xi drags move over a
`span` of the slider that keeps the state near the defaults (10 %..30 %, xi about 0.16..0.46) or the
corner (80 %..100 %, xi about 1.2..1.5); rho's 0.05 step gives too few input events for the warm-up.

Every `l15-` case sets `frameWork`: besides the work per update it reports the work of each
animation frame of the measured moves (`frames`, p50, p95, max), since a LAB15 frame can be longer
than the moves' gap and one update then spans several frames. Every drag also reports the longest
top-level task from the release to the final draw (`releaseLongest`, the release's own fill frame).
Release, Production, x6, median of 3.

| Case | Setup, what it does | Reported |
|---|---|---|
| `l15-drag-s0-default` | s0 drag at the defaults: fills nothing on Smile | frame work p50, p95: the frame's other work |
| `l15-drag-xi-default` | xi drag at the defaults (40 maturity items, 7 973 phi a frame) | frame work p50, p95 (the fill under the ceiling); release to final draw; longest task release to final (the surface item) |
| `l15-drag-xi-corner-t3`, `l15-drag-xi-corner-t01` | xi drag at the corner, T 3 and T 0.1: each frame fills up to the ceiling, the smile and term structure held | as above; release to final draw against 500 ms |

```
node measure.mjs http://localhost:5099 --build "Release publish, Production" --throttles 6 --cases "^l15-"
```

### LAB15 Paths cases

The `l15p-` cases (spec Q-070, rule 7) drive the Paths tab (`tab=paths`) by Q-029's method at x6.
On Paths the progress `t` counts paths, so every case opens settled at `t = paths`
(`l15pdone(paths, steps, maturity)`). Each of the four corners (steps per year 252 and 504,
`maturity` 1 and 3) has four cases; `{tag}` is `s{steps}-t{maturity}`. They decide the three caps
and `SmileItemWeight` (ENG-61/62); the seed change, cold click included, decides
`PathsWorkWarningLevel` (no paths flick: on Paths `t` counts paths and a flick fills none); the
worst-corner fill time (20 000 x 1 512) goes in the spec's *Review*.

| Case | Setup, what it does | Reported |
|---|---|---|
| `l15p-seed-default-{tag}` | 3 New seed clicks at the default 100 paths (`kind: 'hold'`) | final draw (<= 500 ms) |
| `l15p-seed-{tag}` | 3 New seed clicks at 20 000 paths (`kind: 'hold'`) | final draw (<= 500 ms) |
| `l15p-release-xi-{tag}` | xi drag at 20 000 paths, read for its release (`releaseToFinal`) | release to final draw (<= 500 ms) |
| `l15p-drag-xi-{tag}` | the same xi drag, read for its frames | frame work p50, p95 (the preview or Hold); longest task release to final |
| `l15p-drag-xi-default` | xi drag at the defaults (100 paths, 252 steps, T 1; spec Q-071, rule 17) | frame work p50, p95 (<= 33 ms); longest task release to final |
| `l15p-drag-s0-default` | s0 drag at the same defaults, no span | frame work p50, p95 (<= 33 ms) |
| `l15p-memory-max` | memory at 20 000 paths, 504 steps a year, T 3 (1 512 steps), once (ENG-65) | heap after settling (< 256 MB) |

```
node measure.mjs http://localhost:5099 --build "Release publish, Production" --throttles 6 --cases "^l15p-(seed|release|drag)-"
node measure.mjs http://localhost:5099 --build "Release publish, Production" --throttles 1 --cases "^l15p-memory-"
```
