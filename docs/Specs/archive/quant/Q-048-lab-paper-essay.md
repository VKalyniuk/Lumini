# Q-048 - Lab paper essay

- **Status:** Implemented
- **Tier:** 1
- **Services:** Quant (Quant.Web: `Labs/LabPaper.razor`, `Labs/LabPaperEntry.cs`,
  `Text/Lab08Text.cs`..`Lab12Text.cs`, `Styles/app.css`), docs/Quant/spec
- **Architecture docs:** docs/Architecture/quant/lab-framework.md, docs/Architecture/quant/labs/lab08..lab12 files

Tier 1: one frontend zone, Quant.Web, with tests in Quant.Web.UnitTests and Quant.Bff.IntegrationTests;
no SDK contract, persistence, auth, CSP or deployment change (tech-lead, T5). Page copy is in
[Q-048-lab-paper-essay.copy.md](Q-048-lab-paper-essay.copy.md).

## Problem

The owner likes the paper section of the finance labs and asks for more of it. Today `LabPaper`
(`Labs/LabPaper.razor`, DEC-216, DEC-230) renders, on LAB08-LAB12 only:

1. **One paragraph.** `LabPaperEntry(int Year, string Note, string Citation, string Url)` holds one
   `Note`, a const `PaperNote` of 70-90 words in each `LabNNText` (`Lab08Text.cs:35-41`).
2. **Half the width.** From 1200 px its grid row is `"paper paper ."` (`app.css:930`): two of three
   tracks, the third empty; each paragraph is capped at `max-w-[75ch]`.
3. **An outbound link.** The citation line is `<a href="@Entry.Url">` to the paper's DOI or publisher
   record (`LabPaper.razor:48`, DEC-238); the owner wants no link to an external resource there.

## Outcome

On each of LAB08-LAB12 the paper section is a two-to-three paragraph essay that, from 1200 px, spans
the full frame in up to three columns of readable measure, under the heading "{year} · About the
paper", with the paper's citation as plain text and no link. Below 1200 px it stays DEC-230's closed
`<details>`.

## Out of scope

- A paper section on LAB01-LAB07 (DEC-416): a later spec if the owner wants one.
- About's references and video link, Methodology's references: unchanged (DEC-418).
- The section's place in the island and the reading order (DEC-216, DEC-415): unchanged.
- The tab row `"tabs tabs ."`: unchanged; LAB10's tabs label the stage's panel (tech-lead, T2).

## Contracts

No `*.Sdk` surface. Rules, each named by its ID in tests and commits.

### Model (M)

- **M1.** `LabPaperEntry` becomes `(int Year, IReadOnlyList<string> Paragraphs, string Citation)`;
  `Note` and `Url` are removed.
- **M2.** In each of `Lab08Text`..`Lab12Text`, `PaperNote` and `PaperUrl` are removed and
  `public static IReadOnlyList<string> PaperParagraphs { get; }` is added as `Lab01Text.Caveats`
  does, declared **above** `Paper` (static initializers run in textual order). `Paper` is
  `new(year, PaperParagraphs, AboutText.References[i])`; year, citation and `Lab08Text.PaperLanguage`
  are unchanged.

### Markup (P), `LabPaper.razor`

- **P1.** Each paragraph is its own `<p data-paper-note class="max-w-[75ch] text-body text-text">`,
  in order, in both views.
- **P2.** The citation line keeps `data-paper-link` and reads `Paper: {citation}`, plus
  ` ({language})` when set, as plain text: the paper root holds no `<a>` and no `href`, and no URL
  or DOI string.
- **P3.** Compact view (below 1200 px): as today (DEC-230) - the closed `<details>`, summary
  "{year} · About the paper" - holding every paragraph, then the citation line.
- **P4.** Wide view (from 1200 px): first an `<h2 data-paper-year>` reading "{year} · About the paper"
  (`LabText.AboutThePaper`), styled as the lab's other section headings
  (`text-heading font-strong tracking-heading text-text`, as "What you see"); then
  `<div class="quant-lab-paper-prose space-y-2 text-body">` holding the paragraphs; then the citation line,
  outside that div.

