# Quant frontend: shell and hosting

Quant.Bff and the shell around the labs: render modes, components, design tokens, pages, top bar and footer, previews, Methodology and About, the CSP, paths, cookies, scripts and caching. Descriptive: the code wins. Map: [README.md](README.md).

## Render modes

Pages are rendered on the server as static HTML (static SSR); what is
interactive is a prerendered WebAssembly island (`AddInteractiveWebAssemblyComponents`,
`AddInteractiveWebAssemblyRenderMode`). There is no interactive server mode, so no circuit
and no per-visitor state on the server. The islands are each lab page's lab (`Lab01Lab`, spec
Q-006, see *The LAB01 page*, through `Lab15Lab`, one per lab) and the lab preview
(`LabPreview`, spec Q-007; see *The preview island*), which the home page and the catalogue place; Methodology, About and the
not-found page are static HTML throughout. All islands on a page share one WebAssembly
runtime, downloaded once, so static state in Quant.Web is shared between them. The client
ships interpreted, with no AOT; it sets `AllowUnsafeBlocks`, which `[JSImport]`/`[JSExport]`
require.

## Where a component lives

Every server-rendered component lives in Quant.Bff, under
`Components/` (`App.razor`, `Routes.razor`, `Layout/MainLayout`, `Pages/Home`,
`Pages/Labs/Index`, `Pages/Labs/Distributions`, `Pages/Methodology`, `Pages/About`,
`Pages/NotFound`); a component goes in Quant.Web only if it runs in the browser - the islands
and their children, in `Labs/`. A
server-rendered page in the client assembly would ship in the WebAssembly bundle and could
not use server-only APIs. `Routes` and `MapRazorComponents<App>().AddAdditionalAssemblies(...)`
both name Quant.Web's assembly, through its `_Imports`. Quant.Web builds Tailwind the way
Platform.Web does (see *Styling*), and its `Styles/app.css` adds
`@source "../../Kmg.Lumini.Quant.Bff"`, because the server-rendered markup is there.

## Quant design tokens

