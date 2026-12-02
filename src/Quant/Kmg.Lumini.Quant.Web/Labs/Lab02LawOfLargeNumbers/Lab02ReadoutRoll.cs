using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>One number of LAB02's readouts (spec Q-011, Readouts; DEC-48: at the current progress k).</summary>
public enum Lab02Readout
{
    /// <summary>Observations drawn so far in each sequence, k (shown as k / n).</summary>
    Progress,

    /// <summary>The running mean x̄ₖ of sequence 1.</summary>
    RunningMean,

    /// <summary>The mean E[X].</summary>
    Mean,

    /// <summary>The error |x̄ₖ − E[X]| of sequence 1.</summary>
    Error,

    /// <summary>The standard error σ/√k.</summary>
    StandardError,

    /// <summary>The share of sequences inside the closed band, read against "≈ 0.95".</summary>
    InsideBandShare,
}

/// <summary>
/// LAB02's readouts rolling together (spec Q-011, Readouts; UX-12), as <see cref="Lab01ReadoutRoll"/>:
/// one <see cref="ReadoutTween"/> per <see cref="Lab02Readout"/>, each with its provisional mark
/// (DEC-45) and, while undefined, the reason its "—" shows. Set either from the shown snapshot or,
/// above <see cref="Lab02.WorkWarningLevel"/> before any draw is computed, in the DEC-54 state
/// (<see cref="AboveLevel"/>): the readouts that depend on the draws show "—" with "Too many draws
/// to compute in advance." (the prerender) or "Computing…" (live, until the first complete frame),
/// while Observations k / n, E[X] and σ/√k at the linked k come from
/// <see cref="Lab02Theory.For(Lab02Parameters)"/>. Plain C#: time comes in as the frame timestamp.
/// </summary>
public sealed class Lab02ReadoutRoll
{
    /// <summary>
    /// The share the band covers for a normal source, which the share inside the band is read
    /// against: <see cref="Lab02Text.InsideBandTarget"/> is "≈ " and this value.
    /// </summary>
    public const double InsideBandReference = 0.95;

    private static readonly Lab02Readout[] Readouts = Enum.GetValues<Lab02Readout>();
    private readonly ReadoutTween[] _tweens;
    private readonly bool[] _provisional;
    private readonly string?[] _reasons;

    // The text the reasons are worded in (spec Q-060, R4).
    private readonly LabText _text;

