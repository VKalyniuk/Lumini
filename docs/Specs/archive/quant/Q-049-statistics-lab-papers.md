# Q-049 - Statistics lab papers

- **Status:** Implemented
- **Tier:** 1
- **Services:** Quant (Quant.Web: `Text/Lab01Text.cs`..`Lab07Text.cs`, `Text/LabText.cs`,
  `Labs/LabPaper.razor`, `Labs/*/Lab01Lab.razor`..`Lab07Lab.razor`, `Styles/app.css` comment;
  Quant.Bff: the seven statistics lab pages' header comments), docs/Quant/spec
- **Architecture docs:** docs/Architecture/quant/lab-framework.md, docs/Architecture/quant/labs/lab01..lab07 files

Tier 1: one frontend zone and its tests; no SDK contract, persistence, auth, CSP or deployment change
(tech-lead, T5). Page copy is in [Q-049-statistics-lab-papers.copy.md](Q-049-statistics-lab-papers.copy.md).

**Order:** builds on [Q-048](Q-048-lab-paper-essay.md) (`LabPaper`, `LabPaperEntry` with `Paragraphs`,
no link). Implemented after Q-048 and Q-045 merge, rebased on `main` before task 1; Q-045 also edits
`Lab05Text.cs` and the LAB03-LAB07 host tests, in other hunks (tech-lead, T4). The essays hold no
grouped number, so no DEC-183 scan needs them.

## Problem

After Q-048 the paper section is on LAB08-LAB12 only (DEC-416). LAB01-LAB07 render no `LabPaper`:
their islands go from `LabHeader` straight to `LabNotices` (`Lab01Lab.razor:51/61`, likewise
`Lab02Lab.razor`..`Lab07Lab.razor`), and `Get_OtherLabPages_HaveNoPaperHeader`
(`QuantBffHostTests.Lab08.cs:964`) asserts they have none. The owner wants the section on every lab
(DEC-420).

## Outcome

Every lab LAB01-LAB12 shows the paper section of Q-048 (DEC-417, DEC-418), each statistics lab with
its essay and citation from the copy file; LAB02's section names a book.

## Out of scope

- About's references and video, Methodology: unchanged (DEC-420, DEC-418).
- `app.css` layout and `LabPaperEntry`'s shape: as Q-048 leaves them.

## Contracts

No `*.Sdk` surface. Rules, each named by its ID in tests and commits.

### Model (W)

- **W1.** Each of `Lab01Text`..`Lab07Text` gets, just before `WhatYouSee` and in this order,
  `public const string PaperCitation` (the copy file's citation, verbatim), `PaperParagraphs` (as
  Q-048 M2) and `public static LabPaperEntry Paper { get; } = new(year, PaperParagraphs, PaperCitation)`.
  Years: 1895, 1713, 1733, 1937, 1933, 1905, 1949 (DEC-421).
- **W2.** `Lab02Text.PaperLanguage` and `Lab03Text.PaperLanguage` are `"in Latin"`, as
  `Lab08Text.PaperLanguage`; `Lab02Text.PaperIsBook` is `const bool true`.

### Markup (B)

- **B1.** Each of `Lab01Lab.razor`..`Lab07Lab.razor` renders `<LabPaper Entry="LabNNText.Paper" />`
  between `LabHeader` and `LabNotices`, with `Language` on LAB02 and LAB03 and `IsBook` on LAB02.
- **B2.** `LabPaper` gets `[Parameter] public bool IsBook`, default false. When true, both the compact
  `<summary>` and the wide `<h2 data-paper-year>` read "{year} · About the book" (`LabText.AboutTheBook`)
  and the citation line starts `LabText.BookLead` ("Book:"); otherwise Q-048's paper wording. Element
  names, `data-*` attributes and the grid area are unchanged (DEC-422; tech-lead, T6).
### Essay (E)

- **E1.** Each statistics lab's `PaperParagraphs` is its essay in the copy file, verbatim.
- **E2.** Q-048's E2 and E3 hold for LAB01-LAB07.
- **E3.** No paragraph holds `=`, `√`, `σ`, `μ`, `λ`, `π` or a superscript digit (DEC-423), except that
  LAB07's paragraphs name the constant `π` as a word on its own, the lab's on-screen term, never next to
  `/`, `±` or `·` (product-owner).

## Domain

None.

## Acceptance

```
Kmg.Lumini.Quant.Web.UnitTests
- Text/Lab01TextTests (new file) .. Lab07TextTests: Paper_IsYearParagraphsAndCitation (W1, E1)
- Text/Lab01TextTests .. Lab07TextTests: PaperParagraphs_LengthsAndCount_AreWithinTheEssayBudget (E2)
- Text/Lab01TextTests .. Lab07TextTests: PaperParagraphs_HoldNoAddress (E2)
- Text/Lab01TextTests .. Lab07TextTests: PaperParagraphs_HoldNoFormulaSymbols (E3)
- Text/Lab02TextTests: Paper_IsBookInLatin (W2); Text/Lab03TextTests: Paper_IsInLatin (W2)

Kmg.Lumini.Quant.Bff.IntegrationTests
- QuantBffHostTests.Paper: Get_EveryLab_PaperHeaderHasNoLink (renamed from Q-048's
  Get_EveryFinanceLab_PaperHeaderHasNoLink, now over LabRoutes; B1, DEC-418 / Q-048 P2)
- QuantBffHostTests.Paper: Get_EveryLab_PaperHeaderFollowsShare (B1; over LabRoutes, default state:
  one grid item between Share and the paper root, the stage after it, one [grid-area:paper], an
  <h2 data-paper-year> starting with the year)
- QuantBffHostTests.Lab02: Get_Lab02_PaperSectionNamesTheBook (B2: summary and heading "1713 · About
  the book", citation line "Book: {citation} (in Latin)", no "About the paper" and no "Paper:")
- QuantBffHostTests and .Lab02...Lab07: Get_<Page>_RendersTitlePaperExplanationAndFormulasOnTheServer
  (renamed from ..RendersTitleExplanation..; B1, E1: every paragraph, the citation line, the heading)
- QuantBffHostTests.Lab08: Get_OtherLabPages_HaveNoPaperHeader deleted (DEC-420);
  Get_Lab08_PaperHeaderFollowsShareInTheIsland and Get_Lab08_PaperRootCarriesGridAreaPaper stay: they
  run with an invalid link so the notices render, and check the h1, no-script and 75ch measure
```

Manual browser checks, LAB01-LAB07, script on and off, as Q-048's: at 1200 and 1440 px no column line
over 75 characters; at 1440x900 and 1200x800 the stage's top inside the first viewport, else that
essay is cut to two paragraphs; at 320 px the `<details>` reflows.

## Architecture docs at merge

- `docs/Architecture/quant/lab-framework.md`: the paper area is on every lab (`:44`, `:360-361`), and
  `LabPaper.IsBook` with LAB02 its only user.
- `docs/Architecture/quant/labs/lab01..lab07-*.md`: one line each naming the paper root, the year and
  `PaperCitation`; `lab08-*.md`'s test list drops `Get_OtherLabPages_HaveNoPaperHeader`.
- `docs/Quant/spec/04-labs-probability-statistics.md`, after the "Release 1.0" line: "Each lab page
  shows the year, a historical essay of two to three paragraphs about the work behind the lab, and the
  work's citation (no link) (DEC-420, DEC-418, DEC-419)", then a Lab | Work | Year table of DEC-421.

## Plan

Before task 1: Q-048 and Q-045 are merged and this branch is rebased on `main` (Order). One task: the
seven Text classes, `LabPaper.IsBook`, the seven islands and the host tests change together - the
islands need `LabNNText.Paper`, and the widened host theories need all seven islands at once, so no
half passes its tests alone. No migration, SDK contract or deployment order.

## Tasks

Wave 1: 1.

- [x] 1. Statistics lab papers: W1, W2, E1-E3 in `Text/Lab01Text.cs`..`Lab07Text.cs` (essays and
  citations verbatim from the copy file), B2 in `Labs/LabPaper.razor` with `LabText.AboutTheBook` and
  `LabText.BookLead`, B1 in `Lab01Lab.razor`..`Lab07Lab.razor`; the comment edits: `app.css:918-921`
  and `LabPaper.razor`'s header drop "finance", the `Lab01Lab.razor`..`Lab07Lab.razor` island headers
  and the seven statistics Bff page headers name the paper header as the island's second root (as
  `SharpeAndTheCapm.razor:9-10`) (spec-review SR-3); ships every test in `Acceptance`.
  Depends on: none

