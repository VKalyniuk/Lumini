# Q-007 - Shell pages: home, catalogue, methodology, about

- **Status:** Implemented
- **Tier:** 2
- **Services:** Quant (Quant.Bff, Quant.Web), docs/Quant/spec
- **Architecture docs:** docs/Architecture/05-BFF-Topology.md, docs/Architecture/08-Testing-Strategy.md

Tier 2: it publishes the product paths `/labs`, `/methodology`, `/about` and replaces `/`
(DEC-18), crosses Quant.Bff and Quant.Web, and extends the island and stage contract with
previews (decided by tech-lead).

Third spec of the first vertical slice (DEC-26): Q-005 (model) -> Q-006 (LAB01 page) ->
**Q-007 (this)** and Q-008 (O-02 directions) in parallel. Its code starts after Q-006 merges,
on top of Q-006's stage registry, `start` flags, shared frame loop and `Lab01StageSvg`
(Q-006, open question 15); LAB02 starts after this spec merges (DEC-26).

## Problem

After Q-006, Quant has one lab page (`/labs/distributions`) and a top bar whose "Labs" menu is
a hard-coded list (`Components/Layout/MainLayout.razor`, `BuiltLabs`). `/` is still the Q-002
placeholder (`Components/Pages/Home.razor`: wordmark, heading, one line). The product paths
`/labs`, `/methodology` and `/about` reserved by DEC-18 answer 404. The site map of
`docs/Quant/spec/02-experience-and-design.md` 2.1 - a home page with a live hero, a lab
catalogue, a methodology page and an about page - does not exist, and nothing explains to a
visitor how the numbers are made (PRD-03, PRD-04).

## Outcome

- `/` is the home page: headline, pitch, two calls to action, a live LAB01 hero that builds
  once and holds, and a "Start here" card for each built lab.
- `/labs` lists the built labs by group, each card with a preview, title, question,
  prerequisites and time, and a roadmap line.
- `/methodology` explains the engine in plain language with typeset formulas; `/about` says
  what Quant is, the roadmap and the credits.
- The top bar has "All labs" in the Labs menu, the Labs menu fed by one lab registry, and a
  Methodology link; every page has a footer.
- Every page is server-rendered, carries `noindex` (DEC-17), its own title and description,
  the CSP nonce and `private, no-cache`, and sets no cookie.
- Previews and the hero reuse the LAB01 stage; off-screen or reduced-motion stages do not
  animate; the frame budget holds on `/` and `/labs`.

## Out of scope

- **LAB02 and later labs**, and "coming soon" cards: none until built (DEC-26).
- **The O-02 directions**: Q-008 (DEC-28); this spec adds no design tokens.
- **Ownership, contact and legal notice** on About and in the footer: open item O-11, blocks
  launch only (product-owner).
- **Link-preview images and removing `noindex`**: release 1.0 work (DEC-17, DEC-27).
- **A page-load budget**: the product spec has none; time to live is measured for
  information.

## Contracts

No `*.Sdk`, no API endpoint. The contracts are the routes, the island parameters, the
registry and the preview policy.

### Routes (Quant.Bff, static SSR)

| Route | Component | Title | Description |
|---|---|---|---|
| `/` | `Components/Pages/Home.razor` (replaces the placeholder) | "Quant - interactive labs for probability, statistics and quant finance" | "Interactive labs for probability, statistics and quantitative finance. Change a parameter, watch the model respond, and share any state with a link." |
| `/labs` | `Components/Pages/Labs/Index.razor` | "Labs - Quant" | "All Quant labs: interactive models of probability, statistics and quantitative finance, each with its prerequisites and estimated time." |
| `/methodology` | `Components/Pages/Methodology.razor` | "Methodology - Quant" | "How Quant generates random numbers, keeps every result reproducible from a link, computes statistics and histograms, and how accurate the numbers are." |
| `/about` | `Components/Pages/About.razor` | "About - Quant" | "What Quant is, what is available now, what comes next, and the papers and sources behind it." |

Text lives in Quant.Web `Text/` (new static classes `SiteText`, `HomeText`, `CatalogueText`,
`MethodologyText`, `AboutText`); new formulas in `Text.Formulas` and `Formulas.All`, so
`FormulasTests` covers them (decided by tech-lead).

### Lab registry (Quant.Web)

- `Labs/LabEntry.cs`: `sealed record LabEntry(string Id, string Slug, LabGroup Group, string
  Title, string Question, string Prerequisites, int Minutes, string HeroQuery)`;
  `string Path => "/labs/" + Slug`.
