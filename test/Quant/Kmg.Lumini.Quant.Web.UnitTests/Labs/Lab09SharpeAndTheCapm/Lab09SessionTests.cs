using System.Buffers.Binary;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// A LAB09 session (spec Q-031, task 3): the fill with one item per period (R2), the model drag over
// held axes that fills nothing over a complete run (rule 1, DEC-218), the AfterMove release, the n
// hold, the fill before live through the level seam (DEC-54), transitions (question 6), the percent
// fields (Q-044), query and Share. Sizes stay small (n <= 240) or the defaults; the above-level
// state is reached through an injected level.
public class Lab09SessionTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private const string BaseUri = "https://quant.example/";

    // The injected level: n 60 sits exactly at it; n 61 is above.
    private const int Level = 60;
    private const string AtLevel = "n=60&t=60";
    private const string AboveLevel = "n=61&t=61";

    // A small complete run.
    private const string Small = "n=120&t=120";

    // Small caps for the tests that need several frames: a preview of 10 periods, a hold of 20, a
    // refill of 40.
    private static FillPolicy SmallPolicy() => new(10, 20, 40);

    private static Seed FakeNewSeed(uint value) =>
        Seed.New(bytes => BinaryPrimitives.WriteUInt32LittleEndian(bytes, value));

    private static FillPolicy Policy() =>
        new(Lab09Session.PreviewItemsPerFrame, Lab09Session.HoldItemsPerFrame, Lab09Session.RefillItemsPerFrame);

    // Frames 16 ms apart until the result is final (at most limit frames); returns the last.
    private static LabFrameFill FramesUntilFinal(Lab09Session session, FillPolicy policy, ref double timestampMs, int limit = 200)
    {
        LabFrameFill fill = default;
        for (var i = 0; i < limit; i++)
        {
            timestampMs += 16;
            fill = session.Refresh(policy, timestampMs);
            fill.View.ShouldNotBe(FillView.Provisional);
            if (fill.View == FillView.Final)
            {
                return fill;
            }
        }

        return fill;
    }

    // The exact result: a new run with the session's final inputs.
    private static Lab09Snapshot Fresh(Lab09Session session) =>
        new Lab09Run(session.Parameters, session.Seed).Snapshot(session.Playback.Progress);

    private static void ShouldEqualEstimate(Estimate shown, Estimate fresh)
    {
        shown.IsDefined.ShouldBe(fresh.IsDefined);
        shown.Reason.ShouldBe(fresh.Reason);
        if (fresh.IsDefined)
        {
            shown.Value.ShouldBe(fresh.Value);
        }
    }

    private static void ShouldEqualFresh(Lab09Snapshot shown, Lab09Snapshot fresh)
    {
        shown.Progress.ShouldBe(fresh.Progress);
        shown.Prefix.ShouldBe(fresh.Prefix);
        shown.Periods.ShouldBe(fresh.Periods);
        ShouldEqualEstimate(shown.Beta, fresh.Beta);
        ShouldEqualEstimate(shown.BetaStandardError, fresh.BetaStandardError);
        ShouldEqualEstimate(shown.Alpha, fresh.Alpha);
        ShouldEqualEstimate(shown.AlphaT, fresh.AlphaT);
        ShouldEqualEstimate(shown.AlphaPValue, fresh.AlphaPValue);
        shown.AlphaSignificant.ShouldBe(fresh.AlphaSignificant);
        ShouldEqualEstimate(shown.RSquared, fresh.RSquared);
        ShouldEqualEstimate(shown.SystematicVariance, fresh.SystematicVariance);
        ShouldEqualEstimate(shown.IdiosyncraticVariance, fresh.IdiosyncraticVariance);
        for (var i = 0; i < fresh.SmlBeta.Count; i++)
        {
            ShouldEqualEstimate(shown.SmlBeta[i], fresh.SmlBeta[i]);
            ShouldEqualEstimate(shown.SmlMean[i], fresh.SmlMean[i]);
        }

        shown.Theory.Beta.ShouldBe(fresh.Theory.Beta);
        shown.Theory.Alpha.ShouldBe(fresh.Theory.Alpha);
        shown.Theory.MarketRange.ShouldBe(fresh.Theory.MarketRange);
        shown.Theory.AssetRange.ShouldBe(fresh.Theory.AssetRange);
    }

    [Fact]
    public void FromLink_OpensParsedState()
    {
        var link = LabLink.Parse(
            Lab09.Definition, "v=1&s=0000abcd&mx=0.01&sx=0.05&beta=0.8&alpha=0.002&se=0.03&rf=0.004&n=240&raw=on&t=100");

        var session = Lab09Session.FromLink(En, link);

        session.Parameters.ShouldBe(new Lab09Parameters(0.01, 0.05, 0.8, 0.002, 0.03, 0.004, 240, true));
        session.Seed.ShouldBe(new Seed(0xabcd));
        session.Playback.Progress.ShouldBe(100);
        session.Playback.Max.ShouldBe(240);
        session.Playback.State.ShouldBe(PlaybackState.Paused);
        session.WorkWarningLevel.ShouldBe(Lab09.WorkWarningLevel);
        session.HasResult.ShouldBeTrue();
        session.Shown!.Snapshot.Progress.ShouldBe(100);
        session.Shown.Snapshot.Prefix.ShouldBe(100);
        session.Shown.Snapshot.Periods.ShouldBe(240);
        session.Shown.Parameters.ShouldBe(session.Parameters);
        session.HeldAxes.ShouldBeNull();
        session.Notices.ShouldBeEmpty();
    }

    [Fact]
    public void FromLink_InvalidKey_OpensDefaultWithNotice()
    {
        var link = LabLink.Parse(Lab09.Definition, "sx=0&n=60&t=10");

        var session = Lab09Session.FromLink(En, link);

        session.Parameters.MarketVolatility.ShouldBe(0.045);
        session.Parameters.Periods.ShouldBe(60);
        session.Playback.Progress.ShouldBe(10);
        session.Notices.ShouldBe(Lab09LinkNotices.For(link, En.Lab, En.Lab09));
        var notice = session.Notices.ShouldHaveSingleItem();
        notice.Kind.ShouldBe(LabNoticeKind.Rejected);
        notice.Text.ShouldContain("Market volatility sₓ (% per month)");
    }

    [Fact]
    public void Open_AtOrBelowLevel_FillsSynchronously()
    {
        var computation = new WatchedComputation();

        var session = Lab09Session.Open(En, AtLevel, computation, Level);

        session.WorkTotal.ShouldBe(Level);
        session.WorkWarningLevel.ShouldBe(Level);
        session.IsLive.ShouldBeFalse();
        computation.Ready.ShouldBe(60);
        computation.Max.ShouldBe(60);
        computation.FillRequests.ShouldBe([(60, int.MaxValue)]);
        session.HasResult.ShouldBeTrue();
        session.DrawState.ShouldBe(LabDrawState.Result);
        session.DrawPendingReason.ShouldBeNull();
        session.Complete!.Snapshot.Progress.ShouldBe(60);
        session.Shown.ShouldBeSameAs(session.Complete);
        session.ShowsWorkWarning.ShouldBeFalse();
        session.WorkWarning.ShouldBeNull();
    }

    [Fact]
    public void Open_AboveLevel_DoesNotFillSynchronously()
    {
        var computation = new WatchedComputation();

        var session = Lab09Session.Open(En, AboveLevel, computation, Level);

        session.Shown.ShouldBeNull();
        session.Complete.ShouldBeNull();
        session.HasResult.ShouldBeFalse();
        session.IsProvisional.ShouldBeFalse();
        session.Prefix.ShouldBe(0);
        session.DrawState.ShouldBe(LabDrawState.NotComputed);
        session.DrawPendingReason.ShouldBe(En.Lab.AboveLevelReason);
        computation.Retargets.ShouldBe(0);
        computation.FillRequests.ShouldBeEmpty();
        computation.Ready.ShouldBe(0);
        session.Playback.State.ShouldBe(PlaybackState.Completed);
        session.ShowsWorkWarning.ShouldBeTrue();
        session.WorkWarning.ShouldBe(En.Lab09.WorkWarning(61));

        // The theory parts are drawn with no run (rule 3).
        var theory = Lab09Theory.For(session.Parameters);
        session.Theory.Beta.ShouldBe(theory.Beta);
        session.Theory.MarketRange.ShouldBe(theory.MarketRange);
        session.Theory.AssetRange.ShouldBe(theory.AssetRange);
        session.Theory.RSquared.Value.ShouldBe(theory.RSquared.Value);
    }

    [Fact]
    public void ModelDrag_IsContinuousFillsNothingAndHoldsTheDragStartAxes()
    {
        var computation = new WatchedComputation();
        var session = Lab09Session.Open(En, Small, computation);
        var policy = Policy();
        session.Refresh(policy, 0).View.ShouldBe(FillView.Final);
        var fills = computation.FillRequests.Count;
        var timestampMs = 0.0;

        // The axes of the start state, as another drag from it holds them.
        var probe = Lab09Session.Open(En, Small);
        probe.ApplyParameter(Lab09.BetaId, 2, drag: true);
        var start = probe.HeldAxes.ShouldNotBeNull();

        foreach (var (id, value) in new[]
        {
            (Lab09.MarketMeanId, 0.01), (Lab09.MarketVolatilityId, 0.08), (Lab09.BetaId, 0.5),
            (Lab09.AlphaId, 0.005), (Lab09.IdiosyncraticVolatilityId, 0.02), (Lab09.RiskFreeId, 0.008),
        })
        {
            session.ApplyParameter(id, value, drag: true).Transition.ShouldBe(Transition.None);

            session.IsContinuousMove.ShouldBeTrue();
            session.Change.ShouldBe(FillChange.Continuous);
            session.HeldAxes.ShouldBe(start);

            // A model change keeps every computed period (R2): every frame is final and fills nothing.
            var fill = session.Refresh(policy, timestampMs += 16);
            fill.View.ShouldBe(FillView.Final);
            fill.ShownChanged.ShouldBeTrue();
            session.IsProvisional.ShouldBeFalse();
            session.Prefix.ShouldBe(120);
            computation.Ready.ShouldBe(120);
            session.Shown!.Parameters.ShouldBe(session.Parameters);
            ShouldEqualFresh(session.Shown.Snapshot, Fresh(session));
        }

        computation.FillRequests.Skip(fills).ShouldAllBe(request => request.MaxItems == 0);

        // The axes of the end state differ from the held ones: the release morphs to them.
        session.DragEnd().ShouldBeTrue();

        session.HeldAxes.ShouldBeNull();
        session.TakePendingTransition().ShouldBe(Transition.Morph);
    }

    [Fact]
    public void ModelDragEnd_IsAfterMoveAndAsksForMorphWhenAxisMoved()
    {
        var session = Lab09Session.Open(En, Small);
        session.Refresh(Policy(), 0).View.ShouldBe(FillView.Final);
        session.ApplyParameter(Lab09.MarketVolatilityId, 0.08, drag: true);
        session.HeldAxes.ShouldNotBeNull();
        session.TakePendingTransition().ShouldBe(Transition.None);

        session.DragEnd().ShouldBeTrue();

        session.Change.ShouldBe(FillChange.AfterMove);
        session.HeldAxes.ShouldBeNull();
        session.TakePendingTransition().ShouldBe(Transition.Morph);

        // A held key move releases the same way.
        session.ApplyParameter(Lab09.BetaId, 2, drag: true);
        session.SliderKeyEnd().ShouldBeTrue();
        session.Change.ShouldBe(FillChange.AfterMove);
        session.TakePendingTransition().ShouldBe(Transition.Morph);

        // A drag that ends where it began has no axes to morph to.
        var back = Lab09Session.Open(En, Small);
        back.ApplyParameter(Lab09.MarketMeanId, 0.02, drag: true);
        back.ApplyParameter(Lab09.MarketMeanId, 0.006, drag: true);
        back.DragEnd().ShouldBeTrue();
        back.HeldAxes.ShouldBeNull();
        back.TakePendingTransition().ShouldBe(Transition.None);

        // An n drag holds no axes.
        var sizes = Lab09Session.Open(En, Small);
        sizes.ApplyParameter(Lab09.PeriodsId, 60, drag: true);
        sizes.HeldAxes.ShouldBeNull();
        sizes.DragEnd().ShouldBeFalse();
        sizes.TakePendingTransition().ShouldBe(Transition.None);
    }

    [Fact]
    public void PeriodsChange_Grows()
    {
        var session = Lab09Session.Open(En, "n=120&t=60");

        session.ApplyParameter(Lab09.PeriodsId, 240).Transition.ShouldBe(Transition.Grow);
        session.ApplyParameter(Lab09.PeriodsId, 90).Transition.ShouldBe(Transition.Grow);

        session.TakePendingTransition().ShouldBe(Transition.Grow);
        session.Shown!.Snapshot.Periods.ShouldBe(90);
        session.Playback.Progress.ShouldBe(60);
        ShouldEqualFresh(session.Shown.Snapshot, Fresh(session));
    }

    [Fact]
    public void RawToggle_Morphs()
    {
        var computation = new WatchedComputation();
        var session = Lab09Session.Open(En, "n=120&t=60", computation);
        var before = session.Shown!.Snapshot;
        var fills = computation.FillRequests.Count;

        var on = session.ApplyParameter(Lab09.RawId, Lab09.On);

        on.Applied.ShouldBeTrue();
        on.Transition.ShouldBe(Transition.Morph);
        session.TakePendingTransition().ShouldBe(Transition.Morph);
        session.Shown!.Parameters.ShowRaw.ShouldBeTrue();
        computation.FillRequests.Skip(fills).ShouldAllBe(request => request.Target <= computation.Ready);
        ShouldEqualFresh(session.Shown.Snapshot, before);

        session.ApplyParameter(Lab09.RawId, Lab09.Off).Transition.ShouldBe(Transition.Morph);
        session.Shown!.Parameters.ShowRaw.ShouldBeFalse();
    }

    [Fact]
    public void ModelValueTyped_Morphs()
    {
        var computation = new WatchedComputation();
        var session = Lab09Session.Open(En, "n=120&t=60", computation);
        var fills = computation.FillRequests.Count;

        foreach (var (id, text) in new[]
        {
            (Lab09.MarketMeanId, "1"), (Lab09.MarketVolatilityId, "6"), (Lab09.BetaId, "0.7"),
            (Lab09.AlphaId, "0.3"), (Lab09.IdiosyncraticVolatilityId, "2"), (Lab09.RiskFreeId, "0.5"),
        })
        {
            var change = session.ApplyTypedValue(id, text);

            change.Applied.ShouldBeTrue(id);
            change.Transition.ShouldBe(Transition.Morph, id);
            session.TakePendingTransition().ShouldBe(Transition.Morph, id);
        }

        // The same draws under new model values: no period is computed again.
        computation.FillRequests.Skip(fills).ShouldAllBe(request => request.Target <= computation.Ready);
        session.Playback.Progress.ShouldBe(60);
        session.Parameters.ShouldBe(new Lab09Parameters(0.01, 0.06, 0.7, 0.003, 0.02, 0.005, 120, false));
        ShouldEqualFresh(session.Shown!.Snapshot, Fresh(session));
    }

    [Fact]
    public void SeedChange_CrossFadesAndKeepsProgress()
    {
        var session = Lab09Session.Open(En, "n=120&t=60");

        var seed = session.ApplySeed(FakeNewSeed(0x12345678));

        seed.Transition.ShouldBe(Transition.CrossFade);
        session.TakePendingTransition().ShouldBe(Transition.CrossFade);
        session.Seed.ShouldBe(new Seed(0x12345678));
        session.Playback.Progress.ShouldBe(60);
        session.Shown!.Snapshot.Progress.ShouldBe(60);
        ShouldEqualFresh(session.Shown.Snapshot, Fresh(session));
    }

    [Fact]
    public void Reopen_ClearsHeldAxes()
    {
        var session = Lab09Session.Open(En, Small);
        session.ApplyParameter(Lab09.BetaId, 2, drag: true);
        session.HeldAxes.ShouldNotBeNull();

        session.Reopen("beta=2&n=60").ShouldBeTrue();

        session.HeldAxes.ShouldBeNull();
        session.Change.ShouldBe(FillChange.Discrete);
    }

    [Fact]
    public void PeriodsDrag_Holds()
    {
        var computation = new WatchedComputation();
        var session = Lab09Session.Open(En, "n=12&t=12", computation);
        var policy = SmallPolicy();
        session.Refresh(policy, 0).View.ShouldBe(FillView.Final);
        var before = session.Shown;
        var timestampMs = 0.0;

        foreach (var n in new[] { 60, 120 })
        {
            var change = session.ApplyParameter(Lab09.PeriodsId, n, drag: true);
            session.Playback.Seek(n);

            change.Transition.ShouldBe(Transition.None);
            session.IsContinuousMove.ShouldBeFalse();
            session.Change.ShouldBe(FillChange.Held);
            session.HeldAxes.ShouldBeNull();
            session.Refresh(policy, timestampMs += 16).View.ShouldBe(FillView.Hold);
            session.Shown.ShouldBeSameAs(before);

            // The rung is drawn once it is ready, while the drag goes on.
            FramesUntilFinal(session, policy, ref timestampMs).View.ShouldBe(FillView.Final);
            session.Change.ShouldBe(FillChange.Held);
            session.Shown!.Parameters.Periods.ShouldBe(n);
            session.Shown.Snapshot.Progress.ShouldBe(n);
            ShouldEqualFresh(session.Shown.Snapshot, Fresh(session));
            before = session.Shown;
        }

        // One item per period (R2): a hold frame fills at most 20 periods.
        computation.FillRequests.Skip(1).ShouldAllBe(request => request.MaxItems <= 20);
        session.DragEnd().ShouldBeFalse();
        session.Change.ShouldBe(FillChange.Discrete);
    }

    [Fact]
    public void Playback_OneX_AddsSixPeriodsPerSecond()
    {
        var session = Lab09Session.Open(En, "n=120");
        session.Playback.Speed.ShouldBe(1);
        session.Playback.Play().ShouldBeTrue();

        var added = session.Advance(0);
        for (var timestampMs = 10.0; timestampMs <= 2_000; timestampMs += 10)
        {
            added += session.Advance(timestampMs);
        }

        Lab09Session.PeriodsPerSecond.ShouldBe(6);
        added.ShouldBe(12);
        session.Playback.Progress.ShouldBe(12);
    }

    [Fact]
    public void Preset_SetsBetaAlphaAndIdiosyncraticKeepsTheRest()
    {
        var session = Lab09Session.Open(
            En, "s=0000abcd&mx=0.01&sx=0.05&beta=2&alpha=0.004&se=0.09&rf=0.005&n=240&raw=on&t=100");

        var change = session.ApplyPreset("defensive");

        change.Transition.ShouldBe(Transition.Morph);
        session.Parameters.ShouldBe(new Lab09Parameters(0.01, 0.05, 0.6, 0, 0.03, 0.005, 240, true));
        session.Seed.ShouldBe(new Seed(0xabcd));
        session.Playback.Progress.ShouldBe(100);
    }

    [Fact]
    public void TryThis_End_SetsProgressToNewN()
    {
        var session = Lab09Session.Open(En, "n=120&t=10");

        session.ApplyTryThis("try-one-year").Applied.ShouldBeTrue();

        session.Parameters.ShouldBe(new Lab09Parameters(0.006, 0.045, 1.2, 0, 0.05, 0.0025, 12, false));
        session.Playback.Max.ShouldBe(12);
        session.Playback.Progress.ShouldBe(12);
        session.Playback.State.ShouldBe(PlaybackState.Completed);
    }

    [Fact]
    public void TypedValue_OutOfRange_IsRefusedKeepingLastValid()
    {
        var session = Lab09Session.Open(En, "mx=0.01&beta=0.8&n=120");

        var marketMean = session.ApplyTypedValue(Lab09.MarketMeanId, "5");
        var beta = session.ApplyTypedValue(Lab09.BetaId, "4");
        var idiosyncratic = session.ApplyTypedValue(Lab09.IdiosyncraticVolatilityId, "-1");
        var periods = session.ApplyTypedValue(Lab09.PeriodsId, "2.5");
        var largePeriods = session.ApplyTypedValue(Lab09.PeriodsId, "2001");
        var unparsed = session.ApplyTypedValue(Lab09.MarketVolatilityId, "abc");

        marketMean.Applied.ShouldBeFalse();
        marketMean.Message.ShouldBe(En.Lab.RangeMessage("mₓ", -2, 3, "%"));
        beta.Applied.ShouldBeFalse();
        beta.Message.ShouldBe(En.Lab.RangeMessage("β", -1, 3));
        idiosyncratic.Applied.ShouldBeFalse();
        idiosyncratic.Message.ShouldBe(En.Lab.RangeMessage("s_ε", 0, 10, "%"));
        periods.Applied.ShouldBeFalse();
        periods.Message.ShouldBe(En.Lab.WholeNumberMessage("n", 3, 2_000));
        largePeriods.Applied.ShouldBeFalse();
        largePeriods.Message.ShouldBe(En.Lab.WholeNumberMessage("n", 3, 2_000));
        unparsed.Applied.ShouldBeFalse();
        unparsed.Message.ShouldBe(En.Lab.NumberMessage("sₓ", 1, 10, "%"));
        session.Parameters.ShouldBe(new Lab09Parameters(0.01, 0.045, 0.8, 0, 0.05, 0.0025, 120, false));
    }

    [Fact]
    public void TypedValue_Percent_StoresFractionAndRefusesInPercent()
    {
        var session = Lab09Session.Open(En, "n=120");

        var marketMean = session.ApplyTypedValue(Lab09.MarketMeanId, "0.6");
        var riskFree = session.ApplyTypedValue(Lab09.RiskFreeId, "0.25");
        var alpha = session.ApplyTypedValue(Lab09.AlphaId, "-1.5");

        marketMean.Applied.ShouldBeTrue();
        riskFree.Applied.ShouldBeTrue();
        alpha.Applied.ShouldBeTrue();
        session.Parameters.MarketMean.ShouldBe(0.006);
        session.Parameters.RiskFree.ShouldBe(0.0025);
        session.Parameters.Alpha.ShouldBe(-0.015);
        session.CanonicalQuery.ShouldContain("alpha=-0.015");

        // "1.5" is 1.5 %, inside R_f's 0..1 % only as a fraction would be: refused in percent.
        var tooHigh = session.ApplyTypedValue(Lab09.RiskFreeId, "1.5");

        tooHigh.Applied.ShouldBeFalse();
        tooHigh.Message.ShouldBe(En.Lab.RangeMessage("R_f", 0, 1, "%"));
        tooHigh.Message.ShouldBe(Lab09Controls.Spec(Lab09.RiskFreeId).RangeMessage(En.Lab, "R_f", 0, 0.01));
        session.Parameters.RiskFree.ShouldBe(0.0025);
    }

    [Fact]
    public void TypedValue_TrailingPercent_IsAccepted()
    {
        var session = Lab09Session.Open(En, "n=120");

        session.ApplyTypedValue(Lab09.MarketMeanId, "0.6 %").Applied.ShouldBeTrue();
        session.Parameters.MarketMean.ShouldBe(0.006);
        session.ApplyTypedValue(Lab09.MarketVolatilityId, "5%").Applied.ShouldBeTrue();
        session.Parameters.MarketVolatility.ShouldBe(0.05);

        // Any other unit is not a number.
        var other = session.ApplyTypedValue(Lab09.MarketMeanId, "0.6 bp");

        other.Applied.ShouldBeFalse();
        other.Message.ShouldBe(En.Lab.NumberMessage("mₓ", -2, 3, "%"));
    }

    [Fact]
    public void TypedValue_CommaWithPercent_GetsCommaDecimalMessage()
    {
        var session = Lab09Session.Open(En, "n=120");

        var withUnit = session.ApplyTypedValue(Lab09.MarketMeanId, "0,6 %");
        var withoutUnit = session.ApplyTypedValue(Lab09.AlphaId, "0,3");

        withUnit.Applied.ShouldBeFalse();
        withUnit.Message.ShouldBe(En.Lab.CommaDecimalMessage);
        withoutUnit.Applied.ShouldBeFalse();
        withoutUnit.Message.ShouldBe(En.Lab.CommaDecimalMessage);
        session.Parameters.MarketMean.ShouldBe(0.006);
    }

    [Fact]
    public void CanonicalQuery_IsLabLinkFormatOfCurrentState()
    {
        var session = Lab09Session.Open(En, "s=0badcafe&mx=0.01&beta=0.8&n=60&raw=on&t=10");

        session.CanonicalQuery.ShouldBe(LabLink.Format(Lab09.Definition, session.Values, session.Seed, 10));
        session.CanonicalQuery.ShouldBe("v=1&s=0badcafe&mx=0.01&beta=0.8&n=60&raw=on&t=10");
    }

    [Fact]
    public void ShareUrl_IsAbsoluteLab09Link()
    {
        var session = Lab09Session.Open(En, "s=12345678&n=60&t=30");

        session.ShareUrl(BaseUri).ShouldBe(
            "https://quant.example/labs/sharpe-and-the-capm?v=1&s=12345678&n=60&t=30");
        session.ShareUrl("https://quant.example").ShouldBe(session.ShareUrl(BaseUri));
    }

    [Fact]
    public void ComputationError_SetsFailedAndKeepsLastSnapshot()
    {
        var computation = new WatchedComputation();
        var session = Lab09Session.Open(En, "n=120&t=60", computation);
        var last = session.Complete;
        computation.ThrowOnFill = true;

        session.ApplyParameter(Lab09.PeriodsId, 240);

        session.Complete.ShouldBeSameAs(last);
        session.Shown.ShouldBeSameAs(last);
        session.Playback.State.ShouldBe(PlaybackState.Failed);
        session.Playback.FailureReason.ShouldBe(Lab09Session.ComputationErrorReason);
        session.Playback.Progress.ShouldBe(60);
        session.IsPartial.ShouldBeTrue();
        session.LastError.ShouldBeOfType<InvalidOperationException>();
    }

    [Fact]
    public void ItemsPerUnit_IsOne()
    {
        var computation = new WatchedComputation();
        var session = Lab09Session.Open(En, "n=120&t=120", computation);
        session.ApplySeed(FakeNewSeed(3));

        // 120 periods = 120 items, below the hold cap: the plan's cap is the remaining items.
        session.Refresh(Policy(), 0).View.ShouldBe(FillView.Final);

        computation.FillRequests[^1].ShouldBe((120, 120));

        session.ApplyParameter(Lab09.PeriodsId, 240);
        session.Playback.Seek(240);
        session.ApplySeed(FakeNewSeed(4));
        session.Refresh(Policy(), 16).View.ShouldBe(FillView.Final);

        computation.FillRequests[^1].ShouldBe((240, 240));
    }

    [Fact]
    public void Caps_AreTheDecidedValues()
    {
        var maxPeriods = (int)Lab09.Definition.Parameter(Lab09.PeriodsId).Max;

        maxPeriods.ShouldBe(2_000);
        Lab09Session.PreviewItemsPerFrame.ShouldBe(2_000);
        Lab09Session.HoldItemsPerFrame.ShouldBe(2_000);
        Lab09Session.RefillItemsPerFrame.ShouldBe(Lab09Session.HoldItemsPerFrame);
        Lab09Session.HoldItemsPerFrame.ShouldBeGreaterThanOrEqualTo(maxPeriods);
    }

    // The default computation, watched: every fill request, failures on demand, and an optional
    // limit on the periods one fill adds, so a small run takes several frames to fill.
    internal sealed class WatchedComputation : ILab09Computation
    {
        private readonly Lab09RunComputation _inner = new();

        public bool ThrowOnFill { get; set; }

        public int? MaxPeriodsPerFill { get; set; }

        public int Retargets { get; private set; }

        public List<(int Target, int MaxItems)> FillRequests { get; } = [];

        public int Ready => _inner.Ready;

        public int Max => _inner.Max;

        public void Retarget(Lab09Parameters parameters, Seed seed)
        {
            Retargets++;
            _inner.Retarget(parameters, seed);
        }

        public int Fill(int target, int maxItems)
        {
            FillRequests.Add((target, maxItems));
            if (ThrowOnFill)
            {
                throw new InvalidOperationException("Simulated fill failure.");
            }

            var limited = MaxPeriodsPerFill is { } most ? Math.Min(target, _inner.Ready + most) : target;
            return _inner.Fill(limited, maxItems);
        }

        public Lab09Snapshot Snapshot(int progress) => _inner.Snapshot(progress);

        public Lab09Snapshot Provisional(int progress) => _inner.Provisional(progress);

        public double MarketExcess(int period) => _inner.MarketExcess(period);

        public double AssetExcess(int period) => _inner.AssetExcess(period);
    }
}
