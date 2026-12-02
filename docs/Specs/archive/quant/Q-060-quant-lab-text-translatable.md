# Q-060 - Quant: lab and Methodology text translatable, the recipe, LAB01 in es and uk

- **Status:** Implemented
- **Tier:** 1 - one zone (Quant.Web and its host pages in Quant.Bff), no SDK, persistence, auth or deployment change; the owner placed it at Tier 1 (2026-10-28), overriding Q-059's Tier 2 precedent for this kind of crossing
- **Services:** Quant.Web, Quant.Bff (pages only)
- **Architecture docs:** docs/Architecture/quant/lab-framework.md (*Formulas and text*, *Text in every language*), quant/frontend.md (*Text per language and the offered languages*, *Language tests*), quant/status.md (*Languages*), quant/labs/lab01-distributions.md
- **Depends on:** spec Q-059 (the mechanism this extends), merged

## Problem

Spec Q-059 converted the shell's text classes; `LabText`, `Lab01Text`..`Lab12Text` and
`MethodologyText` are still `static`, and `Formulas` is a static class whose MathML holds English
prose in `<mtext>` ("for", "otherwise", "bin width", ...). So every lab page and Methodology is
English only. Lab text classes alias, forward to and compose from `LabText` and each other, each
lab's title and question exist twice (`LabNNText` and `CatalogueText`), and sessions, readout rolls
and chart models read text statically. Translating one lab today means a refactor through every
lab, repeated 13 times.

## Outcome

Every lab and Methodology text class is translatable as `Lab01ChartText` is; LAB01's page is
offered in es and uk; every later translation is a Tier 0 PR by a written recipe, gated by tests,
not by the owner (DEC-440 as revised).

**English output is byte-identical** except R9's `lang` on LAB02's, LAB03's and LAB08's citations:
the HTML of every English route, fetched from the AppHost on `main` and on the branch (default
query), is diffed and shows only those; the PR records the diff. Existing tests change only
mechanically - a `LabNNText.X` read becomes `QuantText.For(QuantLanguage.En).LabNN.X`, a test of a
deleted member moves to its owner - and no expected literal changes, except the tests R12 rewrites.

**Conversion**

1. **R1 Classes.** `LabText`, `Lab01Text`..`Lab12Text` and `MethodologyText` become non-static
   English classes as `Lab01ChartText`. A member holding words (word-order punctuation included) is
   `public virtual`; a static method with arguments becomes a virtual instance method of the same
   signature. `PaperLanguage` ("in Latin") is virtual. A member equal in every language (an id,
   slug, symbol, year, a number such as `Lab12Text.DrawnNodeLimit`, `Lab08Text.Years`'s format)
   stays `const` or `static`. A member that only selects or formats the same class's members and
   invariants, adding no word, is a non-virtual instance member.
2. **R2 Self-contained classes.** A text class's instance members are built only from its own
   members, its literals and invariants (R1's const/static members, `NumberFormat`, engine ids and
   symbols, `AboutText.References`); it never reads another text class's instance member, and no
   class-to-class wiring is added.
   - A member forwarding to `LabText`, `CatalogueText`, `SiteText` or `FormulaText` is deleted and its
     call site reads the owner (`Lab02Text.Undefined` -> `Text.Lab.ForUndefined(...)`;
     `UniformGapMessage` -> `Text.Lab.GapMessage(...)`; `PreviewTagNarrow`, `UpdatingTag`,
     `AboveLevelCaption`, `AboveLevelReason`, `Computing` live once in `LabText`).
   - A member forwarding to another lab becomes the reader's own virtual copy (`Lab03Text.RawMeanTheory`
     and its tooltip; `Lab10Text.TimeProgress`, `StepOfSteps`). `PreviewTagWide` is a virtual
     template ({0} N, {1} k, filled by the stage module) of each lab that shows it, naming its unit
     (observations: LAB01-02; replicates: LAB03-05; steps: LAB06, 08, 10);
     `PreviewTagNarrow` a template of `LabText`. `PreviewTag(..., wide)` is deleted; stages bind the
     templates, and `Lab10HedgeChartModel.PreviewTag(bool)` formats the one it picks.
   - A sentence joined from another class's fragments becomes one literal or method of the reader
     (every Lab10 caption built from `LabText.UnderP`/`UnderQ`; those two stay for `LabMeasureBadge`).
     The call site never joins fragments.
   - `RejectedKeyLabel` answers parameter keys only; the link-notice helper maps `s`, `t`, `v` to
     `Text.Lab.Seed`, `ProgressKeyLabel`, `EngineVersionKeyLabel`.
   - `LabNNText.Title` and `HeaderQuestion` are deleted; their English moves into `CatalogueText`,
     which lab pages read.
