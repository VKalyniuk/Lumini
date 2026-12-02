# Q-044 - Lab control display scale

- **Status:** Implemented
- **Tier:** 2
- **Services:** Quant (Quant.Web: `Labs/ControlSpec.cs`, `Labs/LabControlTable.cs`, `Labs/LabSlider.razor`, `Labs/LabSession.cs`, `Text/LabText.cs`)
- **Architecture docs:** docs/Architecture/quant/lab-framework.md, docs/Architecture/08-Testing-Strategy.md

Tier 2: it changes `LabSession`, the base of the LAB02-LAB08 and later islands (LAB01's standalone `Lab01Session` is
unaffected), and `ControlSpec`, used by every lab's controls
(Q-019's precedent). Split out of Q-031 by tech-lead (Q-031 question 18: past the hard budget, two specs); it merges
before Q-031's code and before LAB10's pages (Q-035, Q-036), which consume it.

## Problem

LAB09 and the finance labs store rates and volatilities as fractions in the link and in code and show them in percent
(DEC-240; LAB10's DEC-278 in Q-033). A control has no way to do that today:

- `ControlSpec(Step, PageStep, Decimals, Ladder)` (`ControlSpec.cs:10`) describes only how a control moves.
- `LabSlider.razor` writes the stored value as is in the field (`FieldText`, :157), `aria-valuetext` (:63), the
  hidden allowed range (:50, `LabText.AllowedRange`) and the range labels (:70-71); `LabControlTable.RangeLabels`
  (:77-82) does the same and is called only by tests.
- `LabSession.ApplyTypedValue` (:359-381) parses the text as a stored value, and the refusals - the base's
  `NumberMessage` (:378) and each lab's `MessageFor` (`Lab08Session.cs:203-215`) - name the stored bounds.

A percent field would show 0.006 next to a label saying "% per month", and a typed 0.6 would be refused.

## Outcome

- A control can declare a display scale and unit. Its field, screen-reader value, allowed range, range labels and
  refusal messages are then in display units, a typed display value is stored divided by the scale, and the link
  keeps the stored fraction (`mx=0.006`, never float noise).
- Every existing control keeps scale 1 and no unit: LAB01-LAB08 render and behave exactly as before.

## Out of scope

- **Any lab's adoption**: LAB09 (Q-031) and LAB10 (Q-035, Q-036) set their own specs; no LAB01-LAB08 control changes
  (LAB04's `conf`, LAB05's `alpha` stay fractions on screen).
- **Readouts, axes, tooltips**: they take units from each lab's copy (DS-11, DS-13), not from `ControlSpec`.
- **A scaled ladder, integer, choice or constraint end**: forbidden (rule 6), so `GapMessage`, the Uniform stop,
  rung display and `WholeNumberMessage` stay unscaled; the gap wording for a future coupled percent pair is DEC-396's.
- **The boundary cue text**: the lab's own `CueMessage` copy writes any number in its units (UX-15, DEC-187).
- **Migrating labs' `MessageFor` to the new helper**: a lab adopts it when it gets a scaled parameter.

## Contracts

There is no `*.Sdk` and no endpoint; the contract is these Quant.Web members.

- `public sealed record ControlSpec(double Step, double PageStep, int Decimals, IReadOnlyList<double>? Ladder,
  double DisplayScale = 1, string? DisplayUnit = null)` - trailing defaults, so every existing `new(...)` compiles
  unchanged. `Step`, `PageStep` and `Decimals` stay in stored units; `LabControls`' grid maths is unchanged. New
  members:
  - `double ToDisplay(double stored)` and `double FromDisplay(double display)`;
  - `string DisplayText(double stored)` - `NumberFormat.Plain(ToDisplay(stored))`, then U+00A0 and the unit when
    `DisplayUnit` is set ("−2 %");
  - `string StripDisplayUnit(string? text)` and `bool TryParseDisplay(string? text, out double stored)` (rule 3);
  - `string NumberMessage(string symbol, double min, double max)` and `string RangeMessage(...)` - `LabText`'s over
    `ToDisplay(min)`, `ToDisplay(max)` and `DisplayUnit` (rule 5).
- `LabText.RangeMessage`, `NumberMessage` and `AllowedRange` gain an optional last parameter `string? unit = null`,
  written after each bound with U+00A0; callers pass bounds already in display units. `WholeNumberMessage` and
  `GapMessage` unchanged.
- `LabSession` gains `protected virtual ControlSpec? ControlSpecOf(ParameterDefinition parameter) => null` (a scaled
  lab overrides it with `parameter.Kind == ParameterKind.Choice ? null : LabNNControls.Spec(parameter.Id)`, the table
  its sliders render from, unfiltered by scale) and `protected string
  OutOfRangeMessage(ParameterDefinition parameter)`: the whole-number message for an integer, else `RangeMessage`
  through `ControlSpecOf(p)?.RangeMessage(...)`, today's `LabText.RangeMessage` when null. `ApplyTypedValue` makes three such
  choices: parse with `spec?.TryParseDisplay`, retry commas on `spec?.StripDisplayUnit(text) ?? text`, refuse with
  `spec?.NumberMessage` - one `spec?.X ?? today` each, no logic.
- `LabSlider` reads everything it shows through its `Spec`'s `DisplayText`, `ToDisplay` and `DisplayUnit`, with no
  private formatting (rule 4).

## Domain

No aggregate, persistence or migration; LabEngine and the link format are unchanged (the link carries stored values).

### Behaviour rules

1. **Identity.** At `DisplayScale` 1 `ToDisplay` and `FromDisplay` return their argument and `DisplayText` equals
   `NumberFormat.Plain`; with no unit, `LabText`'s three messages are byte-identical to today's.
2. **Exact decimal scaling.** `ToDisplay` is `(double)(new decimal(stored) * new decimal(DisplayScale))` and
   `FromDisplay` `(double)(new decimal(display) / new decimal(DisplayScale))`; `new decimal(double)` rounds to 15
   significant digits, which is what makes 0.006 show "0.6" and a typed 0.6 store 0.006 (never `decimal.Parse` of
   the "R" text). An argument that is non-finite, or nonzero with magnitude outside [1e-20, 1e20], uses double maths,
   so nothing throws or underflows to 0. No rounding to `Decimals` (a typed value stays unsnapped, UX-14).
3. **Typed text** (DEC-396). `TryParseDisplay` reads display units: with a `DisplayUnit`, `StripDisplayUnit` removes
   one trailing unit, with or without spaces around it ("0.6%", "0.6 %", "−2 %"), then `NumberFormat.TryParse` and
   `FromDisplay`, unsnapped. Any other unit text fails; without a unit, a "%" fails, as today. `ApplyTypedValue`'s
   comma retry (`LabSession.cs:376`) runs on the stripped text, so "0,6 %" still gets `CommaDecimalMessage`.
4. **Slider display.** The field shows `NumberFormat.Plain(Spec.ToDisplay(Value))`, a bare number, never rewritten
   with the unit; `aria-valuetext` is `Spec.DisplayText(Value)` ("0.6 %"); the hidden description is
   `LabText.AllowedRange` over the display bounds and unit; the range labels are `Spec.DisplayText(Min/Max)`, as is
   `LabControlTable.RangeLabels`. The native input's `min`, `max`, `step`, value, `aria-valuemin`/`max` and the fill
   stay in stored units (the ladder's precedent, `LabSlider.razor:139-147`).
5. **Refusals.** The base's unparseable message (`LabSession.cs:378`) uses the display bounds and unit of
   `ControlSpecOf`; `OutOfRangeMessage` is the out-of-range message a scaled lab's `MessageFor` returns.
6. **Validation.** `ControlSpec`'s init accessors (so `with` cannot bypass them) throw `ArgumentOutOfRangeException`
   for a `DisplayScale` that is not finite or outside [1e-6, 1e6] and `ArgumentException` for an empty `DisplayUnit`.
   The `LabControlTable` constructor throws `ArgumentException` for `DisplayScale` != 1 with a `Ladder`, and for
   `DisplayScale` != 1 or a `DisplayUnit` on an integer or choice parameter or on either end of a
   `definition.Constraints` entry. A `DisplayUnit` at scale 1 is allowed elsewhere.

## Acceptance

```
Kmg.Lumini.Quant.Web.UnitTests

ControlSpecTests (new)
- ToDisplay_ScaleOne_ReturnsValue  (rule 1)
- ToDisplay_FloatNoiseProduct_IsExact  (rule 2: 0.006 x 100 is 0.6)
- FromDisplay_PercentValue_ReturnsFraction  (rule 2: 0.6 / 100 is 0.006, prints "0.006")
- FromDisplay_ToDisplay_RoundTripsGridValues
- FromDisplay_BeyondDecimalRange_DoesNotThrow
- ToDisplay_ExtremeArgument_FallsBackToDouble  (1e27, 1e-25, NaN, infinity)
- DisplayText_WithUnit_AppendsNoBreakSpaceAndUnit
- DisplayText_ScaleOneNoUnit_EqualsPlain
- Ctor_ScaleOutOfRange_Throws  (rule 6: 0, -1, 1e-7, 1e7)
- Ctor_ScaleNotFinite_Throws
- With_ScaleOutOfRange_Throws
- Ctor_EmptyUnit_Throws
LabControlTableTests
- RangeLabels_ScaledSpec_ShowsDisplayUnits  (rule 4; a test spec on Lab08.DriftId)
- RangeLabels_DefaultSpec_AreUnchanged
- Ctor_ScaledIntegerParameter_Throws  (rule 6; Lab08.StepsId with `new(1, 3, 0, null, 100)`, thrown by the table)
- Ctor_ScaledChoiceParameter_Throws  (a LAB08 view parameter)
- Ctor_ScaledSpecWithLadder_Throws
- Ctor_UnitOnIntegerParameter_Throws
- Ctor_UnitOnChoiceParameter_Throws
- Ctor_UnitOnConstraintEnd_Throws
- Ctor_ScaledConstraintEnd_Throws  (a LAB02 Uniform end)
- Ctor_UnitAtScaleOne_IsAllowed
LabTextTests
- RangeMessage_WithUnit_WritesUnitAfterEachBound
- NumberMessage_WithUnit_WritesUnitAfterEachBound
- AllowedRange_WithUnit_WritesUnitAfterEachBound
- Messages_WithoutUnit_AreUnchanged  (rule 1)
ControlSpecTests (continued)
- TryParseDisplay_ScaledText_ReturnsFraction  (rule 3: "0.6" gives 0.006)
- TryParseDisplay_TrailingUnit_IsStripped  ("0.6%", "0.6 %", "−2 %")
- TryParseDisplay_UnitElsewhere_ReturnsFalse  ("%0.6", "0.6 %%", "0.6 bp")
- TryParseDisplay_NoUnitPercent_ReturnsFalse
- TryParseDisplay_ScaleOneNoUnit_MatchesNumberFormatTryParse  (rule 1)
- StripDisplayUnit_CommaText_KeepsNumberForCommaCheck  ("0,6 %" gives "0,6")
- NumberMessage_Scaled_NamesDisplayBoundsAndUnit  (rule 5)
- RangeMessage_Scaled_NamesDisplayBoundsAndUnit  (rule 5)
- NumberMessage_ScaleOneNoUnit_EqualsLabTextNumberMessage  (rule 1)
```

Existing LAB01-LAB08 unit and host tests pass unchanged: `QuantBffHostTests.Lab02`-`Lab08` already assert
`aria-valuetext` and the allowed-range text, which is rule 1's proof that the pages render as before.

Every lab session is sealed and no lab here has a scaled control, so the wiring is tested by Q-031, the first
consumer: `Lab09SessionTests.TypedValue_Percent_StoresFractionAndRefusesInPercent`, `TypedValue_TrailingPercent_IsAccepted`
and `TypedValue_CommaWithPercent_GetsCommaDecimalMessage` (rules 3 and 5), and the host test
`Get_Lab09_PercentControl_ShowsPercentFieldValueTextAndAllowedRange` (rule 4).

## Architecture docs at merge

- `quant/lab-framework.md`: a `### Display scale and unit` subsection under *Shared controls, readouts and feedback*
  (rules 1-6, DEC-396); one line naming `ControlSpecOf` and `OutOfRangeMessage` under *Lab-generic and per-lab
  types*.
- `08-Testing-Strategy.md`: `#### Quant.Web.UnitTests: the control display scale (spec Q-044)` after Q-019's entry.
- `docs/Quant/spec/02-experience-and-design.md` 2.7: one clause - a percent field takes one trailing "%" (DEC-396).
- The regenerated `docs/.index`.

## Plan

One task: `ControlSpec`'s members need `LabText`'s `unit` parameter, and `LabControlTable`, `LabSession` and
`LabSlider` each need `ControlSpec`'s members - one chain in one zone, so one implementer and one commit. No
`*.Sdk`, no endpoint, no migration, no deployment order. The task runs `Kmg.Lumini.Quant.Web.UnitTests` while
working, then the solution build and tests (the LAB02-LAB08 host tests included, rule 1) once before its commit.

## Tasks

Waves: Wave 1: 1.

- [x] 1. The control display scale: `ControlSpec` (`DisplayScale`, `DisplayUnit` with validating init accessors, `ToDisplay`, `FromDisplay`, `DisplayText`, `StripDisplayUnit`, `TryParseDisplay`, `NumberMessage`, `RangeMessage`); `LabText.RangeMessage`, `NumberMessage`, `AllowedRange` with `unit`; `LabControlTable` (constructor checks of rule 6, `RangeLabels` through `DisplayText`); `LabSession` (`ControlSpecOf`, `OutOfRangeMessage`, `ApplyTypedValue`'s three choices); `LabSlider.razor` (field, `aria-valuetext`, allowed range, range labels through its `Spec`). Tests: every `ControlSpecTests`, `LabControlTableTests` and `LabTextTests` name of *Acceptance*. - Depends on: none

## Review

Not reviewed: review=none (owner's default); the range selects no security-reviewer (Quant.Web only).

## Open questions

Answered:

1. Split from Q-031, tier, merge order? Its own Tier 2 spec, merging before Q-031's code - decided by tech-lead: budget, Q-019 and Q-041 precedent.
2. Unit carrier? `DisplayUnit` beside `DisplayScale` on `ControlSpec`, display maths on the record, `unit` parameters on `LabText` - decided by tech-lead: positional defaults keep every call site.
3. Session seam? `ControlSpecOf` returning the lab's spec for every non-choice parameter, not a scale-only virtual - decided by tech-lead: the unit travels too, and one hook cannot disagree with itself.
4. Which range-input attributes scale? Only `aria-valuetext` - decided by tech-lead: the ladder precedent.
5. Validation? Rule 6, the unit banned where the scale is, scale in [1e-6, 1e6], single-property checks in init accessors and the ladder pair in the table - default proposed by tech-lead (review): keeps gap, cue and rung paths out of scope; `with` runs accessors only.
6. Float noise? Decimal multiply and divide, double outside [1e-20, 1e20], no rounding - decided by tech-lead.
7. Tests? Unit tests only, existing host tests prove LAB01-LAB08 unchanged - decided by tech-lead.
8. Field text, typed "%", screen-reader value? Bare number; one trailing "%" accepted; `aria-valuetext` "0.6 %" - decided by product-owner (DEC-396): the label carries the unit, 2.7's leniency.
9. What else switches to percent? Range labels, allowed range, both refusals, field, `aria-valuetext`; a future percent gap says "percentage points"; whole-number message unscaled - default proposed by product-owner.
10. Number-unit separator? U+00A0, so the unit never wraps from its number - default proposed by tech-lead; renders as the space product-owner asked for.
11. Messages for a lab's `MessageFor`? The base helper `OutOfRangeMessage`, LAB01-LAB08 unchanged - decided by tech-lead: scope.
12. Rules 3 and 5 without a test session? Pure members on `ControlSpec`, tested directly; the session only chooses - decided by tech-lead: no test `LabSession` precedent.

Open: none.
