# Q-061 - Quant: spoken numbers in the page's language

- **Status:** Implemented
- **Tier:** 1 - one zone (Quant.Web, its tests), no SDK, persistence, auth or deployment change; the same kind of crossing the owner placed at Tier 1 for Q-060
- **Services:** Quant.Web
- **Architecture docs:** docs/Architecture/quant/lab-framework.md (*Conversion rules*, *Gates*), quant/status.md (*Languages*)
- **Depends on:** spec Q-060 (the text classes and gates this extends), merged

## Problem

`NumberFormat.RealSpoken` (`src/Quant/Kmg.Lumini.Quant.Web/Formatting/NumberFormat.cs`) reads
E notation for assistive technology with English words, "2.972 times 10 to the power minus 6"
(DEC-57), and `EstimateSpoken` calls it. Both are static and language-blind. They are called from
the readouts (`Lab01..Lab04Readouts.razor`), every `Lab05..Lab12ReadoutRoll.FormatSpoken`, the
readouts and stage frames that call those (`Lab05..Lab12Readouts.razor`, `Lab11StageFrame`,
`Lab12StageFrame`), and the text-alternative methods of `Lab01Text`..`Lab10Text` and their `Text/Es`
and `Text/Uk` subclasses. So every es/uk page speaks an E-notation readout in
English, against DEC-437, and LAB12's translation cannot pass its gates.

## Outcome