3. **R3 Bundle.** `QuantText` gains one property per class - `Lab`, `Lab01`..`Lab12`,
   `Methodology`, `Formula` (`FormulaText`) - built as the existing ones, and `Formulas`, built
   lazily once per bundle (`Lazy<Formulas>`); no generic accessor.
4. **R4 Readers.** Island components read `[CascadingParameter] QuantText Text`; Quant.Bff pages read
   `PageLanguage.Text`. Every `Open(...)` and `FromLink(...)` overload of every lab session takes the
   bundle; `LabSession<...>` keeps it as `protected QuantText Text`, `Lab01Session` (no base) as a
   private field. Non-component helpers (readout rolls, chart models, link notices, stage frames,
   control specs, notice helpers) take the text instances they need as parameters. No static read of
   a text class remains in src or test.

**Formula words**

5. **R5 FormulaText.** `Text/FormulaText` holds every word inside an `<mtext>` that DEC-444 calls
   prose; a notation word (`SE`, `BS`, `loc`, `imp`, `old`/`new`, `payoff(.)`, `vega`) stays literal.
   `Formulas` becomes a sealed class built by `Formulas(FormulaText words)`: every formula and
   building block holding a prose word (`PowerOfMu`, ...) a get-only property set once in the
   constructor, `For(Lab01Distribution)` and `FamilyRate(...)` instance methods, `All` a property;
   each word is XML-escaped where it is inserted. Call sites read `Text.Formulas`.
6. **R6 Formula pages.** Every lab page and Methodology name `typeof(FormulaText)` in `[PageText]`.
7. **R7 Formula translations.** `FormulaTextEs` and `FormulaTextUk` translate every member, for all
   labs, in this spec; recipe PRs never touch `FormulaText`.

**LAB01 pilot, paper and glossary**

8. **R8 LAB01 es/uk.** `LabTextEs`/`LabTextUk` and `Lab01TextEs`/`Lab01TextUk` are written straight
   into `Text/Es` and `Text/Uk` by the recipe (R11), no copy file, and listed in the factory table, so
   `/es/labs/distributions` and `/uk/labs/distributions` are offered. Copy follows DEC-440 and DEC-445;
   Ukrainian person names follow Q-059 ("Пірсон (Pearson)" at first use, not in the citation).
   LAB01's y titles are already translated and measured (`Lab01ChartText`, DEC-443).
9. **R9 Paper.** The essay, "Paper:"/"Book:" and the work's-language note are translated; the
   citation stays as published. `LabPaperEntry` gains `CitationLanguage` (default `"en"`; `"la"` for
   LAB02 and LAB03, `"fr"` for LAB08), and `LabPaper` wraps the whole citation in
   `<span lang="...">` whenever it differs from the page's language - on English pages too (DEC-445).
10. **R10 Glossary.** `docs/Quant/spec/09-translation-glossary.md` is created, listed in
    `docs/Quant/spec/README.md` and registered in `Lumini.slnx` under `/docs/Quant/spec/`: the
    conventions of Q-059's copy file (its lines 8-20) and its lab-title glossary, copied (the archive
    stays as is); term tables `en | es | uk | note` by area (UI, probability and statistics, finance,
    names); a formula-word table classing every `<mtext>` word in `Formulas` as translated or notation
    (DEC-444). Each section stays under 8 KB.

**The recipe and the gates**