## Review

Round 1 (`e1daf0da..037469bf`): `security-reviewer`, selected by the comment edits in the seven
Quant.Bff statistics lab pages - PASS, no findings. `code-reviewer`, `ui-reviewer` and
`ux-reviewer` not reviewed: review=none (owner's default). Integration review of task 1: the essays
and citations match the copy file verbatim; `LabPaperEntry`'s doc comment no longer says "a finance
lab" (a wording fix in the task commit). The manual browser checks in *Acceptance* were not run in
this change ([status.md](../../../Architecture/quant/status.md) marker, shared with Q-048).

## Open questions

- Which work per lab? The one answering the lab's question (product-owner, DEC-421).
- LAB01 with no founding paper? Pearson 1895, the histogram and skew curves (product-owner, DEC-421).
- "Paper" for a book? "About the book" on LAB02 only (product-owner, DEC-422): a book called a paper is an error.
- Noun mechanism? `LabPaper.IsBook`, as `Language` (tech-lead, T6): the entry's shape stays Q-048's.
- About lists the works? No (product-owner, DEC-420): its list belongs to the finance video.
- Citation home? `LabNNText.PaperCitation` (tech-lead, T1): nobody else shows it.
- Essay rules for these labs? DEC-419 plus DEC-423 (product-owner): the audience knows high-school algebra.
- `π` in LAB07's essay? Yes, as a word on its own (product-owner, E3): DEC-423's on-screen term.
- Tests? Two `LabRoutes` theories, three per-lab text tests (tech-lead, T2): one rule, one theory.
- Order against Q-045? After it, rebased (tech-lead, T4): a copy spec rebases onto a code spec.