A value in E notation is spoken in the page's language on every lab; English output is
byte-identical; a later recipe PR (LAB12's first) only adds overrides, gated with no test edit.

1. **R1 Templates.** `Lab01Text`..`Lab12Text` each gain two `public virtual` templates, the per-lab
   copies the *Conversion rules* allow (no `LabText` member, since every caller is lab-specific):
   `PowerOfTenSpoken` = `"{0} times 10 to the power {1}"` and `NegativePowerOfTenSpoken` =
   `"{0} times 10 to the power minus {1}"`. `{0}` is the mantissa as `NumberFormat` writes it today
   (U+2212 when negative, decimal point, trailing zeros kept); `{1}` the absolute exponent in ASCII
   digits. A positive exponent has no "plus" word.
2. **R2 SpokenPowers.** `Formatting/SpokenPowers` is
   `public readonly record struct SpokenPowers(string Positive, string Negative)`, holding no
   words. Each lab text class gains the non-virtual `public SpokenPowers Powers =>
   new(PowerOfTenSpoken, NegativePowerOfTenSpoken);`.
3. **R3 NumberFormat.** `RealSpoken(double value, SpokenPowers powers, int significantDigits =
   DefaultSignificantDigits)` fills `powers.Negative` for a negative exponent, else
   `powers.Positive`, with `string.Format(CultureInfo.InvariantCulture, ...)`; fixed notation,
   zero, NaN and an infinity ignore `powers` and equal `Real`. `EstimateSpoken(Estimate,
   SpokenPowers, int = ...)` passes them through ("—" when undefined). The language-blind overloads
   are deleted, so no word is left in `NumberFormat`; its class summary says the caller's words
   are used.
4. **R4 Call sites.** A text class passes its own `Powers`. `LabNNReadoutRoll.FormatSpoken` takes
   the `LabNNText` it reads (`Lab05`'s already does); `LabNNReadouts.razor` pass `Text.LabNN`;
   `Lab11StageFrame` and `Lab12StageFrame` pass the `lab11`/`lab12` their `Summary`/`Spoken` take; `Lab01..Lab04Readouts.razor` `Text.LabNN.Powers`. Every call passes the
   templates of the lab whose readout or sentence it speaks. No virtual method's signature changes.
5. **R5 Translations.** Every existing es/uk subclass of `Lab01Text`..`Lab11Text` (22 classes)
   overrides both templates (product-owner, DEC-446):
   - es `"{0} por 10 elevado a {1}"` / `"{0} por 10 elevado a menos {1}"`;
   - uk `"{0} помножене на 10 у степені {1}"` / `"{0} помножене на 10 у степені мінус {1}"`.

   The glossary gains one row under *UI terms*: "times 10 to the power (spoken E notation) | por 10
   elevado a | помножене на 10 у степені | not 'power' (potencia/потужність)".
6. **R6 Gate.** A generic test reads `QuantText.Translations`, not the bundles (an es/uk bundle
   holds English `Lab12Text` until LAB12's recipe PR): for each language, every listed subclass
   whose base declares `PowerOfTenSpoken` returns the same pair as every other such subclass, and
   both differ from English and contain neither "times" nor "power"; `Lab01Text`..`Lab12Text` all
   return R1's pair. A recipe PR
   that adds `Lab12TextEs` without them fails `Translation_EverySubclass_OverridesEveryVirtualMember`;
   with other words, this gate. `Translation_EveryStringMember_KeepsEnglishPlaceholders` already
   keeps `{0}`/`{1}`.

## Out of scope

- LAB12 in es/uk: its recipe PR after this merges (status.md, *Languages*).
- Reading digits by a language's conventions (decimal comma, ordinal exponent): DEC-439 fixes the
  "en" number profile in every language.
- `Get_EsOfferedPage_ContainsNoEnglishLeak` is not extended: it matches whole English member
  values, which a filled template never equals, and defaults rarely show E notation (tech-lead).
- Other spoken words (LAB12's time units are already virtual members).

## Contracts

None: no `*.Sdk` change.

## Domain

None: no aggregate, event or migration.

## Acceptance

```
Kmg.Lumini.Quant.Web.UnitTests
- NumberFormatTests.RealSpoken_NegativeExponent_FillsNegativeTemplate        (R3; stub "[{0}|{1}]")
- NumberFormatTests.RealSpoken_PositiveExponent_FillsPositiveTemplate        (R3, R1: no plus)
- NumberFormatTests.RealSpoken_NegativeMantissa_KeepsMinusSign               (R1: U+2212 in {0})
- NumberFormatTests.RealSpoken_FixedOrSpecial_EqualsReal                     (R3, existing, new signature)
- NumberFormatTests.EstimateSpoken_Undefined_IsDash                          (R3, existing)
- NumberFormatTests.EstimateSpoken_Defined_FillsTemplate                     (R3)
- LabTextTests.PowerOfTenSpoken_English_ReadsTimesTenToThePower              (R1, DEC-57 unchanged)
- LabTextTests.Powers_EveryLab_SelectsItsOwnTemplates                        (R2)
- QuantTextTests.Translation_SpokenPowers_AreInLanguageAndAgreeAcrossLabs    (R5, R6)
- Lab06TextTests.ReadoutAnnouncement_UkENotation_SpeaksUkrainianWords        (R4, R5: a uk text method)
- Lab06ReadoutRollTests.FormatSpoken_EsENotation_SpeaksSpanishWords          (R4, R5: a roll)
```

Existing tests change only mechanically (`RealSpoken(x)` -> `RealSpoken(x, <lab>.Powers)`), no
expected English literal changes; every English route stays byte-identical (R3).

## Architecture docs at merge

- `quant/lab-framework.md`: *Conversion rules* - the two templates are per-lab copies, `NumberFormat` holds no words and takes `SpokenPowers`; *Gates* - the new gate.
- `quant/status.md`: *Languages* - spoken numbers follow the page's language (Q-061, DEC-446).

## Tasks

One commit: a new virtual member without its es/uk overrides fails
`Translation_EverySubclass_OverridesEveryVirtualMember`, and deleting the language-blind overloads
breaks every caller at once, so the templates, the overrides and the call sites cannot land apart.

Wave 1: 1

- [x] 1. Spoken E notation in the page's language: `Formatting/SpokenPowers`; R1's templates and
  `Powers` in `Lab01Text`..`Lab12Text`; `NumberFormat.RealSpoken`/`EstimateSpoken` taking
  `SpokenPowers`, the old overloads deleted, the class summary updated; every caller in src and
  test moved to the lab's `Powers` (R4); R5's overrides in the 22 es/uk subclasses and the glossary
  row; the R6 gate. Tests: every name under *Acceptance*. Depends on: none

## Review

Not reviewed: review=none (owner's default); the range touches only Quant.Web text and formatting, which selects no security review.

## Open questions

- Where do the words live? Per-lab virtual templates, `SpokenPowers`, `NumberFormat` takes them, the language-blind overloads deleted - decided by tech-lead; the only option keeping self-contained classes and the subclass-only recipe.
- How are they tested? `NumberFormatTests` with stub templates plus a generic `QuantTextTests` gate over the table; the page leak test cannot see a filled template - decided by tech-lead.
- es/uk wording? es "por 10 elevado a [menos] n", uk "помножене на 10 у степені [мінус] n" - default proposed by product-owner (DEC-446); "elevado a"/"у степені" avoid the glossary's "power" sense, "помножене" states a value.
- The mantissa's sign? U+2212 kept, no word; only the exponent's minus is a word - decided by product-owner; DEC-57 and DEC-439 fix the characters.
- A decision row? Yes, DEC-446 refines DEC-57 for every lab - decided by product-owner.