11. **R11 Recipe.** lab-framework.md, *Text in every language*, gains the recipe, replacing "one spec
    per lab": read the glossary; add `Text/Es/<Name>Es` and `Text/Uk/<Name>Uk` overriding every
    virtual member; add their factory-table lines; measure new y titles with `test/Quant/ui-check`
    and add `ChartTitleWidths` entries (a title that cannot fit is fixed by DEC-443); add new glossary
    terms, never change an existing one; update the doc lines that list the page's languages and
    regenerate the index; pass R12's gates. The PR description lists the pages and URLs it made
    available and the terms it added. An owner fix after merge is a Tier 0 PR: the owner's wording
    wins, and a changed term updates the glossary and every page using it in the same PR.
12. **R12 Gates, generic.** Written here so that no recipe PR edits a test (recipe PRs add no method
    or member, R13):
    - `Translation_EverySubclass_OverridesEveryVirtualMember` takes its classes from the bundle's
      property types by reflection.
    - A new test calls every virtual method with arguments on English and every translation, with
      samples written in this spec for every parameter of every converted method, keyed by (class,
      method, parameter): ids from the lab definitions, records built from engine types, every value
      of an enum. A method without a sample, or whose English throws on one, fails. Per sample: the
      translation is null exactly when English is; a list compares item by item; the translation is
      non-empty and its run of digit groups equals English's (DEC-439).
    - `ChartTitleWidthsTests` evaluate a list of `Func<QuantText, string>` y-title selectors covering
      every lab, written here, on every language's bundle; it replaces
      `For_EveryLanguageLab01YTitle_HasMeasuredWidth`.
    - `FormulasTests`: structural assertions (elements, order, operators, symbols) run over
      `QuantLanguage.Supported`; a word assertion compares to `QuantText.For(language).Formula.<Member>`;
      a notation word is the same literal in every language; every formula parses as XML.
    - `Get_EsOfferedPage_ContainsNoEnglishLeak` checks each offered page against the virtual string and
      `IReadOnlyList<string>` members of the classes its `[PageText]` names, by reflection, replacing its
      fixed pairs and `checkedPages.ShouldBe(8)`; it requires at least Home, the catalogue, About, the
      404 and LAB01, each in es and uk; seed values, URLs, `<kbd>` keycaps and R9's citation are excluded.
    - The language tests that assume every lab is English only derive their expectation from
      `QuantText.PageLanguages` instead: a card, hero link or island `LinkLanguage` carries the English
      tag and `hreflang="en"` exactly when its page lacks the language; the redirect, English-tag and
      no-switcher cases use a fake translations table (`PageLanguages(page, translations)`), so they keep a
      subject when every lab is translated.
13. **R13 Tier 0.** `CLAUDE.md`, *Spec-driven development*, Tier 0 gains: "a translation by the recipe
    (`docs/Architecture/quant/lab-framework.md`, *Text in every language*): it only adds
    `Text/Es/<Name>Es` and `Text/Uk/<Name>Uk` subclasses of an already-converted text class, their lines
    in `QuantText`'s factory table, their y titles' entries in `ChartTitleWidths`, glossary entries, and
    the documentation lines that list the page's languages (with the regenerated index). It changes no
    English text, no other class, no call site and no test, and it passes every gate the recipe names.
    Anything more is Tier 1." Authority: the owner's decision of 2026-10-28 (DEC-440 as revised).

By hand, once: the island's first render (test/Quant/perf, x6, 3 repeats) stays within noise of
`main`, and the published Quant.Web WebAssembly size (brotli) on `main` and the branch is recorded
in the PR as the baseline recipe PRs grow.

## Out of scope

- Translating Methodology and LAB02..LAB12: recipe PRs after this merges, one workflow fanning out per lab.
- A per-language number profile (DEC-439); translated URL slugs (DEC-436).
- Dropping the old `cache` schema (spec 030, R7): its own Tier 0 PR.

## Contracts

None: no `*.Sdk` or endpoint change. The page routes are unchanged; `/es/labs/distributions` and
`/uk/labs/distributions` stop answering 302 to English.

## Domain

None. No migration.

## Acceptance

