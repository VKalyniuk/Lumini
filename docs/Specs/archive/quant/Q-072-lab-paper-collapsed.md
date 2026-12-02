# Q-072 - The paper collapsed at every width

- **Status:** Implemented
- **Tier:** 1
- **Services:** Quant.Web, Quant.Bff (host tests)
- **Architecture docs:** docs/Architecture/quant/lab-framework.md (*The paper area*, *The island and its prerender*), docs/Architecture/quant/labs/*.md

Tier 1: one zone, no SDK, auth, persistence or deployment change; it changes English text, so it is not the translation recipe's Tier 0 (decided by tech-lead).

Origin: the owner chose this change from the UI review `docs/Quant/ideas/UI review report.pdf` (2026-11-26): "About the paper" takes the top of every lab page from 1200 px and pushes the stage below the fold. Its sibling, the readouts move, is Q-073.

## Problem

`Labs/LabPaper.razor` renders two views of the paper (DEC-230): below 1200 px a closed `<details>`
(`data-paper-view="compact"`), from 1200 px the wide view (`data-paper-view="wide"`): an
`<h2 data-paper-year>` "{year} · About the paper" and the essay (220-330 words, DEC-419) in up to
three columns (`.quant-lab-paper-prose`, `Styles/app.css`, `@media (width >= 1200px)`), then the
citation line. On every lab (LAB01-LAB15) the wide view stands between the title row and the stage,
so at 1200-1440 px the stage starts below the fold. The citation line repeats the heading:
"About the paper" then "Paper: {citation}" (`LabText.PaperLead`, `LabText.BookLead` and their
`LabTextEs`/`LabTextUk` overrides).

## Outcome

On every lab, in every language, at every width, the paper is one closed `<details>` whose summary
is "{year} · About the paper" ("About the book" on LAB02 and LAB14); the stage follows it directly. Opened,
it shows the essay in one column at most 75ch wide, LAB10's equations, and the citation without a
lead. Nothing else on the page moves.

## Out of scope

- A teaser sentence outside the disclosure, and a "Want to learn more?" summary: rejected by
  product-owner (Open questions 2, 3).
- Moving the paper to the end of the page: rejected (Open questions 4).
- The readouts placement and the explanation's columns: Q-073.
- Renaming `data-paper-link` (a misnomer, no link): not worth touching the host-test regexes.

## Contracts

No SDK contract. Quant.Web only:

1. `LabPaper` renders a single view: its root `<div data-lab-paper ... [grid-area:paper]>` holds
   exactly one `<details>` (closed, no `open`), its `<summary>` as the compact view's today
   (`min-h-11`, the summary text `Title`), and inside, in order: the essay (`Notes`), the equations
   block when `Equations` is not null (`EquationsBlock`), the citation line (`CitationLine`). The
   wide view - the `<h2 data-paper-year>`, `.quant-lab-paper-prose` and its `data-paper-view`
   wrapper - is removed; the `<details>` carries no `data-paper-view` attribute and no
   `quant-lab-paper-compact` class. Tests find it as the single `<details>` in the `data-lab-paper` root.
2. Every essay paragraph keeps `max-w-[75ch]` (one column at every width). The equations lead keeps
   the 75ch measure of `.quant-lab-paper-equations > p`; the rule
   `.quant-lab-paper-wide .quant-lab-paper-equations > p` goes, and the comment above
   `.quant-lab-paper-equations` loses "except in the wide view".
3. The citation line stays `<p data-paper-link class="max-w-[75ch] text-label text-text-muted">`
   and holds the citation (with its `lang` span, spec Q-060 R9) and the language note
   " ({language})" when set - no lead. `IsBook` changes only the summary noun.
4. `LabText.PaperLead` and `LabText.BookLead` and their overrides in `Text/Es/LabTextEs.cs` and
   `Text/Uk/LabTextUk.cs` are removed, with their row in `docs/Quant/spec/09-translation-glossary.md`
   ("Paper: / Book:"); the "About the paper / book" row stays.
5. `Styles/app.css` loses `.quant-lab-paper-compact` (>= 1200 px), `.quant-lab-paper-prose` and
   `.quant-lab-paper-prose > p` (>= 1200 px) and the whole `@media (width < 1200px)` block holding
   `.quant-lab-paper-wide`. The grid's `paper` area and its row are unchanged.
6. `LabPaperEntry` and every `LabNNText.Paper` are unchanged.

## Domain

None. No migration.

## Acceptance

```
Kmg.Lumini.Quant.Web.UnitTests (Styles/PaperViewsTests.cs)
- AppCss_PaperView_HasNoBreakpointRule                      (rules 2, 5; replaces AppCss_HidesCompactFromAndWideBelow1200:
                                                             comments stripped, no selector starting .quant-lab-paper-compact,
                                                             .quant-lab-paper-wide or .quant-lab-paper-prose anywhere in app.css,
                                                             .quant-lab-paper-equations > p keeps max-width: 75ch; not through MediaBlock)
- AppCss_PaperProseFrom1200_FlowsInAtMostThreeColumnsOf45ch  deleted (rule 5)
- AppCss_DesktopGrid_HasTabsRowAfterPaper                   unchanged

Kmg.Lumini.Quant.Bff.IntegrationTests (QuantBffHostTests.Paper.cs)
- Get_EveryLab_PaperIsOneClosedDetails        (rule 1: one <details> without open; no data-paper-year, no data-paper-view, no quant-lab-paper-compact)
- Get_EveryLab_PaperDetailsHoldEssayThenCitation (rule 1: essay, then equations on LAB10, then citation, inside the details)
- Get_EveryLab_PaperCitationHasNoLead         (rules 3, 4: every language QuantText.Offered gives the page, through
                                               CreateAllLanguagesClient; no "Paper:"/"Book:" lead or its es/uk override)
- Get_EveryLab_PaperHeaderHasNoLink           adapted: one citation line
- Get_EveryLab_PaperHeaderFollowsShare        adapted: the year read from the <summary>
- Get_EveryLab_PaperEquationsOnlyOnLab10      adapted: count 1 on LAB10
- Get_LawOfLargeNumbers_CitationMarkedLatin   adapted: one marked citation, no "Book:" lead
- Get_UkDistributions_CitationMarkedEnglish   adapted: one marked citation, no "Стаття:" lead
- ShouldRenderPaperSection (helper)           adapted: the year from the <summary> ("About the book" when IsBook),
                                               one citation line without a lead; covers Lab01, Lab02, Lab03-Lab07, Lab14

Kmg.Lumini.Quant.Bff.IntegrationTests (per lab)
- Lab08PaperCompact (helper)                  renamed PaperDetails, anchored on the single <details>; used by Lab02, Lab08, Lab10
- Lab08PaperWide (helper)                     deleted
- Get_Lab08_PaperWideViewHasHeadingParagraphsAndCitationWithoutDisclosure  deleted (the wide view only)
- Get_Lab08_PaperCompactViewIsClosedDetailsWithYearSummary  renamed Get_Lab08_PaperIsClosedDetailsWithYearSummary;
                                               drops the quant-lab-paper-compact assertion
- Get_Lab08_PaperParagraphsAppearOncePerView  renamed Get_Lab08_PaperParagraphsAppearOnce; each paragraph once
- Get_Lab08_PaperRootCarriesGridAreaPaper     unchanged; its 75ch check on the paragraphs now cites rule 2
- Get_Lab10_RendersTitlePaperExplanationAndFormulasOnTheServer  adapted: runs over the one <details>; the wide-view
                                               half (wideStart, the quant-lab-paper-prose check) deleted
- Get_Lab02_PaperSectionNamesTheBook          adapted: one view, the year from the <summary>
- The year reads from <h2 data-paper-year> in Lab02, Lab08, Lab09, Lab10, Lab11, Lab12, Lab13 and Lab15
  read the <summary> text instead
```

The `Get_EveryLab_*` theories run over `LabRoutes` (LAB01-LAB12), shared with the focus-order tests and
unchanged; LAB13-LAB15 are covered by their own host tests through `ShouldRenderPaperSection` and the
summary year reads above. The translation gates (`Translation_EverySubclass_OverridesEveryVirtualMember`
and the others found by reflection) pass unchanged.

## Architecture docs at merge

- `quant/lab-framework.md`, *The paper area*: one closed `<details>` at every width, the essay in one
  75ch column, LAB10's equations inside, the citation without a lead; DEC-230's two views and
  DEC-417's columns are superseded by DEC-596; the range "LAB01-LAB14" becomes "LAB01-LAB15" there
  and in *The island and its prerender*.
- `quant/labs/lab01-distributions.md`, *The paper area*, and any lab file quoting "Paper:" or the
  wide view: the same, by reference.
- `LabPaper.razor`'s header comment rewritten to the single view (with the task, not at merge).

## Plan

Two independent commits in one wave. The stylesheet half (rules 2 and 5, the CSS comment) and its
unit tests touch only `Styles/app.css` and `PaperViewsTests.cs`; stale CSS for a class the markup
still carries, or markup whose class has no rule, renders and tests the same either way, so neither
needs the other. The markup half (rules 1, 3, 4) cannot be split further: removing the wide view
and the leads breaks the host tests that read them, so `LabPaper.razor`, the `LabText` leads, the
glossary row and every host test that changes ship in one commit (Open question 7). No migration, no
SDK contract, no deployment order. Re-checked 2026-11-27 after the rebase onto Q-073: Q-073
changed only the grid and readouts hunks of `app.css` and `PaperViewsTests.cs`; every rule and
test this plan removes is still there, and task 2 touches 14 files.

## Tasks

Wave 1: 1, 2

- [x] 1. `app.css` loses the paper's wide view, its columns and the compact rule; the equations
  comment rewritten (rules 2, 5). Tests: `AppCss_PaperView_HasNoBreakpointRule` (replaces
  `AppCss_HidesCompactFromAndWideBelow1200`), `AppCss_PaperProseFrom1200_FlowsInAtMostThreeColumnsOf45ch`
  deleted, `AppCss_DesktopGrid_HasTabsRowAfterPaper` unchanged. Files: `Styles/app.css`,
  `test/Quant/Kmg.Lumini.Quant.Web.UnitTests/Styles/PaperViewsTests.cs`. Mechanical: yes - Depends on: none
- [x] 2. `LabPaper` renders one closed `<details>` with the citation without a lead; `PaperLead` and
  `BookLead` removed from `LabText`, `LabTextEs`, `LabTextUk` and the glossary; `LabPaper.razor`'s
  header comment rewritten (rules 1, 3, 4, 6). Tests: every `QuantBffHostTests.Paper.cs` entry under
  Acceptance (`Get_EveryLab_PaperIsOneClosedDetails`, `Get_EveryLab_PaperDetailsHoldEssayThenCitation`,
  `Get_EveryLab_PaperCitationHasNoLead`, the five adapted tests and `ShouldRenderPaperSection`) and
  every per-lab entry (`Lab08PaperCompact` -> `PaperDetails`, `Lab08PaperWide` and
  `Get_Lab08_PaperWideViewHasHeadingParagraphsAndCitationWithoutDisclosure` deleted, the two Lab08
  renames, `Get_Lab08_PaperRootCarriesGridAreaPaper`, `Get_Lab10_RendersTitlePaperExplanationAndFormulasOnTheServer`,
  `Get_Lab02_PaperSectionNamesTheBook`, the summary year reads in Lab02, Lab08-Lab13, Lab15). About
  14 files, small hunks; under the task size. - Depends on: none

## Review

Not reviewed: review=none (owner's default). security-reviewer not selected: the range touches only `.razor`, `.css` and lab text in Quant.Web.

## Open questions

1. One spec or two with the readouts move? Two: Q-072 paper, Q-073 readouts; separate hunks of `app.css` and `PaperViewsTests.cs`, the later one rebases (decided by tech-lead).
2. A teaser sentence outside the disclosure? No; the essay is background, a teaser would bring back height and 45 strings of copy (default proposed by product-owner).
3. Summary wording? Keep "{year} · About the paper" / "About the book"; "Want to learn more?" does not describe its content, WCAG 2.4.6 (decided by product-owner).
4. Position? Unchanged, between the title row and the stage; closed it is one 44 px line (default proposed by product-owner).
5. The "Paper:" lead? Dropped, with "Book:"; the language note stays (default proposed by product-owner).
6. Citation element: `<cite>` or `<p>`? `<p data-paper-link>` kept; `<cite>` marks a title, not a full reference (decided by tech-lead).
7. Removing `PaperLead`/`BookLead` vs the translation gates? No gate names members; one commit with the host tests (decided by tech-lead).
8. Tablet and phone? Unchanged except the citation lead (decided by product-owner).
9. Test inventory, the compact class, LAB13-LAB15 coverage and the CSS test's shape? As Contracts 1-2 and Acceptance now say (decided by tech-lead, design review).
10. Which languages does `Get_EveryLab_PaperCitationHasNoLead` check? Every language `QuantText.Offered(page, QuantBffAllLanguagesHostFactory.AllLanguages)` gives the page, never a hard-coded es/uk list (decided by tech-lead).
