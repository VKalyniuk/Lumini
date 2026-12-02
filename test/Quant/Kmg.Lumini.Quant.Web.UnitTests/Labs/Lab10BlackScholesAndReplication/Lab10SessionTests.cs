using System.Buffers.Binary;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// A LAB10 session on the Price and Monte Carlo tabs (spec Q-035, task 3) and on Hedging (spec
// Q-036, task 3): the hooks table, the caps, the held axes, each tab's remembered progress, the
// transitions, the rules, the level seams and Try this per tab. Sizes stay small (N <= 1 000,
// M <= 50, T <= 0.25) or the defaults; the above-level state is reached through injected levels.
public class Lab10SessionTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private const string BaseUri = "https://quant.example/";

    // The injected level: N = 500 sits exactly at it; 501 is above.
    private const int Level = 500;
    private const string AtLevel = "tab=monte-carlo&paths=500";
    private const string AboveLevel = "tab=monte-carlo&paths=501&t=501";

    // A small complete Monte Carlo run.
    private const string Small = "tab=monte-carlo&paths=200&t=200";

    // A small complete Hedging run: M = 20 paths over T = 0.25, 63 steps, at step 50.
    private const string SmallHedge = "tab=hedging&hpaths=20&maturity=0.25&t=50";

    private const int Price = (int)Lab10Tab.Price;
    private const int MonteCarlo = (int)Lab10Tab.MonteCarlo;
    private const int Hedging = (int)Lab10Tab.Hedging;

    // Small caps for the tests that need several frames at small sizes: a preview of 50 paths, a
    // hold of 100, a refill of 200.
    private static FillPolicy SmallPolicy() => new(50, 100, 200);

    private static FillPolicy Policy() =>
        new(Lab10Session.PreviewItemsPerFrame, Lab10Session.HoldItemsPerFrame, Lab10Session.RefillItemsPerFrame);

    private static Seed FakeNewSeed(uint value) =>
        Seed.New(bytes => BinaryPrimitives.WriteUInt32LittleEndian(bytes, value));

    // Frames 16 ms apart until the result is final (at most limit frames); returns the last.
    private static LabFrameFill FramesUntilFinal(Lab10Session session, FillPolicy policy, ref double timestampMs, int limit = 200)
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

    // A live session with a complete first frame.
    private static Lab10Session Live(string? query, WatchedComputation? computation = null, FillPolicy? policy = null)
    {
        var session = Lab10Session.Open(En, query, computation);
        session.Refresh(policy ?? Policy(), 0).View.ShouldBe(FillView.Final);
        return session;
    }

    // The exact result: a new run with the session's final inputs.
    private static Lab10Snapshot Fresh(Lab10Session session) =>
        new Lab10Run(session.Parameters, session.Seed).Snapshot(session.Playback.Progress);

    private static void ShouldEqualEstimate(Estimate shown, Estimate fresh)
    {
        shown.IsDefined.ShouldBe(fresh.IsDefined);
        shown.Reason.ShouldBe(fresh.Reason);
        if (fresh.IsDefined)
        {
            shown.Value.ShouldBe(fresh.Value);
        }
    }

    // Lab10Pricing's Estimate members compare by reference, so the pricing is compared member by member.
    private static void ShouldEqualPricing(Lab10Pricing shown, Lab10Pricing fresh)
    {
        shown.Price.ShouldBe(fresh.Price);
        shown.CallPrice.ShouldBe(fresh.CallPrice);
        shown.PutPrice.ShouldBe(fresh.PutPrice);
        shown.ParityDifference.ShouldBe(fresh.ParityDifference);
        shown.SpotRange.ShouldBe(fresh.SpotRange);
        ShouldEqualEstimate(shown.Delta, fresh.Delta);
        ShouldEqualEstimate(shown.Gamma, fresh.Gamma);
        ShouldEqualEstimate(shown.Vega, fresh.Vega);
        ShouldEqualEstimate(shown.Theta, fresh.Theta);
    }

    private static void ShouldEqualFresh(Lab10Snapshot shown, Lab10Snapshot fresh)
    {
        shown.Tab.ShouldBe(fresh.Tab);
        shown.Progress.ShouldBe(fresh.Progress);
        shown.Prefix.ShouldBe(fresh.Prefix);
        ShouldEqualPricing(shown.Pricing, fresh.Pricing);
        if (fresh.Hedge is { } hedge)
        {
            var actualHedge = shown.Hedge.ShouldNotBeNull();
            actualHedge.Time.ShouldBe(hedge.Time);
            actualHedge.RebalancesSoFar.ShouldBe(hedge.RebalancesSoFar);
            ShouldEqualEstimate(actualHedge.MeanError, hedge.MeanError);
            ShouldEqualEstimate(actualHedge.ErrorStandardDeviation, hedge.ErrorStandardDeviation);
            ShouldEqualEstimate(actualHedge.ErrorStandardError, hedge.ErrorStandardError);
            actualHedge.Errors.Counts.ToArray().ShouldBe(hedge.Errors.Counts.ToArray());
        }
        else
        {
            shown.Hedge.ShouldBeNull();
        }

        if (fresh.MonteCarlo is not { } expected)
        {
            shown.MonteCarlo.ShouldBeNull();
            return;
        }

        var actual = shown.MonteCarlo.ShouldNotBeNull();
        ShouldEqualEstimate(actual.Estimate, expected.Estimate);
        ShouldEqualEstimate(actual.StandardError, expected.StandardError);
        ShouldEqualEstimate(actual.Error, expected.Error);
        ShouldEqualEstimate(actual.ErrorInStandardErrors, expected.ErrorInStandardErrors);
        actual.InTheMoney.ShouldBe(expected.InTheMoney);
        actual.Terminal.Counts.ToArray().ShouldBe(expected.Terminal.Counts.ToArray());
        actual.Terminal.Below.ShouldBe(expected.Terminal.Below);
        actual.Terminal.Above.ShouldBe(expected.Terminal.Above);
    }

    private static bool HasKey(string query, string key) =>
        query.Split('&').Any(pair => pair.StartsWith(key + "=", StringComparison.Ordinal));

    // The six names every session shares with Lab08SessionTests.

    [Fact]
    public void FromLink_OpensParsedState()
    {
        var link = LabLink.Parse(
            Lab10.Definition,
            "s=0000abcd&tab=monte-carlo&type=put&s0=120&strike=110&maturity=0.5&rate=0.05&sigma=0.3&mu=0.1&paths=500"
            + "&measure=p&t=200");

        var session = Lab10Session.FromLink(En, link);

        session.Tab.ShouldBe(Lab10Tab.MonteCarlo);
        session.Parameters.Type.ShouldBe(OptionType.Put);
        session.Parameters.Spot.ShouldBe(120);
        session.Parameters.Strike.ShouldBe(110);
        session.Parameters.Maturity.ShouldBe(0.5);
        session.Parameters.Rate.ShouldBe(0.05);
        session.Parameters.Volatility.ShouldBe(0.3);
        session.Parameters.Drift.ShouldBe(0.1);
        session.Parameters.Paths.ShouldBe(500);
        session.Parameters.Measure.ShouldBe(Lab10Measure.P);
        session.Seed.ShouldBe(new Seed(0xabcd));
        session.HasProgress.ShouldBeTrue();
        session.Playback.Progress.ShouldBe(200);
        session.Playback.Max.ShouldBe(500);
        session.Playback.State.ShouldBe(PlaybackState.Paused);
        session.WorkWarningLevel.ShouldBe(Lab10.MonteCarloWorkWarningLevel);
        session.HasResult.ShouldBeTrue();
        session.Shown!.Snapshot.Tab.ShouldBe(Lab10Tab.MonteCarlo);
        session.Shown.Snapshot.Progress.ShouldBe(200);
        session.Shown.Snapshot.Prefix.ShouldBe(200);
        session.Shown.Parameters.ShouldBe(session.Parameters);
        session.HeldAxes.ShouldBeNull();
        session.Notices.ShouldBeEmpty();
        ShouldEqualFresh(session.Shown.Snapshot, Fresh(session));
    }

    [Fact]
    public void FromLink_InvalidKey_OpensDefaultWithNotice()
    {
        var link = LabLink.Parse(Lab10.Definition, "sigma=5&tab=monte-carlo&paths=300&t=10");

        var session = Lab10Session.FromLink(En, link);

        session.Parameters.Volatility.ShouldBe(0.2);
        session.Parameters.Paths.ShouldBe(300);
        session.Playback.Progress.ShouldBe(10);
        session.Notices.ShouldBe(Lab10LinkNotices.For(link, En.Lab, En.Lab10));
        var notice = session.Notices.ShouldHaveSingleItem();
        notice.Kind.ShouldBe(LabNoticeKind.Rejected);
        notice.Text.ShouldContain("Volatility σ (%)");
    }

    [Fact]
    public void Open_AtOrBelowLevel_FillsSynchronously()
    {
        var computation = new WatchedComputation();

        var session = Lab10Session.Open(En, AtLevel + "&t=500", computation, Level);

        session.WorkTotal.ShouldBe(Level);
        session.WorkWarningLevel.ShouldBe(Level);
        session.IsLive.ShouldBeFalse();
        computation.Ready.ShouldBe(500);
        computation.Max.ShouldBe(500);
        computation.FillRequests.ShouldBe([(500, int.MaxValue)]);
        session.HasResult.ShouldBeTrue();
        session.DrawState.ShouldBe(LabDrawState.Result);
        session.DrawPendingReason.ShouldBeNull();
        session.Complete!.Snapshot.Progress.ShouldBe(500);
        session.Shown.ShouldBeSameAs(session.Complete);
    }

    [Fact]
    public void Open_AboveLevel_DoesNotFillSynchronously()
    {
        var computation = new WatchedComputation();

        var session = Lab10Session.Open(En, AboveLevel, computation, Level);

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
    }

    [Fact]
    public void HasResult_FalseUntilFirstCompleteFrame()
    {
        // 50 paths a fill: the first result takes several frames.
        var session = Lab10Session.Open(En, AboveLevel, new WatchedComputation { MaxPathsPerFill = 50 }, Level);
        var policy = Policy();
        session.ApplySeed(FakeNewSeed(9));
        var timestampMs = 0.0;
        var holds = 0;

        LabFrameFill fill = default;
        for (var i = 0; i < 200; i++)
        {
            fill = session.Refresh(policy, timestampMs += 16);
            if (fill.View == FillView.Final)
            {
                break;
            }

            holds++;
            fill.View.ShouldBeOneOf(FillView.Hold, FillView.Updating);
            session.HasResult.ShouldBeFalse();
            session.Shown.ShouldBeNull();
            session.DrawState.ShouldBe(LabDrawState.Computing);
            session.DrawPendingReason.ShouldBe(En.Lab.Computing);
        }

        holds.ShouldBeGreaterThan(0);
        fill.View.ShouldBe(FillView.Final);
        fill.ShownChanged.ShouldBeTrue();
        session.HasResult.ShouldBeTrue();
        session.Shown!.Snapshot.Progress.ShouldBe(501);

        // The first complete frame is drawn with no morph: the seed's cross-fade was dropped.
        session.TakePendingTransition().ShouldBe(Transition.None);
    }

    [Fact]
    public void ComputationError_SetsFailedAndKeepsLastSnapshot()
    {
        var computation = new WatchedComputation();
        var session = Lab10Session.Open(En, "tab=monte-carlo&paths=100&t=50", computation);
        var last = session.Complete;
        computation.ThrowOnFill = true;

        session.ApplyParameter(Lab10.PathsId, 200);

        session.Complete.ShouldBeSameAs(last);
        session.Shown.ShouldBeSameAs(last);
        session.Playback.State.ShouldBe(PlaybackState.Failed);
        session.Playback.FailureReason.ShouldBe(Lab10Session.ComputationErrorReason);
        session.Playback.Progress.ShouldBe(50);
        session.IsPartial.ShouldBeTrue();
        session.LastError.ShouldBeOfType<InvalidOperationException>();
    }

    // The Hedging tab opens from a link (spec Q-036: DEC-299's override removed).

    [Fact]
    public void FromLink_HedgingTab_OpensHedging()
    {
        var link = LabLink.Parse(
            Lab10.Definition,
            "s=0000abcd&tab=hedging&s0=120&sigma=0.3&paths=500&hpaths=20&maturity=0.25&rebal=daily&t=50");

        var session = Lab10Session.FromLink(En, link);

        session.Tab.ShouldBe(Lab10Tab.Hedging);
        session.Values.ShouldBe(link.Values);
        session.Parameters.Spot.ShouldBe(120);
        session.Parameters.HedgePaths.ShouldBe(20);
        session.Parameters.Rebalancing.ShouldBe(Lab10Rebalancing.Daily);
        session.Seed.ShouldBe(new Seed(0xabcd));
        session.Notices.ShouldBeEmpty();
        session.HasProgress.ShouldBeTrue();
        session.Playback.Max.ShouldBe(63);
        session.Playback.Progress.ShouldBe(50);
        session.Shown!.Snapshot.Tab.ShouldBe(Lab10Tab.Hedging);
        session.Shown.Snapshot.Hedge!.Progress.ShouldBe(50);
        ShouldEqualFresh(session.Shown.Snapshot, Fresh(session));
        session.CanonicalQuery.ShouldContain("tab=hedging");
        session.CanonicalQuery.ShouldEndWith("&t=50");
    }

    [Fact]
    public void Reopen_HedgingTab_OpensHedging()
    {
        var session = Lab10Session.Open(
            En, "tab=monte-carlo&paths=100&t=10", workWarningLevel: 300, hedgeWorkWarningLevel: 200);

        session.Reopen("tab=hedging&strike=150&hpaths=10&maturity=0.1&cost=0.005&t=20").ShouldBeTrue();

        session.Tab.ShouldBe(Lab10Tab.Hedging);
        session.Parameters.Strike.ShouldBe(150);
        session.Parameters.HedgePaths.ShouldBe(10);
        session.Parameters.Cost.ShouldBe(0.005);
        session.Notices.ShouldBeEmpty();
        session.HasProgress.ShouldBeTrue();
        session.Playback.Max.ShouldBe(25);
        session.Playback.Progress.ShouldBe(20);
        session.TakePendingTransition().ShouldBe(Transition.CrossFade);
        session.CanonicalQuery.ShouldContain("tab=hedging");

        // Both injected levels are kept: 10 x 25 = 250 path-steps are above the hedge level 200.
        session.WorkWarningLevel.ShouldBe(300);
        session.HedgeWorkWarningLevel.ShouldBe(200);
        session.ShowsWorkWarning.ShouldBeTrue();
        session.WorkWarning.ShouldBe(En.Lab10.HedgeWorkWarning(10, 25));
    }

    [Fact]
    public void SizeOf_IsProgressMaxOfOrRunMaxInEveryListedState()
    {
        // Levels 1: nothing on Monte Carlo or Hedging is computed, so the 20 000-path and 500-path items stay cheap.
        var counts = new Dictionary<string, int> { ["price"] = 8, ["monte-carlo"] = 8, ["hedging"] = 9 };
        var all = new List<Lab10Session>();
        foreach (var (tab, count) in counts)
        {
            var query = $"tab={tab}";
            var states = new List<Lab10Session> { Lab10Session.Open(
                En, query, workWarningLevel: 1, hedgeWorkWarningLevel: 1) };
            foreach (var preset in Lab10.Definition.Presets)
            {
                var session = Lab10Session.Open(En, query, workWarningLevel: 1, hedgeWorkWarningLevel: 1);
                session.ApplyPreset(preset.Id);
                states.Add(session);
            }

            foreach (var tryThis in Lab10Session.Open(
                En, query, workWarningLevel: 1, hedgeWorkWarningLevel: 1).TryThisOffered)
            {
                var session = Lab10Session.Open(En, query, workWarningLevel: 1, hedgeWorkWarningLevel: 1);
                session.ApplyTryThis(tryThis.Id);
                states.Add(session);
            }

            states.Count.ShouldBe(count, tab);
            all.AddRange(states);
        }

        // The disabled Hedging states: T = 0, sigma = 0, both, and sigma reaching 0 from a live state.
        foreach (var query in new[] { "tab=hedging&maturity=0", "tab=hedging&sigma=0", "tab=hedging&maturity=0&sigma=0" })
        {
            all.Add(Lab10Session.Open(En, query, workWarningLevel: 1, hedgeWorkWarningLevel: 1));
        }

        var reached = Lab10Session.Open(En, SmallHedge);
        reached.ApplyParameter(Lab10.VolatilityId, 0);
        all.Add(reached);

        foreach (var session in all)
        {
            var bound = Lab10.Definition.ProgressMaxOf(session.Values);
            session.Playback.Max.ShouldBe(bound ?? (session.Tab == Lab10Tab.Hedging ? 0 : 1));
            session.HasProgress.ShouldBe(bound is not null);
            session.Playback.Max.ShouldBe(session.Tab switch
            {
                Lab10Tab.MonteCarlo => session.Parameters.Paths,
                Lab10Tab.Hedging when session.Parameters.Maturity > 0 && session.Parameters.Volatility > 0
                    => Lab10.HedgeSteps(session.Parameters.Maturity),
                Lab10Tab.Hedging => 0,
                _ => 1,
            });
        }

        all.Count(s => s.Tab == Lab10Tab.Hedging && !s.HasProgress).ShouldBe(4);
    }

    [Fact]
    public void TryThis_OffersOnlyActiveTabsItems()
    {
        var session = Lab10Session.Open(En, "tab=hedging", workWarningLevel: 1, hedgeWorkWarningLevel: 1);

        session.TryThisOffered.Select(t => t.Id)
            .ShouldBe(["try-hedge-weekly", "try-hedge-daily", "try-wrong-hedge-volatility", "try-costs"]);

        session.ApplyParameter(Lab10.TabId, Price);

        session.TryThisOffered.Select(t => t.Id).ShouldBe(["try-mu-moves-nothing", "try-near-expiry", "try-parity"]);

        session.ApplyParameter(Lab10.TabId, MonteCarlo);

        session.TryThisOffered.Select(t => t.Id)
            .ShouldBe(["try-monte-carlo-converges", "try-wrong-measure", "try-deep-out-of-the-money"]);
        Lab10.Definition.TryThis.Count.ShouldBe(10);
        foreach (var tab in new[] { Price, MonteCarlo, Hedging })
        {
            session.ApplyParameter(Lab10.TabId, tab);
            session.TryThisOffered.ShouldAllBe(t => (int)t.Values[Lab10.TabId] == tab);
        }
    }

    [Fact]
    public void TryThis_OnHedging_OffersTheFourHedgingItems()
    {
        var session = Lab10Session.Open(En, "tab=hedging", workWarningLevel: 1, hedgeWorkWarningLevel: 1);
        var offered = session.TryThisOffered.Select(t => t.Id).ToList();

        offered.ShouldBe(["try-hedge-weekly", "try-hedge-daily", "try-wrong-hedge-volatility", "try-costs"]);
        foreach (var id in offered)
        {
            var tried = Lab10Session.Open(
                En, "tab=hedging&hpaths=20&rebal=quarterly", workWarningLevel: 1, hedgeWorkWarningLevel: 1);

            tried.ApplyTryThis(id).Applied.ShouldBeTrue(id);

            tried.Tab.ShouldBe(Lab10Tab.Hedging, id);
            tried.Parameters.HedgePaths.ShouldBe(100, id);
            tried.Parameters.Maturity.ShouldBe(1, id);
            tried.Playback.Max.ShouldBe(252, id);
            tried.Playback.Progress.ShouldBe(252, id);
            tried.Playback.State.ShouldBe(PlaybackState.Completed, id);
            tried.TryThisOffered.Select(t => t.Id).ShouldBe(offered, id);
            var parameters = tried.Parameters;
            (parameters.Rebalancing, parameters.OwnHedgeVolatility, parameters.Cost).ShouldBe(
                id switch
                {
                    "try-hedge-weekly" => (Lab10Rebalancing.Weekly, false, 0.0),
                    "try-hedge-daily" => (Lab10Rebalancing.Daily, false, 0.0),
                    "try-wrong-hedge-volatility" => (Lab10Rebalancing.Weekly, true, 0.0),
                    _ => (Lab10Rebalancing.Daily, false, 0.005),
                },
                id);
        }
    }

    [Fact]
    public void ApplyTypedValue_Percent_StoresFraction()
    {
        var session = Lab10Session.Open(En, null);

        session.ApplyTypedValue(Lab10.RateId, "3.1").Applied.ShouldBeTrue();
        session.ApplyTypedValue(Lab10.VolatilityId, "25").Applied.ShouldBeTrue();
        session.ApplyTypedValue(Lab10.DriftId, "-5 %").Applied.ShouldBeTrue();

        session.Parameters.Rate.ShouldBe(0.031);
        session.Parameters.Volatility.ShouldBe(0.25);
        session.Parameters.Drift.ShouldBe(-0.05);
        session.CanonicalQuery.ShouldContain("rate=0.031");

        // The spot and the maturity are typed in their own units.
        session.ApplyTypedValue(Lab10.SpotId, "120").Applied.ShouldBeTrue();
        session.ApplyTypedValue(Lab10.MaturityId, "0.5").Applied.ShouldBeTrue();
        session.Parameters.Spot.ShouldBe(120);
        session.Parameters.Maturity.ShouldBe(0.5);
    }

    [Fact]
    public void MessageFor_OutOfRange_NamesPercentBounds()
    {
        var session = Lab10Session.Open(En, "s0=80");

        var rate = session.ApplyTypedValue(Lab10.RateId, "11");
        var sigma = session.ApplyParameter(Lab10.VolatilityId, 1.5);
        var unparsed = session.ApplyTypedValue(Lab10.VolatilityId, "abc");
        var spot = session.ApplyTypedValue(Lab10.SpotId, "5");
        var paths = session.ApplyTypedValue(Lab10.PathsId, "2.5");

        rate.Applied.ShouldBeFalse();
        rate.Message.ShouldBe(Lab10Controls.Spec(Lab10.RateId).RangeMessage(En.Lab, "r", -0.02, 0.10));
        rate.Message!.ShouldContain("%");
        sigma.Applied.ShouldBeFalse();
        sigma.Message.ShouldBe(En.Lab.RangeMessage("σ", 0, 100, "%"));
        unparsed.Applied.ShouldBeFalse();
        unparsed.Message.ShouldBe(En.Lab.NumberMessage("σ", 0, 100, "%"));
        spot.Applied.ShouldBeFalse();
        spot.Message.ShouldBe(Lab10Controls.Spec(Lab10.SpotId).RangeMessage(En.Lab, "S₀", 10, 300));
        paths.Applied.ShouldBeFalse();
        paths.Message.ShouldBe(En.Lab.WholeNumberMessage("N", 1, 200_000));
        session.Parameters.Spot.ShouldBe(80);
        session.Parameters.Volatility.ShouldBe(0.2);
    }

    [Fact]
    public void PathsDragAndSeed_Hold()
    {
        var computation = new WatchedComputation();
        var session = Live(Small, computation, SmallPolicy());
        var policy = SmallPolicy();
        var before = session.Shown;
        var timestampMs = 0.0;

        // An N drag holds (DEC-46): the last frame stays until the new size is ready.
        var change = session.ApplyParameter(Lab10.PathsId, 500, drag: true);
        session.Playback.Seek(500);

        change.Transition.ShouldBe(Transition.None);
        session.IsContinuousMove.ShouldBeFalse();
        session.Change.ShouldBe(FillChange.Held);
        session.HeldAxes.ShouldBeNull();
        session.Refresh(policy, timestampMs += 16).View.ShouldBe(FillView.Hold);
        session.Shown.ShouldBeSameAs(before);
        FramesUntilFinal(session, policy, ref timestampMs).View.ShouldBe(FillView.Final);
        session.Shown!.Parameters.Paths.ShouldBe(500);
        ShouldEqualFresh(session.Shown.Snapshot, Fresh(session));
        computation.FillRequests.Skip(1).ShouldAllBe(request => request.MaxItems <= 100);
        session.DragEnd().ShouldBeFalse();
        session.Change.ShouldBe(FillChange.Discrete);

        // A typed size and a seed change hold the same way: no provisional frame.
        foreach (var apply in new Action[]
                 {
                     () => session.ApplyTypedValue(Lab10.PathsId, "800").Applied.ShouldBeTrue(),
                     () => session.ApplySeed(FakeNewSeed(4)).Transition.ShouldBe(Transition.CrossFade),
                 })
        {
            before = session.Shown;
            apply();
            session.Playback.Seek(session.Playback.Max);

            var first = session.Refresh(policy, timestampMs += 16);
            first.View.ShouldNotBe(FillView.Provisional);
            first.View.ShouldNotBe(FillView.Final);
            session.Shown.ShouldBeSameAs(before);
            FramesUntilFinal(session, policy, ref timestampMs).View.ShouldBe(FillView.Final);
            ShouldEqualFresh(session.Shown!.Snapshot, Fresh(session));
        }
    }

    [Fact]
    public void WorkWarning_AboveLevelOnMonteCarlo_IsShownNeverOnPrice()
    {
        var session = Lab10Session.Open(En, AboveLevel, workWarningLevel: Level);

        session.WorkTotal.ShouldBe(501);
        session.ShowsWorkWarning.ShouldBeTrue();
        session.WorkWarning.ShouldBe(En.Lab10.WorkWarning(501));

        session.ApplyParameter(Lab10.TabId, Price);

        session.WorkTotal.ShouldBe(1);
        session.ShowsWorkWarning.ShouldBeFalse();
        session.WorkWarning.ShouldBeNull();

        // On Price the largest N never warns; at the level, and at the defaults with the real level, neither does Monte Carlo.
        var price = Lab10Session.Open(En, "paths=200000", workWarningLevel: Level);
        price.WorkWarning.ShouldBeNull();
        price.HasResult.ShouldBeTrue();
        Lab10Session.Open(En, AtLevel, workWarningLevel: Level).WorkWarning.ShouldBeNull();
        var byDefault = Lab10Session.Open(En, "tab=monte-carlo");
        byDefault.WorkWarningLevel.ShouldBe(Lab10.MonteCarloWorkWarningLevel);
        byDefault.WorkTotal.ShouldBe(20_000);
        byDefault.WorkWarning.ShouldBeNull();
    }

    [Fact]
    public void PriceTab_HasNoProgressAndNoPlayback()
    {
        var session = Lab10Session.Open(En, "s=0000abcd&t=7");

        session.Tab.ShouldBe(Lab10Tab.Price);
        session.HasProgress.ShouldBeFalse();
        session.WorkTotal.ShouldBe(1);
        session.Playback.Max.ShouldBe(1);
        session.Playback.Progress.ShouldBe(1);
        session.Playback.State.ShouldBe(PlaybackState.Completed);
        session.Shown!.Snapshot.Tab.ShouldBe(Lab10Tab.Price);
        session.Shown.Snapshot.MonteCarlo.ShouldBeNull();
        HasKey(session.CanonicalQuery, "t").ShouldBeFalse();

        // Playback adds nothing: a stray play is re-pinned.
        session.Playback.Play();
        session.Advance(0).ShouldBe(0);
        session.Advance(1_000).ShouldBe(0);
        session.Playback.Progress.ShouldBe(1);
        session.Playback.State.ShouldBe(PlaybackState.Completed);
    }

    [Fact]
    public void MonteCarloTab_OneX_AddsAThousandPathsPerSecond()
    {
        var session = Lab10Session.Open(En, "tab=monte-carlo&paths=5000", workWarningLevel: 1);
        session.Playback.Speed.ShouldBe(1);
        session.Playback.Play().ShouldBeTrue();

        var added = session.Advance(0);
        for (var timestampMs = 10.0; timestampMs <= 2_000; timestampMs += 10)
        {
            added += session.Advance(timestampMs);
        }

        Lab10Session.PathsPerSecond.ShouldBe(1_000);
        added.ShouldBe(2_000);
        session.Playback.Progress.ShouldBe(2_000);
    }

    [Fact]
    public void TabSwitch_CrossFadesAndRestoresRememberedProgress()
    {
        var session = Lab10Session.Open(En, "tab=monte-carlo&paths=500&t=300");

        var toPrice = session.ApplyParameter(Lab10.TabId, Price);

        toPrice.Transition.ShouldBe(Transition.CrossFade);
        session.TakePendingTransition().ShouldBe(Transition.CrossFade);
        session.Tab.ShouldBe(Lab10Tab.Price);
        session.HasProgress.ShouldBeFalse();
        session.Playback.Max.ShouldBe(1);
        session.Shown!.Snapshot.Tab.ShouldBe(Lab10Tab.Price);

        var back = session.ApplyParameter(Lab10.TabId, MonteCarlo);

        back.Transition.ShouldBe(Transition.CrossFade);
        session.TakePendingTransition().ShouldBe(Transition.CrossFade);
        session.HasProgress.ShouldBeTrue();
        session.Playback.Max.ShouldBe(500);
        session.Playback.Progress.ShouldBe(300);
        session.Playback.State.ShouldBe(PlaybackState.Paused);
        session.Shown!.Snapshot.Progress.ShouldBe(300);
        ShouldEqualFresh(session.Shown.Snapshot, Fresh(session));
        session.CanonicalQuery.ShouldEndWith("&t=300");
    }

    [Fact]
    public void TabSwitch_FirstEntry_OpensAtZeroReady()
    {
        var session = Lab10Session.Open(En, "paths=500");

        session.ApplyParameter(Lab10.TabId, MonteCarlo).Transition.ShouldBe(Transition.CrossFade);

        session.Playback.Max.ShouldBe(500);
        session.Playback.Progress.ShouldBe(0);
        session.Playback.State.ShouldBe(PlaybackState.Ready);
        HasKey(session.CanonicalQuery, "t").ShouldBeFalse();
        session.Shown!.Snapshot.Progress.ShouldBe(0);
    }

    [Fact]
    public void TabSwitch_WhilePlaying_Pauses()
    {
        var session = Lab10Session.Open(En, "tab=monte-carlo&paths=500&t=100");
        session.Playback.Play().ShouldBeTrue();
        session.Advance(0);
        session.Advance(40);
        session.Advance(80);
        session.Advance(100);
        session.Playback.Progress.ShouldBe(200);

        session.ApplyParameter(Lab10.TabId, Price);

        session.Playback.State.ShouldNotBe(PlaybackState.Playing);

        session.ApplyParameter(Lab10.TabId, MonteCarlo);

        // The incoming tab does not play (DEC-304).
        session.Playback.Progress.ShouldBe(200);
        session.Playback.State.ShouldBe(PlaybackState.Paused);
        session.Advance(200).ShouldBe(0);
    }

    [Fact]
    public void Reopen_ClearsTabProgressMemoryAndHeldAxes()
    {
        var session = Lab10Session.Open(En, "tab=monte-carlo&paths=500&t=300");
        session.ApplyParameter(Lab10.TabId, Price);
        session.ApplyParameter(Lab10.VolatilityId, 0.3, drag: true);
        session.HeldAxes.ShouldNotBeNull();

        // A query that differs canonically from the current state (spec Q-053, B2a).
        session.Reopen("sigma=0.25&paths=500").ShouldBeTrue();

        session.HeldAxes.ShouldBeNull();
        session.Change.ShouldBe(FillChange.Discrete);
        session.ApplyParameter(Lab10.TabId, MonteCarlo);
        session.Playback.Progress.ShouldBe(0);
        session.Playback.State.ShouldBe(PlaybackState.Ready);
    }

    [Fact]
    public void MuChange_OnPriceOrUnderQ_FillsNothingAndAsksNoTransition()
    {
        foreach (var query in new[] { "mu=0.05", "tab=monte-carlo&paths=500&t=500&mu=0.05" })
        {
            var computation = new WatchedComputation();
            var session = Live(query, computation);
            var before = session.Shown!.Snapshot;
            var filled = computation.ItemsFilled;
            var retargetReady = computation.Ready;

            var change = session.ApplyParameter(Lab10.DriftId, 0.25);

            change.Applied.ShouldBeTrue();
            change.Transition.ShouldBe(Transition.None, query);
            session.TakePendingTransition().ShouldBe(Transition.None, query);
            session.Refresh(Policy(), 16).View.ShouldBe(FillView.Final);
            computation.ItemsFilled.ShouldBe(filled, query);
            computation.Ready.ShouldBe(retargetReady, query);

            // The identical frame: the same pricing and Monte Carlo values.
            var after = session.Shown!.Snapshot;
            ShouldEqualPricing(after.Pricing, before.Pricing);
            if (before.MonteCarlo is { } monteCarlo)
            {
                ShouldEqualEstimate(after.MonteCarlo!.Estimate, monteCarlo.Estimate);
                ShouldEqualEstimate(after.MonteCarlo.StandardError, monteCarlo.StandardError);
                after.MonteCarlo.Terminal.Counts.ToArray().ShouldBe(monteCarlo.Terminal.Counts.ToArray());
            }

            // A drag of mu moves nothing either.
            session.ApplyParameter(Lab10.DriftId, 0.1, drag: true).Transition.ShouldBe(Transition.None);
            session.Refresh(Policy(), 32).View.ShouldBe(FillView.Final);
            session.DragEnd().ShouldBeTrue();
            session.TakePendingTransition().ShouldBe(Transition.None);
            computation.ItemsFilled.ShouldBe(filled, query);
        }
    }

    [Fact]
    public void MuChange_UnderP_Refolds()
    {
        var computation = new WatchedComputation();
        var session = Live("tab=monte-carlo&paths=500&t=500&measure=p&mu=0.05", computation);
        var before = session.Shown!.Snapshot.MonteCarlo!;
        var filled = computation.ItemsFilled;

        var change = session.ApplyParameter(Lab10.DriftId, 0.25);

        change.Transition.ShouldBe(Transition.Morph);
        var timestampMs = 0.0;
        FramesUntilFinal(session, Policy(), ref timestampMs).View.ShouldBe(FillView.Final);
        computation.ItemsFilled.ShouldBe(filled + 500);
        session.Shown!.Snapshot.MonteCarlo!.Estimate.Value.ShouldNotBe(before.Estimate.Value);
        ShouldEqualFresh(session.Shown.Snapshot, Fresh(session));
    }

    [Fact]
    public void ModelDrag_OnPrice_IsContinuousAndFinal()
    {
        var computation = new WatchedComputation();
        var session = Live(null, computation);
        var start = Lab10ChartModel.AxesFor(session.Parameters);
        var timestampMs = 0.0;

        foreach (var maturity in new[] { 0.5, 0.25, 0.05 })
        {
            var change = session.ApplyParameter(Lab10.MaturityId, maturity, drag: true);

            change.Transition.ShouldBe(Transition.None);
            session.IsContinuousMove.ShouldBeTrue();
            session.Change.ShouldBe(FillChange.Continuous);
            session.HeldAxes.ShouldBe(start);
            session.Refresh(Policy(), timestampMs += 16).View.ShouldBe(FillView.Final);
            session.Shown!.Parameters.Maturity.ShouldBe(maturity);
            ShouldEqualFresh(session.Shown.Snapshot, Fresh(session));
        }

        computation.FillRequests.ShouldAllBe(request => request.Target <= 1);
    }

    [Fact]
    public void ModelDrag_OnMonteCarlo_HoldsAxesAndRefoldsWithinPreviewCap()
    {
        // The decided caps: N = 200 re-folds within one preview frame, every frame final.
        var computation = new WatchedComputation();
        var session = Live(Small, computation);
        var start = Lab10ChartModel.AxesFor(session.Parameters);
        var fills = computation.FillRequests.Count;

        session.ApplyParameter(Lab10.VolatilityId, 0.3, drag: true).Transition.ShouldBe(Transition.None);

        session.IsContinuousMove.ShouldBeTrue();
        session.HeldAxes.ShouldBe(start);
        session.Refresh(Policy(), 16).View.ShouldBe(FillView.Final);
        computation.FillRequests.Skip(fills).ShouldAllBe(request => request.MaxItems <= Lab10Session.PreviewItemsPerFrame);
        ShouldEqualFresh(session.Shown!.Snapshot, Fresh(session));

        // Small caps: above the preview cap the frame is provisional and the re-fold stops at it.
        var small = new WatchedComputation();
        var held = Live(Small, small, SmallPolicy());
        fills = small.FillRequests.Count;
        var heldStart = Lab10ChartModel.AxesFor(held.Parameters);

        held.ApplyParameter(Lab10.StrikeId, 120, drag: true);
        var fill = held.Refresh(SmallPolicy(), 16);

        fill.View.ShouldBe(FillView.Provisional);
        held.IsProvisional.ShouldBeTrue();
        held.Prefix.ShouldBe(50);
        held.Shown!.Parameters.Strike.ShouldBe(120);
        held.HeldAxes.ShouldBe(heldStart);
        held.HeldAxes.ShouldNotBe(Lab10ChartModel.AxesFor(held.Parameters));
        held.Refresh(SmallPolicy(), 32).View.ShouldBe(FillView.Provisional);
        held.Prefix.ShouldBe(50);
        small.FillRequests.Skip(fills).ShouldAllBe(request => request.MaxItems <= 50);
    }

    [Fact]
    public void ModelDragEnd_ReleasesIntoRefoldAndAsksForMorphWhenAxisMoved()
    {
        var computation = new WatchedComputation();
        var session = Live(Small, computation, SmallPolicy());
        var policy = SmallPolicy();
        session.ApplyParameter(Lab10.StrikeId, 120, drag: true);
        session.Refresh(policy, 16).View.ShouldBe(FillView.Provisional);

        session.DragEnd().ShouldBeTrue();

        session.Change.ShouldBe(FillChange.AfterMove);
        session.HeldAxes.ShouldBeNull();
        session.TakePendingTransition().ShouldBe(Transition.Morph);
        session.Refresh(policy, 32);
        computation.FillRequests[^1].MaxItems.ShouldBeLessThanOrEqualTo(200);
        var timestampMs = 32.0;
        FramesUntilFinal(session, policy, ref timestampMs).View.ShouldBe(FillView.Final);
        session.IsProvisional.ShouldBeFalse();
        ShouldEqualFresh(session.Shown!.Snapshot, Fresh(session));

        // A drag that moves no axis - mu on Price - asks for nothing on release.
        session.ApplyParameter(Lab10.TabId, Price);
        session.TakePendingTransition();
        session.ApplyParameter(Lab10.DriftId, 0.2, drag: true);
        session.HeldAxes.ShouldNotBeNull();
        session.DragEnd().ShouldBeTrue();
        session.HeldAxes.ShouldBeNull();
        session.TakePendingTransition().ShouldBe(Transition.None);
    }

    [Fact]
    public void Preset_SetsTheContractValuesKeepsTabSizesSeedAndProgress()
    {
        var session = Lab10Session.Open(
            En, "s=0000abcd&tab=monte-carlo&type=put&s0=90&sigma=0.4&paths=500&measure=p&mu=0.1&t=300");

        var change = session.ApplyPreset("in-the-money");

        change.Transition.ShouldBe(Transition.Morph);
        session.Parameters.Type.ShouldBe(OptionType.Call);
        session.Parameters.Spot.ShouldBe(120);
        session.Parameters.Strike.ShouldBe(100);
        session.Parameters.Maturity.ShouldBe(1);
        session.Parameters.Rate.ShouldBe(0.03);
        session.Parameters.Volatility.ShouldBe(0.2);
        session.Tab.ShouldBe(Lab10Tab.MonteCarlo);
        session.Parameters.Paths.ShouldBe(500);
        session.Parameters.Measure.ShouldBe(Lab10Measure.P);
        session.Parameters.Drift.ShouldBe(0.1);
        session.Seed.ShouldBe(new Seed(0xabcd));
        session.Playback.Progress.ShouldBe(300);
    }

    [Fact]
    public void TryThis_SetsItsTabAndEndsAtMax()
    {
        var session = Lab10Session.Open(En, "paths=500", workWarningLevel: 1);

        session.ApplyTryThis("try-monte-carlo-converges").Transition.ShouldBe(Transition.CrossFade);

        session.Tab.ShouldBe(Lab10Tab.MonteCarlo);
        session.Parameters.Paths.ShouldBe(20_000);
        session.Parameters.Measure.ShouldBe(Lab10Measure.Q);
        session.Playback.Max.ShouldBe(20_000);
        session.Playback.Progress.ShouldBe(20_000);
        session.Playback.State.ShouldBe(PlaybackState.Completed);

        session.ApplyTryThis("try-wrong-measure");

        session.Tab.ShouldBe(Lab10Tab.MonteCarlo);
        session.Parameters.Measure.ShouldBe(Lab10Measure.P);
        session.Parameters.Drift.ShouldBe(0.2);
        session.Playback.Progress.ShouldBe(20_000);
        session.Playback.State.ShouldNotBe(PlaybackState.Playing);
    }

    [Fact]
    public void TryThis_OnPrice_IgnoresProgress()
    {
        var session = Lab10Session.Open(En, "tab=monte-carlo&paths=500&t=300");

        session.ApplyTryThis("try-parity").Transition.ShouldBe(Transition.CrossFade);

        session.Tab.ShouldBe(Lab10Tab.Price);
        session.Parameters.Type.ShouldBe(OptionType.Put);
        session.HasProgress.ShouldBeFalse();
        session.Playback.Max.ShouldBe(1);
        session.Playback.Progress.ShouldBe(1);
        session.Playback.State.ShouldBe(PlaybackState.Completed);
        HasKey(session.CanonicalQuery, "t").ShouldBeFalse();

        // The Monte Carlo tab's progress was remembered on the way out.
        session.ApplyParameter(Lab10.TabId, MonteCarlo);
        session.Playback.Progress.ShouldBe(300);
    }

    [Fact]
    public void CanonicalQuery_TabFirstAndNoProgressOnPrice()
    {
        var session = Lab10Session.Open(En, "s=12345678&paths=500&sigma=0.3&tab=monte-carlo&t=70");

        session.CanonicalQuery.ShouldBe(LabLink.Format(Lab10.Definition, session.Values, session.Seed, 70));
        var pairs = session.CanonicalQuery.Split('&');
        pairs[1].ShouldBe("s=12345678");
        pairs[2].ShouldBe("tab=monte-carlo");
        pairs[^1].ShouldBe("t=70");
        session.ShareUrl(BaseUri).ShouldBe(
            "https://quant.example/labs/black-scholes-and-replication?" + session.CanonicalQuery);

        session.ApplyParameter(Lab10.TabId, Price);

        session.CanonicalQuery.ShouldBe(LabLink.Format(Lab10.Definition, session.Values, session.Seed, 0));
        HasKey(session.CanonicalQuery, "tab").ShouldBeFalse();
        HasKey(session.CanonicalQuery, "t").ShouldBeFalse();
        session.CanonicalQuery.ShouldContain("sigma=0.3&paths=500");
    }

    [Fact]
    public void Caps_AreTheDecidedValues()
    {
        var maxHedgePaths = (int)Lab10.Definition.Parameter(Lab10.HedgePathsId).Max;

        Lab10Session.PreviewItemsPerFrame.ShouldBe(20_000);
        Lab10Session.HoldItemsPerFrame.ShouldBe(50_000);
        Lab10Session.RefillItemsPerFrame.ShouldBe(Lab10Session.HoldItemsPerFrame);
        maxHedgePaths.ShouldBe(2_000);
        Lab10Session.HoldItemsPerFrame.ShouldBeGreaterThanOrEqualTo(maxHedgePaths);
        Lab10Session.PathsPerSecond.ShouldBe(1_000);
        Lab10Session.RelativePath.ShouldBe("labs/black-scholes-and-replication");
    }

    // The Hedging tab (spec Q-036, task 3).

    [Fact]
    public void HedgingTab_TwelveStepsPerSecondAndPathsPerStep()
    {
        var computation = new WatchedComputation();
        var session = Lab10Session.Open(En, "tab=hedging&hpaths=20&maturity=0.25", computation);
        session.Playback.Speed.ShouldBe(1);
        session.Playback.Play().ShouldBeTrue();

        var added = session.Advance(0);
        for (var timestampMs = 10.0; timestampMs <= 2_000; timestampMs += 10)
        {
            added += session.Advance(timestampMs);
        }

        Lab10Session.HedgeStepsPerSecond.ShouldBe(12);
        added.ShouldBe(24);
        session.Playback.Progress.ShouldBe(24);

        // One unit of progress is one step of all M paths: a fresh seed's frame asks for 24 steps of 20 paths.
        session.Playback.Pause();
        session.ApplySeed(FakeNewSeed(2));
        session.Refresh(Policy(), 2_016).View.ShouldBe(FillView.Final);
        computation.FillRequests[^1].ShouldBe((24, 24 * 20 * Lab10Session.HedgeItemWeight));
        session.Shown!.Snapshot.Hedge!.Paths.ShouldBe(20);
    }

    [Fact]
    public void ItemsPerUnit_OnHedging_IsPathsTimesHedgeItemWeight()
    {
        var computation = new WatchedComputation();
        var session = Lab10Session.Open(En, "tab=hedging&hpaths=30&maturity=0.1&t=25", computation);
        session.ApplySeed(FakeNewSeed(3));

        // 25 steps x 30 paths x the weight, below the hold cap: the plan's cap is the remaining items.
        session.Refresh(Policy(), 0).View.ShouldBe(FillView.Final);

        Lab10Session.HedgeItemWeight.ShouldBe(1);
        computation.FillRequests[^1].ShouldBe((25, 25 * 30 * Lab10Session.HedgeItemWeight));

        session.ApplyParameter(Lab10.HedgePathsId, 50);
        session.ApplySeed(FakeNewSeed(4));
        session.Refresh(Policy(), 16).View.ShouldBe(FillView.Final);

        computation.FillRequests[^1].ShouldBe((25, 25 * 50 * Lab10Session.HedgeItemWeight));

        // The computation divides the items by the weight: a step costs M x weight items.
        var run = new Lab10RunComputation();
        run.Retarget(Lab10Parameters.From(LabLink.Parse(Lab10.Definition, "tab=hedging&hpaths=30&maturity=0.1").Values), new Seed(1));
        run.Fill(25, (30 * Lab10Session.HedgeItemWeight) - 1).ShouldBe(0);
        run.Fill(25, 2 * 30 * Lab10Session.HedgeItemWeight).ShouldBe(2);

        // On Monte Carlo a path is one item.
        var monteCarlo = new WatchedComputation();
        var paths = Lab10Session.Open(En, "tab=monte-carlo&paths=300&t=300", monteCarlo);
        paths.ApplySeed(FakeNewSeed(5));
        paths.Refresh(Policy(), 0).View.ShouldBe(FillView.Final);
        monteCarlo.FillRequests[^1].ShouldBe((300, 300));
    }

    [Fact]
    public void HedgingTab_DisabledAtMaturityOrSigmaZero_HasNoProgress()
    {
        foreach (var query in new[] { "tab=hedging&hpaths=20&maturity=0&t=10", "tab=hedging&hpaths=20&sigma=0&t=10" })
        {
            var session = Lab10Session.Open(En, query);

            session.Tab.ShouldBe(Lab10Tab.Hedging, query);
            session.HasProgress.ShouldBeFalse(query);
            session.Playback.Max.ShouldBe(0, query);
            session.Playback.Progress.ShouldBe(0, query);
            session.WorkTotal.ShouldBe(0, query);
            session.ShowsWorkWarning.ShouldBeFalse(query);
            session.Shown!.Snapshot.Hedge!.IsDisabled.ShouldBeTrue(query);
            HasKey(session.CanonicalQuery, "t").ShouldBeFalse(query);

            // Playback adds nothing; a live frame shows the disabled state at once.
            session.Playback.Play();
            session.Advance(0).ShouldBe(0);
            session.Advance(1_000).ShouldBe(0);
            session.Refresh(Policy(), 1_016).View.ShouldBe(FillView.Final);
            session.Shown!.Snapshot.Hedge!.IsDisabled.ShouldBeTrue(query);
        }
    }

    [Fact]
    public void SigmaDragThroughZero_ProgressAboveReady_RestoresStepShownAtDragStart()
    {
        var computation = new WatchedComputation();
        var policy = SmallPolicy();
        var session = Live(SmallHedge, computation, policy);

        // The drag re-folds a 2-step prefix (50 items of 20 paths): the step shown, 50, is above Ready.
        session.ApplyParameter(Lab10.VolatilityId, 0.3, drag: true);
        session.Refresh(policy, 16).View.ShouldBe(FillView.Provisional);
        session.Ready.ShouldBeLessThan(50);
        session.Playback.Progress.ShouldBe(50);

        session.ApplyParameter(Lab10.VolatilityId, 0, drag: true);

        session.HasProgress.ShouldBeFalse();
        session.Playback.Max.ShouldBe(0);
        session.Refresh(policy, 32);
        session.Shown!.Snapshot.Hedge!.IsDisabled.ShouldBeTrue();

        session.ApplyParameter(Lab10.VolatilityId, 0.2, drag: true);

        session.HasProgress.ShouldBeTrue();
        session.Playback.Max.ShouldBe(63);
        session.Playback.Progress.ShouldBe(50);
        session.DragEnd().ShouldBeTrue();
        session.Change.ShouldBe(FillChange.AfterMove);
        var timestampMs = 32.0;
        FramesUntilFinal(session, policy, ref timestampMs).View.ShouldBe(FillView.Final);
        session.Shown!.Snapshot.Progress.ShouldBe(50);
        ShouldEqualFresh(session.Shown.Snapshot, Fresh(session));
    }

    [Fact]
    public void SigmaLeavesZero_StepsShrunk_RestoresRememberedStepClamped()
    {
        var session = Lab10Session.Open(En, "tab=hedging&hpaths=10&maturity=0.25&t=50");

        session.ApplyParameter(Lab10.VolatilityId, 0);
        session.ApplyParameter(Lab10.MaturityId, 0.1);
        session.HasProgress.ShouldBeFalse();
        session.ApplyParameter(Lab10.VolatilityId, 0.2);

        session.HasProgress.ShouldBeTrue();
        session.Playback.Max.ShouldBe(25);
        session.Playback.Progress.ShouldBe(25);
        session.CanonicalQuery.ShouldEndWith("&t=25");
        ShouldEqualFresh(session.Shown!.Snapshot, Fresh(session));

        // T reaching and leaving 0 remembers the step the same way.
        var maturity = Lab10Session.Open(En, "tab=hedging&hpaths=10&maturity=0.25&t=50");
        maturity.ApplyParameter(Lab10.MaturityId, 0);
        maturity.HasProgress.ShouldBeFalse();
        maturity.ApplyParameter(Lab10.MaturityId, 0.25);
        maturity.Playback.Progress.ShouldBe(50);
        maturity.Playback.State.ShouldBe(PlaybackState.Paused);
    }

    [Fact]
    public void SigmaStaysZero_FurtherChanges_KeepRememberedStep()
    {
        var session = Lab10Session.Open(En, "tab=hedging&hpaths=10&maturity=0.25&t=40");

        session.ApplyParameter(Lab10.VolatilityId, 0);
        session.ApplyParameter(Lab10.SpotId, 120);
        session.ApplyParameter(Lab10.StrikeId, 90);
        session.ApplyParameter(Lab10.MaturityId, 0);
        session.ApplyParameter(Lab10.MaturityId, 0.25);
        session.ApplyParameter(Lab10.HedgePathsId, 20);
        session.ApplyParameter(Lab10.TabId, Price);
        session.ApplyParameter(Lab10.TabId, Hedging);
        session.HasProgress.ShouldBeFalse();

        session.ApplyParameter(Lab10.VolatilityId, 0.2);

        session.HasProgress.ShouldBeTrue();
        session.Playback.Progress.ShouldBe(40);

        // A first entry into progress, with nothing remembered, lands on 0 (DEC-266).
        var first = Lab10Session.Open(En, "tab=hedging&hpaths=10&maturity=0.25&sigma=0");
        first.ApplyParameter(Lab10.VolatilityId, 0.2);
        first.Playback.Progress.ShouldBe(0);
    }

    [Fact]
    public void RebalancingChange_FillsNothingAndMorphs()
    {
        var computation = new WatchedComputation();
        var session = Live(SmallHedge, computation);
        var filled = computation.ItemsFilled;

        var change = session.ApplyParameter(Lab10.RebalancingId, (int)Lab10Rebalancing.Daily);

        change.Transition.ShouldBe(Transition.Morph);
        session.TakePendingTransition().ShouldBe(Transition.Morph);
        session.Refresh(Policy(), 16).View.ShouldBe(FillView.Final);
        computation.ItemsFilled.ShouldBe(filled);
        computation.Ready.ShouldBe(63);
        session.Shown!.Snapshot.Hedge!.Rebalancing.ShouldBe(Lab10Rebalancing.Daily);
        ShouldEqualFresh(session.Shown.Snapshot, Fresh(session));
    }

    [Fact]
    public void MaturityChange_CrossFadesAndClampsStep()
    {
        var session = Lab10Session.Open(En, SmallHedge);

        session.ApplyParameter(Lab10.MaturityId, 0.1).Transition.ShouldBe(Transition.CrossFade);

        session.Playback.Max.ShouldBe(25);
        session.Playback.Progress.ShouldBe(25);
        ShouldEqualFresh(session.Shown!.Snapshot, Fresh(session));

        session.ApplyParameter(Lab10.MaturityId, 0.2).Transition.ShouldBe(Transition.CrossFade);

        session.Playback.Max.ShouldBe(50);
        session.Playback.Progress.ShouldBe(25);
        session.TakePendingTransition().ShouldBe(Transition.CrossFade);
        ShouldEqualFresh(session.Shown!.Snapshot, Fresh(session));
    }

    [Fact]
    public void IsContinuous_OnHedging_ModelSlidersButNotMaturityOrPaths()
    {
        foreach (var (id, value) in new[]
                 {
                     (Lab10.SpotId, 110.0), (Lab10.StrikeId, 110.0), (Lab10.RateId, 0.05), (Lab10.VolatilityId, 0.3),
                     (Lab10.DriftId, 0.1), (Lab10.HedgeVolatilityId, 0.3), (Lab10.CostId, 0.005),
                 })
        {
            var session = Lab10Session.Open(En, "tab=hedging&hvol=own", workWarningLevel: 1, hedgeWorkWarningLevel: 1);

            session.ApplyParameter(id, value, drag: true).Transition.ShouldBe(Transition.None, id);

            session.IsContinuousMove.ShouldBeTrue(id);
            session.Change.ShouldBe(FillChange.Continuous, id);
        }

        foreach (var (id, value) in new[] { (Lab10.MaturityId, 0.5), (Lab10.HedgePathsId, 100.0) })
        {
            var session = Lab10Session.Open(En, "tab=hedging", workWarningLevel: 1, hedgeWorkWarningLevel: 1);

            session.ApplyParameter(id, value, drag: true).Transition.ShouldBe(Transition.None, id);

            session.IsContinuousMove.ShouldBeFalse(id);
            session.Change.ShouldBe(FillChange.Held, id);
            session.HeldAxes.ShouldBeNull(id);
        }

        // On Monte Carlo the maturity stays a continuous move.
        var monteCarlo = Lab10Session.Open(En, "tab=monte-carlo", workWarningLevel: 1);
        monteCarlo.ApplyParameter(Lab10.MaturityId, 0.5, drag: true);
        monteCarlo.IsContinuousMove.ShouldBeTrue();
    }

    [Fact]
    public void TransitionBetween_OnHedgingModelChange_Morphs()
    {
        foreach (var (id, value) in new[]
                 {
                     (Lab10.TypeId, (double)(int)OptionType.Put), (Lab10.SpotId, 110.0), (Lab10.StrikeId, 110.0),
                     (Lab10.RateId, 0.05), (Lab10.VolatilityId, 0.3), (Lab10.DriftId, 0.1),
                     (Lab10.HedgeVolatilityChoiceId, (double)Lab10.Own), (Lab10.CostId, 0.005),
                 })
        {
            var session = Lab10Session.Open(En, "tab=hedging", workWarningLevel: 1, hedgeWorkWarningLevel: 1);

            session.ApplyParameter(id, value).Transition.ShouldBe(Transition.Morph, id);
            session.TakePendingTransition().ShouldBe(Transition.Morph, id);
        }

        var own = Lab10Session.Open(En, "tab=hedging&hvol=own", workWarningLevel: 1, hedgeWorkWarningLevel: 1);
        own.ApplyParameter(Lab10.HedgeVolatilityId, 0.3).Transition.ShouldBe(Transition.Morph);

        // Tab B's N moves nothing on Hedging.
        own.ApplyParameter(Lab10.PathsId, 500).Transition.ShouldBe(Transition.None);
    }

    [Fact]
    public void TransitionBetween_SigmahUnderSame_ComputesNothing()
    {
        var computation = new WatchedComputation();
        var session = Live(SmallHedge, computation);
        var before = session.Shown!.Snapshot.Hedge!;
        var filled = computation.ItemsFilled;

        var change = session.ApplyParameter(Lab10.HedgeVolatilityId, 0.3);

        change.Applied.ShouldBeTrue();
        change.Transition.ShouldBe(Transition.None);
        session.TakePendingTransition().ShouldBe(Transition.None);
        session.Refresh(Policy(), 16).View.ShouldBe(FillView.Final);
        computation.ItemsFilled.ShouldBe(filled);
        computation.Ready.ShouldBe(63);
        ShouldEqualEstimate(session.Shown!.Snapshot.Hedge!.MeanError, before.MeanError);
        ShouldEqualFresh(session.Shown.Snapshot, Fresh(session));
    }

    [Fact]
    public void ModelDrag_OnHedging_PreviewsStepPrefixThenRefolds()
    {
        // Small caps: a preview of 50 items re-folds 2 steps of 25 paths per frame, then stalls.
        var computation = new WatchedComputation();
        var policy = SmallPolicy();
        var session = Live("tab=hedging&hpaths=25&maturity=0.25&t=63", computation, policy);
        var fills = computation.FillRequests.Count;

        session.ApplyParameter(Lab10.StrikeId, 110, drag: true).Transition.ShouldBe(Transition.None);
        var fill = session.Refresh(policy, 16);

        fill.View.ShouldBe(FillView.Provisional);
        session.IsProvisional.ShouldBeTrue();
        session.Prefix.ShouldBe(2);
        session.Shown!.Parameters.Strike.ShouldBe(110);
        session.Shown.Snapshot.Progress.ShouldBe(63);
        var prefix = Lab10Run.Unfilled(session.Parameters, session.Seed);
        prefix.Fill(2, int.MaxValue);
        ShouldEqualFresh(session.Shown.Snapshot, prefix.Provisional(63));
        session.Refresh(policy, 32).View.ShouldBe(FillView.Provisional);
        session.Prefix.ShouldBe(2);
        computation.FillRequests.Skip(fills).ShouldAllBe(request => request.MaxItems <= 50);

        // The release refolds the whole run with the refill cap, 200 items: 8 steps a frame.
        session.DragEnd().ShouldBeTrue();
        session.Change.ShouldBe(FillChange.AfterMove);
        session.Refresh(policy, 48);
        computation.FillRequests[^1].MaxItems.ShouldBe(200);
        var timestampMs = 48.0;
        FramesUntilFinal(session, policy, ref timestampMs).View.ShouldBe(FillView.Final);
        session.IsProvisional.ShouldBeFalse();
        ShouldEqualFresh(session.Shown!.Snapshot, Fresh(session));

        // With the decided caps the 63 x 25 items re-fold within one preview frame: every frame final.
        var whole = Live("tab=hedging&hpaths=25&maturity=0.25&t=63");
        whole.ApplyParameter(Lab10.StrikeId, 110, drag: true);
        whole.Refresh(Policy(), 16).View.ShouldBe(FillView.Final);
        ShouldEqualFresh(whole.Shown!.Snapshot, Fresh(whole));
    }

    [Fact]
    public void ModelDrag_OnHedging_HoldsTabCAxesUntilRelease()
    {
        var computation = new WatchedComputation();
        var session = Live(SmallHedge, computation);
        var shown = session.Shown!.Snapshot.Hedge!;
        var c = Lab10HedgeChartModel.AxesFor(session.Parameters, shown.Theory, computation, session.Ready);
        var start = Lab10ChartModel.AxesFor(session.Parameters) with
        {
            PriceYMin = c.PriceYMin,
            PriceYMax = c.PriceYMax,
            ValueYMin = c.ValueYMin,
            ValueYMax = c.ValueYMax,
            ErrorXMin = c.ErrorXMin,
            ErrorXMax = c.ErrorXMax,
            ErrorYMax = Lab10HedgeChartModel.DensityYMax(shown),
            SpreadYMin = c.SpreadYMin,
            SpreadYMax = c.SpreadYMax,
        };
        var timestampMs = 0.0;

        foreach (var spot in new[] { 110.0, 120.0, 130.0 })
        {
            session.ApplyParameter(Lab10.SpotId, spot, drag: true);

            session.HeldAxes.ShouldBe(start);
            session.Refresh(Policy(), timestampMs += 16).View.ShouldBe(FillView.Final);
            session.HeldAxes.ShouldBe(start);
        }

        var now = Lab10HedgeChartModel.AxesFor(
            session.Parameters, session.Shown!.Snapshot.Hedge!.Theory, computation, session.Ready);
        now.PriceYMax.ShouldNotBe(start.PriceYMax);
        start.PriceYMin.ShouldBeLessThan(start.PriceYMax);
        double.IsFinite(start.SpreadYMin).ShouldBeTrue();

        session.DragEnd().ShouldBeTrue();

        session.HeldAxes.ShouldBeNull();
        session.TakePendingTransition().ShouldBe(Transition.Morph);
    }

    [Fact]
    public void OnMoveStarting_HedgingTab_HoldsShownDensityYMax()
    {
        var session = Live(SmallHedge);
        var shown = session.Shown!.Snapshot.Hedge!;

        session.ApplyParameter(Lab10.CostId, 0.005, drag: true);

        var held = session.HeldAxes.ShouldNotBeNull();
        held.ErrorYMax.ShouldBe(Lab10HedgeChartModel.DensityYMax(shown));
        double.IsNaN(held.ErrorYMax).ShouldBeFalse();

        // With no shown result - above the hedge level - tab C's group is not held.
        var above = Lab10Session.Open(En, SmallHedge, hedgeWorkWarningLevel: 1);
        above.ApplyParameter(Lab10.CostId, 0.005, drag: true);
        var unheld = above.HeldAxes.ShouldNotBeNull();
        double.IsNaN(unheld.ErrorYMax).ShouldBeTrue();
        double.IsNaN(unheld.PriceYMin).ShouldBeTrue();
        unheld.ShouldBe(Lab10ChartModel.AxesFor(above.Parameters));
    }

    [Fact]
    public void MaturityDrag_OnHedging_Holds()
    {
        var computation = new WatchedComputation();
        var policy = SmallPolicy();
        var session = Live(SmallHedge, computation, policy);
        var before = session.Shown;
        var timestampMs = 0.0;

        var change = session.ApplyParameter(Lab10.MaturityId, 0.2, drag: true);

        change.Transition.ShouldBe(Transition.None);
        session.IsContinuousMove.ShouldBeFalse();
        session.Change.ShouldBe(FillChange.Held);
        session.HeldAxes.ShouldBeNull();
        session.Playback.Max.ShouldBe(50);
        session.Playback.Progress.ShouldBe(50);
        session.Refresh(policy, timestampMs += 16).View.ShouldBe(FillView.Hold);
        session.Shown.ShouldBeSameAs(before);
        FramesUntilFinal(session, policy, ref timestampMs).View.ShouldBe(FillView.Final);
        session.Shown!.Parameters.Maturity.ShouldBe(0.2);
        ShouldEqualFresh(session.Shown.Snapshot, Fresh(session));
        computation.FillRequests.Skip(1).ShouldAllBe(request => request.MaxItems <= 100);
        session.DragEnd().ShouldBeFalse();
        session.Change.ShouldBe(FillChange.Discrete);
    }

    [Fact]
    public void ModelDrag_OnHedging_ReleasesIntoRefold()
    {
        var computation = new WatchedComputation();
        var policy = SmallPolicy();
        var session = Live(SmallHedge, computation, policy);
        session.ApplyParameter(Lab10.RateId, 0.05, drag: true);
        session.Refresh(policy, 16).View.ShouldBe(FillView.Provisional);
        var retargets = computation.Retargets;

        session.DragEnd().ShouldBeTrue();

        session.Change.ShouldBe(FillChange.AfterMove);
        session.HeldAxes.ShouldBeNull();
        session.TakePendingTransition().ShouldBe(Transition.Morph);
        session.Refresh(policy, 32);
        computation.FillRequests[^1].MaxItems.ShouldBe(200);
        var timestampMs = 32.0;
        FramesUntilFinal(session, policy, ref timestampMs).View.ShouldBe(FillView.Final);
        session.IsProvisional.ShouldBeFalse();
        computation.Retargets.ShouldBe(retargets);
        ShouldEqualFresh(session.Shown!.Snapshot, Fresh(session));
    }

    [Fact]
    public void HedgeVolatilityRelease_RefoldsWithoutRefill()
    {
        var computation = new WatchedComputation();
        var policy = SmallPolicy();
        var session = Live(SmallHedge + "&hvol=own&sigmah=0.2", computation, policy);
        var seed = session.Seed;

        session.ApplyParameter(Lab10.HedgeVolatilityId, 0.3, drag: true).Transition.ShouldBe(Transition.None);
        session.IsContinuousMove.ShouldBeTrue();
        session.Refresh(policy, 16).View.ShouldBe(FillView.Provisional);

        session.DragEnd().ShouldBeTrue();

        // The release re-folds the same draws (AfterMove, the refill cap), never a discrete refill.
        session.Change.ShouldBe(FillChange.AfterMove);
        session.TakePendingTransition().ShouldBe(Transition.Morph);
        var fills = computation.FillRequests.Count;
        var timestampMs = 16.0;
        FramesUntilFinal(session, policy, ref timestampMs).View.ShouldBe(FillView.Final);
        computation.FillRequests.Skip(fills).ShouldAllBe(request => request.MaxItems <= Lab10Session.RefillItemsPerFrame);
        session.Seed.ShouldBe(seed);
        session.Shown!.Parameters.HedgeVolatility.ShouldBe(0.3);
        ShouldEqualFresh(session.Shown.Snapshot, Fresh(session));
    }

    [Fact]
    public void HedgePathsChange_Grows()
    {
        var session = Lab10Session.Open(En, SmallHedge);

        session.ApplyParameter(Lab10.HedgePathsId, 30).Transition.ShouldBe(Transition.Grow);
        session.ApplyParameter(Lab10.HedgePathsId, 10).Transition.ShouldBe(Transition.Grow);

        session.TakePendingTransition().ShouldBe(Transition.Grow);
        session.Shown!.Snapshot.Hedge!.Paths.ShouldBe(10);
        session.Playback.Progress.ShouldBe(50);
        ShouldEqualFresh(session.Shown.Snapshot, Fresh(session));
    }

    [Fact]
    public void WorkWarning_ScaledToHedgeLevel()
    {
        // 10 paths x 25 steps = 250 path-steps against the injected levels L = 100 and H.
        const string Query = "tab=hedging&hpaths=10&maturity=0.1";

        var at = Lab10Session.Open(En, Query, workWarningLevel: 100, hedgeWorkWarningLevel: 250);

        at.WorkWarningLevel.ShouldBe(100);
        at.HedgeWorkWarningLevel.ShouldBe(250);
        at.WorkTotal.ShouldBe(100);
        at.ShowsWorkWarning.ShouldBeFalse();
        at.WorkWarning.ShouldBeNull();
        at.HasResult.ShouldBeTrue();

        // M x n = H + 1.
        var above = Lab10Session.Open(En, Query, workWarningLevel: 100, hedgeWorkWarningLevel: 249);

        above.WorkTotal.ShouldBe(101);
        above.ShowsWorkWarning.ShouldBeTrue();
        above.WorkWarning.ShouldBe(En.Lab10.HedgeWorkWarning(10, 25));
        above.WorkWarning.ShouldBe("M × n = 250 path-steps");
        above.HasResult.ShouldBeFalse();
        above.DrawPendingReason.ShouldBe(En.Lab.AboveLevelReason);

        at.ApplyParameter(Lab10.HedgePathsId, 11);
        at.ShowsWorkWarning.ShouldBeTrue();
        at.WorkWarning.ShouldBe(En.Lab10.HedgeWorkWarning(11, 25));

        // The defaults with the real levels: 100 x 252 = 25 200 path-steps sit at H, scaled to L.
        var byDefault = Lab10Session.Open(En, "tab=hedging");
        byDefault.HedgeWorkWarningLevel.ShouldBe(Lab10.HedgeWorkWarningLevel);
        byDefault.WorkTotal.ShouldBe(Lab10.MonteCarloWorkWarningLevel);
        byDefault.WorkWarning.ShouldBeNull();
    }

    [Fact]
    public void WorkTotal_OneOnPriceZeroWhenDisabled()
    {
        Lab10Session.Open(En, null).WorkTotal.ShouldBe(1);
        Lab10Session.Open(En, "tab=hedging&maturity=0").WorkTotal.ShouldBe(0);
        Lab10Session.Open(En, "tab=hedging&sigma=0").WorkTotal.ShouldBe(0);

        var session = Lab10Session.Open(
            En, "tab=hedging&hpaths=10&maturity=0.1&sigma=0", workWarningLevel: 10, hedgeWorkWarningLevel: 100);
        session.WorkTotal.ShouldBe(0);
        session.ShowsWorkWarning.ShouldBeFalse();

        session.ApplyParameter(Lab10.VolatilityId, 0.2);

        // ceil(250 x 10 / 100) = 25 in L's units.
        session.WorkTotal.ShouldBe(25);
        session.ShowsWorkWarning.ShouldBeTrue();

        session.ApplyParameter(Lab10.TabId, Price);

        session.WorkTotal.ShouldBe(1);
        session.ShowsWorkWarning.ShouldBeFalse();
    }

    [Fact]
    public void Open_HedgeLevelZeroOrLess_Throws()
    {
        var link = LabLink.Parse(Lab10.Definition, "tab=hedging");
        foreach (var level in new[] { 0, -1 })
        {
            Should.Throw<ArgumentOutOfRangeException>(() => Lab10Session.Open(
                En, "tab=hedging", hedgeWorkWarningLevel: level));
            Should.Throw<ArgumentOutOfRangeException>(() => Lab10Session.FromLink(
                En, link, hedgeWorkWarningLevel: level));
        }

        Lab10Session.Open(En, "tab=hedging", hedgeWorkWarningLevel: 1).HedgeWorkWarningLevel.ShouldBe(1);
    }

    [Fact]
    public void Open_WorkLevelZeroOrLess_Throws()
    {
        var link = LabLink.Parse(Lab10.Definition, "tab=monte-carlo");
        foreach (var level in new[] { 0, -1 })
        {
            Should.Throw<ArgumentOutOfRangeException>(() => Lab10Session.Open(
                En, "tab=monte-carlo", workWarningLevel: level));
            Should.Throw<ArgumentOutOfRangeException>(() => Lab10Session.FromLink(En, link, workWarningLevel: level));
        }

        Lab10Session.Open(En, "tab=monte-carlo", workWarningLevel: 1).WorkWarningLevel.ShouldBe(1);
    }

    // The default computation, watched: every fill request, the items each fill added, failures on
    // demand, and an optional limit on the paths one fill adds.
    internal sealed class WatchedComputation : ILab10Computation
    {
        private readonly Lab10RunComputation _inner = new();

        public bool ThrowOnFill { get; set; }

        public int? MaxPathsPerFill { get; set; }

        public int Retargets { get; private set; }

        public long ItemsFilled { get; private set; }

        public List<(int Target, int MaxItems)> FillRequests { get; } = [];

        public int Ready => _inner.Ready;

        public int Max => _inner.Max;

        public void Retarget(Lab10Parameters parameters, Seed seed)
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

            var before = _inner.Ready;
            var limited = MaxPathsPerFill is { } most ? Math.Min(target, _inner.Ready + most) : target;
            var ready = _inner.Fill(limited, maxItems);
            ItemsFilled += ready - before;
            return ready;
        }

        public Lab10Snapshot Snapshot(int progress) => _inner.Snapshot(progress);

        public Lab10Snapshot Provisional(int progress) => _inner.Provisional(progress);

        public Estimate RunningEstimateAt(int k) => _inner.RunningEstimateAt(k);

        public double Price(int step) => _inner.Price(step);

        public double ModelValue(int step) => _inner.ModelValue(step);

        public double Delta(Lab10Rebalancing rebalancing, int step) => _inner.Delta(rebalancing, step);

        public double Portfolio(Lab10Rebalancing rebalancing, int step) => _inner.Portfolio(rebalancing, step);
    }
}
