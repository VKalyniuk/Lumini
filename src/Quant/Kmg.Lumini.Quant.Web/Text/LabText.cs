using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.Web.Formatting;

namespace Kmg.Lumini.Quant.Web.Text;

/// <summary>
/// The UI strings every lab shares (spec Q-006): playback, seed, Share, notices, input messages,
/// undefined reasons, the stage's narrow preview tag and its updating tag. Numbers inside a message
/// are formatted by <see cref="NumberFormat"/>. A lab's own strings are in its own class
/// (<see cref="Lab01Text"/>). The class is English; a translation is a subclass that overrides
/// every virtual member (spec Q-059, R11; spec Q-060, R1).
/// </summary>
public class LabText
{
    // Headings of the lab page's blocks.

    /// <summary>Heading of the explanation of the view.</summary>
    public virtual string WhatYouSeeHeading => "What you see";

    /// <summary>Heading of the theory block.</summary>
    public virtual string TheoryHeading => "Theory";

    /// <summary>Heading of the experiments block.</summary>
    public virtual string TryThisHeading => "Try this";

    /// <summary>
    /// The one-shot announcement after a Try this applies (spec Q-025, F02; DEC-181): "Set up:
    /// Small samples are noisy."
    /// </summary>
    public virtual string SetUp(string title) => $"Set up: {title}.";

    /// <summary>Heading of the caveats block.</summary>
    public virtual string CaveatsHeading => "Caveats";

    /// <summary>Heading of the presets.</summary>
    public virtual string PresetsHeading => "Presets";

    /// <summary>The button that restores every parameter's default.</summary>
    public virtual string ResetToDefaults => "Reset to defaults";

    /// <summary>Heading of the parameter panel.</summary>
    public virtual string ParametersHeading => "Parameters";

    /// <summary>Heading of the readouts.</summary>
    public virtual string ReadoutsHeading => "Readouts";

    // The parameter panel's drawer (tablet) and bottom sheet (phone), and the phone readouts.

    /// <summary>The drawer's close button (icon-only).</summary>
    public virtual string CloseParameters => "Close parameters";

    /// <summary>The bottom sheet handle's accessible name while the sheet is closed.</summary>
    public virtual string ShowParameters => "Show parameters";

    /// <summary>The bottom sheet handle's accessible name while the sheet is half open.</summary>
    public virtual string ExpandParameters => "Expand parameters";

    /// <summary>The bottom sheet handle's accessible name while the sheet is fully open.</summary>
    public virtual string HideParameters => "Hide parameters";

    /// <summary>The phone button that shows or hides the full readouts table under the compact strip.</summary>
    public virtual string AllReadouts => "All readouts";

    /// <summary>The readouts' column of sample statistics (empirical).</summary>
    public virtual string SampleColumn => "Sample";

    /// <summary>The readouts' column of the values the theory predicts.</summary>
    public virtual string TheoryColumn => "Theory";

    /// <summary>The chart legend's entry for the sample, drawn as filled bars.</summary>
    public virtual string LegendSample => "Sample (filled bars)";

    /// <summary>The chart legend's entry for a continuous distribution's theory, drawn as a dashed curve.</summary>
    public virtual string LegendTheory => "Theory (dashed)";

    /// <summary>The chart legend's entry for a discrete distribution's theory, drawn as outlined markers.</summary>
    public virtual string LegendTheoryDiscrete => "Theory (outlined markers)";

    /// <summary>The chart legend's theory entry as the theory is drawn: outlined markers when discrete, else dashed.</summary>
    public string LegendTheoryFor(bool isDiscrete) => isDiscrete ? LegendTheoryDiscrete : LegendTheory;

    /// <summary>The accessible name of the playback bar.</summary>
    public virtual string Playback => "Playback";

    // Playback bar.

    /// <summary>Play button.</summary>
    public virtual string Play => "Play";

    /// <summary>Pause button.</summary>
    public virtual string Pause => "Pause";

    /// <summary>Step button.</summary>
    public virtual string Step => "Step";

    /// <summary>Restart button.</summary>
    public virtual string Restart => "Restart";

    /// <summary>Run to end button.</summary>
    public virtual string RunToEnd => "Run to end";

    /// <summary>Label of the speed select.</summary>
    public virtual string Speed => "Speed";

    /// <summary>Label of the scrubber.</summary>
    public virtual string Progress => "Progress";

    /// <summary>The button that shows the shortcut hint.</summary>
    public virtual string KeyboardShortcuts => "Keyboard shortcuts";

    /// <summary>The shortcut hint (DEC-31).</summary>
    public virtual string ShortcutHint =>
        "Space: play or pause · →: step · Home: restart · End: run to end. Not while typing in a field or using a slider.";

    /// <summary>The status shown, after a delay, until the island is interactive.</summary>
    public virtual string Loading => "Loading the lab…";

    // Seed chip.

    /// <summary>Label of the seed chip and of a rejected <c>s</c> key.</summary>
    public virtual string Seed => "Seed";