- `Labs/LabGroup.cs`: `enum LabGroup { ProbabilityAndStatistics, QuantitativeFinance }`.
- `Labs/LabCatalogue.cs` (static): `IReadOnlyList<LabEntry> Built` (built labs only, DEC-26),
  `LabEntry Get(string id)` (an unknown id throws), `LabEntry Hero` (LAB01),
  `IReadOnlyList<LabEntry> Featured` (built labs, at most three), and the groups that have a
  built lab, in enum order. Id and slug come from the engine constants
  (`Lab01.Id`, `Lab01.Slug`); display strings from `Text.CatalogueText`.
- LAB01's entry: group Probability & Statistics; title "Distributions"; question "What does a
  sample from a distribution look like, and how does it approach the distribution's shape?"
  (doc 4); prerequisites "high-school algebra" (stored lower-case, as the meta line shows it);
  about 10 minutes; hero query `v=1&s=3f9a01c2`
  (the defaults).
- Consumers: MainLayout's Labs menu, `/labs`, Home.

### Preview island (Quant.Web)

- `Labs/LabPreview.razor`, `@rendermode InteractiveWebAssembly`, prerendered; parameters
  `string LabId`, `PreviewMode Mode` (an enum `Hero` / `Card`; interactive-root parameters are
  JSON-serialised, an enum as its number). It switches on `LabId` to `Labs/Lab01/Lab01Preview.razor`.
- `Lab01Preview` opens `Lab01Session.Open(entry.HeroQuery)`, prerenders `Lab01StageSvg` of the
  **Completed** state (Compact for cards), and once interactive registers an `ILabStage` and
  calls `start(stageId, canvasId, flags)` - Hero: `WhenVisible`; Card: `Compact | WhenVisible`;
  never `Keyboard`, never URL writes, never Share.
- In Card mode the island renders the whole card through a shared child `Labs/LabCard.razor`
  (link, preview, text), used by Home and `/labs`, so it receives the pointer and focus events
  (`@onpointerenter`, `@onpointerleave`, `@onfocusin`, `@onfocusout` on the card's `<a>` -
  pointer events, not mouse events). The events only record the intent with a timestamp and
  call `invalidate`; the policy decides on the next `Frame`, so a touch tap never plays
  (`CanHover` is 0). Focus on a card before WebAssembly starts is lost when the island replaces
  its DOM - accepted, as in Q-006.
- The hero's Pause/Play button renders `disabled` until interactive and stays disabled after a
  failed start (the SVG stays); the "Open this in the lab" link is live without script.
- The preview's `ILabStage` calls Q-006's `Lab01StageFrame`; its decisions come from `env`
  (`ReducedMotion`, `CanHover`, `HalfVisible`) passed to `Frame`.