```
Kmg.Lumini.Quant.Web.UnitTests
- QuantTextTests.Translation_EverySubclass_OverridesEveryVirtualMember (classes from the bundle; R1, R3, R12)
- QuantTextTests.Translation_EveryVirtualMethod_RendersEveryArgument (R1, R12)
- QuantTextTests.Translation_EveryStringMember_KeepsEnglishPlaceholders (R12): a translation keeps English's `{n}`
- QuantTextTests.For_EveryLanguage_ExposesEveryLabTextClass (R3)
- QuantTextTests.Formulas_SameBundle_BuiltOnce (R3)
- QuantTextTests.Translations_Spanish_IncludeLabLab01AndFormulaText (R7, R8)
- QuantTextTests.Translations_Ukrainian_IncludeLabLab01AndFormulaText (R7, R8)
- QuantTextTests.TextClasses_NoInstanceMember_ReadsAnotherTextClass (R2; English instances vs a
  subclass of each other class returning sentinels: no class's output changes)
- CatalogueTextTests.LabTextClasses_NoLab_HasTitleOrHeaderQuestionMember (R2)
- Lab01TextTests.RejectedKeyLabel_SharedKey_Throws (R2)
- Lab01LinkNoticesTests.RejectedKeyLabel_SeedKey_ReadsLabTextSeed (R2)
- FormulasTests.AllFormulas_EveryLanguage_ParseAsXml (R5, R12)
- FormulasTests.<every existing test>, structural over QuantLanguage.Supported, words from the bundle (R12)
- FormulasTests.UniformDensity_Spanish_UsesFormulaTextWords (R5)
- FormulasTests.NotationWords_EveryLanguage_StayLiteral (R5)
- FormulasTests.Formula_WordWithAmpersand_IsEscaped (R5)
- ChartTitleWidthsTests.ChartTitleWidths_EveryLanguageYTitle_HasWidth (replaces the LAB01-only test; R12)
- Lab01SessionTests.Open_SpanishBundle_RejectedNoticeIsSpanish (R4)
- Lab03SessionTests.FromLink_SpanishBundle_TextIsThatBundle (R4)

Kmg.Lumini.Quant.Bff.UnitTests
- PageTextTests.PageText_EveryLabPageAndMethodology_NamesFormulaText (R6)
- PageTextTests.PageLanguages_Distributions_IsEnglishSpanishUkrainian (R8)

Kmg.Lumini.Quant.Bff.IntegrationTests
- QuantBffHostTests.Get_EsOfferedPage_ContainsNoEnglishLeak (per-page classes, minimum set; R12)
- QuantBffHostTests.Get_UkCatalogue_LabLinksFollowPageLanguages (was ..._UntranslatedLabLinksEnglishWithTag; R12)
- QuantBffHostTests.Get_EsHome_HeroLinkFollowsPageLanguages (was ..._HeroOpenInLabLinksEnglishWithTag; R12)
- QuantBffHostTests.Get_UkPage_IslandParametersCarryLanguage (LinkLanguage from PageLanguages; R12)
- QuantBffHostTests.Get_Page_OneLanguageOffered_RendersNoSwitcher (fake table; R12)
- QuantBffHostTests.Get_EsPageNotOffered_Redirects302ToEnglishWithQuery (was Get_EsLabPage_...; fake table; R12)
- QuantBffHostTests.Get_EsDistributions_RendersSpanishLabAndFormula (R8, R5)
- QuantBffHostTests.Get_EsDistributions_NotRedirected (R8)
- QuantBffHostTests.Get_UkDistributions_CitationMarkedEnglish (R9)
- QuantBffHostTests.Get_LawOfLargeNumbers_CitationMarkedLatin (R9)
- the existing lab, MethodologyAbout, Paper and Readouts tests, changed only mechanically (R1, R2, R4)
```

R10, R11 and R13 are documents, checked by RepoLint `check` and the review.

## Architecture docs at merge

