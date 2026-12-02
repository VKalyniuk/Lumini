using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.LabEngine.Parameters;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

/// <summary>The typed parameters of <see cref="ModeLab"/>.</summary>
internal sealed record ModeParameters(int Mode, int Size, double X)
{
    /// <summary>The work items of a state without progress (spec Q-032, Acceptance).</summary>
    public const int NoProgressWork = 50;

    /// <summary>The progress bound, as <see cref="ModeLab"/>'s <c>ProgressBound</c>; null without progress.</summary>
    public int? Bound => Mode switch
    {
        ModeLab.Size => Size,
        ModeLab.Bound => X == 0 ? null : (int)Math.Round(252 * X),
        _ => null,
    };

    /// <summary>The run's maximum: the bound, or the work items without progress (C1).</summary>
    public int Work => Bound ?? NoProgressWork;

    public static ModeParameters From(ParameterValues values) =>
        new((int)values[ModeLab.ModeId], (int)values[ModeLab.SizeId], values[ModeLab.XId]);
}

/// <summary>A snapshot at <paramref name="Progress"/>, taken with <paramref name="Ready"/> units ready.</summary>
internal sealed record ModeSnapshot(int Progress, int Ready, bool IsProvisional);

/// <summary>A snapshot with the parameters it was computed for.</summary>
internal sealed record ModeResult(ModeSnapshot Snapshot, ModeParameters Parameters);

/// <summary>
/// A fake run (spec Q-032, Acceptance): its <see cref="Max"/> is the work-item count
/// (<see cref="ModeParameters.Work"/>), a unit costs one item, and <see cref="Fill"/> fills at most
/// <c>maxItems</c>; failures and a wrong maximum on demand, every fill request recorded.
/// </summary>
internal sealed class ModeComputation : ILabComputation<ModeParameters, ModeSnapshot>
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    public bool ThrowOnFill { get; set; }

    public bool ThrowOnRetarget { get; set; }

    // A maximum the next retarget reports instead of the work.
    public int? MaxOverride { get; set; }

    public int Retargets { get; private set; }

    public List<(int Target, int MaxItems)> FillRequests { get; } = [];

    public int Ready { get; private set; }

    public int Max { get; private set; }

    public void Retarget(ModeParameters parameters, Seed seed)
    {
        Retargets++;
        if (ThrowOnRetarget)
        {
            throw new InvalidOperationException("Simulated retarget failure.");
        }

        Max = MaxOverride ?? parameters.Work;
        Ready = 0;
    }

    public int Fill(int target, int maxItems)
    {
        FillRequests.Add((target, maxItems));
        if (ThrowOnFill)
        {
            throw new InvalidOperationException("Simulated fill failure.");
        }

        Ready = (int)Math.Min(Math.Min(target, Max), (long)Ready + maxItems);
        return Ready;
    }

    public ModeSnapshot Snapshot(int progress)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(progress, Ready);
        return new ModeSnapshot(progress, Ready, false);
    }

    public ModeSnapshot Provisional(int progress) => new(progress, Ready, true);
}

/// <summary>
/// A session over <see cref="ModeLab"/> (spec Q-032, Acceptance): its size is the run's work
/// (<see cref="ModeParameters.Work"/>) unless a test overrides it, and it records every
/// <see cref="ProgressAfterChange"/> call, returning <see cref="Hook"/>'s value when set.
/// </summary>
internal sealed class ModeSession : LabSession<ModeParameters, ModeSnapshot, ModeResult, ModeComputation>
{
    public const string RelativePath = "labs/mode-lab";

    // Far above every test's work: the session always fills before live, unless a test opens it with a lower level.
    private const int Level = 1_000_000;

    private ModeSession(
        LabDefinition definition, LinkParseResult link, string? appliedQuery, ModeComputation computation,
        Func<ModeParameters, int>? sizeOverride, Func<LinkParseResult, LinkParseResult>? adjustLink = null,
        int level = Level)
        : base(definition, computation, level, RelativePath, "MODE", QuantText.For(QuantLanguage.En))
    {
        SizeOverride = sizeOverride;
        AdjustLinkOverride = adjustLink;
        Initialise(link, appliedQuery);
    }

    /// <summary>A size other than the work, to make it disagree with the bound; null for the work.</summary>
    public Func<ModeParameters, int>? SizeOverride { get; set; }