### Stylesheet (S), `app.css`

- **S1.** The `>= 1200px` grid's paper row is `"paper paper paper"`; the other eight rows and
  `grid-template-rows` are unchanged.
- **S2.** In the `>= 1200px` block, `.quant-lab-paper-prose { columns: 45ch 3; column-gap:
  var(--quant-space-8); }` and `.quant-lab-paper-prose > p { orphans: 2; widows: 2; }`; no
  `break-inside` on the paragraphs, so the essay flows and the columns balance. No rule for the class
  below 1200 px. With a 45ch minimum and at most three columns, a column is 45-73 ch, under 75 (DEC-417, DS-17);
  how many columns fit (two or three) follows from the font and is not a rule.

### Essay (E)

- **E1.** Each lab's `PaperParagraphs` is that lab's essay in the copy file, verbatim, one string
  per block quote.
- **E2.** Each essay has 2-3 paragraphs of 70-130 words and 220-330 words in all (DEC-419).
- **E3.** No paragraph holds `http`, `www.` or `doi`.

## Domain

None.

## Acceptance

```
Kmg.Lumini.Quant.Web.UnitTests
- Text/Lab08TextTests .. Lab12TextTests: Paper_IsYearParagraphsAndCitation (M1, M2, E1;
  replaces Paper_IsYearNoteCitationAndUrl / _AndDoi)
- Text/Lab08TextTests .. Lab12TextTests: PaperParagraphs_LengthsAndCount_AreWithinTheEssayBudget (E2)
- Text/Lab08TextTests .. Lab12TextTests: PaperParagraphs_HoldNoAddress (E3)
- Text/Lab08TextTests .. Lab12TextTests: each copy scan that read Paper.Note or PaperNote reads
  PaperParagraphs (Lab10TextTests.cs:85 and :297, Lab11TextTests.cs:373)
- Styles/PaperViewsTests: AppCss_DesktopGrid_HasTabsRowAfterPaper (S1: "paper paper paper",
  "tabs tabs ." next)
- Styles/PaperViewsTests: AppCss_PaperProseFrom1200_FlowsInAtMostThreeColumnsOf45ch (S2)
- Styles/PaperViewsTests: AppCss_HidesCompactFromAndWideBelow1200 (unchanged, P3)

Kmg.Lumini.Quant.Bff.IntegrationTests
- QuantBffHostTests.Paper: Get_EveryFinanceLab_PaperHeaderHasNoLink (P2; [Theory] over LAB08-LAB12,
  as QuantBffHostTests.FocusOrder)
- QuantBffHostTests.Lab08: Get_Lab08_PaperCitationIsPlainTextWithoutScript (P2; replaces
  Get_Lab08_PaperLinkLeavesTheSiteWithoutScript)
- QuantBffHostTests.Lab08: Get_Lab08_PaperCompactViewIsClosedDetailsWithYearSummary (P1, P3)
- QuantBffHostTests.Lab08: Get_Lab08_PaperWideViewHasHeadingParagraphsAndCitationWithoutDisclosure
  (P4; replaces ..HasYearNoteAndLinkWithoutDisclosure)
- QuantBffHostTests.Lab08: Get_Lab08_PaperParagraphsAppearOncePerView (P1; replaces
  Get_Lab08_PaperNoteAppearsOncePerView)
- QuantBffHostTests.Lab08: Get_OtherLabPages_HaveNoPaperHeader (unchanged, DEC-416)
- QuantBffHostTests.Lab09/10/12: Get_Lab09_PaperCitationIsPlainTextWithoutLanguage,
  Get_Lab10_PaperCitationIsPlainTextWithoutScript, Get_Lab12_PaperCitationIsPlainTextWithoutScript
  (P2; replace the three PaperLinkIsTheDoi tests)
- QuantBffHostTests.Lab08..Lab12: Get_LabNN_RendersTitlePaperExplanationAndFormulasOnTheServer
  (P1, P2, P4: every paragraph of PaperParagraphs; `<h2 data-paper-year>` reads "{year} · About the
  paper"; Lab11's two-link assertion becomes no `<a>` in the paper root)
```