    /// <summary>Readouts showing <paramref name="snapshot"/>, not rolling, their reasons worded by <paramref name="text"/>.</summary>
    public Lab02ReadoutRoll(Lab02Snapshot snapshot, LabText text)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(text);
        _text = text;
        _tweens = Readouts.Select(readout => new ReadoutTween(TargetOf(readout, snapshot))).ToArray();
        _provisional = Readouts.Select(readout => IsProvisionalIn(readout, snapshot)).ToArray();
        _reasons = Readouts.Select(readout => ReasonOf(readout, snapshot, text)).ToArray();
        InsideBandTargetReason = TargetReasonOf(snapshot.Theory, text);
    }

    private Lab02ReadoutRoll(Lab02Parameters parameters, int progress, bool computing, LabText text)
    {
        ArgumentNullException.ThrowIfNull(text);
        _text = text;
        var theory = Lab02Theory.For(parameters);
        _tweens = Readouts.Select(readout => new ReadoutTween(AboveLevelTargetOf(readout, theory, progress))).ToArray();
        _provisional = new bool[Readouts.Length];
        _reasons = Readouts.Select(readout => AboveLevelReasonOf(readout, theory, progress, computing, text)).ToArray();
        InsideBandTargetReason = TargetReasonOf(theory, text);
    }

    /// <summary>
    /// Readouts in the DEC-54 state for <paramref name="parameters"/> at <paramref name="progress"/>,
    /// with no run and no draw computed, not rolling: Observations k / n, E[X] and σ/√k at k show
    /// their values (Cauchy keeps "Undefined - LLN does not apply."); the running mean, the error
    /// and the share inside the band show "—" with "Too many draws to compute in advance.", or
    /// "Computing…" when <paramref name="computing"/> (the live island before its first complete
    /// frame). A reason that holds whatever the draws - no finite mean, or no observation at
    /// k = 0 - is shown in its place. Nothing is marked provisional.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="progress"/> is outside <c>0..parameters.Observations</c>.</exception>
    public static Lab02ReadoutRoll AboveLevel(Lab02Parameters parameters, int progress, LabText text, bool computing = false)
    {
        CheckAboveLevel(parameters, progress);
        return new Lab02ReadoutRoll(parameters, progress, computing, text);
    }

    /// <summary>
    /// Moves every readout to <paramref name="snapshot"/>'s value at <paramref name="timestampMs"/>
    /// and sets its provisional mark and its reason in the same call, so a mark changes in the same
    /// render as its value (spec Q-009, rule 17; DEC-45): the first complete snapshot clears every
    /// mark.
    /// </summary>
    public void Set(Lab02Snapshot snapshot, double timestampMs, ReadoutChange change, bool reducedMotion)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        foreach (var readout in Readouts)
        {
            _tweens[(int)readout].Set(TargetOf(readout, snapshot), timestampMs, change, reducedMotion);
            _provisional[(int)readout] = IsProvisionalIn(readout, snapshot);
            _reasons[(int)readout] = ReasonOf(readout, snapshot, _text);
        }

        InsideBandTargetReason = TargetReasonOf(snapshot.Theory, _text);
    }

    /// <summary>
    /// Moves every readout to the DEC-54 state of <see cref="AboveLevel"/> for
    /// <paramref name="parameters"/> at <paramref name="progress"/>, at <paramref name="timestampMs"/>;
    /// every mark clears.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="progress"/> is outside <c>0..parameters.Observations</c>.</exception>
    public void SetAboveLevel(
        Lab02Parameters parameters, int progress, bool computing, double timestampMs, ReadoutChange change, bool reducedMotion)
    {
        CheckAboveLevel(parameters, progress);
        var theory = Lab02Theory.For(parameters);
        foreach (var readout in Readouts)
        {
            _tweens[(int)readout].Set(AboveLevelTargetOf(readout, theory, progress), timestampMs, change, reducedMotion);
            _provisional[(int)readout] = false;
            _reasons[(int)readout] = AboveLevelReasonOf(readout, theory, progress, computing, _text);
        }

        InsideBandTargetReason = TargetReasonOf(theory, _text);
    }

    /// <summary>
    /// Why the theory cell beside the share inside the band shows "—" instead of
    /// <see cref="Lab02Text.InsideBandTarget"/> (spec Q-025, F16; DEC-185): the reason the theory
    /// mean is undefined (Cauchy: no finite mean, so no band); null while it is defined. Every set
    /// updates it, so a live change between Normal and Cauchy does too.
    /// </summary>
    public string? InsideBandTargetReason { get; private set; }

    /// <summary>The final value of <paramref name="readout"/>; null when undefined.</summary>
    public double? Target(Lab02Readout readout) => _tweens[(int)readout].Target;

    /// <summary>The value <paramref name="readout"/> shows at <paramref name="timestampMs"/>; null when undefined.</summary>
    public double? ValueAt(Lab02Readout readout, double timestampMs) => _tweens[(int)readout].ValueAt(timestampMs);

    /// <summary>
    /// Whether <paramref name="readout"/> is shown provisional ("≈", muted; DEC-45): set with its
    /// value; never while it is undefined, never for Observations k / n, E[X] or σ/√k.
    /// </summary>
    public bool IsProvisional(Lab02Readout readout) => _provisional[(int)readout];

    /// <summary>Why <paramref name="readout"/> shows "—", as its tooltip reads; null while it has a value.</summary>
    public string? Reason(Lab02Readout readout) => _reasons[(int)readout];

    /// <summary>
    /// What <paramref name="readout"/> shows at <paramref name="timestampMs"/>: its value, its
    /// provisional mark and its reason together, all from the same set.
    /// </summary>
    public Lab02ReadoutValue Shown(Lab02Readout readout, double timestampMs) =>
        new(ValueAt(readout, timestampMs), IsProvisional(readout), Reason(readout));

    /// <summary>Whether any readout still rolls at <paramref name="timestampMs"/>.</summary>
    public bool IsRolling(double timestampMs) => _tweens.Any(tween => tween.IsRolling(timestampMs));

    /// <summary>
    /// The value of <paramref name="readout"/> in <paramref name="snapshot"/>, at its progress k;
    /// null when undefined. The running mean and the error are sequence 1's; the share inside the
    /// band is the snapshot's. E[X] and σ/√k are theory: σ/√k is the theoretical σ over √k at the
    /// progress, not at a provisional snapshot's prefix.
    /// </summary>
    public static double? TargetOf(Lab02Readout readout, Lab02Snapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return readout switch
        {
            Lab02Readout.Progress => snapshot.Progress,
            Lab02Readout.RunningMean => Value(snapshot.Means[0]),
            Lab02Readout.Mean => Value(snapshot.Theory.Mean),
            Lab02Readout.Error => Value(snapshot.Errors[0]),
            Lab02Readout.StandardError => Value(StandardErrorAt(snapshot.Theory, snapshot.Progress)),
            Lab02Readout.InsideBandShare => Value(snapshot.InsideBandShare),
            _ => throw new ArgumentOutOfRangeException(nameof(readout), readout, null),
        };
    }

    /// <summary>
    /// Why <paramref name="readout"/> is undefined in <paramref name="snapshot"/>, as its tooltip
    /// reads ("Needs at least 1 observation." at k = 0, "Undefined - LLN does not apply." for every
    /// readout that depends on E[X] or σ under Cauchy), worded by <paramref name="text"/>; null when
    /// it has a value.
    /// </summary>
    public static string? ReasonOf(Lab02Readout readout, Lab02Snapshot snapshot, LabText text)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(text);
        var estimate = readout switch
        {
            Lab02Readout.Progress => null,
            Lab02Readout.RunningMean => snapshot.Means[0],
            Lab02Readout.Mean => snapshot.Theory.Mean,
            Lab02Readout.Error => snapshot.Errors[0],
            Lab02Readout.StandardError => StandardErrorAt(snapshot.Theory, snapshot.Progress),
            Lab02Readout.InsideBandShare => snapshot.InsideBandShare,
            _ => throw new ArgumentOutOfRangeException(nameof(readout), readout, null),
        };

        return estimate?.Reason is { } reason ? text.ForUndefined(reason) : null;
    }

    /// <summary>
    /// Whether <paramref name="readout"/> is provisional in <paramref name="snapshot"/> (DEC-45): an
    /// empirical value - the running mean, the error, the share inside the band - while the
    /// snapshot's values are taken at fewer observations than its progress, and only when it is
    /// defined. Observations k / n, E[X] and σ/√k never are.
    /// </summary>
    public static bool IsProvisionalIn(Lab02Readout readout, Lab02Snapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return IsEmpirical(readout) && snapshot.IsProvisional && TargetOf(readout, snapshot) is not null;
    }

    /// <summary>
    /// Whether <paramref name="readout"/> can ever be shown provisional (DEC-45): the readouts
    /// reserve the width of its "≈" (UX-41). These are also the readouts that depend on the draws
    /// (DEC-54).
    /// </summary>
    public static bool CanBeProvisional(Lab02Readout readout) => IsEmpirical(readout);

    private static bool IsEmpirical(Lab02Readout readout) => readout
        is Lab02Readout.RunningMean
        or Lab02Readout.Error
        or Lab02Readout.InsideBandShare;

    // The theory's σ/√k at k: undefined with σ (Cauchy) first, then at k = 0.
    private static Estimate StandardErrorAt(Lab02Theory theory, int k)
    {
        var sigma = theory.StandardDeviation;
        if (!sigma.IsDefined)
        {
            return sigma;
        }

        return k == 0
            ? Estimate.Undefined(new NeedsAtLeastObservations(1))
            : Estimate.Of(sigma.Value / Math.Sqrt(k));
    }

    private static double? AboveLevelTargetOf(Lab02Readout readout, Lab02Theory theory, int progress) => readout switch
    {
        Lab02Readout.Progress => progress,
        Lab02Readout.Mean => Value(theory.Mean),
        Lab02Readout.StandardError => Value(StandardErrorAt(theory, progress)),
        _ => null,
    };

    // A draw-dependent readout's reason above the level: one that holds whatever the draws (no
    // finite mean for those that depend on E[X], no observation at k = 0) before DEC-54's.
    private static string? AboveLevelReasonOf(
        Lab02Readout readout, Lab02Theory theory, int progress, bool computing, LabText text)
    {
        switch (readout)
        {
            case Lab02Readout.Progress:
                return null;
            case Lab02Readout.Mean:
                return theory.Mean.Reason is { } meanReason ? text.ForUndefined(meanReason) : null;
            case Lab02Readout.StandardError:
                return StandardErrorAt(theory, progress).Reason is { } reason ? text.ForUndefined(reason) : null;
        }

        if (readout is not Lab02Readout.RunningMean && theory.Mean.Reason is { } noMean)
        {
            return text.ForUndefined(noMean);
        }

        if (progress == 0)
        {
            return text.ForUndefined(new NeedsAtLeastObservations(1));
        }

        return computing ? text.Computing : text.AboveLevelReason;
    }

    private static void CheckAboveLevel(Lab02Parameters parameters, int progress)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        if (progress < 0 || progress > parameters.Observations)
        {
            throw new ArgumentOutOfRangeException(nameof(progress), progress, "The progress must be 0..Observations.");
        }
    }

    private static string? TargetReasonOf(Lab02Theory theory, LabText text) =>
        theory.Mean.Reason is { } reason ? text.ForUndefined(reason) : null;

    private static double? Value(Estimate estimate) => estimate.IsDefined ? estimate.Value : null;
}

/// <summary>
/// What one LAB02 readout shows (spec Q-009, rule 17): its value - null when undefined -, whether
/// it is provisional and, while undefined, why, taken together so a mark or a reason never changes
/// in a different render from its value.
/// </summary>
/// <param name="Value">The value shown; null when undefined.</param>
/// <param name="IsProvisional">Whether it is shown provisional ("≈", muted); never for an undefined value.</param>
/// <param name="Reason">Why it shows "—"; null while it has a value.</param>
public readonly record struct Lab02ReadoutValue(double? Value, bool IsProvisional, string? Reason);