**Quant design tokens** (spec Q-008; DEC-38, DEC-41, DEC-43 in
[`docs/Quant/spec/07-decisions.md`](../../Quant/spec/07-decisions.md)). Every visual value of
the Quant frontend is a `--quant-*` custom property in Quant.Web's `Styles/app.css`: the
colour roles of the product spec's 2.4, fonts, spacing, radii, the type scale with its
line-heights, weights, tracking and label case, chart strokes and the theory dash, glass,
shadows and the glass highlight, the stage's glow and grid, the page pattern and the motion
durations and easing. Markup carries no raw visual value: it uses Tailwind utilities that
`@theme inline` aliases to the tokens (`bg-surface`, `text-label`, `p-panel`, `gap-control`,
`rounded-panel`, `font-strong`, `tracking-title`, `border-control-boundary`, ...; the label
case is the `case-label` utility). The exceptions are fixed by decision, not by a direction:
the chart's tick labels are Tailwind's `text-xs` (0.75rem, a size the chart layout shares
with `Lab01ChartModel`, DEC-42), the legend marker is `rounded-full`, and the inline Display
popover resets its glass with `rounded-none`/`shadow-none`. The SVG prerender takes its stroke width and dash from
CSS (`[stroke-width:var(--quant-stroke-line)]`, which outranks the presentation attribute).
The set is direction A "Observatory", which the owner adopted (DEC-41); it is the only set,
and there is no direction attribute or override file. **Theme** is the `data-theme`
attribute on `<html>`: the base `:root` block is the light theme, and the dark values are
declared twice with the same content - under `@media (prefers-color-scheme: dark)` for
`:root:not([data-theme="light"])`, the no-script fallback, and under
`:root[data-theme="dark"]`. Theme-dependent are the colours, the control boundary, the
shadows and the glass highlight, the glow and the grid alphas; every glow token is zero in
the light theme (DS-03), so the stage module has no theme branch. **Motion** is the
`data-motion` attribute: `reduce` sets the duration tokens to `0ms` and ends CSS animations
and transitions at once, with a `prefers-reduced-motion` fallback when no script ran; static
glow stays under reduced motion (DEC-39). **Control boundary**: `--quant-control-boundary`
outlines what identifies a control or its state - the slider track and thumb, field
outlines, the selected segment, icon-only buttons - at 3:1 or more on bg and surface in both
themes; panel borders and dividers stay `--quant-border`, decorative (DEC-38). **Type steps
switch by utility variant, never by redefining a token per breakpoint**: the full Readouts
card's values are `text-readout-compact md:text-readout` (1.5rem below 768 px, 2rem from it,
DEC-43), so each token has one value per theme, the token tests read true values, and a later
override stays independent of source order. **Fonts**: Manrope for the UI and JetBrains Mono
for numbers and seeds (`--quant-font-sans`, `--quant-font-mono`), both SIL OFL 1.1 and
self-hosted under Quant.Web's `wwwroot/fonts/manrope/` and `wwwroot/fonts/jetbrains-mono/`,
each folder holding the upstream's per-subset variable WOFF2 files unmodified (Latin and
Cyrillic), `OFL.txt` and a `SOURCE.txt` naming the version and the URLs they came from. One
`@font-face` per subset with the upstream's `unicode-range`, so Cyrillic downloads only when
used, and `font-display: swap`; each family is followed in its stack by a metric-matched
fallback face on `local("Arial")` / `local("Courier New")` (`size-adjust` and the ascent,
descent and line-gap overrides, computed once from the font files, as the comment in
`app.css` says), so the swap barely moves the layout. A character outside the self-hosted
subsets - Greek (π, π̂), the subscripts (U₁, U₂) and √, which LAB07's copy uses - renders in the
fallback face, so π̂'s combining hat can sit beside π rather than over it (spec Q-024, review
UI-2: an accepted residual, with a Tier 1 follow-up spec "Math symbols in the UI font" - check
whether upstream Manrope has Greek, else limit the fallback face's `unicode-range`, else MathML
or a drawn hat; see LAB07's *Current state* in [labs/lab07-monte-carlo.md](labs/lab07-monte-carlo.md#current-state)). The URLs are root-absolute
(`/fonts/...`), because Tailwind rebases a relative URL against `Styles/`, and the CSP's
`font-src 'self'` admits them. They are **not fingerprinted** and not preloaded (an `@Assets`
preload would fetch a second, fingerprinted copy): `MapStaticAssets` serves them at their
plain URL, which answers `Cache-Control: no-cache` with an `ETag` (as measured for plain
static URLs, see *Caching*), so a repeat load revalidates with a 304. Every token the stage
module reads is a literal - hex, rgba, a number or px, never `var()` or `color-mix()` -
because it is read as text (see *The stage module*); `--quant-panel-fill`, which the module
does not read, is the one `var()`. Tested by `TokenContrastTests` and `TokenSetTests` (see
*Tests* below). **Measure colours** (FIN-03, spec Q-042, DEC-296, DEC-313):
`--quant-measure-p` (teal; light `#0D6C65`, dark `#22A594`) and `--quant-measure-q` (orange;
light `#B3520F`, dark `#FB923C`), aliased as `measure-p` / `measure-q`. Each is >= 4.5:1 on `bg`
and `surface`, CIEDE2000 >= 20 from `empirical` and `theory` and >= 12 from `positive`, `warning`
and `negative`, both themes (`TokenContrastTests` with the test-only `Styles/Ciede2000.cs`,
checked against Sharma, Wu and Dalal 2005's 34 pairs). A new value that fails moves lightness
first, then hue within HSL 165-195 deg (P) or 15-35 deg (Q), then relaxes only the status-colour
pairs to >= 10; 4.5:1 and >= 20 never relax. **Heatmap ramp** (spec Q-038, DEC-352):
`--quant-heat-1` .. `--quant-heat-9`, viridis in nine stops, lightness rising - a sequential
ramp of its own, not built from the roles (light `#440154` .. `#FDE725`; dark starts at
`#316A8D`, so its low end clears 3:1 on the dark `surface`), aliased as Tailwind theme colours
`heat-1` .. `heat-9`. The stage module interpolates between the stops; the SVG stand-in takes
the nearest stop through the classes `fill-heat-1` .. `fill-heat-9`, written as literal strings
in C# so Tailwind's scan finds them. `TokenContrastTests` checks the low end and the hatch lines
(`text-muted`) at 3:1 against `surface` in both themes.

## The pages

**The pages** (spec Q-007; DEC-32..35 in
[`docs/Quant/spec/07-decisions.md`](../../Quant/spec/07-decisions.md)). Every page is static SSR
and, but for the not-found page (titled "Quant", the layout's default), sets its own title
and meta description in the page's language (see *Languages*); `App.razor` sets
`<html lang>` to that language's code, one `<link rel="alternate" hreflang>` per language the
page is offered in plus `hreflang="x-default"` to the English URL (spec Q-059, R9; DEC-436), and
`<meta name="robots" content="noindex">` in every language until launch (DEC-17). Titles follow "<Page> -
Quant", except the home page's ("Quant - interactive labs for probability, statistics and
quant finance"). `MainLayout`'s `<main>` sets no width, because a lab page
uses the full width; every other page sets its own.
- `/` (`Pages/Home`): the hero area - h1 "See probability happen.", the pitch and two
  calls to action ("Start with Distributions" to the hero lab, "Browse all labs" to `/labs`)
  with the live hero (a `LabPreview` in Hero mode) beside them from 1024 px, at about 55 % of
  the width, and under them below - then "Start here" with one card (a `LabPreview` in Card
  mode) per `LabCatalogue.Featured` lab, then the roadmap line "More labs are on the way -
  see the roadmap." to `/about#roadmap`.
- `/labs` (`Pages/Labs/Index`): h1 "Labs", an intro, one h2 group per `LabCatalogue.Groups`
  entry (a group without a built lab is not shown), each a list of cards, and the roadmap
  line after the last group.
- `/labs/distributions` (`Pages/Labs/Distributions`): see *The LAB01 page*.
- `/labs/law-of-large-numbers` (`Pages/Labs/LawOfLargeNumbers`): see *The LAB02 page*.
- `/labs/central-limit-theorem` (`Pages/Labs/CentralLimitTheorem`): see *The LAB03 page*.
- `/labs/estimation-and-confidence-intervals` (`Pages/Labs/EstimationAndConfidenceIntervals`): see *The LAB04 page*.
- `/labs/hypothesis-tests` (`Pages/Labs/HypothesisTests`): see *The LAB05 page*.
- `/labs/random-walks` (`Pages/Labs/RandomWalks`): see *The LAB06 page*.
- `/labs/monte-carlo` (`Pages/Labs/MonteCarlo`): see *The LAB07 page*.
- `/labs/bachelier-and-brownian-motion` (`Pages/Labs/BachelierAndBrownianMotion`): see *The LAB08 page*.
- `/labs/sharpe-and-the-capm` (`Pages/Labs/SharpeAndTheCapm`): see *The LAB09 page* in [labs/lab09-sharpe-and-the-capm.md](labs/lab09-sharpe-and-the-capm.md).
- `/labs/black-scholes-and-replication` (`Pages/Labs/BlackScholesAndReplication`): see *Page* in [labs/lab10-black-scholes-and-replication.md](labs/lab10-black-scholes-and-replication.md).
- `/labs/dupire-and-local-volatility` (`Pages/Labs/DupireAndLocalVolatility`): see *Page* in [labs/lab11-dupire-and-local-volatility.md](labs/lab11-dupire-and-local-volatility.md).
- `/labs/carr-madan-and-fft-pricing` (`Pages/Labs/CarrMadanAndFftPricing`): see *Page* in [labs/lab12-carr-madan-and-fft-pricing.md](labs/lab12-carr-madan-and-fft-pricing.md).
- `/labs/joint-distributions-covariance-and-correlation` (`Pages/Labs/JointDistributionsCovarianceAndCorrelation`): see *Page* in [labs/lab13-joint-distributions-covariance-and-correlation.md](labs/lab13-joint-distributions-covariance-and-correlation.md).
- `/labs/linear-regression-and-least-squares` (`Pages/Labs/LinearRegressionAndLeastSquares`): see *Page* in [labs/lab14-linear-regression-and-least-squares.md](labs/lab14-linear-regression-and-least-squares.md).
- `/labs/heston-and-stochastic-volatility` (`Pages/Labs/HestonAndStochasticVolatility`): see *Page* in [labs/lab15-heston-and-stochastic-volatility.md](labs/lab15-heston-and-stochastic-volatility.md).
- `/methodology` and `/about`: see *Methodology and About*.
- Any other path: `Pages/NotFound` with 404 (see *Unknown paths answer 404*).

## One lab registry

`Labs/LabCatalogue` (Quant.Web, static) lists the built labs only
(DEC-26) as `LabEntry` records - the engine's id and slug (`Lab01.Id`, `Lab01.Slug`), a
`LabGroup` (`ProbabilityAndStatistics`, `QuantitativeFinance`), minutes and the `HeroQuery`
the previews open; a lab's title, question and prerequisites are `CatalogueText` members read
by id (`Title(id)`, `Question(id)`, `Prerequisites(id)`) in the page's language (spec Q-059,
R14) (every built lab's query:
`v=1&s=3f9a01c2`, the defaults; LAB07: `v=1&s=3f9a01c2&reps=1`, the default main run, DEC-169; LAB08: `v=1&s=3f9a01c2&paths=200`,
the first 200 paths at a fifth of the default work, DEC-222; LAB09: `v=1&s=3f9a01c2`, the defaults, 120 months run to the end, spec Q-031; LAB10: `v=1&s=3f9a01c2`, the Price tab, a still with no fill, spec Q-036; LAB13: `v=1&s=3f9a01c2`, the defaults, 500 points run to the end, spec Q-064; LAB14: `v=1&s=3f9a01c2`, the defaults, 50 points run to the end, spec Q-066);
`Path` is `/labs/` + slug. `Built` holds LAB01, LAB02, LAB03,
LAB04, LAB05, LAB13, LAB14, LAB06, LAB07 under `ProbabilityAndStatistics` (LAB13 after LAB05, spec Q-064, and LAB14 after LAB13, spec Q-066, DEC-449), then LAB08, LAB09, LAB10, LAB11, LAB15, LAB12 under `QuantitativeFinance` (LAB15 after LAB11, DEC-449; spec Q-011, DEC-52; LAB02's prerequisites "high-school algebra; the Distributions lab
helps", about 10 min; spec Q-014, DEC-71: LAB03's "high-school algebra; the Law of large numbers
lab helps", about 10 min; spec Q-017, DEC-91: LAB04's "high-school algebra; the Central limit
theorem lab helps", about 10 min; spec Q-020, DEC-122: LAB05's "high-school algebra; the
Estimation and confidence intervals lab helps", about 10 min; spec Q-022, DEC-147: LAB06's
"high-school algebra; the Central limit theorem lab helps", about 10 min; spec Q-024, DEC-169:
LAB07's "high-school algebra; the Law of large numbers lab helps", about 10 min; spec Q-029,
DEC-206, DEC-222: LAB08's "first-year calculus and basic probability; the Random walks lab helps",
about 10 min; spec Q-031: LAB09's "basic statistics (mean, variance, a straight-line fit); the
Hypothesis tests lab helps", about 10 min; spec Q-036: LAB10's "basic probability and the normal
distribution; the Bachelier and Brownian motion lab helps", about 15 min; spec Q-064: LAB13's
"high-school algebra; the Distributions lab helps", about 10 min; spec Q-066: LAB14's "basic
statistics (mean, variance, hypothesis tests); the Joint distributions, covariance and correlation lab
helps", about 12 min). It answers `Built`, `Get(id)` (an unknown id throws), `Hero` (LAB01,
DEC-32), `Featured` (the built labs, at most three: LAB01, LAB02 and LAB03), `Groups` (those with a built
lab, in enum order) and `InGroup(group)`. The display strings are in `Text/CatalogueText`. The
Labs menu, the catalogue, the home page and About's roadmap all read it, so a new lab is
added in one place.

## The top bar

**The top bar** (`Layout/MainLayout`, specs Q-006 and Q-007; DEC-35): the wordmark, the
"Labs" menu, the Methodology link, the display choices - Theme (System / Light / Dark)
and Motion (System / Reduced / Full), each defaulting to System - and the language switcher.
Every label is in the page's language (`PageLanguage.Text.Site`) and every link a `SiteLink`
(see *Languages*). The Labs menu starts with
"All labs" (`/labs`), a divider, then the built labs under their group label, from
`LabCatalogue`. The Methodology link is rendered twice: in the bar with `hidden sm:inline`
and as the menu's last item with `sm:hidden`, so below 640 px, where the bar has no room in
every language, it is in the menu; below 400 px the bar's gaps are `gap-2` and its buttons
`px-1.5` (`min-[25rem]:` restores `gap-4` and `px-2`; spec Q-059, review UI-1). A link to the
page being shown carries `aria-current="page"` - the menu's items, both Methodology links and
the footer's links - compared on the path from `NavigationManager` relative to its base, which
holds the language prefix, so the unprefixed `SitePaths` constant matches on a prefixed page
too; the query and the fragment are ignored. The menus
are native popovers (`<button popovertarget>` and `popover`): they open, and close on Escape
and light dismiss, without script, and need no CSP source. The Display popover is
a dropdown at every width (spec Q-057, DEC-433): the "Display" button opens it with a Theme
section, a divider and a Motion section (`role="group"` named by its heading), each a vertical
list of `<button aria-pressed>` items in the Labs menu's item look, the chosen one with an
`aria-hidden` SVG check and a strong label, both shown off `aria-pressed` by CSS
(`group-aria-pressed:`). A choice applies at once and leaves the dropdown open.

**The language switcher** (spec Q-059, R15; DEC-438) follows the Display button, and only
when the page is offered in more than one language (`PageLanguage.Offered`): a button with an
`aria-hidden` inline SVG globe and the current language's endonym, the endonym hidden below
640 px (`hidden sm:inline`, as the bar's Methodology link), named "`SiteText.Language`:
<endonym>". Its native popover `quant-language` has its own anchor and position classes,
`quant-anchor-language` and `quant-popover-language` (`position-anchor: --quant-language`),
because `.quant-popover-end` names `--quant-display`. It lists the offered languages, in the
enabled list's order, as links to the same path and query in each (`PageLanguage.UrlIn`),
labelled with endonyms, each with `lang`, `hreflang` and `data-enhance-nav="false"`; the
current one has `aria-current="true"` and the Display items' check and strong label
(`group-aria-[current=true]:`). A language change is a full page load, so it works without
script.

## The footer

**The footer** (`Layout/MainLayout`, DEC-35), on every page: a nav "Labs, Methodology,
About" and the muted line "Every lab runs in your browser. Same link, same numbers.". There
is no owner, contact or copyright line until open item O-11 is decided (see [status.md](status.md)).
Header, `<main>` and footer form a column at least as tall as the viewport, so the footer
sits at the bottom of a short page.

## The page frame

**The page frame** (`.quant-frame` in `Styles/app.css`, spec Q-027; DEC-195 refining DS-16):
one content frame on every page - `max-width: calc(1440px + 2rem)`, `padding-inline: 1rem`,
centred, border-box, so the content is min(100% - 2rem, 1440px). `MainLayout` puts it on the
header's inner div, on `<main>` itself (`quant-frame flex-1 py-12`, no wrapper) and on the
footer's inner div; the header's and footer's borders and backgrounds run full-bleed. No page
sets its own centred width: the lab grid, Home and the catalogue fill the frame, and About,
Methodology and NotFound keep their `max-w-prose` reading column left-aligned at the frame's
edge, so header content, title row, body and footer content share one left edge at every width.

## The preview island

**The preview island** (spec Q-007). `Labs/LabPreview` (`@rendermode InteractiveWebAssembly`,
prerendered) takes `LabId` and `Mode` (`PreviewMode`: `Hero = 0`, `Card = 1`; an
interactive root's parameters are JSON-serialised into the page, an enum as its number),
looks the entry up in `LabCatalogue` and switches on the lab id to that lab's preview -
for LAB01 `Labs/Lab01Distributions/Lab01Preview`, for LAB02 `Labs/Lab02LawOfLargeNumbers/Lab02Preview` (spec Q-011: Card
mode only, as LAB01's card - its Running means plot alone, the Completed state of the default
link, playing once at 4x on hover or focus; the hero stays LAB01 and Hero mode throws), for
LAB03 `Labs/Lab03CentralLimitTheorem/Lab03Preview` (spec Q-014: Card mode only in the same way - the histogram
alone, no Source chart, the Completed state of the default link; Hero mode throws).
`Lab01Preview` opens `Lab01Session.Open(entry.HeroQuery)`
and runs it to the end, so the prerender - and a page without script or a crawler - shows the
**Completed** state as `Lab01StageSvg` (`Compact` for a card; `HideWhenLive` hides it once
the box is live). In Hero mode it renders the full stage inside a `role="img"` box whose
label is the text alternative (not a live region), then the Pause/Play button ("Pause
animation" / "Play animation" / "Replay animation"), `disabled` until the stage is started
and again after a failed start or a failed frame, and the link "Open this in the lab" (the
arrow after it an `aria-hidden` span), live without script; it has no panel, readouts, seed
chip or scrubber. In Card mode it renders the whole card through `Labs/LabCard` (one link
to the lab with a visible focus ring: the preview box, `aria-hidden`; the h3 title; the
question; the meta line - the entry's prerequisites ("Prerequisites: high-school algebra")
and time ("About 10 min") - as a definition list, the time's label visually hidden), so the card's pointer and focus events
reach the preview: `@onpointerenter`, `@onpointerleave`, `@onfocusin` and `@onfocusout` on
the card's `<a>` go to plain delegates (the card implements `IHandleEvent`, so an event
re-renders nothing) that only record the intent and call `invalidate`. Focus on a card
before WebAssembly starts is lost when the island replaces its DOM. Once interactive, the
preview imports the stage module, renders its canvas in the stage box, registers itself in
`LabStageRegistry` as an `ILabStage` and calls `start` with its flags; it never routes keys
(`Shortcut` and `SliderKey` answer `false`), never writes the URL and has no Share.
Disposal - leaving the page, or an enhanced navigation - unregisters it, releases the card
slot and calls `stop`.

## Preview playback: `PreviewPolicy` and `CardPreviewSlot`

**Preview playback: `PreviewPolicy` and `CardPreviewSlot`** (spec Q-007; DEC-32, DEC-33).
Each `Frame` of a preview asks `Labs/PreviewPolicy` (plain C#, frame timestamps in) first,
then Q-006's `Lab01StageFrame`: a policy decision may force a draw with its own transition,
and the stage keeps running while either asks for it. The policy decides from the mode, the
frame's `StageEnvironment` (`ReducedMotion`, `CanHover`, `HalfVisible`), the card's intent
and the slot, and moves the `Playback`. **Hero**: the first frame draws Completed with no
transition, replacing the SVG invisibly; the first half-visible frame without reduced motion
seeks to 0, cross-fades (transition 2), holds 250 ms by timestamp, then plays once at 2x
(`HeroSpeed`, 500 observations per second) and holds Completed with "Replay animation".
Under reduced motion it stays the Completed still with "Play animation"; played, it redraws
at the DEC-30 cadence. A started hero keeps playing below half visibility, and a motion
switch never pauses, resumes or replays it. Pause acts at once, Play from a pause plays on,
Play from the still and Replay restart with the same cross-fade and hold. **Card**: the still
is Completed; entering (pointer over or focus in the link) arms one play, which on the next
frame - with `CanHover` and without reduced motion - plays from 0 at 4x (`CardSpeed`) once
and holds; leaving, reduced motion, losing the hover capability or losing the slot return it
to the still at once, with no fade. A touch tap therefore never plays, and focus counts on
any focus (`focusin`), not only a visible-focus one. `Labs/CardPreviewSlot.Shared` (one per
runtime, so one per page) keeps one card playing at a time: a card that plays claims it by
stage id and invalidates the previous owner, which on its next frame no longer owns it and
returns to its still; a card releases it when it stops and on disposal. The hero's link is
`PreviewPolicy.HeroLinkQuery(session)`: the shown state's canonical query - `t` equal to the
sample size when Completed (the prerender included, `t=5000`), `t = k` when paused part-way,
no `t` while playing or at 0. The hero's button and link re-render only when the playback
state or the button's action changes. Pausing off-screen or in a hidden tab is frame
starvation, not a `visibilitychange` listener, and `Playback`'s long-gap cap keeps a
returning stage from jumping.

## Methodology and About

**Methodology and About** (spec Q-007, DEC-34). Both are static SSR pages in Quant.Bff with
no island. `Pages/Methodology` (`/methodology`) explains engine version 1 in plain language
in h2 sections - where the randomness comes from, one stream per observation, from random
bits to numbers, seeds and links, engine version, statistics, histograms, numerical
accuracy, what is not claimed - with the references at the foot; its copy is
`MethodologyText`, which takes the engine version (`EngineVersion.Current`), the default
seed and the labs' ids and stream names from the engine rather than repeating them (spec
Q-011 added the Cauchy transform, the affine running mean and LAB02's streams; spec Q-014
LAB03's streams, one generator per replicate, the standardised Z and the bias-adjusted skewness
and excess kurtosis; spec Q-020 LAB05's stream, the standard form Z = W + Δ with the bins over W,
the strict rejection rule, the families as consecutive blocks and Φ by `Normal.Cdf`, DEC-123;
spec Q-022 LAB06's streams, one generator per walk, the strict up-step with p replaying the same
uniforms, the exact readouts, the position range and the time-above-zero bins, DEC-148;
spec Q-024 LAB07's two streams with the main run as replicate 1, the unfused hit test with
correctly rounded estimates, and the square's density as drawn only, DEC-170; specs Q-035 and
Q-036 LAB10's `StreamsLab10`, `BlackScholesPricing`, `StreamsLab10Hedge` and `DeltaHedging`; spec Q-070
LAB15's `StreamsLab15`, after `StreamsLab11`, with why variance paths reach 0 although Feller holds, DEC-586), and its
formulas are MathML strings from `Formulas`, so they are typeset without script and after
an enhanced navigation. Methodology is offered in en, es and uk: `/methodology`,
`/es/methodology` and `/uk/methodology`; `MethodologyTextEs`/`MethodologyTextUk` translate its
copy. DEC-34 makes the page part of any spec that changes the engine
version or adds a numerical method. `Pages/About` (`/about`) says what Quant is, shows the
roadmap (`id="roadmap"`, the target of the roadmap lines) as Available now / Next
without release numbers or dates (O-04; with every probability lab built, spec Q-024 moved
each stage up one - Next is quantitative finance, After that the Portfolio Lab - and removed
Later, DEC-169; with LAB08 built, spec Q-029 names the four remaining finance papers under Next,
DEC-222; with LAB09 built, spec Q-031 names the remaining three - Black-Scholes, Dupire, Carr-Madan;
with LAB10 built, spec Q-036 drops Black-Scholes, DEC-239; with LAB12 built, spec Q-040 makes
Next the Portfolio Lab and removes After that; LAB13, spec Q-064, LAB14, spec Q-066, and LAB15, spec Q-070, leave Next unchanged), every built
lab under "Available now" in `LabCatalogue.Built`'s order (LAB13 after LAB05, LAB14 after LAB13, LAB15 after LAB11), linked from it (spec Q-011), and the credits and references. The credit for Roman Paolucci's video is an
ordinary link that leaves the site, never an embed, which would load third-party script.
Neither page names an owner, a contact or a legal notice (O-11).

## Languages

Quant is written in English, Spanish and Ukrainian (spec Q-059; DEC-434..440, DEC-442,
DEC-443 in [`docs/Quant/spec/07-decisions.md`](../../Quant/spec/07-decisions.md)). The language
is the URL's path prefix: English unprefixed (`/`, `/labs/<slug>`), Spanish and Ukrainian under
`/es` and `/uk` with the same paths and slugs (DEC-436). Quant never chooses a language itself -
no Accept-Language, no stored preference, no cookie, no `localStorage` - so `/` is always
English. Numbers keep the fixed "en" profile in every language (DEC-439).

- `Localisation/QuantLanguage` (Quant.Web): `En`, `Es`, `Uk`, each with its lower-case code
  (the prefix and the `lang` value) and endonym; `Supported` lists them in that order;
  `TryFromCode` compares ordinally, so `ES` is no language.
- `Localisation/IOfferedLanguages` (Quant.Web): `Offered`, the languages the Quant
  application's settings enable, in the settings' order with English always offered (first
  when the settings omit it, DEC-435), read per request and never cached by a caller. Quant.Bff
  implements it with `Languages/OfferedLanguagesSnapshot` (below).
- `Localisation/IQuantLanguageFeature` (Quant.Web) and `Hosting/QuantLanguageFeature`
  (Quant.Bff): the request's `Requested` language (the prefix's, English without one) and
  `Language`, the one the response renders in; the Bff class adds `EnglishPathBase`.

### Text per language and the offered languages

The page is the unit of translation (DEC-437): a page is offered in a language only when all
its copy exists there. Every routable page carries `[PageText(typeof(...), ...)]`
(`Localisation/PageTextAttribute`) naming every text class whose copy it renders, the layout's
`SiteText` included; a lab card's live preview is decorative, not copy (DEC-442), so Home and
the catalogue do not name `Lab02Text`..`Lab14Text`, while the Home hero is copy
(`Lab01ChartText`). `Localisation/QuantText` holds an explicit table from language to the
factories of its translated subclasses (`new`, no reflection, so trimming keeps them); a class
has a language only when the table has a subclass of it for that language.
`QuantText.PageLanguages(page)` is English plus every language each named class has, in
`Supported` order; `QuantText.Offered(page, offered)` is that intersected with
`IOfferedLanguages.Offered`, in its order. `QuantText.For(language)` answers a bundle built once
per language (`Site`, `Home`, `Catalogue`, `About`, `NotFound`, `Lab01Chart`, and since spec
Q-060 `Lab`, `Lab01`..`Lab12`, `Methodology` and `Formula`, the `FormulaText`; since spec Q-064
`Lab13`, since spec Q-066 `Lab14`), the English class
standing in where the table has no subclass; `Formulas` is built lazily from its `Formula`, once
per bundle. There is no generic accessor: a reader names the property. How a text class is translated is in
[lab-framework.md](lab-framework.md), *Formulas and text*.

`Hosting/QuantPages` (Quant.Bff, a singleton from `QuantPages.ForQuant()`) maps every route of
the page types in Quant.Bff's assembly and Quant.Web's (`_Imports`) to its page, built once from
their `RouteAttribute`s, and answers `Offered(path, offered)` for an unprefixed path, query and
fragment stripped, compared case-insensitively. A link uses it to know whether its target
exists in the page's language.

**Where the offered languages come from** (spec Q-058; DEC-434, DEC-435, DEC-441). The Quant
application's `Settings` in Access hold `{"languages":["en","es","uk"]}`; Access writes them to
the shared cache as the application context ([11](../11-Authentication-and-Authorization.md),
*The application context*). Quant.Bff's `Languages/ConfigureOfferedLanguages` registers
`AddRedisCacheReader("cache")` (no `ICacheService`), `QuantBffOptions` (`Bff:ApplicationId` in
`appsettings.json`, which must equal the key in the `quant` ACL line) and one
`OfferedLanguagesSnapshot`, both `IOfferedLanguages` and a hosted service:

- its first read is in `StartAsync`, bounded by 2 s, before the server listens; until a read
  has found an entry it serves English only and reads every 5 s, afterwards every 30 s;
- an entry found replaces the list with `QuantLanguagesParser.Parse(settings).Offered`; no
  entry, an error or a timeout keeps the last list, logged at `Warning`;
- `QuantLanguagesParser` compares codes case-insensitively, keeps the settings' order, drops
  duplicates, and reports unknown codes and non-string elements as `Ignored` (logged once per
  settings change); missing, malformed or non-array settings mean English only;
- a request never touches the cache. A saved change reaches Quant in about 30 s, after a cache
  restart in about 90 s.

### The prefix and the pipeline

`Hosting/LanguagePathPrefix` (`UseLanguagePathPrefix`) moves a first segment that is a
supported non-English code, compared ordinally, into `Request.PathBase` (`/es` and `/es/` both
become the home's `/`), sets the `IQuantLanguageFeature`, and restores `PathBase` and `Path`
after the rest of the pipeline. A run of leading slashes or backslashes after the prefix
collapses to one `/`, so a URL built from the rest is never protocol-relative. `/en` and
`/en/...` answer 301 to the unprefixed URL, query kept. Any other path - unprefixed, upper-case
(`/ES/labs`) or a code Quant does not support (`/fr/labs`) - is English and untouched, so it is
routed as is and answers 404.

`Hosting/LanguageAvailability` (`UseLanguageAvailability`) answers an es/uk request whose
endpoint is a page (`ComponentTypeMetadata`) not offered in that language - not enabled or not
translated - with 302 to the English URL of the same page, query kept. It never redirects an
endpoint without a page type (a static asset, `/health`), an English request, or a re-executed
request (`IStatusCodeReExecuteFeature`): that one keeps its status and its `Language` falls
back to English (see *Unknown paths answer 404*).

`Program.cs` orders the pipeline so: `UseContentSecurityPolicyNonce` (stays first, see
*Caching*), `UseLanguagePathPrefix` (before re-execution, so a not-found page under a prefix
keeps the prefix's language and path base), `UseStatusCodePagesWithReExecute`,
`UseWebAssemblyDebugging` (development), an explicit `UseRouting()` - so the next middleware
sees the endpoint - `UseLanguageAvailability`, then `MapDefaultEndpoints`, `MapStaticAssets`
and `MapRazorComponents`. No `UseAntiforgery` is added. A side effect of the explicit
`UseRouting()`: the antiforgery middleware the framework adds automatically sees no endpoint,
which is harmless here (antiforgery is off, every request is a GET, and the cookie test guards
it, see *Antiforgery is off, and no cookie is set*).

### Pages, links and the base

`App.razor` makes one `Components/PageLanguage` per request (`PageLanguage.For(HttpContext)`)
and cascades it (`IsFixed`) to the layout and the pages: the `Language` from the feature, its
`QuantText`, the page's `Offered` languages, and the unprefixed `Path` and `Query` - for a
re-executed request the ones the visitor asked for. A server page and `MainLayout` take their
text from `PageLanguage.Text`; an island receives only a language code (see
[lab-framework.md](lab-framework.md), *The island and its prerender*).

`<base href="/">` is the same in every language, so one `_framework` serves every language.
Every internal link is absolute through `Text/SitePaths.For(language, path)` (the shell's
paths, `const`, the same in every language) and on a server page is a `Components/SiteLink`:
under the page's prefix when the target is offered in the page's language
(`PageLanguage.LinkLanguage`), otherwise the English URL with `hreflang="en"`, the translated
label kept and followed by `SiteText.EnglishTag` in `TagClass` (by default the caption style of
a card's meta line; a link on a coloured background passes its own) (R17). Every link that
changes language carries `data-enhance-nav="false"`, because the other page has another
`<html lang>`. On an es/uk page cited titles, `AboutText.References`, `AboutText.VideoTitle`, a
card preview's English text and an English-only link's English label sit inside `lang="en"`
(R18).

## Content Security Policy by nonce

`UseContentSecurityPolicyNonce`
(`Hosting/ContentSecurityPolicyNonce`), first in the pipeline, makes a nonce for every request
(`CspNonce`: 16 random bytes, base64), stores it in `HttpContext.Items[CspNonce.ItemsKey]`, and
sets `QuantContentSecurityPolicy.ForNonce`: the shared directive set (see *Content Security
Policy*) with `'nonce-<n>'` as the one extra script source and no hash. `App.razor` renders
that nonce on `<ImportMap>` and on the boot script. A nonce costs nothing here, since the
document is rendered per response anyway; Platform's static `index.html` has to be admitted by
hash instead. Pages, static assets and the 404 page all carry the policy.

## Unknown paths answer 404

There is no SPA fallback: `MapRazorComponents` maps the
declared routes only, and in static SSR an address no endpoint matches never reaches the
Router. `UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true)`
re-executes it to `Pages/NotFound` ("Page not found" and a link home) with status 404.
Re-execution keeps the response headers and `HttpContext.Items`, so the 404 page carries the
nonce of its own header. A direct `GET /not-found` answers 200, as in the template.
Under a prefix (`/uk/no-such-page`) the 404 page renders in the prefix's language when
`NotFound` is offered in it, else in English: `LanguageAvailability` does not redirect a
re-executed request but sets its `Language` to English, so the page renders English links and
`lang="en"` (spec Q-059, R10).

## Reserved paths

Quant is served at the root of its own origin; `/`, `/labs`,
`/labs/<slug>`, `/methodology` and `/about` are product paths (DEC-18), and no technical
endpoint takes them or anything under `/labs/`. The health endpoints come from
`MapDefaultEndpoints`. Every ISO 639-1 two-letter code is reserved as a first segment (spec
Q-059, R7; DEC-436, amending DEC-18): a supported one is a language prefix (lower-case only),
and no product path or technical endpoint takes any. `/js/` (static assets) is not a code. A
code Quant does not support (`/fr/labs`) and an upper-case one (`/ES/labs`) are routed as is
and answer 404. A static asset requested under a prefix (`/uk/js/theme.js`) is served after the
prefix is stripped - a safety net only, since every link is absolute.

## Antiforgery is off, and no cookie is set

Quant may set cookies within DEC-16 - strictly
necessary ones without consent, any other only after the visitor's consent - but stage 1
sets none. With no form post and no ambient credential there is nothing to forge, so
`Program.cs` registers `NoAntiforgeryStateProvider` (it never has a token, so no page asks
for one and the WebAssembly island persists none), maps the components with
`DisableAntiforgery()`, and calls no `UseAntiforgery()`. Pages are then also free of the
`Cache-Control: no-store` antiforgery adds. The host test
`Get_EveryComponentRoute_SetsOnlyAllowListedCookies` requests every component route it finds
in `EndpointDataSource` - and fails on a route with parameters it cannot fill, so a later
`/labs/{slug}` is never skipped - and checks every `Set-Cookie` name against an allow-list
that is empty. Since spec Q-059 (R20) it also requests every route under `/es` and `/uk` on a
second host fixture, `QuantBffAllLanguagesHostFactory`, which offers every language: it expects
200 where `QuantPages` says the page is offered and 302 otherwise, and checks `Set-Cookie` on
both. The explicit `UseRouting()` of *Languages* adds no `UseAntiforgery`.
A cookie joins the list, with its DEC-16 class, in the spec that introduces it.
Antiforgery comes back, as the framework default, with the first form post or ambient
credential, and its cookie then joins the list as strictly necessary.

## Quant's script tags

Unlike Platform.Web (see *Our own script*), Quant loads its script
by tag, all of it its own and from its own origin. The import map and the **boot script**
are inline and carry the nonce. The boot script is a classic, synchronous `<script>` in
`<head>` with two jobs, both before first paint (a module would run deferred and flash): the
stored or the system theme on `<html>` (`data-theme`), and the stored or the system motion
(`data-motion`, `reduce` or `full`, from `prefers-reduced-motion` for System; spec Q-006,
A11Y-03). `_framework/blazor.web.js` and the modules `js/theme.js` and `js/motion.js`
(Quant.Web's `wwwroot/js/`) load by `src` under `'self'`; `lab-stage.js` is imported by the
island instead, and it imports `lab-stage/core.js` and `lab-stage/kinds/*.js` by relative
specifiers that the import map resolves to fingerprinted URLs (see *The stage module* in
`lab-framework.md`; spec Q-041). `theme.js` wires the theme switcher, keeps the
choice in `localStorage` under `quant-theme` - never a cookie - follows
`prefers-color-scheme` for System, and re-applies the theme on Blazor's `enhancedload` event,
because enhanced navigation patches the document against server HTML that has no theme
attribute. `motion.js` does the same for motion under `quant-motion` (absent means System)
and also follows the `storage` event from other tabs; the motion tokens and the
`reduce-motion` Tailwind variant follow `data-motion`, with a `prefers-reduced-motion`
fallback when no script ran. `motion.js` also handles the top bar's popovers: a primary click
on a link inside an open popover closes it in the capture phase, before the navigation
starts - otherwise the closing popover hands focus back to its button mid-navigation, and
`FocusOnNavigate`, which yields to a focus change made during a navigation, leaves focus
there instead of on the new page's h1 - and a popover still open after an enhanced
navigation is closed. Each module shares its storage key and resolution with the boot
script.

## No sessions

Quant has no accounts in stage 1 (DEC-04). Quant.Bff holds no session, no
`/auth/*`, no reverse proxy, no caller or service token, no `bff` database and no
`ApplicationCheck`. It is the frontend of the application
`a2000000-0000-0000-0000-000000000002`, seeded by spec Q-001 (see
[10-Roles-and-Access.md](../10-Roles-and-Access.md), *Seeded data: the Quant application*);
`Bff:ApplicationId` names it only to read its application context from the cache (*Languages*).

## Caching: HTML is `private, no-cache`

Each page carries its own nonce, so a shared HTTP
cache in front of Quant - a CDN or a caching reverse proxy - must never replay one page, and
with it one nonce, to many visitors: a nonce everybody has seen admits an injected script.
So every `text/html` response - a page or the not-found page - carries
`Cache-Control: private, no-cache` (spec Q-004). `UseContentSecurityPolicyNonce`
(`Hosting/ContentSecurityPolicyNonce`), the middleware that makes the nonce, registers a
`Response.OnStarting` hook that sets it when the response's media type parses as `text/html`
(case-insensitive, parameters such as `charset` ignored), overwriting any value already
there. `private` forbids storage by any shared cache (RFC 9111 5.2.2.7), so a cache added
later cannot replay a nonce without anyone remembering a rule; `no-cache` makes the browser
revalidate. Never `no-store`, which would also shut pages out of the back/forward cache.
**The hook must stay first in the pipeline**: ASP.NET Core runs `OnStarting` callbacks in
reverse order of registration, so the one registered first runs last and its value wins over
anything a later component sets; the code comment says so. The not-found page is covered
because status-code re-execution writes it to the same response, and the nonce middleware,
before `UseStatusCodePagesWithReExecute`, does not run again. Static assets (`text/javascript`,
`text/css`, ...) and responses with no content type are left alone and are not marked
`private`. Measured on the first dev deploy (2026-10-15, `Quant` run 418): a static asset at
its plain URL (`/js/theme.js`) answers `Cache-Control: no-cache` with an `ETag`; at its
fingerprinted URL (`/js/theme.ft8bu3kq5o.js`, the one the page links through `@Assets`) it
answers `Cache-Control: max-age=31536000, immutable`. Neither is `private`, and static
responses carry the Content Security Policy header too.

## Tests

`Kmg.Lumini.Quant.Bff.UnitTests` covers the nonce, the policy and the antiforgery
provider; `Kmg.Lumini.Quant.Bff.IntegrationTests` runs the host in process and checks the
cookie allow-list, the nonce in header and page, the 404, the caching (no `no-store`;
`private, no-cache` on a page and on the 404 - `Get_Page_IsPrivateAndNoCache`,
`Get_UnknownPath_IsPrivateAndNoCache`; a static asset not `private` -
`Get_StaticAsset_IsNotMarkedPrivate`), `/health` on the app port answering the not-found page
when a management port is set (`Get_HealthOnAppPortWithManagementPort_RendersNotFoundPage`),
and the reserved paths; for spec Q-006 also the boot script's motion job
(`Get_Page_BootScriptSetsMotionAttribute`) and the LAB01 page's server HTML (the
`Get_Distributions_*` tests: title, explanation and formulas, the island prerendered as a
WebAssembly component, the ready-state SVG with 40 bars and empty readouts, disabled
controls, a query's state and an invalid query's notice, the `<noscript>` notice, the nonce,
`noindex` and no `Set-Cookie`). `QuantBffHostTests` is a `partial` class, one file per area;
for spec Q-041, `QuantBffHostTests.StageModules.cs` checks that the page's import map maps the
stage entry, core and each kind module to a fingerprinted URL and that each is served, plain and
fingerprinted, as `text/javascript` under the policy;
for spec Q-007, `QuantBffHostTests.Shell.cs` checks the top bar
(`Get_Page_TopBarHasAllLabsMethodologyAndCatalogueLabs`, which replaced Q-006's top-bar test
and keeps its theme, Motion, Display and main-width asserts), `aria-current`
(`Get_LabsPage_MarksAllLabsAriaCurrent`) and the footer
(`Get_Page_HasFooterWithLabsMethodologyAbout`); `QuantBffHostTests.HomeLabs.cs` the home page
(`Get_Home_RendersHeadlinePitchActionsAndStartHereOnTheServer`, which replaced the
placeholder's test, and `Get_Home_PrerendersHeroAsWebAssemblyComponentWithCompletedSvg`: the
`LabPreview` marker, the decoded `Mode`, the Completed SVG, the disabled button and the
link with `t=5000`), the catalogue (`Get_Labs_*`: grouped cards, empty groups hidden, the
roadmap line, one prerendered preview per built lab) and every shell page's title,
description, `noindex`, nonce and `private, no-cache`
(`Get_ShellPages_CarryTitleDescriptionNoindexNonceAndPrivateNoCache`);
`QuantBffHostTests.MethodologyAbout.cs` the two text pages
(`Get_Methodology_RendersSectionsAndMathMLOnTheServer`,
`Get_About_RendersRoadmapAnchorAndCredits`). The cookie test covers the new routes without
change. For spec Q-011, `QuantBffHostTests.Lab02.cs` checks the LAB02 page's server HTML (the
`Get_LawOfLargeNumbers_*` tests: title, explanation and formulas, the island as a WebAssembly
component, disabled controls, a query's state and an invalid query's notice, the `<noscript>`
notice, both charts with the line, the band and undefined readouts, no view control, Cauchy's
empty Error chart, the work warning above the level and none at the default, no paths with
the DEC-54 captions and the theory readouts above the level, the nonce, `noindex` and no
`Set-Cookie`), and the shell's files gain the LAB02 card after LAB01 with its meta line and
its Completed paths SVG, the Labs menu, About's *Available now*, the home's featured labs with
the hero still LAB01, and Methodology's Cauchy transform, affine running mean and LAB02
streams. For spec Q-014, `QuantBffHostTests.Lab03.cs` checks the LAB03 page's server HTML in
the same way (the `Get_CentralLimitTheorem_*` tests: the histogram, the overlay, the Source
chart and the readouts, the Show control, the product-limit notice, the work warning above the
level and none at the default, no bars with the DEC-54 caption and the theory readouts above
the level), and the shell's files gain the LAB03 card after LAB02 with its Completed histogram
SVG, the Labs menu, About, the home's three featured labs with the hero still LAB01, and
Methodology's LAB03 streams. `Kmg.Lumini.Quant.Web.UnitTests` (spec Q-006) covers the client's plain C#:
`NumberFormatTests`, `FormulasTests` and `LabTextTests`, and the lab's rules in
`Lab01ControlsTests`, `PlaybackTests`, `Lab01SessionTests`, `Lab01ChartModelTests`,
`ChartTicksTests`, `Lab01StageFrameTests`, `LabStageRegistryTests`, `ParameterSheetTests`,
`ReadoutTweenTests`, `Lab01ReadoutRollTests`, `ReadoutAnnouncerTests`, `ShortcutPolicyTests`,
`UrlSyncPolicyTests` and `NoticeTests`; for spec Q-007 the registry (`LabCatalogueTests`),
the preview rules (`PreviewPolicyTests`, `CardPreviewSlotTests`) and the Methodology's
engine version (`MethodologyTextTests`); for spec Q-008 the prerender's tick bands
(`ChartTickBandsTests`) and the design tokens over the embedded `Styles/app.css`
(`TokenContrastTests`: A11Y-01 and DEC-38 in both themes; `TokenSetTests`: the two dark
blocks equal, no type size below 0.75rem, `readout-compact` below `readout`, every glow
token zero in the light theme); for spec Q-009 the fill scheduling (`FillPolicyTests`) and
the readout cadence (`ReadoutCadenceTests`), with the progressive session, stage frame, chart
model, readout marks, held keys, stage tag text and the `warning` contrast added to the
existing classes, and the engine's run (`Lab01RunTests`, `RunningStatisticsTests`,
`ContinuousHistogramTests`, `DiscreteHistogramTests` in
`Kmg.Lumini.Quant.LabEngine.UnitTests`); for spec Q-011 the lab-generic pieces
(`LabControlsTests`, `StageLayoutTests`, `FillPolicyTests`' items per unit) and LAB02's page
types (`Lab02ControlsTests`, `Lab02SessionTests`, `Lab02StageFrameTests`,
`Lab02ChartModelTests`, `Lab02ReadoutRollTests`, `Lab02LinkNoticesTests`, `Lab02TextTests`),
with `NumberFormatTests` (`WorkTotal`), `LabCatalogueTests` and `NoticeTests` extended, and
`Lab02.WorkWarningLevel` and the curated sizes in LabEngine's `LabDefinitionTests`; for spec
Q-014 `LabControlsTests` (`ProductStop`), `StageLayoutTests` (version 4) and LAB03's page types
(`Lab03ControlsTests`, `Lab03SessionTests`, `Lab03StageFrameTests`, `Lab03ChartModelTests`,
`Lab03ReadoutRollTests`, `Lab03LinkNoticesTests`, `Lab03TextTests`), with `LabCatalogueTests`
extended and `Lab03.WorkWarningLevel` in `LabDefinitionTests`. The
JavaScript modules, the interop, the layouts,
the previews' live behaviour and the frame budget are checked by hand in browsers; see
[08-Testing-Strategy.md](../08-Testing-Strategy.md), *Manual browser checks*.

### Language tests

For spec Q-059: `Kmg.Lumini.Quant.Web.UnitTests` covers the languages and text bundles
(`QuantLanguageTests`, `QuantTextTests`: `PageLanguages`, `Offered`, `For`'s English stand-in
and cache, and `Translation_EverySubclass_OverridesEveryVirtualMember`, which fails on a
partial translation), the prefixed paths (`SitePathsTests`), `Lab01ChartTextTests`,
`CatalogueTextTests` (titles by id) and the measured es/uk y titles
(`ChartTitleWidthsTests`). `Kmg.Lumini.Quant.Bff.UnitTests` covers `[PageText]` on every
routable page (`PageTextTests`, which fails on a page without one),
`QuantLanguagesParserTests`, `OfferedLanguagesSnapshotTests` and the prefix middleware (`LanguagePathPrefixTests`:
moved to `PathBase`, unprefixed and upper-case untouched, restored after `next`, an unsupported
code left for the 404, `/en` 301 with the query). In `Kmg.Lumini.Quant.Bff.IntegrationTests`,
`QuantBffHostTests.Languages.cs` checks the routing on the English-only host (`QuantPages`
against every route, the 302s with the query, Accept-Language ignored, an unsupported prefix's
404, a prefixed static asset, `/js/` not a language, `/es/health` never redirected on the
management port), and `QuantBffHostTests.LanguagePages.cs` renders the es and uk pages on
`QuantBffAllLanguagesHostFactory`: `lang`, titles and glossary titles, `lang="en"` marks, the
localised 404 and its English fallback, prefixed links with `aria-current`, the hreflang
alternates and x-default, `noindex`, the English tag on links to English-only pages, the
switcher (absent with one language), the islands' `Language` parameter, the hero's Spanish
axis titles, and `Get_EsOfferedPage_ContainsNoEnglishLeak`, which fails when an offered page
shows, outside `lang="en"`, the English value of a translated virtual member.

Since spec Q-060 these gates are generic, so a translation by the recipe edits no test
([lab-framework.md](lab-framework.md), *Text in every language*, *Gates*): `QuantTextTests` takes
the classes from the bundle's property types and runs every virtual method on per-class samples,
checks placeholders and reads each class's IL for a read of another; `ChartTitleWidthsTests`
evaluates per-lab y-title selectors on every language's bundle; `FormulasTests` runs over
`QuantLanguage.Supported`; the leak test checks every offered es/uk page against the virtual
string and string-list members of the classes its `[PageText]` names, by reflection, and needs at
least Home, the catalogue, About, the 404 and LAB01 in each; and the link, hero and island tests
derive their expectation from `QuantText.PageLanguages`, while the redirect and no-switcher tests
run on a fake translations table, so they keep a subject when every page is translated.