    /// <summary>What <see cref="AdjustLink"/> returns (spec Q-035); null for the base hook.</summary>
    public Func<LinkParseResult, LinkParseResult>? AdjustLinkOverride { get; set; }

    /// <summary>What <see cref="Normalise"/> returns (spec Q-038); null for the base hook.</summary>
    public Func<ParameterValues, ParameterValues>? NormaliseOverride { get; set; }

    /// <summary>Called with every <see cref="TransitionBetween"/> call's values, from and to.</summary>
    public Action<ParameterValues, ParameterValues>? OnTransitionBetween { get; set; }

    /// <summary>What <see cref="ProgressAfterChange"/> returns; null for the base hook.</summary>
    public Func<ParameterValues, ParameterValues, int?, int>? Hook { get; set; }

    /// <summary>What <see cref="IsContinuous"/> returns (spec Q-066); null for the base hook.</summary>
    public Func<ParameterDefinition, bool>? ContinuousOverride { get; set; }

    /// <summary>Every <see cref="OnMoveStarting"/> call's id, in order.</summary>
    public List<string> MoveStarts { get; } = [];

    /// <summary>Every <see cref="ProgressAfterChange"/> call, in order.</summary>
    public List<(ParameterValues From, ParameterValues To, int? Progress)> HookCalls { get; } = [];

    public override long WorkTotal => SizeOf(Parameters);

    protected override double UnitsPerSecond => 10;

    protected override int ItemsPerUnit => 1;

    public static ModeSession Open(
        string? query, ModeComputation? computation = null, Func<ModeParameters, int>? sizeOverride = null,
        LabDefinition? definition = null, Func<LinkParseResult, LinkParseResult>? adjustLink = null,
        int level = Level)
    {
        var lab = definition ?? ModeLab.Definition;
        return new ModeSession(
            lab, LabLink.Parse(lab, query), NormaliseQuery(query), computation ?? new ModeComputation(), sizeOverride, adjustLink,
            level);
    }

    /// <summary>Opens a session from a parsed link over <see cref="ModeLab"/>, as <see cref="Open"/>.</summary>
    public static ModeSession FromLink(
        LinkParseResult link, ModeComputation? computation = null, Func<ModeParameters, int>? sizeOverride = null,
        Func<LinkParseResult, LinkParseResult>? adjustLink = null) =>
        new(ModeLab.Definition, link, null, computation ?? new ModeComputation(), sizeOverride, adjustLink);

    /// <summary>The session's <see cref="SizeOf"/>, for the C1 agreement test.</summary>
    public int SizeFor(ModeParameters parameters) => SizeOf(parameters);

    protected override ModeParameters ParametersFrom(ParameterValues values) => ModeParameters.From(values);

    protected override int SizeOf(ModeParameters parameters) => SizeOverride?.Invoke(parameters) ?? parameters.Work;

    protected override LinkParseResult AdjustLink(LinkParseResult link) =>
        AdjustLinkOverride?.Invoke(link) ?? base.AdjustLink(link);

    protected override IEnumerable<LabNotice> LinkNotices(LinkParseResult link) =>
        link.RejectedKeys.Count > 0 ? [new LabNotice(LabNoticeKind.Rejected, Text.Lab.RejectedNotice(link.RejectedKeys))] : [];

    protected override ModeResult ResultOf(ModeSnapshot snapshot, ModeParameters parameters) => new(snapshot, parameters);

    protected override ParameterValues Normalise(ParameterValues values) =>
        NormaliseOverride?.Invoke(values) ?? base.Normalise(values);

    protected override Transition TransitionBetween(ParameterValues from, ParameterValues to)
    {
        OnTransitionBetween?.Invoke(from, to);
        return from.Equals(to) ? Transition.None : Transition.Morph;
    }

    protected override string MessageFor(ParameterDefinition parameter, ParameterCheck check) => OutOfRangeMessage(parameter);

    protected override string Symbol(ParameterDefinition parameter) => parameter.Id;

    protected override bool IsContinuous(ParameterDefinition parameter) =>
        ContinuousOverride?.Invoke(parameter) ?? base.IsContinuous(parameter);

    protected override void OnMoveStarting(string id) => MoveStarts.Add(id);

    protected override int ProgressAfterChange(ParameterValues from, ParameterValues to, int? progress)
    {
        HookCalls.Add((from, to, progress));
        return Hook?.Invoke(from, to, progress) ?? base.ProgressAfterChange(from, to, progress);
    }
}
