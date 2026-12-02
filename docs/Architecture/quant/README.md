# Quant architecture

The Quant zone (`src/Quant/`) as implemented. Descriptive like the rest of `docs/Architecture/`: where this and the code disagree, the code wins. Product rules live in [docs/Quant/spec/](../../Quant/spec/README.md); decisions in its `07-decisions.md`.

`src/Quant/` is Quant's frontend (spec Q-002; DEC-15 in [`docs/Quant/spec/07-decisions.md`](../../Quant/spec/07-decisions.md)): `Kmg.Lumini.Quant.Bff`, a
Blazor Web App server, and `Kmg.Lumini.Quant.Web`, its WebAssembly client project. Quant's pages
are public (DEC-04) and must be visible to search engines and link previews (DEC-09), which a
standalone WebAssembly client cannot serve, because it renders nothing for a crawler. The
browser still talks only to its same-origin BFF, which hosts its WebAssembly client. The zone
also holds `Kmg.Lumini.Quant.LabEngine`, the lab engine library (spec Q-003), which Quant.Web
references (spec Q-006); Quant.Bff reaches it only through Quant.Web. See
[01-Solution-Structure.md](../01-Solution-Structure.md), *Quant lab engine*.

## How to read this folder

Read this map, then only the file your change touches. A lab page change reads its own lab file and the sections of `lab-framework.md` it uses; a new lab starts from the newest lab file of the same kind as its template. Do not read the folder whole. Each file names its topics as headings, none over 8 KB; `grep -n '^#' <file>` lists them with their line numbers, so read only the range you need, and a reference written *like this* in the text is one of those topics.

| File | Holds |
| --- | --- |
| [frontend.md](frontend.md) | Render modes; Where a component lives; Quant design tokens; The pages; One lab registry; The top bar; The footer; The page frame; The preview island; Preview playback: `PreviewPolicy` and `CardPreviewSlot`; Methodology and About; Content Security Policy by nonce; Unknown paths answer 404; Reserved paths; Antiforgery is off, and no cookie is set; Quant's script tags; No sessions; Caching: HTML is `private, no-cache`; Tests |
| [lab-framework.md](lab-framework.md) | The island and its prerender; Chart y titles; Lab-generic and per-lab types; Shared controls, readouts and feedback; The stage module, `js/lab-stage.js`; The layout table; The bridge: `[JSImport]` and `[JSExport]`; Key routing; Progressive fill and provisional frames; The address bar follows the state without history entries; Formulas and text |
| [status.md](status.md) | What is done and what is pending across the zone: Implemented; Not yet implemented; Deferred; Not yet decided |

## Labs

| Lab | Route | File |
| --- | --- | --- |
| LAB01 | `/labs/distributions` | [labs/lab01-distributions.md](labs/lab01-distributions.md) |
| LAB02 | `/labs/law-of-large-numbers` | [labs/lab02-law-of-large-numbers.md](labs/lab02-law-of-large-numbers.md) |
| LAB03 | `/labs/central-limit-theorem` | [labs/lab03-central-limit-theorem.md](labs/lab03-central-limit-theorem.md) |
| LAB04 | `/labs/estimation-and-confidence-intervals` | [labs/lab04-estimation-and-confidence-intervals.md](labs/lab04-estimation-and-confidence-intervals.md) |
| LAB05 | `/labs/hypothesis-tests` | [labs/lab05-hypothesis-tests.md](labs/lab05-hypothesis-tests.md) |
| LAB06 | `/labs/random-walks` | [labs/lab06-random-walks.md](labs/lab06-random-walks.md) |
| LAB07 | `/labs/monte-carlo` | [labs/lab07-monte-carlo.md](labs/lab07-monte-carlo.md) |
| LAB08 | `/labs/bachelier-and-brownian-motion` | [labs/lab08-bachelier-and-brownian-motion.md](labs/lab08-bachelier-and-brownian-motion.md) |
| LAB09 | `/labs/sharpe-and-the-capm` | [labs/lab09-sharpe-and-the-capm.md](labs/lab09-sharpe-and-the-capm.md) |
| LAB10 | `/labs/black-scholes-and-replication` (Price, Monte Carlo and Hedging) | [labs/lab10-black-scholes-and-replication.md](labs/lab10-black-scholes-and-replication.md) |
| LAB11 | `/labs/dupire-and-local-volatility` (page and engine; listed) | [labs/lab11-dupire-and-local-volatility.md](labs/lab11-dupire-and-local-volatility.md) |
| LAB12 | `/labs/carr-madan-and-fft-pricing` (page and engine; listed) | [labs/lab12-carr-madan-and-fft-pricing.md](labs/lab12-carr-madan-and-fft-pricing.md) |
| LAB13 | `/labs/joint-distributions-covariance-and-correlation` (page and engine; listed) | [labs/lab13-joint-distributions-covariance-and-correlation.md](labs/lab13-joint-distributions-covariance-and-correlation.md) |
| LAB14 | `/labs/linear-regression-and-least-squares` (page and engine; listed) | [labs/lab14-linear-regression-and-least-squares.md](labs/lab14-linear-regression-and-least-squares.md) |
| LAB15 | `/labs/heston-and-stochastic-volatility` (page and engine, Smile and Paths tabs; listed) | [labs/lab15-heston-and-stochastic-volatility.md](labs/lab15-heston-and-stochastic-volatility.md) |

A new lab gets its own file here at close-out, with the sections *Page*, *Engine tests*, *Manual browser checks* and *Current state*, and a row above. What it adds to the shared framework goes into `lab-framework.md`, not into its lab file.

## Status

What is done and what is pending across the zone is in [status.md](status.md); lab-specific items are in each lab file's *Current state*.