- `quant/lab-framework.md`: *Formulas and text* - `Formulas` per bundle from `FormulaText`; *Text in every language* split into subheadings *Conversion rules* (R1, R2, R4, no per-lab case list), *Recipe* (R11), *Gates* (R12); R9's citation language in the paper's place.
- `quant/frontend.md`: *Text per language* - the bundle's new properties; *Language tests* - the generic gates.
- `quant/status.md`: *Languages* - LAB01 in es/uk; Methodology and LAB02..LAB12 pending, by recipe.
- `quant/labs/lab01-distributions.md`: *Current state* - offered in en, es, uk.

## Plan

All in Quant.Web, Quant.Bff pages and their tests; no migration, no SDK contract, no deployment order.

1. **Shared conversion** (wave 1). Every text class loses `static` on its declaration (Lab02..Lab12
   and Methodology keep static members for now), so `QuantText` gets all R3 properties and `Create`
   picks at once and later tasks never touch `QuantText.cs`. `LabText`, `Lab01Text`, `FormulaText`
   and instance `Formulas` are converted in full, with every call site in every lab, the session and
   helper plumbing (R4), every compile break in another lab's class fixed by R2 (aliases of `LabText`
   or `Lab01Text` deleted or copied), titles and questions moved to `CatalogueText`, `[PageText]` R6,
   R9's `CitationLanguage`. The R12 gate machinery is generic from here: method samples and y-title
   selectors live in one file per text class (`Samples/LabNNTextSamples.cs`, `YTitles/LabNNYTitles.cs`),
   so later tasks add files, never edit a shared one.
2. **Pilot** (wave 2). `LabText`, `Lab01Text`, `FormulaText` in es and uk (R7, R8), their
   factory-table lines, the glossary (R10), the data-driven language tests and the LAB01 integration
   tests (R12), the recipe in lab-framework.md (R11) and the Tier 0 line in `CLAUDE.md` (R13).
3. **LAB02..LAB07 members** (wave 2): each class's members converted per R1/R2, call sites, sample and
   selector files, mechanical test updates.
4. **LAB08..LAB12 and Methodology members** (wave 2): as 3.

## Tasks

Wave 1: 1 - Wave 2: 2, 3 - Wave 3: 4 (LAB08 and LAB10 read `Lab06Text`)

- [x] 1. Shared conversion: all classes non-static, the full bundle, `LabText`/`Lab01Text`/`FormulaText`/`Formulas` converted with every call site and R2 fix they force, R4 plumbing, titles to `CatalogueText`, R6, R9 carrier, generic gates with per-class sample and selector files. Tests: `QuantTextTests.Translation_EverySubclass_OverridesEveryVirtualMember`, `Translation_EveryVirtualMethod_RendersEveryArgument`, `Translation_EveryStringMember_KeepsEnglishPlaceholders`, `For_EveryLanguage_ExposesEveryLabTextClass`, `Formulas_SameBundle_BuiltOnce`, `TextClasses_NoInstanceMember_ReadsAnotherTextClass`; `CatalogueTextTests.LabTextClasses_NoLab_HasTitleOrHeaderQuestionMember`; `Lab01TextTests.RejectedKeyLabel_SharedKey_Throws`; `Lab01LinkNoticesTests.RejectedKeyLabel_SeedKey_ReadsLabTextSeed`; `FormulasTests.AllFormulas_EveryLanguage_ParseAsXml`, every existing `FormulasTests` test made structural, `NotationWords_EveryLanguage_StayLiteral`, `Formula_WordWithAmpersand_IsEscaped`; `ChartTitleWidthsTests.ChartTitleWidths_EveryLanguageYTitle_HasWidth`; `PageTextTests.PageText_EveryLabPageAndMethodology_NamesFormulaText`; `QuantBffHostTests.Get_LawOfLargeNumbers_CitationMarkedLatin`; the existing lab, MethodologyAbout, Paper and Readouts tests changed mechanically. Depends on: none
- [x] 2. LAB01 pilot: `LabTextEs`/`Uk`, `Lab01TextEs`/`Uk`, `FormulaTextEs`/`Uk` and their factory lines; `docs/Quant/spec/09-translation-glossary.md` (README, `Lumini.slnx`); the recipe and gates in lab-framework.md *Text in every language* subheadings; the `CLAUDE.md` Tier 0 line. Tests: `QuantTextTests.Translations_Spanish_IncludeLabLab01AndFormulaText`, `Translations_Ukrainian_IncludeLabLab01AndFormulaText`; `FormulasTests.UniformDensity_Spanish_UsesFormulaTextWords`; `Lab01SessionTests.Open_SpanishBundle_RejectedNoticeIsSpanish`; `PageTextTests.PageLanguages_Distributions_IsEnglishSpanishUkrainian`; `QuantBffHostTests.Get_EsOfferedPage_ContainsNoEnglishLeak`, `Get_UkCatalogue_LabLinksFollowPageLanguages`, `Get_EsHome_HeroLinkFollowsPageLanguages`, `Get_UkPage_IslandParametersCarryLanguage`, `Get_Page_OneLanguageOffered_RendersNoSwitcher`, `Get_EsPageNotOffered_Redirects302ToEnglishWithQuery`, `Get_EsDistributions_RendersSpanishLabAndFormula`, `Get_EsDistributions_NotRedirected`, `Get_UkDistributions_CitationMarkedEnglish`. Depends on: 1
- [x] 3. `Lab02Text`..`Lab07Text` members converted per R1/R2 with their call sites, sample and y-title selector files, tests updated mechanically. Tests: `Lab03SessionTests.FromLink_SpanishBundle_TextIsThatBundle`. Mechanical: yes. Depends on: 1
- [x] 4. `Lab08Text`..`Lab12Text` and `MethodologyText` members converted per R1/R2 (Lab08's preview tag and Lab10's forwards to Lab08 copied) with their call sites, sample and y-title selector files, tests updated mechanically. Mechanical: yes. Depends on: 1, 3

