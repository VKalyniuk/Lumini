# 4. Labs: Probability and Statistics (LAB01–LAB07, LAB13–LAB14)

LAB01–LAB07 Release 1.0, LAB13–LAB14 Release 1.3 (DEC-447). All rules of [document 3](03-lab-engine.md) apply. Each lab lists only what is specific to it.

Each lab page shows the year, a historical essay of two to three paragraphs about the work behind the lab, and the work's citation (no link) (DEC-420, DEC-418, DEC-419). The works (DEC-421):

| Lab | Work | Year |
|---|---|---|
| LAB01 | Pearson, skew variation in homogeneous material | 1895 |
| LAB02 | Bernoulli, *Ars conjectandi* (a book, in Latin) | 1713 |
| LAB03 | de Moivre, *Approximatio ad summam terminorum binomii* (in Latin) | 1733 |
| LAB04 | Neyman, outline of a theory of statistical estimation | 1937 |
| LAB05 | Neyman and Pearson, on the most efficient tests of statistical hypotheses | 1933 |
| LAB06 | Pearson, the problem of the random walk | 1905 |
| LAB07 | Metropolis and Ulam, the Monte Carlo method | 1949 |
| LAB13 | Galton, co-relations and their measurement | 1888 |
| LAB14 | Legendre, *Nouvelles méthodes pour la détermination des orbites des comètes* (a book, in French, with its appendix on least squares) | 1805 |

The catalogue shows LAB13 and LAB14 after LAB05 (DEC-449).

**How to read the parameter tables.** *Class* is the parameter class from ENG-11: **M** model, **S** size, **St** structure, **V** view (rendering only). Ranges are inclusive unless shown with parentheses. All values are Defaults.

**Playback rate.** At 1× a run with default sizes takes about 20 s. Each lab gives its 1× rate.

---

## Shared distribution catalogue

Used by LAB01–LAB03. Sampling is by inverse CDF of the item's uniform `U` (ENG-16), so every sample moves continuously or monotonically as parameters change.

| Distribution | Parameters (range, default) | Transform `X = F⁻¹(U)` | E[X] | Var[X] | Skewness γ₁ | Excess kurtosis γ₂ |
| --- | --- | --- | --- | --- | --- | --- |
| Normal N(μ, σ²) | μ ∈ [−10, 10], 0; σ ∈ [0.05, 5], 1 | μ + σ·Φ⁻¹(U) | μ | σ² | 0 | 0 |
| Uniform U(a, b) | a, b ∈ [−10, 10], b − a ≥ 0.01; 0, 1 | a + (b − a)·U | (a+b)/2 | (b−a)²/12 | 0 | −6/5 |
| Exponential Exp(λ) | rate λ ∈ [0.1, 5], 1 | −ln(1 − U)/λ | 1/λ | 1/λ² | 2 | 6 |
| Binomial Bin(m, p) | m ∈ {1…200}, 20; p ∈ [0, 1], 0.3 | discrete inverse CDF (ENG-34) | mp | mp(1−p) | (1−2p)/√(mp(1−p)) | (1−6p(1−p))/(mp(1−p)) |
| Poisson Pois(λ) | λ ∈ [0.1, 50], 4 | discrete inverse CDF | λ | λ | 1/√λ | 1/λ |

Exponential is new compared with draft v0.3: it gives the skewed source that makes the CLT demo convincing. Skewness and kurtosis are undefined for degenerate binomials (p ∈ {0, 1}).

Switching distribution is a Structure change: the view cross-fades, seed and progress are kept, and the same uniforms are re-used, so a draw that was in the upper tail stays in the upper tail.

---

## LAB01 — Distributions

**Question:** what does a sample from a distribution look like, and how does it approach the distribution's shape?

Path: `/labs/distributions` (DEC-29).

Prerequisites: high-school algebra. Estimated time: about 10 min (DEC-33).

### Parameters

| Parameter | Range | Default | Class |
| --- | --- | --- | --- |
| Distribution | catalogue above | Normal | St |
| Distribution parameters | catalogue above | catalogue | M |
| Sample size n | 1 … 100 000 | 5 000 | S |
| Bins (continuous) | 10 … 100 | 40 | V |
| Y-axis | density / frequency (continuous); mass (discrete) | density | V |

Progress unit: observation. 1× = 250 observations/s. Observation `i` uses stream `("lab01", "obs", i)`.

Uniform requires b − a ≥ 0.01; a narrower pair is refused (DEC-29).

### URL keys

ENG-40 with these keys (DEC-29). Keys are lowercase. A key is written only when its parameter applies and differs from its default; a key whose parameter does not apply is neither written nor reported when read. The panel keeps the other distributions' values within a session.

| Key | Parameter | Values / range | Applies when |
| --- | --- | --- | --- |
| `dist` | Distribution | `normal`, `uniform`, `exp`, `binom`, `pois` | always |
| `mu` | μ | [−10, 10] | Normal |
| `sigma` | σ | [0.05, 5] | Normal |
| `a` | a | [−10, 10], b − a ≥ 0.01 | Uniform |
| `b` | b | [−10, 10], b − a ≥ 0.01 | Uniform |
| `lambda` | rate λ | [0.1, 5] (Exponential); [0.1, 50] (Poisson) | Exponential or Poisson |
| `m` | trials m | {1…200} | Binomial |
| `p` | p | [0, 1] | Binomial |
| `n` | sample size n | {1…100 000} | always |
| `bins` | bins | {10…100} | Normal, Uniform, Exponential |
| `y` | Y-axis | `density`, `freq` | Normal, Uniform, Exponential |
| `v` | engine version | ENG-40 | always written |
| `s` | seed | ENG-40 | always written |
| `t` | progress k | {0…n}; absent opens `ready` at 0 | written if not 0 |

`lambda` is one key for Exponential and Poisson, which never apply together; it is read against the range of the one that applies, so `dist=exp&lambda=20` is refused and `dist=pois&lambda=20` kept.

### Views

- **Histogram** (primary). Continuous: bins per ENG-52 with the theoretical pdf overlaid. Discrete: one bar per integer in the range of ENG-52, with the pmf as outlined markers. The most recent observations visibly drop into their bins at speeds ≤ 4×.
- **Sample strip** (secondary). The last 60 observations as dots on a number line, newest highlighted.

### Readouts

| Empirical | Theory |
| --- | --- |
| progress k / n | — |
| x̄ | E[X] |
| s² and s | Var[X] and √Var[X] |
| below / above bin range counts | P(X below range), P(X above range) |

### Presets

"Bell curve" `bell-curve` (Normal 0, 1) · "Flat" `flat` (Uniform 0, 1) · "Waiting times" `waiting-times` (Exp λ = 1) · "Coin flips" `coin-flips` (Bin 20, 0.5) · "Rare events" `rare-events` (Pois 1.5). A preset sets only these values and keeps seed and progress (progress clamped to n, ENG-13) (DEC-29).

### Try this

Each experiment sets only the listed values and keeps the seed. Progress *End* sets progress to the new n; *Keep* keeps it, clamped to n (DEC-29).

| Id | Title | Sets | Progress |
| --- | --- | --- | --- |
| `try-small-sample` | Small samples are noisy | Normal, μ = 0, σ = 1, n = 50, bins = 20 | End |
| `try-large-sample` | More data, closer fit | Normal, μ = 0, σ = 1, n = 100 000, bins = 100 | Keep |
| `try-bins` | Bins change the picture | Exp, λ = 1, n = 5 000, bins = 10 | End |
| `try-shift-scale` | Same draws, new parameters | Normal, μ = 0, σ = 1, n = 5 000, bins = 40, y = density | End |
| `try-binomial-shape` | A count that looks Normal | Bin, m = 200, p = 0.5, n = 5 000 | End |

### Acceptance criteria

- **LAB01-1** The progress counter equals the number of observations in all bars plus the out-of-range counters.
- **LAB01-2** Frequencies plus out-of-range shares sum to 1 (abs 1e-12). For density, Σ density × width + out-of-range shares = 1.
- **LAB01-3** Density is compared only with the pdf, mass only with the pmf; the y-axis label states which is shown.
- **LAB01-4** Changing μ of a Normal moves every observation by exactly Δμ; changing σ scales every observation's distance from μ. The histogram morphs; seed and progress are kept.
- **LAB01-5** Bin(m, 0) or Bin(m, 1) is allowed: all mass at one value, x̄ exact, s² = 0 for k ≥ 2; skewness and kurtosis are not shown.
- **LAB01-6** Statistical test (3.8) at n = 1 000 for each catalogue default: x̄ and s² agree with E[X] and Var[X].

---

## LAB02 — Law of Large Numbers

**Question:** why does the average of many draws settle down, and how fast?