    /// <summary>The seed chip's copy button.</summary>
    public virtual string Copy => "Copy";

    /// <summary>The button that draws a fresh seed.</summary>
    public virtual string NewSeed => "New seed";

    /// <summary>Feedback after the seed was copied.</summary>
    public virtual string SeedCopied => "Seed copied";

    /// <summary>The fallback popover when the clipboard refuses the seed.</summary>
    public virtual string CopyThisSeed => "Copy this seed:";

    /// <summary>A typed seed that <see cref="Kmg.Lumini.Quant.LabEngine.Seed.TryParse"/> refuses.</summary>
    public virtual string SeedInvalid => "Seed must be 1 to 8 hex characters (0-9, a-f).";

    // Share.

    /// <summary>The Share button's visible label.</summary>
    public virtual string Share => "Share";

    /// <summary>The Share button's accessible name (icon-only on phones).</summary>
    public virtual string ShareLink => "Share link";

    /// <summary>Feedback after the link was copied, shown for about 2 s and announced.</summary>
    public virtual string LinkCopied => "Link copied";

    /// <summary>The fallback popover when the clipboard refuses the link.</summary>
    public virtual string CopyThisLink => "Copy this link:";

    /// <summary>The button that closes the copy fallback popover.</summary>
    public virtual string Close => "Close";

    // The paper header of every lab (spec Q-029, DEC-216; spec Q-049, DEC-420).

    /// <summary>The paper section's title after the year: "1900 · About the paper", the summary of the paper's disclosure (spec Q-072).</summary>
    public virtual string AboutThePaper => "About the paper";

    /// <summary>The paper section's title after the year when the work is a book: "1713 · About the book" (spec Q-049, B2; DEC-422).</summary>
    public virtual string AboutTheBook => "About the book";

    // Notices.

    /// <summary>The button that dismisses a notice.</summary>
    public virtual string DismissNotice => "Dismiss notice";

    /// <summary>The <c>&lt;noscript&gt;</c> notice of the static page.</summary>
    public virtual string NoScriptNotice =>
        "The interactive lab needs JavaScript. Without it you see this view as a still picture.";

    /// <summary>The notice when the island could not start its stage.</summary>
    public virtual string StartFailureNotice => "The interactive lab could not start. Reload the page to try again.";

    /// <summary>The fallback reason of a failed computation (DEC-268, DEC-428).</summary>
    public virtual string FailureFallbackReason => "the calculation could not finish for these values";

    /// <summary>The notice while a failed computation leaves the last complete view on show (ENG-04; spec Q-054, rule 1).</summary>
    public virtual string PartialNotice =>
        "Partial result: " + FailureFallbackReason + ". Showing the last complete view; change a value to try again.";

    /// <summary>The notice after a failed computation with no complete view (spec Q-054, rule 2; DEC-430).</summary>
    public virtual string NoResultNotice => "No result: " + FailureFallbackReason + "; change a value to try again.";

    /// <summary>The notice after the stage stopped (spec Q-054, rule 6; DEC-429).</summary>
    public virtual string StageStoppedNotice => "The interactive view stopped working. Reload the page to try again.";

    /// <summary>The label of a rejected <c>t</c> key.</summary>
    public virtual string ProgressKeyLabel => "Progress";

    /// <summary>The label of a rejected <c>v</c> key.</summary>
    public virtual string EngineVersionKeyLabel => "Engine version";

    /// <summary>
    /// The notice for a link made with another engine version (ENG-42).
    /// </summary>
    public virtual string VersionNotice(int linkEngineVersion, int currentEngineVersion) =>
        "This link was made with a different version of Quant's simulation engine "
        + $"(v{linkEngineVersion}; this page uses v{currentEngineVersion}). "
        + "Your settings are kept, but the random sample may differ from the one the sender saw.";

    /// <summary>
    /// The notice for a link with rejected values (ENG-42); <paramref name="labels"/> are the panel
    /// labels in the order the keys were rejected.
    /// </summary>
    public virtual string RejectedNotice(IEnumerable<string> labels)
    {
        ArgumentNullException.ThrowIfNull(labels);
        return "Some settings in this link were not valid, so their default values are used: "
            + string.Join(", ", labels) + ".";
    }

    // Input messages (UX-14, UX-15).

    /// <summary>
    /// A typed real value outside its range: "μ must be between −10 and 10."; with a
    /// <paramref name="unit"/> it follows each bound after U+00A0 (spec Q-044). The bounds are in
    /// display units.
    /// </summary>
    public virtual string RangeMessage(string symbol, double min, double max, string? unit = null) =>
        $"{symbol} must be between {NumberFormat.Prose.Plain(min)}{UnitSuffix(unit)} and {NumberFormat.Prose.Plain(max)}{UnitSuffix(unit)}.";