Manual browser checks, LAB08-LAB12, script on and off: at 1200 and 1440 px no column line exceeds
75 characters and the section's edges meet the frame's within 1 px (DS-16); at 1440x900 and 1200x800
the top of the stage, or of the tab strip on LAB10, is inside the first viewport - if not, that essay
is cut to two paragraphs (product-owner, Q5); at 320 px the `<details>` reflows (A11Y-07).

## Architecture docs at merge

- `docs/Architecture/quant/lab-framework.md`: the paper area (moved there from
  `labs/lab01-distributions.md:26-33`, which LAB01 does not use), its row `"paper paper paper"`, S2's
  columns, the heading and the plain citation; `:44` and `:360` follow.
- `docs/Architecture/quant/labs/lab08..lab12-*.md`: the DOI or link wording becomes "citation, plain
  text"; LAB08's test list (`:71-77`) names the renamed tests.
- `docs/Quant/spec/05-labs-quant-finance.md:13`: "Each lab page shows the year, a historical essay of
  two to three paragraphs about the paper, and the paper's citation (no link)" (DEC-418, DEC-419).

## Tasks

Wave 1: 1. One task: the record, the five Text classes, the component, the stylesheet and their tests
change together - `LabPaperEntry`'s new shape breaks all five at once, so no half builds alone. No
migration, SDK contract or deployment order.

- [x] 1. Paper essay: M1, M2, P1-P4, S1, S2 and E1-E3 in `Labs/LabPaperEntry.cs`, `Labs/LabPaper.razor`,
  `Text/Lab08Text.cs`..`Lab12Text.cs` (essays verbatim from the copy file) and `Styles/app.css`; every
  comment that names the paper's link or note updated (`app.css:918-921`, `LabPaper.razor`'s header and
  parameter docs, `LabPaperEntry.cs`, the header comments of `Lab08Lab.razor`..`Lab12Lab.razor` and of
  the five Bff lab pages, `Lab08Text.PaperLanguage`'s summary); ships every test in `Acceptance`.
  Depends on: none

## Review

Round 1 (`c66d717f..fa60a9f0`): `security-reviewer`, selected by the comment edits in the five
Quant.Bff lab pages - PASS, no findings. `code-reviewer`, `ui-reviewer` and `ux-reviewer` not
reviewed: review=none (owner's default). Integration review of task 1: the wide view's paragraphs
had no gap (preflight zeroes `<p>` margins); P4 now adds `space-y-2`, fixed in task 1. The manual
browser checks in *Acceptance* (75 ch per column line, the first viewport at 1440x900 and 1200x800,
320 px) were not run in this change.

## Open questions

- "All models" incl. LAB01-LAB07? No, LAB08-LAB12 (product-owner, DEC-416): the owner named the financial models.
- Full width vs 75 ch? Balanced columns, 45ch min, at most 3 (product-owner, DEC-417; CSS tech-lead).
- Citation once the link goes? Plain text; About, Methodology unchanged (owner's request, DEC-418).
- Essay length, order, voice? DEC-419 (product-owner): the owner asked for 2-3 readable paragraphs.
- Record shape? `Paragraphs` for `Note`, no `Url`, declared first (tech-lead, T1): one text, one field.
- "No link" test? One theory over the paper root (tech-lead, T3): shell links are same-site.
- Taller row above the panel? Fine, with the first-viewport check (product-owner, Q5).
- Column count at 1440 px? Not a rule; the measure is (main agent on review SR-Q1): it depends on the font's ch.
- Gap between the wide view's paragraphs? `space-y-2`, as the compact view (main agent on task 1): preflight zeroes `<p>` margins, and a margin at an unforced column break truncates to zero.
- LAB12's "as N and a change" misread as an article? Reworded to "the damping a" (main agent on review SR-Q2).