Path: `/labs/law-of-large-numbers` (DEC-48).

Prerequisites: high-school algebra; the Distributions lab helps. Estimated time: about 10 min (DEC-52).

### Parameters

| Parameter | Range | Default | Class |
| --- | --- | --- | --- |
| Distribution and its parameters | catalogue + Cauchy (see below) | Exp(1) | St / M |
| Observations n | 1 … 100 000 | 2 000 | S |
| Independent sequences M | 1 … 50 | 5 | S |
| X-axis | linear / log | log | V |
| Show ±1.96·σ/√k band | on / off | on | V |

Progress unit: observation index k (all sequences advance together). 1× = 100 observations/s. Sequence `j` uses stream `("lab02", "obs", j)`.

**Cauchy (counter-example).** Cauchy(x₀, γ), x₀ ∈ [−5, 5] default 0, γ ∈ [0.1, 5] default 1, transform x₀ + γ·tan(π(U − ½)). It has no mean; E[X] is shown as "undefined — LLN does not apply" and no band is drawn. Its running means keep jumping at any n.

The highlighted sequence is always sequence 1; it is not a parameter and has no key (DEC-48).

### URL keys

ENG-40 with these keys (DEC-48). Keys are lowercase. A key is written only when its parameter applies and differs from its default; a key whose parameter does not apply is neither written nor reported when read. The panel keeps the other distributions' values within a session (DEC-29). The catalogue keys are LAB01's.

| Key | Parameter | Values / range | Applies when |
| --- | --- | --- | --- |
| `dist` | Distribution | `normal`, `uniform`, `exp`, `binom`, `pois`, `cauchy` | always |
| `mu` | μ | [−10, 10] | Normal |
| `sigma` | σ | [0.05, 5] | Normal |
| `a` | a | [−10, 10], b − a ≥ 0.01 | Uniform |
| `b` | b | [−10, 10], b − a ≥ 0.01 | Uniform |
| `lambda` | rate λ | [0.1, 5] (Exponential); [0.1, 50] (Poisson) | Exponential or Poisson |
| `m` | trials m | {1…200} | Binomial |
| `p` | p | [0, 1] | Binomial |
| `x0` | x₀ | [−5, 5] | Cauchy |
| `gamma` | γ | [0.1, 5] | Cauchy |
| `n` | observations n | {1…100 000} | always |
| `seqs` | independent sequences M | {1…50} | always |
| `x` | X-axis | `log`, `lin` | always |
| `band` | ±1.96·σ/√k band | `on`, `off` | every distribution except Cauchy |
| `v` | engine version | ENG-40 | always written |
| `s` | seed | ENG-40 | always written |
| `t` | progress k | {0…n}; absent opens `ready` at 0 | written if not 0 |

`lambda` is one key for Exponential and Poisson, read against the range of the one that applies, as in LAB01. M is `seqs` because `m` is the Binomial trials key. `band` does not apply under Cauchy: it is not written, a link's `band` with Cauchy is ignored silently, and the session value is kept (DEC-48).

### Views

- **Running means** (primary): x̄ₖ = (X₁ + … + Xₖ)/k for each sequence, the horizontal line E[X], and the band E[X] ± 1.96·σ/√k labelled "≈ 95 % band (normal approximation)". One sequence highlighted.
- **Error** (secondary): |x̄ₖ − E[X]| on log–log axes with the reference slope σ/√k.

Layout (DEC-50): *Running means* is the stage and *Error* a smaller chart under it; both are always shown, there is no choice between them and no view key. The X-axis control (Log / Linear) applies to *Running means* only; *Error* is always log–log. An error of exactly 0 is not drawn on the log scale (a gap); when every drawn error is 0 the *Error* chart says "Every error is 0: nothing to show on a log scale."; under Cauchy it is empty with "Undefined - LLN does not apply.". Every one of the M paths is drawn (ENG-64: none is left out), each sampled at exact running means.

Axes and single points: the *Running means* y range is E[X] ± 1.1·1.96·σ clamped to the support, the same with the band on or off (DEC-198); the *Error* y axis is fixed by σ and n, the reference σ/√k plus 10 % of its log span on each side, at least one decade - so for n ≤ 46 one decade centred on the reference (DEC-197). A path with one drawn point (every path on the first frame of a run) is a dot, and a dot outside the y range sits on the nearest edge with an open chevron pointing out (DEC-199, DEC-205). At n = 1 the *Running means* x axis is linear [0, 2] whatever the X-axis setting, the band is a vertical bar at k = 1, and the *Error* chart is empty with "Needs at least 2 observations to show a trend." (DEC-199, DEC-203).

### Readouts

Every readout is at the current progress k (DEC-48): x̄ₖ of the highlighted sequence (sequence 1) and E[X]; |x̄ₖ − E[X]| of the highlighted sequence; σ/√k; share of sequences inside the band vs ≈ 0.95. The band is closed: a sequence is inside when |x̄ₖ − E[X]| ≤ 1.96·σ/√k.

### Presets

"Bell curve" `bell-curve` (Normal 0, 1) · "Waiting times" `waiting-times` (Exp λ = 1) · "Coin flips" `coin-flips` (Bin 20, 0.5) · "Rare events" `rare-events` (Pois 1.5) · "Heavy tails" `heavy-tails` (Cauchy 0, 1). A preset sets only the distribution and its parameters, and keeps n, M, X-axis, band, seed and progress (DEC-48).

### Try this

Each experiment sets only the listed values and keeps the seed. Progress *End* sets progress to the new n (DEC-29, DEC-48).

| Id | Title | Sets | Progress |
| --- | --- | --- | --- |
| `try-more-sequences` | Most paths stay in the band | Normal, μ = 0, σ = 1, n = 2 000, M = 50, band = on | End |
| `try-long-run` | The long run | Exp, λ = 1, n = 20 000, M = 5 | End |
| `try-no-noise` | No spread, no band | Bin, m = 20, p = 1, n = 2 000 | End |
| `try-cauchy` | Averages that never settle | Cauchy, x₀ = 0, γ = 1, n = 20 000, M = 5 | End |
| `try-one-sequence` | One path wanders | Exp, λ = 1, n = 2 000, M = 1, x = lin | End |

No curated item - a Try this, a preset, a preview's state or the default - sets n × M above `Lab02.WorkWarningLevel` (DEC-56).

The page's copy - title and description, *What you see*, the Theory lead and the Cauchy text, the caveats, the Try this texts, labels, legend, readouts, axes and messages - is the *LAB02 copy* section of spec Q-011 (`docs/Specs/archive/quant/Q-011-lab02-page.md`), held verbatim in Quant.Web's `Text/Lab02Text`.

### Acceptance criteria

- **LAB02-1** x̄ₖ uses only the first k values of its sequence.
- **LAB02-2** Explanation states convergence holds for i.i.d. draws with a finite mean, and does not promise the error decreases at every step.
- **LAB02-3** For a degenerate source (σ = 0) the band collapses onto the line and all running means equal E[X].
- **LAB02-4** Adding a sequence (M + 1) does not change existing sequences; removing it restores the previous state exactly.
- **LAB02-5** Cauchy shows no theoretical line or band and labels E[X] as undefined.

---

## LAB03 — Central Limit Theorem

**Question:** why do averages of almost anything look normal?

Path: `/labs/central-limit-theorem` (DEC-59).

Prerequisites: high-school algebra; the Law of large numbers lab helps. Estimated time: about 10 min (DEC-59).

Each replicate r = 1…R draws n observations X_{r,1…n} and computes the standardised mean `Z_r = √n · (x̄_r − μ) / σ` using the source's known μ and σ.

### Parameters

| Parameter | Range | Default | Class |
| --- | --- | --- | --- |
| Source distribution and parameters | catalogue; σ > 0 required (Binomial p ∈ [0.01, 0.99]) | Exp(1) | St / M |
| Observations per replicate n | 1 … 500 | 1 | S |
| Replicates R | 1 … 20 000 | 4 000 | S |
| Show | Z (standardised) / x̄ (raw means) | Z | V |

n × R ≤ 2 000 000. Progress unit: replicate. 1× = 200 replicates/s. Replicate r uses stream `("lab03", "obs", r)`; observation j is its j-th uniform. Hence changing n adds or removes observations at the end of every replicate and leaves the first ones unchanged — dragging n from 1 to 50 morphs the histogram from the source's shape into a bell curve. This is the signature interaction of the lab and the default "Try this".

**Product limit** (DEC-59). The n control's maximum is min(500, ⌊2 000 000 / R⌋) and the R control's maximum is ⌊2 000 000 / n⌋ (at most 20 000); a typed value over it is refused. A link over the limit drops `reps` to its default, or `n` if `reps` was not in the link, with the ENG-42 notice naming the dropped key. At n = 500 the default R sits exactly on the limit (500 × 4 000 = 2 000 000), so only a link carrying both `n` and `reps` can break it.