    /// <summary>
    /// A typed integer value outside its range or not whole: "m must be a whole number between 1
    /// and 200."
    /// </summary>
    public virtual string WholeNumberMessage(string symbol, double min, double max) =>
        $"{symbol} must be a whole number between {NumberFormat.Prose.Plain(min)} and {NumberFormat.Prose.Plain(max)}.";

    /// <summary>
    /// Typed text for a real parameter that is not a number (DEC-182): "μ must be a number between
    /// −10 and 10."; with a <paramref name="unit"/> it follows each bound after U+00A0 (spec Q-044).
    /// The bounds are in display units.
    /// </summary>
    public virtual string NumberMessage(string symbol, double min, double max, string? unit = null) =>
        $"{symbol} must be a number between {NumberFormat.Prose.Plain(min)}{UnitSuffix(unit)} and {NumberFormat.Prose.Plain(max)}{UnitSuffix(unit)}.";

    /// <summary>
    /// Typed text for a real parameter that would be a number with a point for its commas
    /// (DEC-182).
    /// </summary>
    public virtual string CommaDecimalMessage => "Use a point for decimals, like 1.5.";

    /// <summary>
    /// A typed pair closer than its minimum gap: "b must be at least 0.01 greater than a."
    /// </summary>
    public virtual string GapMessage(string lowerSymbol, string upperSymbol, double minGap) =>
        $"{upperSymbol} must be at least {NumberFormat.Prose.Plain(minGap)} greater than {lowerSymbol}.";

    /// <summary>
    /// The visually hidden description of a field: "Allowed range −10 to 10."; with a
    /// <paramref name="unit"/> it follows each bound after U+00A0 (spec Q-044). The bounds are in
    /// display units.
    /// </summary>
    public virtual string AllowedRange(double min, double max, string? unit = null) =>
        $"Allowed range {NumberFormat.Plain(min)}{UnitSuffix(unit)} to {NumberFormat.Plain(max)}{UnitSuffix(unit)}.";

    // A unit after a bound, joined by a no-break space; nothing without one.
    private static string UnitSuffix(string? unit) => unit is null ? string.Empty : NumberFormat.ProseGroupSeparator + unit;

    // Readouts.

    /// <summary>
    /// Why an estimate has no value (UX-42): "Needs at least 1 observation.", "Needs at least 2
    /// observations.", and for a distribution with no finite mean (Cauchy) "Undefined - LLN does not
    /// apply.".
    /// </summary>
    public virtual string ForUndefined(UndefinedReason reason) => reason switch
    {
        NeedsAtLeastObservations { Count: 1 } => "Needs at least 1 observation.",
        NeedsAtLeastObservations needs => $"Needs at least {NumberFormat.Prose.Integer(needs.Count)} observations.",
        NoFiniteMean => "Undefined - LLN does not apply.",
        null => throw new ArgumentNullException(nameof(reason)),
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Unknown undefined reason."),
    };

    // Above the work-warning level (DEC-54), shared by LAB02-LAB04 (spec Q-019).

    /// <summary>The caption in each chart when no draw was computed in advance.</summary>
    public virtual string AboveLevelCaption =>
        "Too many draws to compute in advance - this run is computed in your browser.";

    /// <summary>The reason a draw-dependent readout shows "—" in the prerender above the level.</summary>
    public virtual string AboveLevelReason => "Too many draws to compute in advance.";

    /// <summary>The reason a draw-dependent readout shows "—" live until the first complete frame.</summary>
    public virtual string Computing => "Computing…";

    // The stage tag (spec Q-009, DEC-44, DEC-46): drawn on the canvas by the stage module, which
    // takes the templates from the canvas's data attributes and fills {0} with N and {1} with k
    // through its plainProse(), mirroring NumberFormat.Prose (DEC-183). Never announced (A11Y-06).
    // The wide tag names the lab's unit, so each lab that shows it has its own (spec Q-060, R2).

    /// <summary>The preview tag below 768 px, a template: "Preview: {0} of {1}".</summary>
    public virtual string PreviewTagNarrow => "Preview: {0} of {1}";

    /// <summary>The tag of a hold that has lasted 1 s (DEC-46).</summary>
    public virtual string UpdatingTag => "Updating…";

    /// <summary>A speed stop's label: "0.25x", "1x", "64x".</summary>
    public string SpeedLabel(double speed) => NumberFormat.Plain(speed) + "x";

    // Measures (FIN-03, spec Q-042, DEC-296 and DEC-315).

    /// <summary>The accessible name and title of the P badge.</summary>
    public virtual string MeasureP => "Measure P (real world)";

    /// <summary>The accessible name and title of the Q badge.</summary>
    public virtual string MeasureQ => "Measure Q (risk-neutral)";

    /// <summary>
    /// The lead of a P-dependent chart's accessible name, summary sentence and readout-table
    /// caption.
    /// </summary>
    public virtual string UnderP => "Under P (real world): ";

    /// <summary>
    /// The lead of a Q-dependent chart's accessible name, summary sentence and readout-table
    /// caption.
    /// </summary>
    public virtual string UnderQ => "Under Q (risk-neutral): ";
}