- `Labs/CardPreviewSlot.cs` (plain C#): `int? Claim(int stageId)` (returns the previous owner),
  `void Release(int stageId)` (a no-op unless owner), `bool Owns(int stageId)`; one static
  `CardPreviewSlot.Shared`, touched only when interactive (all islands share one runtime, so
  static state is shared). After a claim the island invalidates the previous owner, which on
  its next `Frame` draws the still and returns `false`; `DisposeAsync` releases.
- `Labs/PreviewPolicy.cs` (plain C#, timestamps in): decides play, hold and reset for the hero
  and the card from the mode, visibility, hover/focus, the `hover` media capability, reduced
  motion and the playback state; `HeroLinkQuery(session)` gives the hero link's query (the entry adds nothing to it; main agent at task 2).

### Behaviour

**Home** (DEC-32, product-owner):

- Order: hero area (text left, live stage right at about 55 % width on desktop; stage under
  the text on phones), then "Start here" with one catalogue card per featured lab (one now),
  then "More labs are on the way - see the roadmap." linking to `/about#roadmap`.
- h1 "See probability happen."; pitch "Quant is a set of interactive labs for probability,
  statistics and quantitative finance. Drag a parameter and the model reshapes in front of
  you; press play and watch a sample build up, one random draw at a time. Every lab is free,
  runs in your browser, and gives you a link that reproduces exactly what you see."; primary
  action "Start with Distributions" -> `/labs/distributions`; secondary "Browse all labs" ->
  `/labs`; section heading "Start here".
- The hero is a display: LAB01 at the defaults (Normal 0, 1; n 5 000; 40 bins; Density; seed
  `3f9a01c2`); no panel, readouts, seed chip or scrubber. Controls: a Pause/Play button
  ("Pause animation" / "Play animation" / "Replay animation") and a link "Open this in the lab
  ->" that opens the shown state: `t = 5000` when Completed (the prerender included), `t = k`
  when paused part-way, no `t` while playing or at 0 (product-owner, DEC-32 as amended); the
  href re-renders only on a playback-state change.
- Prerender (and no script, and a crawler): the Completed state as SVG. The first `Frame` draws
  Completed with transition 0 (replacing the SVG invisibly). On the first frame with
  `HalfVisible` and without `ReducedMotion`: `Seek(0)`, draw with transition 2 (cross-fade
  250 ms), hold 250 ms by timestamp, then play once at 2x (500 observations per second, about
  10 s) and hold Completed ("Replay animation"). Replay is Restart, the same cross-fade, then
  Play. A stage off-screen or in a hidden tab gets no frames, so it pauses by starvation and
  resumes under the long-gap cap of `Playback`; no `visibilitychange` listener. A hero that has
  started keeps playing while 1-49 % visible. Under reduced motion it shows the Completed still
  with "Play animation"; played, it redraws per DEC-30. Switched to Reduced while playing, it
  keeps playing at the DEC-30 cadence; switched back to Full it carries on, and a paused or
  Completed hero does not auto-replay (product-owner). A failed start leaves the SVG.
- Text alternative: "Animated example: 5 000 random draws from a Normal distribution fill a
  histogram that settles onto the bell curve." Not a live region.

**Catalogue `/labs`** (DEC-33, product-owner):

- h1 "Labs"; intro "Each lab is one model you can play with. Change a parameter and the
  picture responds at once; press play and watch the randomness build up. Every lab says what
  you need to know before you start."
- Groups as h2 "Probability & Statistics", "Quantitative Finance", shown only with at least one
  built lab; after the last group "More labs are on the way - see the roadmap." -> `/about#roadmap`.
- A card is one link to the lab with a visible focus ring: preview (decorative, `alt=""`), h3
  title, the question, and the meta line "Prerequisites: high-school algebra · About 10 min"
  (a definition list or visually hidden labels "Prerequisites" and "Estimated time").
- The preview at rest is the Completed still. On a device with hover, while the pointer is
  over the card or it has focus, it plays from 0 at 4x once and holds; leaving returns it to the
  still. Never on touch-only devices, never under reduced motion, never more than one card at a
  time (`CardPreviewSlot`). A card playing when Motion switches to Reduced returns to its still
  at once, with no fade (product-owner).

**Methodology** (DEC-34, product-owner): the copy in *Methodology copy* below, h2 sections,
formulas as MathML strings, references at the foot.

**About** (DEC-34, product-owner): the copy in *About copy* below; the roadmap section has
`id="roadmap"`, shown as Now / Next / Later without release numbers or dates (O-04 is open).

**Top bar and footer** (DEC-35, product-owner): logo -> Labs menu -> Methodology link -> theme
and motion (the Display popover below 768 px). The Methodology link is rendered twice: in the
bar with `hidden min-[25rem]:inline` and as the Labs menu's last item with
`min-[25rem]:hidden` (400 px, checked by hand at 320, 360 and 390 px); both carry
`aria-current` on `/methodology` (tech-lead). The Labs menu starts with "All labs" -> `/labs`, a divider, then
the built labs under their group label; the current page's item has `aria-current="page"`,
compared on the path from `NavigationManager`, ignoring the query.
Footer on every page: a nav "Labs · Methodology · About" and the muted line "Every lab runs in
your browser. Same link, same numbers."; no owner or copyright line (O-11).

**Stages and performance** (tech-lead): all islands on a page share one WebAssembly runtime;
`WhenVisible` stages get no frames off-screen (one `IntersectionObserver` in the module); the
long-gap cap of `Playback` prevents a jump on re-entry; the module's `MutationObserver` on
`data-motion` invalidates the stages, and `PreviewPolicy` decides from `env`. All visible stages together keep main-thread work per
frame p95 <= 33 ms at x6 and <= 16.7 ms at x1 (ENG-61); if they miss, the preview sample size is
cut - never a worker in this spec.

### Methodology copy (Default, product-owner)

Lead: "Every lab in Quant computes its own random numbers and statistics, step by step, in your
browser. This page explains how, so you can judge the numbers you see. The method is fixed for
each version of the simulation engine; this page describes engine version 1."

- **Where the randomness comes from**: "Quant does not use your browser's built-in random
  function. Each lab uses a pseudo-random generator called xoshiro256** (Blackman and Vigna,
  2018): a fast algorithm whose output passes the standard statistical test batteries for
  randomness, including BigCrush. A pseudo-random generator is deterministic: started from the
  same point, it produces the same numbers. That is what makes every picture reproducible. It is
  not suitable for cryptography, and Quant never uses it for anything secret."
- **One stream per observation**: "Instead of one long sequence of numbers, every observation
  has its own stream. Its starting point is computed from four things: the seed, the lab, the
  name of the stream, and the observation's number. They are mixed with the SplitMix64 function
  (Steele, Lea and Flood, 2014). Streams are numbered from 0, so in Distributions the first
  observation always comes from the stream ("lab01", "obs", 0), and the 1 237th from ("lab01",
  "obs", 1 236)." Then the three consequences: "Growing the sample size adds new
  observations at the end; the ones you already have stay exactly as they were." / "Changing a
  parameter, say the mean, does not draw new numbers. It transforms the same draws, so the
  histogram moves instead of being replaced." / "Scrubbing back and forth, or playing at any
  speed, always reaches the same state for the same position."
- **From random bits to numbers**: "Each observation starts from one uniform number U strictly
  between 0 and 1. It is taken from the top 52 bits k of one 64-bit output:" `U = (k + 1/2) /
  2^52, 0 <= k < 2^52`. "So U is never exactly 0 or 1, and every transform below stays finite.
  The observation is then X = F⁻¹(U), the inverse of the distribution's cumulative distribution
  function:" Normal `X = μ + σ Φ⁻¹(U)` "with Φ⁻¹ computed by Wichura's algorithm AS 241 (1988),
  accurate to about 16 significant digits."; Uniform `X = a + (b − a) U`; Exponential
  `X = −ln(1 − U) / λ`; Binomial and Poisson "X is the smallest whole number x with F(x) ≥ U,"
  `X = min{x : F(x) ≥ U}` "Quant builds a table of the probabilities, computed through
  logarithms of factorials so that large values do not overflow, adds them up from x = 0, and
  searches the table." Closing: "Because a larger U always gives a larger (or equal) X, a draw
  from the upper tail stays in the upper tail when you change parameters or even switch
  distributions."
- **Seeds and links**: "The seed is a 32-bit number shown as 8 hexadecimal characters, for
  example 3f9a01c2. Every lab opens with that seed, so everyone sees the same first picture.
  "New seed" picks a fresh one from your browser's secure random source. You can also type a
  seed: 1 to 8 hex characters, with or without 0x. Whenever the lab comes to rest - you pause, a
  run finishes, or you let go of a control - the address bar holds the whole state: the engine
  version (v), the seed (s), every parameter you changed, and the progress
  (t). Copy the link, or press Share, and anyone who opens it sees the same sample. The link
  itself carries everything; Quant does not save your lab sessions. If a link contains a value
  that is out of range or not understood, the lab uses the default instead and tells you which
  one it replaced. Progress past the end of the sample is the exception: the lab simply opens at
  the end."
- **Engine version**: "The engine version changes whenever a change to Quant could alter a
  generated number: the generator, the way streams are derived, a transform or a numerical
  method. A change that only affects drawing does not change it. The current version is 1. A
  link made with another version still opens with your parameters and seed, but the page warns
  that the sample may differ from the one the sender saw."
- **How statistics are computed**: "All observations count. Statistics use every observation
  drawn so far, never only the ones visible on screen." / mean and variance `x̄ = (1/k) Σ x_i`,
  `s² = (1/(k−1)) Σ (x_i − x̄)²` "They are updated one observation at a time with Welford's
  method (1962), which stays accurate over long runs." / "Undefined is not zero. With no
  observations there is no mean, and with fewer than two there is no variance. Quant shows "—"
  and says why, never 0 and never a stale value." / "Theory and sample are kept apart. Each
  sample statistic sits next to the value the model predicts, with labels such as x̄ and E[X].
  A finite sample is not expected to match theory exactly."
- **How histograms are built**: "Continuous distributions: the bars are equal-width bins
  between the distribution's 0.1 % and 99.9 % points, or its hard edge where it has one (0 for
  the Exponential, a and b for the Uniform). The bins move with the parameters." / "Bin edges:
  each bin includes its left edge and excludes its right edge, so a value exactly on an edge
  between two bins goes to the upper one. The last bin includes both edges." / "Discrete
  distributions: one bar per whole number from the 0.05 % point to the 99.95 % point, which
  holds at least 99.9 % of the probability." / "Below and above: observations outside the bars
  are not dropped. They are counted in ◂ below and above ▸ and included in every share, so all
  bars plus both counters add up to 100 %." / "The y-axis says what is shown:" `frequency =
  count / k`, `density = count / (k × bin width)` "For a discrete distribution each bar is a
  probability mass: the share of observations equal to that value."
- **Numerical accuracy**: "Arithmetic uses 64-bit floating point numbers, about 15 to 16
  significant digits." / "Formulas with a closed form (means, variances, probabilities) agree
  with high-precision reference values to a relative error of 10⁻¹² or better." / "Readouts
  show 4 significant digits." / "The same link on two devices: the random bits are identical
  everywhere. Functions such as logarithms can differ in the last digit between devices, so a
  reported value may differ by up to one part in 10⁹. Very rarely an observation lands within
  rounding distance of a bin edge or a step of a discrete distribution, and a count differs by
  one." / "Quant's automated tests check the generator against its published reference
  outputs, the formulas against known values, and the sample statistics against theory over
  many simulated runs."
- **What we do not claim**: "A sample is not the distribution. Differences between sample and
  theory are real and expected; they shrink roughly like 1/√n but never vanish." /
  "Pseudo-random is not random. The numbers behave like independent random draws for the
  purposes of these labs; they are not secret, not unpredictable, and not for cryptography or
  gambling." / "Same version, same numbers. Results are reproducible within one engine version;
  a new version may produce a different sample from the same link." / "Models are not the
  world. The distributions and models in Quant are idealisations; real data rarely follow them
  exactly."
- **References**: D. Blackman, S. Vigna, "Scrambled linear pseudorandom number generators",
  ACM TOMS 47(4), 2021 (preprint 2018), reference code at prng.di.unimi.it; G. L. Steele Jr.,
  D. Lea, C. H. Flood, "Fast splittable pseudorandom number generators", OOPSLA 2014; M. J.
  Wichura, "Algorithm AS 241: The percentage points of the normal distribution", Applied
  Statistics 37(3), 1988; B. P. Welford, "Note on a method for calculating corrected sums of
  squares and products", Technometrics 4(3), 1962; P. L'Ecuyer, R. Simard, "TestU01: A C library
  for empirical testing of random number generators", ACM TOMS 33(4), 2007.

The claims are checked against the code before merge (task 9): engine version 1
(`EngineVersion.Current`), and "over many simulated runs" against the Q-005 LAB01-6 test
(200 seeds - true).

### About copy (Default, product-owner)

- **What Quant is**: "Quant is a place to learn the mathematics behind chance and markets by
  playing with it. Each lab takes one idea - a distribution, an average, a random walk, an
  option price - and turns it into a model you can change and run. You see what the theory
  predicts next to what a random sample actually does, and you can share any state with a link.
  Quant is for curious learners, students, developers and analysts, and for teachers who want to
  show an idea in class. Every lab is free and needs no account."
- **Roadmap** (`id="roadmap"`): "Available now - Distributions." (links to the lab) / "Next - the
  rest of probability and statistics: Law of large numbers, Central limit theorem, Estimation
  and confidence intervals, Hypothesis tests, Random walks, Monte Carlo." / "After that -
  quantitative finance, built on five papers that shaped the field: Bachelier's random walk of
  prices, Sharpe's CAPM, Black–Scholes option pricing, Dupire's local volatility, and Carr–Madan
  option pricing with the fast Fourier transform." / "Later - a Portfolio Lab for exploring
  long-term portfolios."
- **Credits and references**: "The finance labs follow Roman Paolucci's video "The 5 papers that
  built modern quant finance"." linking to https://www.youtube.com/watch?v=ZwS1gMGegrM (an
  ordinary link that leaves the site; no embed, no third-party script); L. Bachelier, "Théorie de
  la spéculation", Annales scientifiques de l'École Normale Supérieure, 1900; W. F. Sharpe,
  "Capital asset prices: A theory of market equilibrium under conditions of risk", Journal of
  Finance 19(3), 1964; F. Black, M. Scholes, "The pricing of options and corporate
  liabilities", Journal of Political Economy 81(3), 1973; B. Dupire, "Pricing with a smile",
  Risk 7(1), 1994; P. Carr, D. B. Madan, "Option valuation using the fast Fourier transform",
  Journal of Computational Finance 2(4), 1999; "How the simulations work, with their own
  references: see Methodology." -> `/methodology`.

## Domain

No aggregate, no persistence, no migration, no engine change.

## Acceptance

```
Kmg.Lumini.Quant.Web.UnitTests

LabCatalogueTests
- Built_IdsAndSlugsAreUnique
- Lab01Entry_UsesEngineIdAndSlug
- Path_IsLabsSlashSlug
- HeroQuery_IsCanonicalFormatOfItsParsedState
- Get_UnknownId_Throws
- Groups_OnlyThoseWithBuiltLabs_InEnumOrder
- Text_EachEntryHasTitleQuestionPrerequisitesAndTime
- Minutes_WithinFiveToFifteen
- Featured_IsBuiltLabsAtMostThree

PreviewPolicyTests
- Hero_FirstFrame_DrawsCompletedWithoutTransition
- Hero_FirstHalfVisibleFrame_CrossFadesToZeroThenPlaysAfter250Ms
- Hero_FullMotionVisible_PlaysOnceAt2xAndHolds
- Hero_FramesResumeAfterGap_AdvanceAtMostOneFrame
- Hero_ReducedMotion_ShowsCompletedStill
- Hero_ReducedMotionPlayed_RedrawsAtMostEvery500Ms
- Hero_SwitchToReducedWhilePlaying_ContinuesAtReducedCadence
- Hero_SwitchToFullWhenCompleted_DoesNotReplay
- Hero_Replay_RestartsFromZero
- HeroLink_Completed_CarriesTEqualsN
- HeroLink_PausedPartWay_CarriesT
- HeroLink_PlayingOrAtZero_HasNoT
- Card_HoverOrFocus_PlaysOnceAt4xAndHolds
- Card_Leave_ReturnsToStill
- Card_NoHoverCapability_NeverPlays
- Card_ReducedMotion_NeverPlays
- Card_SwitchToReducedWhilePlaying_ReturnsToStill
- Card_LosingTheSlot_ReturnsToStill

CardPreviewSlotTests
- Claim_SecondStage_ReturnsFirstAsPrevious
- Release_ByNonOwner_KeepsOwner

MethodologyTextTests
- EngineVersionSentence_NamesEngineVersionCurrent

Kmg.Lumini.Quant.Bff.IntegrationTests

QuantBffHostTests
- Get_Home_RendersHeadlinePitchActionsAndStartHereOnTheServer   (replaces the placeholder test)
- Get_Home_PrerendersHeroAsWebAssemblyComponentWithCompletedSvg   (the LabPreview marker, the decoded Mode, 40 bars not all of height 0, the href with t=5000)
- Get_Labs_RendersGroupedCardsWithTitleQuestionMetaAndLink
- Get_Labs_HidesEmptyGroupsAndLinksTheRoadmap
- Get_Labs_PrerendersOnePreviewPerBuiltLab
- Get_Methodology_RendersSectionsAndMathMLOnTheServer
- Get_About_RendersRoadmapAnchorAndCredits
- Get_ShellPages_CarryTitleDescriptionNoindexNonceAndPrivateNoCache   (theory over the four routes)
- Get_Page_TopBarHasAllLabsMethodologyAndCatalogueLabs   (replaces Q-006's Get_Page_TopBarHasLabsMenuAndMotionSwitcher, keeping its theme, Motion, Display and main-width asserts; both Methodology links)
- Get_LabsPage_MarksAllLabsAriaCurrent                     (theory over /labs, /labs/distributions, /methodology)
- Get_Page_HasFooterWithLabsMethodologyAbout
- Get_EveryComponentRoute_SetsOnlyAllowListedCookies             (existing, covers the routes)
```

**Manual verification**, recorded here by the main agent:

1. Chromium and Firefox under the enforced CSP: no violation; one runtime download on `/`;
   off-screen stages get no frames (performance trace); reduced motion shows stills and Full
   resumes; shortcuts are inert on `/` and `/labs`; the hero plays once, pauses off-screen,
   replays; a card plays on hover and focus only; enhanced navigation `/` -> `/labs` -> lab ->
   back disposes stages; formulas render after an enhanced navigation into `/methodology`; a
   popover closes after following a link inside it; the Methodology link at 320, 360 and
   390 px.
2. Performance (the Q-006 method): `/` and `/labs` at x6 and x1 - all visible stages together
   within ENG-61; time from first byte to the first live frame recorded for information.

**Results (task 9, 2026-10-15)**, from 79ab9a9, Chromium (system Chrome 152, headless) and
Firefox build 1495 through playwright-core 1.56.1; performance on a Release publish.

1. Every item passes in both browsers: no CSP violation on any page or interaction; `/` loads
   the runtime once for the hero and the card (Firefox fetches the small `dotnet.<hash>.js`
   loader twice because the framework's `ResourcePreloader` preloads it as a classic script -
   framework behaviour, also on the lab page); an off-screen hero gets 0 frames and resumes
   without a jump, a below-the-fold card stays SVG until scrolled in; reduced motion shows
   stills, a play under Full keeps playing when switched to Reduced (draws about 500 ms apart);
   shortcuts are inert on `/` and `/labs`; the hero plays once after a 273 ms hold, pauses with
   `t` in its link, replays from 0; a card plays only on hover or focus and returns to its still;
   enhanced navigation `/` -> `/labs` -> lab -> back -> `/about` leaves 2, 1, 1, 1, 2, 0 live
   stages; the nine formulas render after an enhanced navigation into `/methodology`; a popover
   closes after following its link and the h1 gets focus; the Methodology link is in the menu at
   320, 360 and 390 px and in the bar from 400 px, with no overflow. Also checked: the footer on
   every page, `aria-current`, the video credit as a plain link with no request to YouTube, no
   `Set-Cookie`, `noindex`, no third-party request.
2. Work per frame, p95: `/` hero and card together 3.2 ms at x1 and 19.0 ms at x6; `/labs` card
   1.9 / 13.2 ms - within ENG-61. First byte to the first live frame (median of 3): `/` about
   0.8 s at x1 and 5.9 s at x6, `/labs` 0.7 s and 5.6 s.
3. **Methodology claims** against the engine: all match, citing the code, except three that
   task 10 corrects in the copy (product-owner, after the engine check): streams are numbered
   from 0, so the 1 237th observation comes from ("lab01", "obs", 1 236); progress past the end
   of the sample opens at the end without a notice (the Q-006 decision), so it is named as the
   exception; and the address bar holds the whole state when the lab comes to rest, not during
   playback. The "one part in 10⁹" across devices is a design target that no test checks.

**Accepted deviations** (accepted by the main agent at review): the code differs from the
text above in these points, each accepted as it is. (`HeroLinkQuery(session)` taking the
session only is recorded under *Preview island*.)

- `lab-stage.js` observes a `WhenVisible` stage's **stage box** (`[data-lab-stage]`), not its
  canvas: the canvas is `display: none` until the first draw, and an element that is not
  rendered never intersects, so a canvas-observed stage never got that draw (task 6, a fix to
  Q-006's module).
- The footer's links also carry `aria-current="page"` on the page they name, not only the Labs
  menu's items and the two Methodology links.
- A card's focus intent is any focus of its link (`focusin`), a click included, not only a
  visible-focus one; on a device without hover it still never plays.
- The hero's link reads "Open this in the lab" with the arrow as an `aria-hidden` span after
  it, so the arrow is not part of the link's accessible name.
- Each `WhenVisible` stage has its own `IntersectionObserver` (as since Q-006), not one for
  the module.
- A card's preview is hidden from assistive technology with `aria-hidden="true"` on its stage
  box rather than an empty `alt`, which a canvas and an inline SVG do not have; the effect is
  the same.

## Architecture docs at merge

- `05-BFF-Topology.md`, *Quant frontend*: the page list, the footer, previews and their
  modes, the one registry for menu, catalogue and home.
- `08-Testing-Strategy.md`: the new tests and manual checks.
- Product spec (task): `02-experience-and-design.md` 2.1 - the Methodology link exists, the
  Labs menu starts with "All labs", the footer; the home and catalogue behaviour by reference
  to DEC-32/33; `04-labs-probability-statistics.md` LAB01 - "Prerequisites: high-school
  algebra. Estimated time: about 10 min."; `07-decisions.md` - DEC-32..35 and O-11.

## Plan

Plain C# first, pages from the outside in, one owner per shared file: `MainLayout` task 3,
`Text/Formulas.cs` task 4, `app.css` (if needed) and `Home.razor` task 5. `QuantBffHostTests`
becomes a `partial class` in task 1, so tasks add their own `QuantBffHostTests.<Area>.cs`.
**Order constraint:** code starts after Q-006 merges; this branch is rebased onto `main` then.

Waves: {1, 2, 4, 8} -> {3, 5} -> {6} -> {9} -> {10}.

## Tasks

- [x] 1. `Labs/LabEntry.cs`, `LabGroup.cs`, `LabCatalogue.cs`, `Text/SiteText.cs`,
  `Text/CatalogueText.cs`; `QuantBffHostTests` made partial. Tests: `LabCatalogueTests`.
  - Depends on: none
- [x] 2. `Labs/PreviewPolicy.cs`, `Labs/CardPreviewSlot.cs`. Tests: `PreviewPolicyTests`,
  `CardPreviewSlotTests`. - Depends on: none
- [x] 3. `MainLayout`: the Labs menu from `LabCatalogue` ("All labs", divider, groups,
  `aria-current`), the Methodology link twice, the footer. Tests:
  `Get_Page_TopBarHasAllLabsMethodologyAndCatalogueLabs`, `Get_LabsPage_MarksAllLabsAriaCurrent`,
  `Get_Page_HasFooterWithLabsMethodologyAbout`. - Depends on: 1
- [x] 4. `Text/MethodologyText.cs`, `Text/AboutText.cs`, the new formulas in `Text.Formulas`,
  `Pages/Methodology.razor`, `Pages/About.razor`. Tests: `MethodologyTextTests`,
  `Get_Methodology_RendersSectionsAndMathMLOnTheServer`,
  `Get_About_RendersRoadmapAnchorAndCredits` (`FormulasTests` covers the formulas).
  - Depends on: none
- [x] 5. `Text/HomeText.cs`, `Labs/LabPreview.razor`, `Labs/Lab01/Lab01Preview.razor`,
  `Labs/LabCard.razor` in their prerendered form, `Pages/Home.razor`, `Pages/Labs/Index.razor`.
  Tests: the `Get_Home_*` and `Get_Labs_*` host tests,
  `Get_ShellPages_CarryTitleDescriptionNoindexNonceAndPrivateNoCache`. - Depends on: 1, 4
- [x] 6. Live previews: the preview `ILabStage` over `Lab01StageFrame`, `start` with Hero
  `WhenVisible` and Card `Compact | WhenVisible`, `PreviewPolicy` and `CardPreviewSlot` wired,
  pointer and focus intent, Pause/Play/Replay, the hero link, disposal. No new unit tests (rules
  in task 2; manual check 1). - Depends on: 2, 5
- [x] 8. Product spec: `02-experience-and-design.md` 2.1, `04-labs-probability-statistics.md`
  LAB01 prerequisites and time. No tests (documentation). - Depends on: none
- [x] 9. Manual verification 1-2 and the Methodology claims check against the code, reported;
  the main agent records the results in this spec. - Depends on: 3, 4, 5, 6
- [x] 10. The three Methodology copy corrections from task 9 in `Text/MethodologyText.cs` (and its
  doc comment), as the copy above now reads; tests pinning the old strings follow. - Depends on: 9

## Open questions

Answered:

1. **Reuse of the stage**: one preview island type reusing `lab-stage.js` with `start` flags and
   the `ILabStage` registry fed back into Q-006 before its stage task; the preview policy in
   plain C#. Decided by tech-lead.
2. **Hero and card behaviour**: the hero plays once at 2x when visible and holds; the card is a
   still that plays once at 4x on hover or focus, hover devices only; reduced motion shows
   stills. Decided by product-owner (DEC-32, DEC-33), over tech-lead's looping proposal - the
   mechanics (visibility, shared loop, budget) are tech-lead's and unchanged.
3. **Pages and text**: static SSR pages in Quant.Bff; text in Quant.Web `Text/`; formulas as
   MathML strings. Decided by tech-lead.
4. **Registry**: `LabCatalogue` in Quant.Web, built labs only. Default proposed by tech-lead;
   entry values by product-owner.
5. **Copy, titles, descriptions, top bar, footer, roadmap**: as above. Default proposed by
   product-owner (DEC-32..35).
6. **Ownership, contact, legal notice**: deferred to open item O-11 (blocks launch only).
   product-owner.
7. **Spec review, 2026-10-15** (main agent and tech-lead), all applied: the stage environment,
   per-stage idling, SVG until first draw and `Lab01StageFrame` fed back into Q-006 before its
   stage task; `CardPreviewSlot` for one card at a time; hover capability through `env` and
   pointer/focus intent; pausing by frame starvation; the hero's start, cross-fade and replay
   timings; the hero link rule; `HeroQuery` checked as canonical; motion switched mid-play; the
   top-bar test replaced; the Methodology link by breakpoint; the prerendered control state;
   `LabCard` shared; `Mode` as an enum; formulas after enhanced navigation; an engine-version
   test for Methodology; partial host tests; the task plan. Decided by tech-lead; the hero link,
   the mid-play switch and the home title by product-owner.
8. **Main-agent design, for `/spec-review` to challenge**: in Card mode the island renders the
   whole card so it gets the hover and focus events; `HeroQuery` names the preview state for both
   modes; the catalogue route component is `Pages/Labs/Index.razor`.

9. **The video's URL** (owner, 2026-10-15): https://www.youtube.com/watch?v=ZwS1gMGegrM - a plain
   link in the credits, never an embed (an embed would load third-party script, CLAUDE.md).

Open: none.