### URL keys

ENG-40 with these keys (DEC-59). Keys are lowercase. A key is written only when its parameter applies and differs from its default; a key whose parameter does not apply is neither written nor reported when read. The panel keeps the other distributions' values within a session (DEC-29). The catalogue keys are LAB01's, except that Binomial p is limited to [0.01, 0.99].

| Key | Parameter | Values / range | Applies when |
| --- | --- | --- | --- |
| `dist` | Distribution | `normal`, `uniform`, `exp`, `binom`, `pois` | always |
| `mu` | μ | [−10, 10] | Normal |
| `sigma` | σ | [0.05, 5] | Normal |
| `a` | a | [−10, 10], b − a ≥ 0.01 | Uniform |
| `b` | b | [−10, 10], b − a ≥ 0.01 | Uniform |
| `lambda` | rate λ | [0.1, 5] (Exponential); [0.1, 50] (Poisson) | Exponential or Poisson |
| `m` | trials m | {1…200} | Binomial |
| `p` | p | [0.01, 0.99] | Binomial |
| `n` | observations per replicate n | {1…500}, n × R ≤ 2 000 000 | always |
| `reps` | replicates R | {1…20 000}, n × R ≤ 2 000 000 | always |
| `show` | Show | `z`, `mean` | always |
| `v` | engine version | ENG-40 | always written |
| `s` | seed | ENG-40 | always written |
| `t` | progress r | {0…R}; absent opens `ready` at 0 | written if not 0 |

`lambda` is one key for Exponential and Poisson, read against the range of the one that applies, as in LAB01. A link over n × R ≤ 2 000 000 follows the product-limit rule above: `?n=500&reps=20000` opens n = 500, R = 4 000 and names `reps`.

### Views

- **Histogram of Z_r** (primary) over [−4, 4] with the standard normal pdf φ(z). For discrete sources the bin width is a whole multiple of the lattice spacing 1/(σ√n) and bins are aligned to the lattice, so bars do not alias. In "raw means" mode: histogram of x̄_r with N(μ, σ²/n).
- **Source** (secondary): the source pdf/pmf, so the user compares the source with the result.

**Bins** (DEC-60).

- Continuous sources (Normal, Uniform, Exponential): 40 bins of 0.2 over [−4, 4].
- Discrete sources (Binomial, Poisson): the bin width is the smallest whole multiple of the lattice spacing 1/(σ√n) that is at least 0.2, and the bins are aligned so every lattice point sits mid-bin. The outer bins may reach past ±4 by less than one bin.
- Values outside the bins go to the below / above counters (ENG-52) and count in the total.
- Raw-means mode uses the same bins, mapped by x̄ = μ + σz/√n.

### Readouts

| Empirical (over replicates so far) | Theory for Z | Theory for raw means x̄ |
| --- | --- | --- |
| Replicates r / R | — | — |
| mean | 0 | μ |
| standard deviation | 1 | σ/√n |
| skewness | γ₁ / √n (exact) | γ₁ / √n (unchanged) |
| excess kurtosis | γ₂ / n (exact) | γ₂ / n (unchanged) |
| below / above bin range counts | — | — |

The empirical column is over Z in Z mode and over x̄_r in raw-means mode. Skewness is '—' below 3 replicates and excess kurtosis below 4; both are undefined when every Z is equal (no spread) (DEC-60).

### Presets

"Bell curve" `bell-curve` (Normal 0, 1) · "Flat" `flat` (Uniform 0, 1) · "Waiting times" `waiting-times` (Exp λ = 1) · "Coin flips" `coin-flips` (Bin 20, 0.5) · "Rare events" `rare-events` (Pois 1.5). LAB01's five, same ids and values. A preset sets only the source and its parameters, and keeps n, R, show, seed and progress (DEC-60).

### Try this

Each experiment sets only the listed values and keeps the seed. Progress *End* sets progress to the new R (DEC-29, DEC-60). Titles and texts are spec Q-014's; `try-drag-n` comes first and its text asks the learner to drag n to 50.

| Id | Sets | Progress |
| --- | --- | --- |
| `try-drag-n` | Exp, λ = 1, n = 1, R = 4 000 | End |
| `try-normal-in` | Normal, μ = 0, σ = 1, n = 1, R = 4 000 | End |
| `try-uniform-fast` | Uniform, a = 0, b = 1, n = 5, R = 4 000 | End |
| `try-rare-events` | Bin, m = 1, p = 0.01, n = 30, R = 4 000 | End |
| `try-raw-means` | Exp, λ = 1, n = 50, R = 4 000, show = mean | End |