## Open questions

- Convert every class here, or each lab in its recipe PR? Every class here; recipe PRs only add - decided by tech-lead (labs alias each other; refactor reviewed once).
- Conversion shape and readers? R1, R3, R4 - decided by tech-lead (Q-059 precedent; sessions already word messages); session factories corrected to `Open`/`FromLink` at review (spec-reviewer SR-3).
- Cross-class aliases, forwards and compositions? R2's self-contained rule - decided by tech-lead at review (a cross-class read hard-wires English past `PageLanguages`; whole sentences translate, fragments do not).
- How are formula words translated? `FormulaText` + instance `Formulas` per bundle, all labs' words here - default proposed by tech-lead (one glossary, bundle already built once).
- Which formula words translate? Prose yes, symbol-like labels no; the glossary classes each - decided by product-owner (DEC-444).
- What stays English on a lab page, and how is the citation marked? DEC-445 as revised at review: the whole citation in the published work's language - decided by product-owner (one bibliographic unit; WCAG 3.1.2); keycap names default proposed.
- Where does the glossary live? `docs/Quant/spec/09-translation-glossary.md`, extended by each recipe PR - decided by product-owner (copy rules are product, not architecture).
- Copy file for the pilot? None - decided by product-owner (the pilot tests the recipe unchanged).
- DEC-440 revision and post-merge fixes? Row edited in place (Owner), fixes as R11 - wording by product-owner.
- Found in task 1: `PreviewTagWide` a template (the stage binds one); `Formulas` an explicit constructor (CS0236) - decided by tech-lead. A `{n}` placeholder gate - default proposed by tech-lead. The cross-class gate reads IL (sentinels see nothing).
- Gates and Tier 0 wording? R12, R13 - decided by tech-lead; method samples, formula-test split, leak scope and data-driven language tests added at review (tech-lead B2, B4, B5, M1).

## Review

Round 1 (range `611a599d..b43c76e4`), review=none (owner's default): only `security-reviewer`, selected by the Quant.Bff pages - PASS, no findings (the one HTML sink, `Formulas` `MarkupString`, takes only escaped compile-time words). No round 2.

English output: every English route's HTML on `main` and the branch, rendered by the test host, differs only in R9's `lang` spans on LAB02's, LAB03's and LAB08's citations (nonces, asset fingerprints and prerender ids normalised); recorded in the PR.
