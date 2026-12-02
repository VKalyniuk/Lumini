# Q-059 - Quant localisation: language prefix, switcher and the shell in es and uk

- **Status:** Implemented
- **Tier:** 2 - crosses Quant.Bff and Quant.Web (hosting pipeline, routing, every island's parameters) and every page's head
- **Services:** Quant.Bff, Quant.Web
- **Architecture docs:** docs/Architecture/quant/frontend.md, quant/lab-framework.md (*The island and its prerender*, *Formulas and text*), quant/status.md
- **Depends on:** spec Q-057 (the Display dropdown, beside which the switcher sits). Runs in parallel with 030; Q-058 replaces this spec's `EnglishOnlyOfferedLanguages`.
- **Copy:** [Q-059-quant-localisation-and-shell.copy.md](Q-059-quant-localisation-and-shell.copy.md) - the es and uk text, used by task 3 and R16-R18

## Problem

Every Quant string is English and static: `const`/`static` members of the classes in
`Quant.Web/Text/` (`SiteText`, `HomeText`, `CatalogueText`, `AboutText`, `LabText`,
`Lab01Text`..`Lab12Text`, `MethodologyText`), plus literals in Quant.Bff's Razor
(`MainLayout`'s "Theme", "Motion", "Display", "System"..; `NotFound`'s heading and link).
`App.razor` writes `<html lang="en">` and `<base href="/">`; the pipeline in `Program.cs` knows no
language; no URL carries one. The owner decided Quant is offered in English, Spanish and
Ukrainian (DEC-434). The copy is about 590 KB, so it is translated page by page across specs;
this one builds the mechanism and translates the shell.

## Outcome

Rules R1-R21. Numbers keep the fixed "en" profile of 2.7 in every language (DEC-439);
`Formulas`, `NumberFormat`, URL query keys and values and every text class not named here are
unchanged.

**Languages and what a page is offered in**

1. **R1 Languages.** `QuantLanguage` (Quant.Web, `Localisation/`) is `En`, `Es`, `Uk`, each with
   its code (`en`, `es`, `uk`) and endonym ("English", "Español", "Українська");
   `QuantLanguage.Supported` lists them in that order.
2. **R2 Offered.** `IOfferedLanguages` (Quant.Web, `Localisation/`) has one member,
   `IReadOnlyList<QuantLanguage> Offered { get; }`: the languages the settings enable, English
   always first. It is read per request, never cached by a caller (Q-058 changes it at run
   time). Quant.Bff registers `EnglishOnlyOfferedLanguages` until Q-058 replaces it.
3. **R3 Page languages.** Every routable page carries `[PageText(typeof(...), ...)]` naming every
   text class whose copy it renders, the layout's included (`SiteText`). `QuantText` holds an
   explicit table from language to the factories of its translated classes (`new`, no
   reflection). A class has a language only when the table has a subclass of it for that
   language, and a subclass overrides every virtual member - no partial translation.
   `QuantText.PageLanguages(Type page)` is English plus the languages every named class has; a
   page is **offered** in `PageLanguages(page)` intersected with `Offered`, in `Offered`'s order
   (DEC-437). A lab card's live preview is decorative, not page copy (DEC-442): Home's and the
   catalogue's `[PageText]` do not name `Lab02Text`..`Lab12Text`; the Home hero is copy (R16).

**The URL carries the language (DEC-436)**

4. **R4 Prefix.** English is unprefixed (`/`, `/labs/<slug>`, ...); Spanish and Ukrainian are
   `/es`, `/es/labs/<slug>`, `/uk/about`, ...; `/es` and `/es/` both render the home. Paths and
   slugs are the same in every language; the prefix is lower-case only (`/ES/...` is routed as
   is and answers 404). `UseLanguagePathPrefix` (`Hosting/LanguagePathPrefix`) moves a first
   segment that is a supported non-English code into `Request.PathBase`, sets
   `IQuantLanguageFeature` (`Requested`, the prefix's language, and `Language`, the one the
   response renders in) and restores `PathBase` and `Path` after the rest of the pipeline; any
   other path is English and untouched.
5. **R5 Pipeline.** In this order: `UseContentSecurityPolicyNonce` (stays first),
   `UseLanguagePathPrefix` (also answers `/en` and `/en/...` with 301 to the unprefixed URL),
   `UseStatusCodePagesWithReExecute`, `UseWebAssemblyDebugging` (development), an explicit
   `UseRouting()`, `UseLanguageAvailability`, then `MapDefaultEndpoints`, `MapStaticAssets`,
   `MapRazorComponents`. No `UseAntiforgery` is added; the automatic one sees no endpoint, which
   is harmless here (antiforgery off, GET only, R20 guards it).
6. **R6 Redirects.** Every redirect keeps the query string. `UseLanguageAvailability` answers an
   es/uk request whose page (`ComponentTypeMetadata`) is not offered in that language - not
   enabled or not translated - with 302 to the English URL of the same page. It never redirects
   an endpoint without a page type (a static asset, `/health`) or a re-executed request
   (`IStatusCodeReExecuteFeature` present). Quant never chooses a language itself: no
   Accept-Language, no stored preference, no cookie, no localStorage; `/` is always English.
7. **R7 Reserved.** Every ISO 639-1 code is reserved as a first segment (amending DEC-18's list);
   no product path or technical endpoint takes one. `/js/` (static assets) is not a code. A code
   Quant does not support (`/fr/labs`) is routed as is and answers 404. A static asset requested
   under a prefix (`/uk/js/theme.js`) is served after the prefix is stripped - a safety net only.
8. **R8 Links.** `<base href="/">` in every language. Every internal link is absolute through
   `SitePaths.For(QuantLanguage, string path)` (the paths split out of `SiteText`, `const`), so it
   carries the page's prefix - except a link to a page not offered in that language (R17).
   `QuantPages` (Quant.Bff) answers which languages a path's page is offered in, built once from
   the `RouteAttribute`s and `[PageText]` of the page types in Quant.Bff's assembly and
   `typeof(Kmg.Lumini.Quant.Web._Imports).Assembly`, query and fragment stripped before lookup.
   Every link that changes language (R15, R17) carries `data-enhance-nav="false"`.
   `MainLayout.Current` compares against the unprefixed `SitePaths` constant, so `aria-current`
   holds on prefixed pages.
9. **R9 Head.** Every page sets, in its language: `<html lang>`, `<title>`, meta description, one
   `<link rel="alternate" hreflang>` per language it is offered in, plus `hreflang="x-default"` to
   the English URL. DEC-17's `noindex` stays on every language.
10. **R10 404.** A not-found under a prefix renders `Pages/NotFound` with status 404, in the
    prefix's language when NotFound is offered in it, else in English: on the re-executed request
    `Language` falls back to English, and the page then renders English links and `lang="en"`.

**Text in every language**

11. **R11 Text classes.** `SiteText`, `HomeText`, `CatalogueText`, `AboutText`, a new
    `NotFoundText` and a new `Lab01ChartText` (R16) become non-static classes whose translatable
    members are `public virtual`; a member that is the same in every language (a path, an id, a
    URL, `SiteText.Separator`, `SiteText.Name`, `AboutText.References`, `AboutText.VideoTitle`)
    stays `const` or `static`. The class itself is English; a translation is a subclass
    `Text/Es/<Name>Es`, `Text/Uk/<Name>Uk`. `QuantText.For(QuantLanguage)` answers a cached
    bundle, the English class standing in for a class the table has no subclass of.
    `LabText`, `Lab02Text`..`Lab12Text`, `Lab01Text`'s other members and `MethodologyText` stay
    static.
12. **R12 Server pages.** A server-rendered page and `MainLayout` take their language from
    `IQuantLanguageFeature.Language` and their text from `QuantText.For` it. The Razor literals
    named in *Problem* move into `SiteText`/`NotFoundText` members.
13. **R13 Islands.** `LabPreview` and every `LabNNLab` take `[Parameter] public string Language`
    (default `"en"`) and wrap their content in
    `<CascadingValue Value="QuantText.For(...)" IsFixed="true">`; children take
    `[CascadingParameter] QuantText Text`. A page passes its language's code; `LabPreview` also
    takes `LinkLanguage` (a code), the language its link target is offered in, computed by the
    page with `QuantPages`. Only strings cross the island boundary - never a bundle,
    `QuantLanguage` or `LabEntry`. No static current language: all islands share one runtime.
14. **R14 Catalogue entries.** `LabEntry` keeps id, slug, group, minutes and hero query; its
    title, question and prerequisites are read from `CatalogueText` by lab id
    (`Title(id)`, `Question(id)`, `Prerequisites(id)`), so the Labs menu, the catalogue, Home and
    About's roadmap show them in the page's language.

**The switcher (DEC-438)**

15. **R15 Switcher.** A top-bar control after Q-057's Display button: a globe icon (inline SVG,
    `aria-hidden`) and the current language's endonym, the endonym hidden below 640 px
    (`sm:inline`), as the bar's Methodology link (review UI-1); accessible name "`SiteText.Language`: <endonym>". It opens a native
    popover with its own anchor and position classes, `quant-anchor-language` and
    `quant-popover-language` (`position-anchor: --quant-language`), because
    `.quant-popover-end` names `--quant-display`. The popover lists the page's offered languages
    as links to the same path and query in that language, labelled with endonyms, each with
    `lang` and `hreflang`; the current one has `aria-current="true"` and Q-057's check mark. Not
    rendered when the page is offered in one language.

**The shell in es and uk**

16. **R16 Shell copy and the hero.** `SiteText`, `HomeText`, `CatalogueText`, `AboutText`,
    `NotFoundText` and `Lab01ChartText` get complete `Es`/`Uk` subclasses with the copy file's
    text, so Home, `/labs`, About and NotFound are offered in es and uk. Lab titles and group
    labels follow the copy file's glossary (DEC-440). The hero's strings are Home's copy:
    `Lab01ChartText` holds every string `Lab01StageSvg` renders - `ChartLabel` and the four axis
    titles, moved from `Lab01Text`, which the LAB01 page reads there too.
17. **R17 Links to English-only pages.** On an es/uk page a link to a page not offered in that
    language - an untranslated lab in the Labs menu, a catalogue card or the hero, Methodology in
    the top bar, the menu and the footer - keeps its translated label, points at the English URL
    with `hreflang="en"`, and is followed by the tag `SiteText.EnglishTag` ("Inglés",
    "Англійською") in the caption style of a card's meta line. A card's decorative preview
    (DEC-442) keeps its English text inside `lang="en"`.
18. **R18 Marked English.** On an es/uk page exactly these are inside an element with
    `lang="en"`: cited titles, `AboutText.References`, `AboutText.VideoTitle`, a card preview's
    English text, and an English-only link's label where it is English. "Quant", units, `%` and
    notation are not marked (WCAG 2.2 SC 3.1.2).
19. **R19 Chart title widths.** `ChartTitleWidths` holds measured L/W2/W3 entries for the es and
    uk `Lab01ChartText` y titles, keyed by text; the English keys read `Lab01ChartText`. The task
    measures them in the browser as earlier titles were (ui-check, rounded up to 0.05em).

**Tests that hold it**

20. **R20 Cookie allow-list.** `Get_EveryComponentRoute_SetsOnlyAllowListedCookies` also requests
    every route under `/es` and `/uk` on a second host fixture, `QuantBffAllLanguagesHostFactory`,
    offering es and uk; it expects 200 where `QuantPages` says offered and 302 otherwise, and
    checks `Set-Cookie` on both. The allow-list stays empty.
21. **R21 Completeness.** A reflection test fails when a routable page lacks `[PageText]` or a
    translated subclass leaves a virtual member unoverridden. A host test renders every page
    offered in es and uk and fails when it contains, outside `lang="en"`, the English value of
    a virtual member of the classes R11 converts whose translation differs.

## Out of scope

- `LabText`: converted and translated with the first lab's translation spec. `Lab01Text`..
  `Lab12Text` and `MethodologyText` (with its formulas): one later spec per lab or small group
  and one for Methodology; until then English-only pages (R6, R17). Every page in every language
  is a release 1.0 task (DEC-437, status.md).
- The lab Share URL with a prefix: the first lab's translation spec.
- `og:*` and `rel="canonical"`: the release 1.0 SEO task with DEC-17, per language.
- A per-language number profile or decimal comma: a later release (DEC-439).
- Accept-Language detection, a "this page exists in ..." banner, a stored language preference.
- Reading the settings: spec Q-058.

## Contracts

No `*.Sdk` or endpoint change. URL surface: R4-R7. Island parameters gain `Language` and, on
`LabPreview`, `LinkLanguage` (R13).

## Domain

None: no aggregate, event or migration.

## Acceptance

```
Kmg.Lumini.Quant.Web.UnitTests
- Supported_Always_IsEnglishSpanishUkrainianInOrder            (R1)
- PageLanguages_EveryClassTranslated_IncludesThatLanguage      (R3)
- PageLanguages_OneTextClassUntranslated_IsEnglishOnly         (R3)
- Offered_LanguageNotEnabled_IsExcluded                        (R3)
- For_LanguageWithoutSubclass_UsesEnglishClass                 (R11)
- For_SameLanguage_ReturnsCachedBundle                         (R11)
- Translation_EverySubclass_OverridesEveryVirtualMember        (R3, R21)
- For_EsAndUk_SitePathsCarryPrefix                             (R8)
- Lab01ChartText_ChartLabelAndAxisTitles_MatchFormerLab01Text  (R16)
- Title_EveryBuiltLab_ReadsFromCatalogueText                   (R14)
- For_EveryLanguageLab01YTitle_HasMeasuredWidth                (R19)

Kmg.Lumini.Quant.Bff.UnitTests
- PageText_EveryRoutablePage_IsDeclared                        (R21)
- EnglishOnly_Offered_IsEnglishFirstAndOnly                    (R2)
- LanguagePathPrefix_EsSegment_MovesToPathBase                 (R4)
- LanguagePathPrefix_NoPrefix_IsEnglishUntouched               (R4)
- LanguagePathPrefix_UpperCasePrefix_IsNotALanguage            (R4)
- LanguagePathPrefix_AfterNext_RestoresPathBaseAndPath         (R4)
- LanguagePathPrefix_TwoLetterUnsupported_LeavesPathFor404     (R7)
- LanguagePathPrefix_EnPrefix_Redirects301WithQuery            (R5)

Kmg.Lumini.Quant.Bff.IntegrationTests
- QuantPages_EveryRoute_MapsToItsPageLanguages                 (R8)
- Get_EsLabPage_Redirects302ToEnglishWithQuery                 (R6)
- Get_UkPage_LanguageNotOffered_Redirects302ToEnglish          (R6)
- Get_Root_AcceptLanguageEs_RendersEnglish                     (R6)
- Get_UnsupportedPrefix_Returns404                             (R7)
- Get_PrefixedStaticAsset_IsServed                             (R7)
- Get_UkStaticAssetPage_JsPathIsNotALanguage                   (R7)
- Get_EsHealth_IsNeverRedirected                               (R6)
- Get_EveryComponentRoute_SetsOnlyAllowListedCookies           (R20, extended)
- Get_UkHome_RendersUkrainianWithLangAttribute                 (R4, R9, R16)
- Get_EsHomeTrailingSlash_RendersHome                          (R4)
- Get_EsCatalogue_RendersSpanishGlossaryTitles                 (R16)
- Get_UkAbout_MarksCitedTitlesLangEn                           (R18)
- Get_UkUnknownPath_RendersUkrainianNotFoundWith404            (R10)
- Get_UkUnknownPath_UkNotOffered_RendersEnglishNotFoundWith404 (R10)
- Get_EsPage_LinksCarryPrefixAndAriaCurrent                    (R8)
- Get_UkPage_HasHreflangAlternatesAndXDefault                  (R9)
- Get_UkPage_KeepsNoindex                                      (R9)
- Get_UkCatalogue_UntranslatedLabLinksEnglishWithTag           (R17)
- Get_EsPage_MethodologyLinkIsEnglishWithTag                   (R17)
- Get_Page_OneLanguageOffered_RendersNoSwitcher                (R15)
- Get_EsPage_SwitcherListsOfferedEndonymsWithCurrentMarked     (R15)
- Get_UkPage_IslandParametersCarryLanguage                     (R13)
- Get_EsHome_HeroAxisTitlesInSpanish                           (R16)
- Get_EsHome_HeroOpenInLabLinksEnglishWithTag                  (R13, R17)
- Get_UkCatalogue_CardTextFromCatalogueTextById                (R14)
- Get_EsOfferedPage_ContainsNoEnglishLeak                      (R21)
```

The es/uk host tests run on `QuantBffAllLanguagesHostFactory` (R20); `Get_EsHealth_IsNeverRedirected`
uses the management-port client. Visual check before merge (DEC-424): Home, `/labs`, About and
NotFound in es and uk at 320, 768 and 1920 px, both themes - no wrap or overflow of the top bar
with the switcher (as Q-057 R7), tags legible, the switcher with script off; the translated LAB01
y titles at 320 px wrap to at most three lines; `/es` then an English lab downloads `_framework`
once, and the hero is interactive on `/es` and `/uk`. If one `<base href="/">` fails that, the
base becomes the PathBase and status.md records the second download.

## Architecture docs at merge

- `quant/frontend.md`: a new *Languages* section (R1-R8, `PageText`, `QuantPages`), the pipeline
  order (R5), `<base href="/">` and cross-language links (R8), *Reserved paths* (R7), *Unknown
  paths answer 404* (R10), *The top bar* (R15), *The pages* (R9), *Antiforgery is off...* (R5,
  R20), *Tests*.
- `quant/lab-framework.md`: *The island and its prerender* (R13, the cascade), *Formulas and
  text* (R11, per-language classes, with subheadings to stay under 8 KB), *Chart y titles* (R19).
- `quant/status.md`: open - `LabText` (conversion and translation) and every lab, Methodology in
  es/uk, the Share URL prefix, og/canonical per language; measure the brotli size of
  Quant.Web's assembly in each translation PR; release 1.0 needs every page in every language.
- `docs/Quant/spec/02-experience-and-design.md` 2.7 and `08-open-questions.md` O-01: closed by
  DEC-434..440 and DEC-442 (product spec edits travel with the close-out).

## Plan

1. The mechanism in Quant.Web, every converted class's consumer moved onto it in English, island
   parameters with an English default: nothing visible changes.
2. In parallel: the hosting (prefix, pipeline, redirects, page map) and the es/uk subclasses.
3. The server pages, head, layout, links, switcher and islands use the request's language; host
   tests prove es and uk end to end.

No migration, no SDK contract, no deployment order. The branch merges with English only offered
(`EnglishOnlyOfferedLanguages`) until Q-058.

## Tasks

Wave 1: 1 - Wave 2: 2, 3 - Wave 3: 4

- [x] 1. Localisation core and English conversion: `QuantLanguage`, `IOfferedLanguages`,
  `IQuantLanguageFeature`, `PageTextAttribute`, `QuantText` (factory table, `For`,
  `PageLanguages`, offered intersection; the test overload takes a table of fake types) in
  `Quant.Web/Localisation/`; `SitePaths` split from `SiteText`; `SiteText`, `HomeText`,
  `CatalogueText` (by lab id; `LabEntry` loses its strings), `AboutText`, new `NotFoundText` and
  `Lab01ChartText` (`ChartLabel` and axis titles) as instance classes (R1-R3, R11, R14); every
  consumer in Quant.Web and Quant.Bff reads the English bundle; `LabPreview` and every
  `LabNNLab` take `Language = "en"` and cascade the bundle (R13); `ChartTitleWidths`' English
  LAB01 keys read `Lab01ChartText`; every routable page carries `[PageText]`. Tests:
  `Supported_Always_IsEnglishSpanishUkrainianInOrder`,
  `PageLanguages_EveryClassTranslated_IncludesThatLanguage`,
  `PageLanguages_OneTextClassUntranslated_IsEnglishOnly`, `Offered_LanguageNotEnabled_IsExcluded`,
  `For_LanguageWithoutSubclass_UsesEnglishClass`, `For_SameLanguage_ReturnsCachedBundle`,
  `Translation_EverySubclass_OverridesEveryVirtualMember`, `For_EsAndUk_SitePathsCarryPrefix`,
  `Lab01ChartText_ChartLabelAndAxisTitles_MatchFormerLab01Text`,
  `Title_EveryBuiltLab_ReadsFromCatalogueText`, `PageText_EveryRoutablePage_IsDeclared`.
  Depends on: none
- [x] 2. Hosting: `UseLanguagePathPrefix` and `UseLanguageAvailability` in `Hosting/`,
  `QuantPages`, `EnglishOnlyOfferedLanguages`, the `Program.cs` pipeline (R4-R7, R10's
  re-execution rule); `QuantBffAllLanguagesHostFactory` and the extended cookie test (R20).
  Tests: `EnglishOnly_Offered_IsEnglishFirstAndOnly`,
  `LanguagePathPrefix_EsSegment_MovesToPathBase`, `LanguagePathPrefix_NoPrefix_IsEnglishUntouched`,
  `LanguagePathPrefix_UpperCasePrefix_IsNotALanguage`,
  `LanguagePathPrefix_AfterNext_RestoresPathBaseAndPath`,
  `LanguagePathPrefix_TwoLetterUnsupported_LeavesPathFor404`,
  `LanguagePathPrefix_EnPrefix_Redirects301WithQuery`, `QuantPages_EveryRoute_MapsToItsPageLanguages`,
  `Get_EsLabPage_Redirects302ToEnglishWithQuery`, `Get_Root_AcceptLanguageEs_RendersEnglish`,
  `Get_UnsupportedPrefix_Returns404`, `Get_PrefixedStaticAsset_IsServed`,
  `Get_UkStaticAssetPage_JsPathIsNotALanguage`, `Get_EsHealth_IsNeverRedirected`,
  `Get_EveryComponentRoute_SetsOnlyAllowListedCookies` (extended). Depends on: 1
- [x] 3. Spanish and Ukrainian subclasses `Text/Es/*Es`, `Text/Uk/*Uk` of `SiteText`,
  `HomeText`, `CatalogueText`, `AboutText`, `NotFoundText` and `Lab01ChartText`, verbatim from
  the copy file, registered in `QuantText`'s table (R16); `ChartTitleWidths` entries for the
  es/uk LAB01 y titles, measured in the browser (R19). Test:
  `For_EveryLanguageLab01YTitle_HasMeasuredWidth`. Depends on: 1
- [x] 4. Pages, head, layout, links, switcher and islands in the request's language:
  `App.razor` (`lang`, R9's head), every server page and `MainLayout` from
  `IQuantLanguageFeature.Language` (R12), links through `SitePaths.For` and `QuantPages` with the
  English tag and `MainLayout.Current` on the unprefixed constant (R8, R17, R18), `NotFound`
  (R10), the switcher with `quant-anchor-language`/`quant-popover-language` in `app.css` (R15);
  pages pass `Language` to every island and Home and the catalogue pass `LabPreview`'s
  `LinkLanguage` (R13, R16). Tests: `Get_UkPage_LanguageNotOffered_Redirects302ToEnglish`,
  `Get_UkHome_RendersUkrainianWithLangAttribute`, `Get_EsHomeTrailingSlash_RendersHome`,
  `Get_EsCatalogue_RendersSpanishGlossaryTitles`, `Get_UkAbout_MarksCitedTitlesLangEn`,
  `Get_UkUnknownPath_RendersUkrainianNotFoundWith404`,
  `Get_UkUnknownPath_UkNotOffered_RendersEnglishNotFoundWith404`,
  `Get_EsPage_LinksCarryPrefixAndAriaCurrent`, `Get_UkPage_HasHreflangAlternatesAndXDefault`,
  `Get_UkPage_KeepsNoindex`, `Get_UkCatalogue_UntranslatedLabLinksEnglishWithTag`,
  `Get_EsPage_MethodologyLinkIsEnglishWithTag`, `Get_Page_OneLanguageOffered_RendersNoSwitcher`,
  `Get_EsPage_SwitcherListsOfferedEndonymsWithCurrentMarked`,
  `Get_UkPage_IslandParametersCarryLanguage`, `Get_EsHome_HeroAxisTitlesInSpanish`,
  `Get_EsHome_HeroOpenInLabLinksEnglishWithTag`, `Get_UkCatalogue_CardTextFromCatalogueTextById`,
  `Get_EsOfferedPage_ContainsNoEnglishLeak`. Depends on: 2, 3

## Review

Round 1 (code, security, ui, ux; range cbdc9ca7..e62ba926), round 2 (security, ui, ux; ..5b912ca2).
The UI and UX rounds ran against Quant.Bff from a local copy offering en, es and uk (not committed).

| ID | Severity | Place | Problem | Disposition |
|---|---|---|---|---|
| SEC-1 | major | `Hosting/LanguagePathPrefix.cs` | `/en//host` answered a protocol-relative 301 (open redirect) | fixed a3853526: leading slashes collapse; round 2 closed |
| UI-1 | blocker | `Layout/MainLayout.razor` | es/uk top bar overflowed 300-572 px | decided by product-owner (spec 0614416c: bar Methodology and endonym from 640 px, tighter bar below 400 px); fixed 706c17cb; round 2 closed |
| UI-2 / UX-1 | major | `SiteLink.razor`, `Lab01Preview.razor` | English tag glued to the label (Razor trimmed the space) | fixed 706c17cb; round 2 closed |
| UI-3 | major | `Pages/Home.razor` | tag's muted colour failed contrast on the inverted primary action | fixed 706c17cb (`TagClass`, 17.5:1 / 16.7:1); round 2 closed |

Code review: PASS, no findings. During task 3 the literal es/uk LAB01 frequency y titles broke
DEC-190; product-owner shortened the copy (DEC-443, spec 4c1f0ae8). Visual check by the
integrator in Chrome: `/uk` and `/es/labs` at 1536 px.

## Open questions

All answered; one line each.

- Split of the work? Mechanism and shell here; LabText, labs, Methodology later - product-owner.
- Unit of translation? The page; untranslated pages 302 to English, tagged links - product-owner (DEC-437).
- Language in the URL? Path prefix, English bare, slugs kept, URL only - product-owner (DEC-436).
- Switcher? R15 - product-owner (DEC-438).
- Numbers per language? The fixed "en" profile - product-owner default, no tech-lead objection (DEC-439).
- Who translates, what stays? Agent-written, owner reviews, glossary reused - product-owner default (DEC-440).
- Hero preview strings? Home's copy, translated here - product-owner.
- Card previews? Decorative, not page copy, English inside `lang="en"` - product-owner at spec review (DEC-442).
- LabText? Stays static; converted and translated with the first lab - product-owner and tech-lead at spec review.
- og:* and canonical? Out; the release 1.0 SEO task per language, bare-path canonical recommended - product-owner at spec review.
- Methodology links? Translated label, English URL, tag - product-owner default.
- Mechanism? Per-language C# subclasses from an explicit factory table - tech-lead default; interpolations stay compile-checked.
- Routing? PathBase middleware; pipeline order of R5 - tech-lead; Blazor routes have no regex constraint.
- base href? "/" in every language, absolute links - tech-lead default; avoids a second `_framework` download.
- Island language? A string parameter and a fixed cascade - tech-lead; cascades do not cross the island.
- Re-executed 404? Never redirected; English when NotFound is not offered - spec-reviewer and tech-lead.
- Reserved segments? ISO 639-1 codes, not every two-letter one - spec review; `/js/` serves assets.
- Upper-case prefix, `/es/`, path restore? Lower-case only, `/es/` is home, restored after next - tech-lead default.
- Catalogue text per language? `CatalogueText` by lab id (R14) - spec review.
- Hero chart strings' home? `Lab01ChartText` with every `Lab01StageSvg` string - main agent from tech-lead's options.
- Translated y-title widths? Measured entries in `ChartTitleWidths` (R19) - spec-reviewer.
- Split the last task in two (tech-lead m9)? No - it would make four waves, over Tier 2's three; the
  pages are shared files anyway - main agent.
- LAB01 frequency y title in es/uk? "Frecuencia relativa" / "Відносна частота" - decided by product-owner (DEC-443); the literal translations break DEC-190's three-line cap at 320 px.
- Top bar fit (review UI-1)? From 640 px (`sm`) the Methodology link and the endonym show; below, Methodology is the Labs menu's last item and the switcher a globe - every language alike - decided by product-owner.
- Below 400 px? Bar gaps 8 px, button padding 6 px; Display keeps its label (DEC-433) - default proposed by product-owner (review UI-1).