No curated item sets n × R above `Lab03.WorkWarningLevel` (DEC-56's rule, DEC-60).

The page's copy - title and description, *What you see*, the Theory lead and paragraphs, the caveats, the presets and Try this texts, labels, legend, readouts, axes, accessible names, the summary and messages - is the *LAB03 copy* section of spec Q-014 (`docs/Specs/archive/quant/Q-014-lab03-page.md`), held verbatim in Quant.Web's `Text/Lab03Text`.

### Acceptance criteria

- **LAB03-1** The histogram shows standardised means of replicates, never transformed raw observations.
- **LAB03-2** Degenerate sources cannot be selected (σ = 0 is outside the allowed ranges).
- **LAB03-3** Changing n keeps R and the first min(n_old, n_new) observations of every replicate.
- **LAB03-4** The explanation states that the quality of the normal approximation depends on the source and n; at n = 1 the histogram is the standardised source itself.
- **LAB03-5** Statistical test at Exp(1), n = 5, R = 20 000: mean, sd, skewness of Z agree with 0, 1, 2/√5.

---

## LAB04 — Estimation and Confidence Intervals

**Question:** what does "95 % confidence" actually promise?

Path: `/labs/estimation-and-confidence-intervals` (DEC-75).

Prerequisites: high-school algebra; the Central limit theorem lab helps. Estimated time: about 10 min (DEC-75).

Source: Normal N(μ, σ²). The method does not know σ; the generator knows μ to judge coverage.

### Part A — Estimator bias (secondary view)

For each replicate compute s²ₙ₋₁ = Σ(X − x̄)²/(n − 1) and s²ₙ = Σ(X − x̄)²/n. Show the running average of both over replicates against σ² and the theoretical E[s²ₙ] = (n − 1)σ²/n. Demonstrates why n − 1.

### Part B — Confidence intervals (primary)

Interval for replicate r: `x̄_r ± q · s_r / √n`. The interval is closed: replicate r covers μ when lower ≤ μ ≤ upper (DEC-75).

| Method | q | Theoretical coverage |
| --- | --- | --- |
| Student t (correct) | t_{1−α/2, n−1} | exactly 1 − α |
| z with estimated s (naïve) | z_{1−α/2} | 2·F_{t, n−1}(z_{1−α/2}) − 1 < 1 − α |

### Parameters

| Parameter | Range | Default | Class |
| --- | --- | --- | --- |
| μ | [−10, 10] | 0 | M |
| σ | [0.1, 5] | 1 | M |
| n | 2 … 200 | 10 | S |
| Confidence 1 − α | [0.50, 0.999] | 0.95 | M |
| Method | t / naïve z | t | M |
| Replicates R | 1 … 2 000 | 200 | S |

Progress unit: replicate. 1× = 10 replicates/s. Replicate r uses stream `("lab04", "obs", r)`; observation j is its j-th uniform. Every parameter always applies; there is no product limit (n × R ≤ 400 000 within the ranges). No curated item sets n × R above `Lab04.WorkWarningLevel` (DEC-56's rule, DEC-75).

### URL keys

ENG-40 with these keys, in this order (DEC-75). Keys are lowercase. A key is written only when it differs from its default (DEC-29). There is no view key: the interval stack, the running coverage and the estimator bias are always shown.

| Key | Parameter | Values / range | Applies when |
| --- | --- | --- | --- |
| `mu` | μ | [−10, 10] | always |
| `sigma` | σ | [0.1, 5] | always |
| `n` | observations per replicate n | {2…200} | always |
| `conf` | confidence 1 − α, as a fraction | [0.50, 0.999] | always |
| `method` | Method | `t`, `z` | always |
| `reps` | replicates R | {1…2 000} | always |
| `v` | engine version | ENG-40 | always written |
| `s` | seed | ENG-40 | always written |
| `t` | progress r | {0…R}; absent opens `ready` at 0 | written if not 0 |

`conf` is written as a fraction (`conf=0.99`); the control shows the same number, labelled "Confidence 1 − α". The method's values `t` and `z` are values, not keys, so they do not collide with the progress key `t`.

### Views

- **Interval stack** (primary): the last 100 intervals as horizontal segments, newest entering from the top, vertical line at μ. Covering intervals `positive`, missing ones `negative` with a "miss" marker.
- **Running coverage** (secondary): covered / completed vs the theoretical coverage, with band ± 1.96·√(c(1−c)/r).
- **Estimator bias** (tertiary, Part A).

### Readouts

Coverage (covered / completed, both counts visible) vs theoretical coverage; mean interval width vs E[width] = 2·q·σ·c₄(n)/√n, where c₄(n) = √(2/(n−1))·Γ(n/2)/Γ((n−1)/2).

| Empirical (over completed replicates) | Theory |
| --- | --- |
| Replicates r / R | — |
| coverage covered / completed (both counts) | 1 − α (t); 2·F_{t, n−1}(z_{1−α/2}) − 1 (naïve z) |
| mean interval width | 2·q·σ·c₄(n)/√n |
| mean s²ₙ₋₁ | σ² |
| mean s²ₙ | (n − 1)σ²/n |

Every empirical value is '—' (undefined) below 1 completed replicate. The coverage band c ± 1.96·√(c(1−c)/r) around the theoretical coverage c is drawn from r ≥ 1 and is closed: the running coverage ĉ is inside when |ĉ − c| ≤ the half-width (DEC-78).

### Presets

"90 % confidence" `conf-90` (1 − α = 0.90) · "95 % confidence" `conf-95` (0.95) · "99 % confidence" `conf-99` (0.99). A preset sets only the confidence and keeps every other value, the seed and progress; "Reset to defaults" keeps the seed and progress (DEC-76, UX-16).

### Try this

Drag 1 − α: every interval stretches or shrinks and changes colour exactly when μ enters or leaves it. Drag μ or σ: data and intervals move together and coverage does not change — the procedure is pivotal. Switch to naïve z at n = 3: coverage drops well below nominal.

Each experiment sets only the listed values and keeps the seed. Progress *End* sets progress to the new R (DEC-29, DEC-77). In this order:

| Id | Sets | Progress |
| --- | --- | --- |
| `try-drag-confidence` | μ = 0, σ = 1, n = 10, 1 − α = 0.95, method = t, R = 200; the text asks to drag Confidence | End |
| `try-move-mu-sigma` | μ = 0, σ = 1, n = 10, 1 − α = 0.95, method = t, R = 2 000; drag μ or σ, coverage does not change | End |
| `try-naive-z` | method = z, n = 3, 1 − α = 0.95, R = 2 000 | End |
| `try-large-n` | method = z, n = 100, 1 − α = 0.95, R = 1 000 | End |
| `try-bias-small-n` | method = t, n = 2, R = 2 000 | End |

The page's copy - title and description, *What you see*, the Theory lead, formulas and paragraphs, the caveats, the presets and Try this texts, labels and the method helper line, legend, readouts, the phone strip, axes and chart headings, accessible names, the summary, the announcement and messages - is the *LAB04 copy* section of spec Q-017 (`docs/Specs/archive/quant/Q-017-lab04-page.md`), held verbatim in Quant.Web's `Text/Lab04Text` and `Formulas.Lab04Theory`.

### Acceptance criteria

- **LAB04-1** For n < 2, s² and the interval are undefined (prevented by the range, verified by tests on the engine).
- **LAB04-2** Coverage = intervals containing μ / completed replicates; the method never uses μ or σ.
- **LAB04-3** The explanation states that a completed interval either contains μ or not; 1 − α describes the procedure across repeated samples.
- **LAB04-4** Estimating the variance does not imply showing a confidence interval for the variance.
- **LAB04-5** Statistical test: coverage at defaults within ±4 binomial SE of 0.95 (t) and of the exact naïve value (z).

---

## LAB05 — Hypothesis Tests

**Question:** what do significance level, false rejections and power mean?

Path: `/labs/hypothesis-tests` (DEC-101).

Prerequisites: high-school algebra; the Estimation and confidence intervals lab helps. Estimated time: about 10 min (DEC-101).

Two-sided z-test of H₀: μ = μ₀ on n i.i.d. normal observations with known σ. Statistic `Z = √n·(x̄ − μ₀)/σ`; reject if |Z| > z_{1−α/2}. Each replicate is a new independent sample.

**Rejection and p-value** (DEC-101). The rejection is strict: a test rejects H₀ exactly when |Z| > z_{1−α/2}, and |Z| = z_{1−α/2} does not reject. The p-value of a test is p = 2·Φ(−|Z|). The rejection flag is normative: a test is counted and coloured as a rejection from the rule above, never by comparing p with α, so the p-value never contradicts the rejection shown.

### Parameters

| Parameter | Range | Default | Class |
| --- | --- | --- | --- |
| Hypothesised mean μ₀ | [−5, 5] | 0 | M |
| True mean μ | [−5, 5] | 0 | M |
| σ (known) | [0.1, 5] | 1 | M |
| n | 1 … 500 | 25 | S |
| α | [0.001, 0.5] | 0.05 | M |
| Replicates R | 1 … 10 000 | 1 000 | S |
| Family size m | 1 … 100 | 20 | M |

n × R ≤ 2 000 000. Progress unit: replicate. 1× = 50 replicates/s. Replicate r uses stream `("lab05", "obs", r)`; observation j is its j-th uniform. Every parameter always applies. No curated item sets n × R above `Lab05.WorkWarningLevel` (DEC-56's rule, DEC-101).

**Product limit** (DEC-101, as DEC-59). The n control's maximum is min(500, ⌊2 000 000 / R⌋) and the R control's maximum is min(10 000, ⌊2 000 000 / n⌋); a typed value over it is refused. A link over the limit drops `reps` to its default, with the ENG-42 notice naming the dropped key. The limit stands because each test draws n observations, so the cost grows with n.

### URL keys

ENG-40 with these keys, in this order (DEC-101). Keys are lowercase. A key is written only when it differs from its default (DEC-29). There is no view key: the test statistic, the power curve and the families are always shown.

| Key | Parameter | Values / range | Applies when |
| --- | --- | --- | --- |
| `mu0` | hypothesised mean μ₀ | [−5, 5] | always |
| `mu` | true mean μ | [−5, 5] | always |
| `sigma` | σ (known) | [0.1, 5] | always |
| `n` | observations per test n | {1…500}, n × R ≤ 2 000 000 | always |
| `alpha` | significance level α, as a fraction | [0.001, 0.5] | always |
| `reps` | replicates R | {1…10 000}, n × R ≤ 2 000 000 | always |
| `family` | family size m | {1…100} | always |
| `v` | engine version | ENG-40 | always written |
| `s` | seed | ENG-40 | always written |
| `t` | progress r | {0…R}; absent opens `ready` at 0 | written if not 0 |

`alpha` is written as a fraction (`alpha=0.01`); the control shows the same number, labelled "Significance level α". The family size key is `family`, not `m`, which means Binomial trials in LAB01–LAB03 links. A link over n × R ≤ 2 000 000 follows the product-limit rule above: `?n=500&reps=10000` opens n = 500, R = 1 000 (its default) and names `reps`.

### Views

- **Test statistic** (primary): pdf of Z under H₀, N(0, 1), and under the true mean, N(δ, 1) with δ = √n(μ − μ₀)/σ; rejection regions shaded; histogram of the Z_r so far.
- **Power curve** (secondary): theoretical power(μ) = Φ(−z_{1−α/2} + δ) + Φ(−z_{1−α/2} − δ) over μ, current point marked with the empirical rate.
- **Families** (tertiary): consecutive complete blocks of m tests; share of blocks with at least one rejection.

### Readouts

| Empirical (over completed replicates) | Theory |
| --- | --- |
| Replicates r / R | — |
| rejection rate rejections / completed (both counts) | α if μ = μ₀, else power(μ) |
| families with ≥ 1 rejection / complete blocks (both counts) | 1 − (1 − p)^m, with p = α if μ = μ₀, else power(μ) |
| p-value of the latest test (replicate r) | — |

The rejection rate is labelled **"False rejection rate"** when μ = μ₀ and **"Empirical power"** otherwise; the families readout is labelled **"Families with a false rejection"** when μ = μ₀ and **"Families with at least one rejection"** otherwise. μ = μ₀ means equality of the held parameter values. Complete blocks = ⌊r / m⌋; the trailing incomplete block is excluded (DEC-104).

The rejection rate and the p-value are '—' (undefined) below 1 completed replicate (r = 0). The families readout is '—' below 1 complete block (r < m), with "Needs at least <m> replicates for one family." The p-value uses DEC-57's format and shows "< 1e−99" below 1e−99 (read "less than 10 to the power minus 99") (DEC-104).

### Presets

"No effect" `no-effect` (μ = 0) · "Small effect (d = 0.2)" `small-effect` (μ = 0.2) · "Medium effect (d = 0.5)" `medium-effect` (μ = 0.5) · "Large effect (d = 0.8)" `large-effect` (μ = 0.8), Cohen's d benchmarks. A preset sets μ₀ = 0, σ = 1 and its μ, and keeps n, α, R, family, the seed and progress; "Reset to defaults" keeps the seed and progress (DEC-102, UX-16).

### Try this

Each experiment sets only the listed values and keeps the seed. Progress *End* sets progress to the new R (DEC-29, DEC-103). In this order:

| Id | Sets | Progress |
| --- | --- | --- |
| `try-false-rejections` | μ₀ = 0, μ = 0, σ = 1, n = 25, α = 0.05, R = 1 000, family = 20 | End |
| `try-family-of-20` | as `try-false-rejections` with R = 2 000: 100 families, near 1 − 0.95^20 ≈ 0.64 | End |
| `try-small-effect` | μ₀ = 0, μ = 0.2, σ = 1, n = 25, α = 0.05, R = 1 000; power ≈ 0.17 | End |
| `try-grow-n` | as `try-small-effect` with R = 500; the text asks to drag n to 200, power ≈ 0.81 | End |
| `try-alpha-tradeoff` | μ₀ = 0, μ = 0.5, σ = 1, n = 25, α = 0.05, R = 1 000; the text asks to drag α to 0.01, power ≈ 0.71 → 0.47, then set μ to μ₀ | End |

The page's copy - title and description, *What you see*, the Theory lead, formulas and paragraphs, the caveats, the presets and Try this texts, labels and the α helper line, legend, readouts, the phone strip, axes and chart headings, accessible names, the summary, the announcement and messages - is the *LAB05 copy* section of spec Q-020 (`docs/Specs/archive/quant/Q-020-lab05-page.md`), held verbatim in Quant.Web's `Text/Lab05Text` and `Formulas.Lab05Theory`.

### Acceptance criteria

- **LAB05-1** α is shown before running; rejection counts and denominators are always visible.
- **LAB05-2** Every replicate uses an independent sample; tests on growing prefixes of one sample are never presented as independent repetitions.
- **LAB05-3** The explanation separates the level of one test from the probability of at least one false rejection in a family.
- **LAB05-4** Incomplete trailing blocks are excluded from the family statistic.
- **LAB05-5** Statistical test: rejection rate at defaults within ±4 SE of α; at μ = 0.5 within ±4 SE of power.

---

## LAB06 — Random Walks

**Question:** how far does a random walk wander, and how predictable is the crowd of walks compared to one walk?

Path: `/labs/random-walks` (DEC-131).

Prerequisites: high-school algebra; the Central limit theorem lab helps. Estimated time: about 10 min (DEC-131).

`S₀ = 0`, `S_k = ε₁ + … + ε_k`, with ε_i = +1 if U_i < p, else −1 (monotone in p: as p rises, steps flip from −1 to +1). Time is a step index, not a calendar.

**Transform** (DEC-131). The up-step is strict: step i is +1 exactly when its uniform U_i < p, and −1 otherwise. With ENG-32's open interval for U, p = 0 makes every step −1 and p = 1 every step +1 exactly (LAB06-3). Every position is an integer, so the walks and their empirical statistics are exact.

### Parameters

| Parameter | Range | Default | Class |
| --- | --- | --- | --- |
| Up-probability p | [0, 1] | 0.5 | M |
| Steps K | 1 … 10 000 | 500 | S |
| Paths M | 1 … 5 000 | 200 | S |

K × M ≤ 5 000 000. Paths drawn: first 200 (DS-14). Progress unit: step; all paths advance together. 1× = 25 steps/s. Path j uses stream `("lab06", "steps", j)`; step i is its i-th uniform. Every parameter always applies. No curated item sets K × M above `Lab06.WorkWarningLevel`, nor above the defaults' 100 000 (DEC-56's rule, DEC-131, DEC-133, DEC-151).

p is new compared with draft v0.3 (it was fixed at ½); ½ remains the default.

**Product limit** (DEC-131, as DEC-59). The K control's maximum is min(10 000, ⌊5 000 000 / M⌋) and the M control's maximum is min(5 000, ⌊5 000 000 / K⌋); a typed value over it is refused. A link over the limit drops `paths` to its default, or `steps` if `paths` was not in the link, with the ENG-42 notice naming the dropped key.

### URL keys

ENG-40 with these keys, in this order (DEC-131). Keys are lowercase. A key is written only when it differs from its default (DEC-29). There is no view key: the paths, the position distribution and the time above zero are always shown. The highlighted path is always path 1; it is not a parameter.

| Key | Parameter | Values / range | Applies when |
| --- | --- | --- | --- |
| `p` | up-probability p | [0, 1] | always |
| `steps` | steps K | {1…10 000}, K × M ≤ 5 000 000 | always |
| `paths` | paths M | {1…5 000}, K × M ≤ 5 000 000 | always |
| `v` | engine version | ENG-40 | always written |
| `s` | seed | ENG-40 | always written |
| `t` | progress k | {0…K}; absent opens `ready` at 0 | written if not 0 |

`p` is written shortest round-trip (`p=0.55`); it means a probability, as `p` does in LAB01–LAB03 links. A link over K × M ≤ 5 000 000 follows the product-limit rule above: `?steps=10000&paths=1000` opens K = 10 000, M = 200 (its default) and names `paths`.

### Views

- **Paths** (primary) with the theoretical mean k(2p − 1) and band mean ± 2·√(4kp(1 − p)); one path highlighted.
- **Position distribution** (secondary) at the current step k: mass over the reachable lattice vs the exact pmf P(S_k = 2j − k) = C(k, j)·p^j·(1 − p)^{k−j}.
- **Time above zero** (always shown, DEC-135): histogram of each path's fraction of steps 1..k that end strictly above 0 (a step ending at 0 counts as neither above nor below), 20 bins on [0, 1]; the arcsine density 1/(π√(x(1−x))) overlaid only at p = ½, labelled as a large-k approximation.

### Readouts

At the current step k over all M paths (DEC-134):

| Empirical (over all M paths at step k) | Theory |
| --- | --- |
| Steps k / K | — |
| mean of S_k | k(2p − 1) |
| sample variance of S_k (divisor M − 1, ENG-50) | 4kp(1 − p) |
| share with S_k > 0 | P(Bin(k, p) > k/2) |

Every empirical value is '—' (undefined) at k = 0, with "Needs at least 1 step."; the variance is '—' at M = 1, with "Needs at least 2 paths." (DEC-134).

The position distribution shows bars on the reachable lattice over DEC-22's range of Bin(k, p), the up-count j mapped to the position 2j − k, with below/above counters, against the exact pmf; at k = 0 it is a single bar at 0 (DEC-134).

**Time above zero** (DEC-135). A path's time above zero at step k is the number of its steps 1..k whose position S_i is strictly above 0, divided by k; a step ending at 0 counts as neither above nor below. The fractions fall in 20 bins on [0, 1] with DEC-22's edge rule (a fraction on an inner edge goes to the upper bin, 1 to the last, closed bin); the histogram is empty at k = 0. The chart is always drawn; when p ≠ ½ the arcsine curve is not overlaid and the caption reads "The arcsine curve applies only at p = 0.5." (DEC-50's keep-the-chart precedent).

### Presets

"Fair coin (p = 0.5)" `fair` (p = 0.5) · "Slight drift (p = 0.55)" `slight-drift` (p = 0.55) · "Drift down (p = 0.45)" `drift-down` (p = 0.45) · "Strong drift (p = 0.75)" `strong-drift` (p = 0.75). A preset sets only p, and keeps K, M, the seed and progress; "Reset to defaults" keeps the seed and progress (DEC-132, UX-16).

### Try this

Each experiment sets only the listed values and keeps the seed. Progress *End* sets progress to the new K (DEC-29, DEC-133). In this order:

| Id | Sets | Progress |
| --- | --- | --- |
| `try-one-vs-crowd` | p = 0.5, K = 500, M = 1; the text asks to raise M to 200 | End |
| `try-sqrt-spread` | p = 0.5, K = 2 000, M = 50; the band grows like √k, not k | End |
| `try-drift-wins` | p = 0.55, K = 5 000, M = 20; the drift k(2p − 1) eventually beats the spread | End |
| `try-arcsine` | p = 0.5, K = 1 000, M = 100; most walks spend most of their time on one side | End |
| `try-certain` | p = 1, K = 500, M = 200; the variance readout is 0 (LAB06-3) | End |

The page's copy - title and description, *What you see*, the Theory lead, formulas and paragraphs, the caveats, the presets and Try this texts, labels, legend, readouts, the stage tag and the work warning, the phone strip, axes and chart headings, the canvas words, accessible names, the summary, the announcement and messages - is the *LAB06 copy* section of spec Q-022 (`docs/Specs/archive/quant/Q-022-lab06-page.md`), held verbatim in Quant.Web's `Text/Lab06Text` and `Formulas.Lab06Theory`.

### Acceptance criteria

- **LAB06-1** Every increment is ±1; every S_k has the parity of k.
- **LAB06-2** Statistics use all M paths even when 200 are drawn.
- **LAB06-3** p = 0 gives every path S_k = −k; p = 1 gives +k; variance readout 0.
- **LAB06-4** Increasing K extends paths without altering existing steps.

---

## LAB07 — Monte Carlo

**Question:** how does randomness compute a deterministic number, and how accurate is it after N draws?

Path: `/labs/monte-carlo` (DEC-155).

Prerequisites: high-school algebra; the Law of large numbers lab helps. Estimated time: about 10 min (DEC-155).

Estimate π from points (U₁, U₂) uniform on [0, 1]².

| Estimator | Per-point value | Estimate | Variance per point |
| --- | --- | --- | --- |
| Hit-or-miss | 4·𝟙{U₁² + U₂² ≤ 1} | mean | 16·(π/4)(1 − π/4) ≈ 2.697 |
| Mean value | 4·√(1 − U₁²) | mean | 32/3 − π² ≈ 0.797 |

Both use the same points, so switching estimator morphs the estimate trace and shows variance reduction directly.

### Parameters

| Parameter | Range | Default | Class |
| --- | --- | --- | --- |
| Points N | 1 … 1 000 000 | 20 000 | S |
| Estimator | hit-or-miss / mean value | hit-or-miss | M |
| Replicates R (for the spread view) | 1 … 1 000 | 5 (DEC-155, DEC-56) | S |

N × R ≤ 5 000 000. Points drawn on the square: first 20 000, then a density raster. Progress unit: point. 1× = 1 000 points/s (the replicate view fills in alongside). Every parameter always applies.

**Runs and streams** (DEC-155). There are R runs, and the main run - the one on the square, the convergence and the readouts - is run 1, one of the R, marked on the spread; all R runs advance point by point together, so at progress k the spread shows every run's π̂ after its first k points. The work is N × R point pairs. Point i = 0 … N − 1 of the main run uses stream `("lab07", "points", i)`; U₁ and U₂ are its first two uniforms. Run r = 2 … R uses stream `("lab07", "reps", r − 1)`; its point i is the (2i + 1)-th and (2i + 2)-th uniforms. A run's points do not depend on N or R, and the runs are independent.

**Hit test and estimates** (DEC-155). A point is a hit when `U₁·U₁ + U₂·U₂ ≤ 1`, evaluated as written in IEEE double (two products and one sum, each rounded, no fused multiply-add); its height is `4·√(1 − U₁·U₁)`. Both are computed in one pass for every point of every run, so switching estimator draws nothing. Over the first k points of a run, with H_k the hits and S_k the heights summed in point order, π̂ = 4·H_k / k (hit-or-miss) or S_k / k (mean value). Every value is bit-exact on every device.

**Product limit** (DEC-155, as DEC-59). The N control's maximum is min(1 000 000, ⌊5 000 000 / R⌋) and the R control's maximum is min(1 000, ⌊5 000 000 / N⌋); a typed value over it is refused. A link over the limit drops `reps` to its default, or `n` if `reps` was not in the link, with the ENG-42 notice naming the dropped key. At N = 1 000 000 the default R sits exactly on the limit (1 000 000 × 5 = 5 000 000), so only a link carrying both `n` and `reps` can break it.

No curated item - a preset, a Try this or the default - sets N × R above `Lab07.WorkWarningLevel`, initially 100 000 (DEC-56's rule, DEC-155). Spec Q-024 measured the level at x6 (N* = 100 000, the level unchanged), so the default R and the curated sizes stay at R1's 100 000 row (DEC-174, DEC-175); N stays 20 000.

### URL keys

ENG-40 with these keys, in this order (DEC-155). Keys are lowercase. A key is written only when it differs from its default (DEC-29). There is no view key: the square, the convergence and the spread are always shown.

| Key | Parameter | Values / range | Applies when |
| --- | --- | --- | --- |
| `n` | points N | {1…1 000 000}, N × R ≤ 5 000 000 | always |
| `est` | Estimator | `hit`, `mean` | always |
| `reps` | replicates R | {1…1 000}, N × R ≤ 5 000 000 | always |
| `v` | engine version | ENG-40 | always written |
| `s` | seed | ENG-40 | always written |
| `t` | progress k | {0…N}; absent opens `ready` at 0 | written if not 0 |

A link over N × R ≤ 5 000 000 follows the product-limit rule above: `?n=1000000&reps=1000` opens N = 1 000 000, R = 5 (its default) and names `reps`.

### Views

- **Square** (primary): quarter circle, points coloured inside/outside (hit-or-miss) or the curve √(1 − x²) with sampled heights (mean value).
- **Convergence** (secondary): π̂ after k points (log x) with the line π and band π ± 1.96·√(v/k).
- **Spread** (tertiary): histogram of π̂ over R replicates at the current k vs N(π, v/k).

### Readouts

Every readout is at the current progress k (DEC-158): Points k / N; hits over all k main-run points, shown under hit-or-miss only; π̂ of the main run (selected estimator) vs π; |π̂ − π|; the theoretical standard error √(v/k) for the selected estimator; the standard deviation of π̂ over the R runs at k points vs √(v/k).

π̂, its error, the standard error and the spread values are '—' (undefined) with "Needs at least 1 point." at k = 0 (LAB07-1). The standard deviation over runs is '—' with "Needs at least 2 replicates." at R = 1 (DEC-158).

### Presets

"Hit or miss" `hit-or-miss` (estimator hit-or-miss) · "Mean value" `mean-value` (estimator mean value) · "1 000 points" `few-points` (N = 1 000) · "100 000 points, 1 replicate" `many-points` (N = 100 000, R = 1). A preset sets only its values and keeps every other value, the seed and progress (clamped to N); "Reset to defaults" keeps the seed and progress (DEC-156, UX-16). `many-points`' R is R1's 100 000 row (the measured level, spec Q-024).

### Try this

Each experiment sets only the listed values and keeps the seed. Progress *End* sets progress to the new N (DEC-29, DEC-157). Sizes are for the work warning level 100 000, measured by spec Q-024 (DEC-56, DEC-175). Titles and texts are spec Q-024's. In this order:

| Id | Sets | Progress |
| --- | --- | --- |
| `try-switch-estimator` | estimator hit-or-miss, N = 2 000, R = 50; the text asks to switch to mean value, about 1.84× narrower | End |
| `try-four-times-n` | estimator hit-or-miss, N = 500, R = 50; the text asks to set N to 2 000, the spread halves | End |
| `try-one-run-vs-many` | estimator hit-or-miss, N = 1 000, R = 100; one run can be lucky (LAB07-4) | End |
| `try-first-points` | estimator hit-or-miss, N = 100, R = 200; π̂ moves in steps of 4/k | End |
| `try-long-run` | estimator hit-or-miss, N = 100 000, R = 1 | End |

The page's copy - title and description, *What you see*, the Theory lead, formulas and paragraphs, the caveats, the presets and Try this texts, labels, legend, readouts, the stage tag and the work warning, the phone strip, axes and chart headings, the canvas words, accessible names, the card, the summary, the announcement and messages - is the *LAB07 copy* section of spec Q-024 (`docs/Specs/archive/quant/Q-024-lab07-page.md`), held verbatim in Quant.Web's `Text/Lab07Text` and `Formulas.Lab07Theory`.

### Acceptance criteria

- **LAB07-1** π̂ is undefined at N = 0 and defined from N = 1.
- **LAB07-2** Counters N and hits match all generated points, not only drawn ones.
- **LAB07-3** Speed changes never alter π̂ for the same N and seed.
- **LAB07-4** Explanation states the spread is demonstrated by replicates, not guaranteed for one run.
- **LAB07-5** Statistical test: sd of π̂ over replicates within ±4 SE of √(v/N) for both estimators.

---

## LAB13 — Joint Distributions, Covariance and Correlation

**Question:** how do two random quantities move together, what do covariance and correlation measure, and what do they miss?

Path: `/labs/joint-distributions-covariance-and-correlation` (DEC-448). Prerequisites: LAB01. Estimated time: about 10 min. Release 1.3.

A pair (U, V) with mean 0 and variance 1 each and correlation ρ is drawn from the chosen family, then scaled: X = σ_x·U, Y = σ_y·V. The families (DEC-451):

| Family | (U, V) | Pearson correlation |
| --- | --- | --- |
| Normal | U = Z₁, V = ρZ₁ + √(1 − ρ²)·Z₂ | ρ |
| Student t, ν = 3 | the normal pair times √((ν − 2)/W), W ~ χ²_ν, independent of Z | ρ |
| Mixture | an independent standard-normal pair as the main cloud plus an outlier cluster of weight 5 % at distance d along the diagonal (sign of ρ), standardised; d grows with \|ρ\| and is 0 at ρ = 0, where the mixture is the independent normal pair | ρ |
| Parabola | U = Z₁, V = (Z₁² − 1 + τ·Z₂)/√(2 + τ²), τ = 0.5 | 0, whatever ρ |

The mixture's cluster distance d is solved from ρ in Q-063; at ρ = 0 there is no separate cluster. With the parabola, ρ does not apply: the control is disabled with the note "Correlation is 0 for this family."

### Parameters

| Parameter | Range | Default | Class |
| --- | --- | --- | --- |
| Family | normal, student-t, mixture, parabola | normal | M |
| Correlation ρ | [−0.99, 0.99] | 0.6 | M |
| Scale σ_x | [0.5, 2] | 1 | M |
| Scale σ_y | [0.5, 2] | 1 | M |
| Points n | 2 … 5 000 | 500 | S |
| Slice centre x₀ (in units of σ_x) | [−2.5, 2.5] | 1 | V |
| Show the independent pair (Z₁, Z₂) | on / off | off | V |
| Covariance ellipses | on / off | on | V |

Progress unit: point. 1× = 25 points/s. One stream per point; no model value enters the draws, so the cloud is prefix-stable in n and a model change morphs the same points (UX-13). The work warning level is `Lab13.WorkWarningLevel` = 5 000, the largest n, so the warning is unreachable: spec Q-064 measured it at x6 (N* = 5 000; the n flick to 5 000 339 ms, a seed change at 5 000 485 ms, both within ENG-61's 500 ms).

### URL keys

ENG-40 with these keys, in this order, lowercase, written only when different from the default (DEC-29).

| Key | Parameter | Values / range | Applies when |
| --- | --- | --- | --- |
| `family` | family | `normal`, `student-t`, `mixture`, `parabola` | always |
| `rho` | correlation ρ | [−0.99, 0.99] | family is not `parabola` |
| `sx` | σ_x | [0.5, 2] | always |
| `sy` | σ_y | [0.5, 2] | always |
| `n` | points | {2…5 000} | always |
| `x0` | slice centre | [−2.5, 2.5] | always |
| `z` | independent pair | `off`, `on` | family is `normal` |
| `ellipse` | ellipses | `on`, `off` | family is `normal` |

### Views

- **Joint** (primary): the scatter of (X, Y) with marginal histograms on both axes; the 1σ and 2σ covariance ellipses for the normal family. With `z` on, the points show (σ_x Z₁, σ_y Z₂) and turning it off morphs each point to its correlated position (the Cholesky step as motion, UX-12).
- **Conditional slice** (secondary): the points with |X/σ_x − x₀| ≤ 0.25 highlighted on the scatter; beside it the histogram of their Y with, for the normal family only, the density N(ρσ_y x₀, σ_y²(1 − ρ²)); other families show "Theory not available for this family" (PRD-03).
- **Matrices** (panel): the covariance matrix Σ and its Cholesky factor L, theory and sample.

### Readouts

| Empirical | Theory |
| --- | --- |
| sample covariance | ρσ_xσ_y (0 for the parabola) |
| Pearson r | ρ (0 for the parabola) |
| sample variances | σ_x², σ_y² |
| sample Σ and its Cholesky factor | Σ = [[σ_x², ρσ_xσ_y], [ρσ_xσ_y, σ_y²]], L = [[σ_x, 0], [ρσ_y, σ_y√(1 − ρ²)]] |
| slice: points, mean and SD of Y | normal only: ρσ_y x₀ and σ_y√(1 − ρ²) |

Undefined: n < 2 makes the sample covariance, r and the sample matrices '—' ("Needs at least 2 points."); a slice with fewer than 2 points makes its SD '—', with none its mean too; a sample Σ that is not positive definite makes the sample L '—' ("The sample covariance is singular.").

### Computation (Q-063)

- **Draws.** Point i (0-based) has its own stream, item i of the stream named `point` of the lab, and draws in this order: Z₁, Z₂, G₁, G₂, G₃ (standard normal), then M (uniform on (0, 1)). Six draws per point whatever the family, so a change of family or ρ moves the same points and the cloud is prefix-stable in n. The run stores Z₁, Z₂, W = G₁² + G₂² + G₃² and M per point; nothing a parameter touches is stored.
- **Mixture.** With p = 0.05 and B = p(1 − p): d² = |ρ| / (B(1 − |ρ|)) and s = sign(ρ) (+1 at 0). The raw pair is (Z₁, Z₂) when M ≥ p, else (d + Z₁, s·d + Z₂); then U = (U′ − p·d) / √(1 + B·d²) and V = (V′ − p·s·d) / √(1 + B·d²). The main cloud and the cluster both have unit spread, the theory correlation is ρ exactly, and at ρ = 0 the pair is the normal family's. The standardised cluster centre is at most √((1 − p)/p), about 4.36, inside the axis range; points beyond the range are counted, not drawn.
- **Student t.** ν = 3, so the factor is √(1/W).
- **Slice.** The shown pair is (Z₁, Z₂) with the independent pair on in the normal family, else (U, V) - a kept `z` = on outside the normal family shows (U, V); the band, the slice and its histogram follow the points as shown. A point is in the slice when |x/σ_x − x₀| ≤ `SliceHalfWidth` = 0.25 (x₀ in units of σ_x, as above). The theory for the normal family is read at the band centre: mean ρσ_y x₀, SD σ_y√(1 − ρ²), or 0 and σ_y with the independent pair on.
- **Histograms.** The marginals of the shown X and Y: 36 bins over [−4.5σ, 4.5σ] of their own scale. The slice histogram of Y: 24 bins over [−4.5σ_y, 4.5σ_y]. The range is fixed for every family, in standardised units, so the axes agree; points outside it are counted as below and above, not binned.
- **Sample moments.** Divisor k − 1, computed in the standardised pair and then scaled, so r is bit-identical under a change of σ.
- **Undefined, in order.** k < 2: "Needs at least 2 points." for the covariance, r, variances and sample matrices. Zero spread in U or V at k ≥ 2: r is undefined as "no spread". The sample L: needs at least 2 points first, then "singular" when the determinant is at most 1e-12 of S₁₁S₂₂ (so at k = 2 and at zero spread). The slice mean needs 1 point, its SD 2.

### Presets

Each sets the family and ρ and keeps the scales, n, the view switches, the seed and progress: `independent` (normal, ρ = 0) · `strong-positive` (normal, 0.8) · `negative` (normal, −0.6) · `heavy-tails` (student-t, 0.6).

### Try this

Each sets only the listed values, the defaults otherwise, keeps the seed, and sets progress to *End*. In this order:

| Id | Sets | Shows |
| --- | --- | --- |
| `try-scale` | σ_x = 2 | the covariance doubles; r does not move |
| `try-same-r` | family mixture | the same r as the default, a different picture |
| `try-zero-not-independent` | family parabola | r near 0, yet Y is a function of X plus noise |
| `try-small-sample` | ρ = 0, n = 20 | sample r far from 0 by chance |
| `try-condition` | ρ = 0.8, x₀ = 2 | the conditional mean moves, the conditional SD shrinks |
| `try-cholesky` | z = on | the independent pair; turn it off to watch L act |
| `try-near-singular` | ρ = 0.99 | L's lower-right entry near 0: almost one dimension |

The page's copy - title and description, *What you see*, the Theory lead, formulas and paragraphs, the caveats, the presets and Try this texts, the panel's labels and notes, legend, captions, readouts and their reasons, the phone strip, axes and chart headings, accessible names, the card, the summary, the announcement, messages and the Methodology sections - is the copy file of spec Q-064 (`docs/Specs/archive/quant/Q-064-lab13-page.copy.md`), held in Quant.Web's `Text/Lab13Text` (the card in `CatalogueText`, Methodology in `MethodologyText`).

### Acceptance criteria

- **LAB13-1** Statistical test at the defaults, per family: the sample r is within 4 standard errors of the theory value, with the standard error estimated over seeds.
- **LAB13-2** Changing σ_x or σ_y leaves the sample r unchanged (relative 1e-12) and scales the sample covariance by the same factor.
- **LAB13-3** L·Lᵀ = Σ within relative 1e-12, theory and sample.
- **LAB13-4** With the parabola, the theory r is exactly 0 and the ρ control is disabled with its note.
- **LAB13-5** The conditional density is drawn only for the normal family.
- **LAB13-6** The explanation states that correlation measures linear dependence only, that ρ = 0 implies independence for the bivariate normal but not in general, and why a 3×3 correlation matrix can be impossible (positive semidefiniteness); these are Theory text, not controls (DEC-451).

---

## LAB14 — Linear Regression and Least Squares

**Question:** which straight line fits a cloud of points best, how sure can we be of its slope, and what can break it?

Path: `/labs/linear-regression-and-least-squares` (DEC-448). Prerequisites: basic statistics (mean, variance, hypothesis tests); the Joint distributions, covariance and correlation lab helps. Estimated time: about 12 min. Release 1.3.

Generic notation, no finance (DEC-450): x_i ~ Uniform(−3, 3), y_i = b₀ + b₁x_i + s·(1 + h|x_i|)·ε_i with independent standard normal ε_i. h > 0 makes the noise grow with |x| (heteroskedasticity). An optional extra point (x_o, y_o) is placed by the user, not drawn: dragged on the scatter or set by its x_o and y_o sliders (WCAG 2.5.7). With the extra point, n in the fit and in the leverage formula counts it; the Points control counts drawn points only.

**Draws.** Two streams of the lab, `x` and `eps`, one generator each (item 0 of each, from the seed). Point i (0-based) takes the (i + 1)th uniform of `x`, U_i, and the (i + 1)th standard normal of `eps`, ε_i, and x_i = −3 + 6U_i. No parameter, not n and not the extra point, enters the draws: the cloud is prefix-stable in n and a model change moves the same points. The stream names are part of engine v1's realisation; a change bumps the engine version (ENG-44).

The user's trial line is c₀ + c₁x. OLS gives b̂₀, b̂₁; SSE(c₀, c₁) = Σ(y_i − c₀ − c₁x_i)².

### Parameters

| Parameter | Range | Default | Class |
| --- | --- | --- | --- |
| True intercept b₀ | [−5, 5] | 1 | M |
| True slope b₁ | [−3, 3] | 0.8 | M |
| Noise s | [0, 3] | 1 | M |
| Heteroskedasticity h | [0, 2] | 0 | M |
| Points n | 3 … 1 000 | 50 | S |
| Trial intercept c₀ | [−10, 10] | 0 | V |
| Trial slope c₁ | [−5, 5] | 0 | V |
| Extra point | on / off | off | M |
| Extra point x_o | [−6, 6] | 5 | M |
| Extra point y_o | [−15, 15] | −5 | M |
| Residual squares | on / off | off | V |
| Reverse regression (x on y) | on / off | off | V |

Progress unit: point. 1× = 2.5 points/s. The extra point is shown and included in the fit at every progress, from the first frame. The trial line moves by its sliders and by dragging its two handles on the scatter or the point on the SSE map; every drag has its slider (WCAG 2.5.7). "Fit OLS" sets c₀, c₁ to b̂₀, b̂₁ of the shown sample. The work warning level is `Lab14.WorkWarningLevel` = 1 000, the largest n, so the warning is unreachable: spec Q-066 measured it at x6 (N* = 1 000; the n flick to 1 000 293 ms, a seed change at 1 000 461 ms, both within ENG-61's 500 ms).

### URL keys

ENG-40 with these keys, in this order, lowercase, written only when different from the default (DEC-29).

| Key | Parameter | Values / range | Applies when |
| --- | --- | --- | --- |
| `b0` | true intercept | [−5, 5] | always |
| `b1` | true slope | [−3, 3] | always |
| `noise` | noise | [0, 3] | always |
| `h` | heteroskedasticity | [0, 2] | always |
| `n` | points | {3…1 000} | always |
| `c0` | trial intercept | [−10, 10] | always |
| `c1` | trial slope | [−5, 5] | always |
| `extra` | extra point | `off`, `on` | always |
| `xo` | extra point x | [−6, 6] | `extra` is `on` |
| `yo` | extra point y | [−15, 15] | `extra` is `on` |
| `squares` | residual squares | `off`, `on` | always |
| `reverse` | reverse regression | `off`, `on` | always |

### Views

- **Scatter** (primary): the points, the true line (`theory`), the OLS line (`empirical`), the trial line with its handles and its residuals as vertical segments (as squares when `squares` is on). With the extra point, the OLS line without it is drawn dashed. With `reverse`, the x-on-y line is drawn too.
- **SSE map** (secondary): SSE over (c₀, c₁) as a 2D heatmap with contours, the OLS minimum marked and the trial point on it; no 3D (as LAB11, DEC-331).
- **Residuals** (tertiary): OLS residuals against x; with h > 0 they fan out.

### Readouts

| Empirical | Theory |
| --- | --- |
| SSE of the trial line, SSE of OLS | — |
| b̂₀, b̂₁ with standard errors and 95 % confidence intervals | b₀, b₁ |
| t-statistic and two-sided p-value for b̂₁ = 0 | — |
| R² and r | b₁²·3 / (b₁²·3 + s²(1 + 3h + 3h²)) |
| residual standard error s_e | s√(1 + 3h + 3h²) |
| with `reverse`: slope of x on y; product of the two slopes (equals r²) | — |
| with the extra point: b̂₁ without it, its leverage 1/n + (x_o − x̄)²/Σ(x − x̄)² | — |

Standard errors as LAB09: s_e² = SSE/(n − 2), with Student t at n − 2 degrees of freedom. With h > 0 a note under the readouts says the classical standard errors assume constant noise and are not trustworthy here (robust standard errors are not shown, DEC-450).

Undefined, in this order of precedence, each tested on the computed value: at n < 2 every empirical value is '—' (needs 2); at n ≤ 2 the standard errors, intervals, t and p are '—' (needs 3); with no spread in x, b̂₁, b̂₀ and everything after them are '—' ("No spread in x."); with no spread in y, R², r and the reverse slope are '—'; t and p are '—' when se(b̂₁) is 0.

### Presets

Each sets b₁, s and h and keeps b₀, n, the trial line, the extra point, the view switches, the seed and progress: `clean` (0.8, 0.3, 0) · `noisy` (0.8, 2.5, 0) · `fan` (0.8, 1, 1.5) · `flat` (0, 1, 0).

### Try this

Each sets only the listed values, the defaults otherwise, keeps the seed, and sets progress to *End*. In this order:

| Id | Sets | Shows |
| --- | --- | --- |
| `try-fit` | c₀ = 1, c₁ = 0.8 | the true line is close to, but not, the least-squares line |
| `try-leverage` | extra on, x_o = 6, y_o = −10 | a far point drags the slope |
| `try-no-leverage` | extra on, x_o = 0, y_o = 10 | a central outlier moves the intercept, barely the slope |
| `try-fan` | h = 2 | the residual fan; the classical standard errors understate the slope's uncertainty |
| `try-few` | n = 5 | wide confidence intervals |
| `try-two-lines` | s = 2, reverse on | two different lines; their slopes multiply to r² |
| `try-no-slope` | b₁ = 0, n = 30 | the slope test usually finds nothing |

The page's copy - title and description, *What you see*, the Theory paragraphs, formulas and caveats, the presets and Try this texts, the panel's labels and notes, legend, captions, readouts and their reasons, the phone strip, axes and chart headings, accessible names, the card, the summary, the announcement and the Methodology section - is the copy file of spec Q-066 (`docs/Specs/archive/quant/Q-066-lab14-page.copy.md`), held in Quant.Web's `Text/Lab14Text` (the card in `CatalogueText`, Methodology in `MethodologyText`).

### Acceptance criteria

- **LAB14-1** SSE at the OLS fit is at most the SSE of any trial line; "Fit OLS" makes them equal (absolute 1e-12·max(Syy, 1)).
- **LAB14-2** Statistical test at the defaults: b̂₀ and b̂₁ unbiased within 4 SE over seeds; the 95 % intervals cover the true value in 95 % ± 3 % of 2 000 seeds at h = 0.
- **LAB14-3** The product of the y-on-x and x-on-y slopes equals r² (relative 1e-12).
- **LAB14-4** With the extra point, both fits are shown and the leverage readout equals its formula.
- **LAB14-5** With h > 0 the constant-noise note is shown; with h = 0 it is not.
- **LAB14-6** The explanation states OLS as minimising SSE, the normal equations, the slope as r·s_y/s_x, and the link to LAB09's β̂ without repeating LAB09's finance (DEC-450).
