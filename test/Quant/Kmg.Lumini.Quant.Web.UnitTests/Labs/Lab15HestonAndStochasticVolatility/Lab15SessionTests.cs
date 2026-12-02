using System.Buffers.Binary;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// A LAB15 session (spec Q-069, task 4b; spec Q-070, task 5): the hooks table on both tabs, the caps
// in path-steps and the work level, the staged Smile fill of a model drag (the 40 maturity items
// under the ceiling, the surface on release), the characteristic-function ceiling, the Paths
// preview or hold of a model drag, the held axes and the morph at the release, the tabs' progress,
// the transitions, presets, Try this and the percent and variance fields. The Smile run is the 41
// items at the default or nearby parameters; a ceiling of one makes a frame fill one step (spec
// Q-071 rule 7), and the stepped computation can fill one whole item a frame instead. A
// Paths run is 100 paths of 52 steps (T = 1), the levels and caps injected or related.
public class Lab15SessionTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private const string BaseUri = "https://quant.example/";

    private const int Items = Lab15Run.SmileMax;

    private const int MaturityItems = Lab15Run.SmileMaturityItemCount;

    // A Paths state below every level: 100 paths of 52 steps, 5 200 path-steps.
    private const string PathsQuery = "tab=paths&paths=100&steps=52";

    private const int PathCount = 100;

    private const int Steps = 52;

    private static readonly string[] SmileTryThis =
        ["try-flip-skew", "try-vol-of-vol", "try-fast-reversion", "try-falling-term", "try-black-scholes"];

    private static readonly string[] PathsTryThis = ["try-variance-hits-zero"];

    private static FillPolicy Policy(
        int preview = Lab15Session.PreviewItemsPerFrame, int hold = Lab15Session.HoldItemsPerFrame) =>
        new(preview, hold, hold);

    private static Seed FakeNewSeed(uint value) =>
        Seed.New(bytes => BinaryPrimitives.WriteUInt32LittleEndian(bytes, value));

    // A live session with a complete first frame.
    private static Lab15Session Live(
        string? query, ILab15Computation? computation = null, int previewItemsPerFrame = Lab15Session.PreviewItemsPerFrame)
    {
        var session = Lab15Session.Open(En, query, computation, previewItemsPerFrame: previewItemsPerFrame);
        session.Refresh(Policy(previewItemsPerFrame), 0).View.ShouldBe(FillView.Final);
        return session;
    }

    // Frames 16 ms apart until the frame shows the final result (at most limit frames); returns the
    // frames it took.
    private static int RefreshUntilFinal(Lab15Session session, ref double timestampMs, int limit = 200, FillPolicy? policy = null)
    {
        policy ??= Policy();
        for (var i = 1; i <= limit; i++)
        {
            if (session.Refresh(policy, timestampMs += 16).View == FillView.Final)
            {
                return i;
            }
        }

        throw new ShouldAssertException($"No final frame within {limit} frames.");
    }

    // The exact result: a new run with the session's final inputs.
    private static Lab15Snapshot Fresh(Lab15Session session) =>
        new Lab15Run(session.Parameters, session.Seed).Snapshot(session.HasProgress ? session.Playback.Progress : Items);

    // The Paths values shown equal a new run's with the session's final inputs.
    private static void ShouldEqualFreshPaths(Lab15Session session)
    {
        var shown = session.Shown.ShouldNotBeNull().Snapshot.Paths.ShouldNotBeNull();
        var fresh = Fresh(session).Paths!;
        session.Shown.Parameters.ShouldBe(session.Parameters);
        shown.Prefix.ShouldBe(fresh.Prefix);
        ShouldEqualEstimate(shown.CheckEstimate, fresh.CheckEstimate);
        ShouldEqualEstimate(shown.CheckStandardError, fresh.CheckStandardError);
        ShouldEqualEstimate(shown.ZeroVarianceShare, fresh.ZeroVarianceShare);
        shown.LogTerminal.Counts.ToArray().ShouldBe(fresh.LogTerminal.Counts.ToArray());
    }

    private static void ShouldEqualEstimate(Estimate shown, Estimate fresh)
    {
        shown.IsDefined.ShouldBe(fresh.IsDefined);
        if (fresh.IsDefined)
        {
            shown.Value.ShouldBe(fresh.Value);
        }
    }

    private static void ShouldEqualFresh(Lab15Smile shown, Lab15Smile fresh)
    {
        ShouldEqualEstimate(shown.AtmVolatility, fresh.AtmVolatility);
        ShouldEqualEstimate(shown.Skew, fresh.Skew);
        shown.UndefinedCount.ShouldBe(fresh.UndefinedCount);
        shown.VolatilityRange.ShouldBe(fresh.VolatilityRange);
    }

    private static void ShouldEqualFresh(Lab15Surface shown, Lab15Surface fresh)
    {
        shown.UndefinedCount.ShouldBe(fresh.UndefinedCount);
        shown.VolatilityRange.ShouldBe(fresh.VolatilityRange);
    }

    private static bool HasKey(string query, string key) =>
        query.Split('&').Any(pair => pair.StartsWith(key + "=", StringComparison.Ordinal));

    [Fact]
    public void FromLink_OpensParsedState()
    {
        var link = LabLink.Parse(
            Lab15.Definition,
            "v=1&s=0000abcd&s0=120&rate=0.05&v0=0.09&theta=0.0625&kappa=3&xi=0.5&rho=-0.5&maturity=2"
            + "&kstar=1.2&paths=5000&steps=52");

        var session = Lab15Session.FromLink(En, link);

        session.Parameters.ShouldBe(new Lab15Parameters(
            Lab15Tab.Smile, 120, 0.05, 0.09, 0.0625, 3, 0.5, -0.5, 2, 1.2, 5_000, 52));
        session.Seed.ShouldBe(new Seed(0xabcd));
        session.Playback.Progress.ShouldBe(Items);
        session.Playback.Max.ShouldBe(Items);
        session.Playback.State.ShouldBe(PlaybackState.Completed);
        session.WorkWarningLevel.ShouldBe(Lab15.PathsWorkWarningLevel);
        session.PreviewItemCap.ShouldBe(Lab15Session.PreviewItemsPerFrame);
        session.HasResult.ShouldBeTrue();
        session.Shown!.Snapshot.Progress.ShouldBe(Items);
        session.Shown.Snapshot.Prefix.ShouldBe(Items);
        session.Shown.Parameters.ShouldBe(session.Parameters);
        session.HeldAxes.ShouldBeNull();
        session.Notices.ShouldBeEmpty();
    }

    [Fact]
    public void FromLink_InvalidKey_OpensDefaultWithNotice()
    {
        var link = LabLink.Parse(Lab15.Definition, "xi=2&s0=150");

        var session = Lab15Session.FromLink(En, link);

        session.Parameters.VolOfVol.ShouldBe(0.3);
        session.Parameters.Spot.ShouldBe(150);
        session.Notices.ShouldBe(Lab15LinkNotices.For(link, En.Lab, En.Lab15));
        var notice = session.Notices.ShouldHaveSingleItem();
        notice.Kind.ShouldBe(LabNoticeKind.Rejected);
        notice.Text.ShouldContain(En.Lab15.ParameterLabel(Lab15.VolOfVolId));
    }

    [Fact]
    public void Open_AtOrBelowLevel_FillsSynchronously()
    {
        var computation = new WatchedComputation();

        var session = Lab15Session.Open(En, null, computation);

        session.WorkTotal.ShouldBe(Lab15Session.SmileWorkWarningLevel);
        session.ShowsWorkWarning.ShouldBeFalse();
        session.IsLive.ShouldBeFalse();
        computation.Ready.ShouldBe(Items);
        computation.Max.ShouldBe(Items);
        computation.FillRequests.ShouldBe([(Items, int.MaxValue)]);
        session.HasResult.ShouldBeTrue();
        session.DrawState.ShouldBe(LabDrawState.Result);
        session.DrawPendingReason.ShouldBeNull();
        session.Complete!.Snapshot.Progress.ShouldBe(Items);
        session.Complete.Snapshot.Surface.ShouldNotBeNull();
        session.Shown.ShouldBeSameAs(session.Complete);
    }

    [Fact]
    public void TypedValue_OutOfRange_IsRefusedKeepingLastValid()
    {
        var session = Lab15Session.Open(En, "s0=80");
        var before = session.Parameters;

        foreach (var (id, text, min, max) in new[]
                 {
                     (Lab15.SpotId, "5", 10.0, 300.0),
                     (Lab15.InitialVarianceId, "0.3", 0.0025, 0.25),
                     (Lab15.LongRunVarianceId, "0.001", 0.0025, 0.25),
                     (Lab15.MeanReversionId, "20", 0.1, 10),
                     (Lab15.VolOfVolId, "2", 0.01, 1.5),
                     (Lab15.CorrelationId, "-1", -0.95, 0.95),
                     (Lab15.MaturityId, "0.05", 0.1, 3),
                 })
        {
            var change = session.ApplyTypedValue(id, text);

            change.Applied.ShouldBeFalse(id);
            change.Message.ShouldBe(Lab15Controls.Spec(id).RangeMessage(En.Lab, En.Lab15.ParameterSymbol(id), min, max), id);
        }

        // The Paths tab's values have no field on Smile; a link's out-of-range value names them as LAB12's do.
        var kstar = session.ApplyTypedValue(Lab15.CheckMoneynessId, "3");
        var paths = session.ApplyTypedValue(Lab15.PathsId, "2.5");
        var unparsed = session.ApplyTypedValue(Lab15.SpotId, "abc");

        kstar.Applied.ShouldBeFalse();
        kstar.Message.ShouldBe(En.Lab.RangeMessage("K/S₀", 0.5, 2));
        paths.Applied.ShouldBeFalse();
        paths.Message.ShouldBe(En.Lab.WholeNumberMessage(En.Lab15.ParameterLabel(Lab15.PathsId), 100, 20_000));
        unparsed.Applied.ShouldBeFalse();
        unparsed.Message.ShouldBe(Lab15Controls.Spec(Lab15.SpotId).NumberMessage(En.Lab, "S₀", 10, 300));
        session.ApplyTypedValue(Lab15.MeanReversionId, "1,5").Message.ShouldBe(En.Lab.CommaDecimalMessage);
        Should.Throw<ArgumentException>(() => session.ApplyTypedValue(Lab15.TabId, "1"));
        session.Parameters.ShouldBe(before);
    }

    [Fact]
    public void ShareUrl_IsAbsoluteLab15Link()
    {
        var session = Lab15Session.Open(En, "s=12345678&xi=0.5");

        session.ShareUrl(BaseUri).ShouldBe(
            "https://quant.example/labs/heston-and-stochastic-volatility?" + session.CanonicalQuery);
        session.ShareUrl("https://quant.example").ShouldBe(session.ShareUrl(BaseUri));
        Lab15Session.RelativePath.ShouldBe("labs/" + Lab15.Slug);
    }

    [Fact]
    public void ComputationError_SetsFailedAndKeepsLastSnapshot()
    {
        var computation = new WatchedComputation();
        var session = Lab15Session.Open(En, null, computation);
        var last = session.Complete;
        computation.ThrowOnFill = true;

        session.ApplyParameter(Lab15.VolOfVolId, 0.5);

        session.Complete.ShouldBeSameAs(last);
        session.Shown.ShouldBeSameAs(last);
        session.Playback.State.ShouldBe(PlaybackState.Failed);
        session.Playback.FailureReason.ShouldBe(Lab15Session.ComputationErrorReason);
        session.IsPartial.ShouldBeTrue();
        session.LastError.ShouldBeOfType<InvalidOperationException>();
    }

    [Fact]
    public void Open_AboveLevel_DoesNotFillSynchronously()
    {
        var computation = new WatchedComputation();
        var level = (PathCount * Steps) - 1;

        var session = Lab15Session.Open(En, PathsQuery, computation, level);

        session.WorkTotal.ShouldBeGreaterThan(session.WorkWarningLevel);
        session.ShowsWorkWarning.ShouldBeTrue();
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

        // At the level the same link fills before live.
        var atLevel = new WatchedComputation();
        Lab15Session.Open(En, PathsQuery, atLevel, level + 1).HasResult.ShouldBeTrue();
        atLevel.FillRequests.ShouldBe([(PathCount, int.MaxValue)]);
    }

    [Fact]
    public void SmileTab_HasNoProgressAndNoPlayback()
    {
        var session = Lab15Session.Open(En, "t=5");

        session.Tab.ShouldBe(Lab15Tab.Smile);
        session.HasProgress.ShouldBeFalse();
        session.Playback.State.ShouldBe(PlaybackState.Completed);
        session.Playback.Progress.ShouldBe(Items);
        session.Playback.Max.ShouldBe(Items);
        HasKey(session.CanonicalQuery, "t").ShouldBeFalse();

        // Playback adds nothing: a stray play is re-pinned.
        session.Playback.Play();
        session.Advance(0).ShouldBe(0);
        session.Advance(1_000).ShouldBe(0);
        session.Playback.Progress.ShouldBe(Items);
        session.Playback.State.ShouldBe(PlaybackState.Completed);
    }

    [Fact]
    public void HasProgress_FollowsTheTab()
    {
        var session = Lab15Session.Open(En, "paths=100&steps=52");
        session.HasProgress.ShouldBeFalse();

        session.ApplyParameter(Lab15.TabId, Lab15.Paths);

        session.HasProgress.ShouldBeTrue();
        session.Playback.Max.ShouldBe(PathCount);

        session.ApplyParameter(Lab15.TabId, Lab15.Smile);

        session.HasProgress.ShouldBeFalse();
        session.Playback.Max.ShouldBe(Items);
        session.Playback.Progress.ShouldBe(Items);
        session.Playback.State.ShouldBe(PlaybackState.Completed);
    }

    [Fact]
    public void FromLink_TabPaths_OpensPaths()
    {
        var query = "s=0000abcd&tab=paths&xi=0.5&kstar=1.2&paths=100&steps=52&t=40";
        var link = LabLink.Parse(Lab15.Definition, query);

        var session = Lab15Session.FromLink(En, link);

        session.Tab.ShouldBe(Lab15Tab.Paths);
        session.Parameters.VolOfVol.ShouldBe(0.5);
        session.Parameters.CheckMoneyness.ShouldBe(1.2);
        session.Parameters.Paths.ShouldBe(PathCount);
        session.Parameters.StepsPerYear.ShouldBe(Steps);
        session.Seed.ShouldBe(new Seed(0xabcd));
        session.Notices.ShouldBeEmpty();
        session.HasProgress.ShouldBeTrue();
        session.Playback.Max.ShouldBe(PathCount);
        session.Playback.Progress.ShouldBe(40);
        session.HasResult.ShouldBeTrue();
        session.Shown!.Snapshot.Tab.ShouldBe(Lab15Tab.Paths);
        session.Shown.Snapshot.Progress.ShouldBe(40);
        session.Prefix.ShouldBe(40);
        ShouldEqualFreshPaths(session);

        // The canonical query keeps the tab and the progress, and the same link re-opens nothing.
        session.CanonicalQuery.ShouldContain("tab=paths");
        session.CanonicalQuery.ShouldEndWith("&t=40");
        session.Reopen(query).ShouldBeFalse();
        Lab15Session.Open(En, query).Parameters.ShouldBe(session.Parameters);
    }

    [Fact]
    public void TabSwitch_CrossFadesAndRestoresRememberedProgress()
    {
        var session = Lab15Session.Open(En, PathsQuery + "&t=60");

        var toSmile = session.ApplyParameter(Lab15.TabId, Lab15.Smile);

        toSmile.Transition.ShouldBe(Transition.CrossFade);
        session.TakePendingTransition().ShouldBe(Transition.CrossFade);
        session.Tab.ShouldBe(Lab15Tab.Smile);
        session.HasProgress.ShouldBeFalse();
        session.Playback.Max.ShouldBe(Items);
        session.Shown!.Snapshot.Tab.ShouldBe(Lab15Tab.Smile);

        var back = session.ApplyParameter(Lab15.TabId, Lab15.Paths);

        back.Transition.ShouldBe(Transition.CrossFade);
        session.TakePendingTransition().ShouldBe(Transition.CrossFade);
        session.HasProgress.ShouldBeTrue();
        session.Playback.Max.ShouldBe(PathCount);
        session.Playback.Progress.ShouldBe(60);
        session.Playback.State.ShouldBe(PlaybackState.Paused);
        session.Shown!.Snapshot.Progress.ShouldBe(60);
        ShouldEqualFreshPaths(session);
        session.CanonicalQuery.ShouldEndWith("&t=60");
    }

    [Fact]
    public void TabSwitch_FirstEntry_OpensAtZeroReady()
    {
        var session = Lab15Session.Open(En, "paths=100&steps=52");

        session.ApplyParameter(Lab15.TabId, Lab15.Paths).Transition.ShouldBe(Transition.CrossFade);

        session.Playback.Max.ShouldBe(PathCount);
        session.Playback.Progress.ShouldBe(0);
        session.Playback.State.ShouldBe(PlaybackState.Ready);
        HasKey(session.CanonicalQuery, "t").ShouldBeFalse();
        session.Shown!.Snapshot.Progress.ShouldBe(0);

        // Opening forgets the remembered progress: the next entry is a first entry again.
        session.Playback.Seek(30);
        session.ApplyParameter(Lab15.TabId, Lab15.Smile);
        session.Reopen("paths=100&steps=52&xi=0.5").ShouldBeTrue();
        session.ApplyParameter(Lab15.TabId, Lab15.Paths);
        session.Playback.Progress.ShouldBe(0);
        session.Playback.State.ShouldBe(PlaybackState.Ready);
    }

    [Fact]
    public void TabSwitch_WhilePlaying_Pauses()
    {
        var session = Lab15Session.Open(En, PathsQuery + "&t=10");
        session.Playback.Play().ShouldBeTrue();
        session.Advance(0);
        session.Advance(50);
        session.Advance(100);
        session.Playback.Progress.ShouldBe(20);

        session.ApplyParameter(Lab15.TabId, Lab15.Smile);

        session.Playback.State.ShouldNotBe(PlaybackState.Playing);

        session.ApplyParameter(Lab15.TabId, Lab15.Paths);

        // The incoming tab does not play (DEC-304).
        session.Playback.Progress.ShouldBe(20);
        session.Playback.State.ShouldBe(PlaybackState.Paused);
        session.Advance(200).ShouldBe(0);
    }

    [Fact]
    public void UnitsPerSecond_IsOneHundred()
    {
        Lab15Session.PathsPerSecond.ShouldBe(100);
        var session = Lab15Session.Open(En, PathsQuery);
        session.Playback.Play().ShouldBeTrue();

        // Ten frames of 50 ms: half a second at 1x.
        session.Advance(0);
        var added = Enumerable.Range(1, 10).Sum(frame => session.Advance(frame * 50));

        added.ShouldBe(50);
        session.Playback.Progress.ShouldBe(50);
    }

    [Fact]
    public void CanonicalQuery_WritesTOnlyOnPaths()
    {
        var session = Lab15Session.Open(En, PathsQuery + "&t=40");

        session.CanonicalQuery.ShouldBe(LabLink.Format(Lab15.Definition, session.Values, session.Seed, 40));
        session.CanonicalQuery.ShouldEndWith("&t=40");

        session.ApplyParameter(Lab15.TabId, Lab15.Smile);

        HasKey(session.CanonicalQuery, "t").ShouldBeFalse();
        HasKey(session.CanonicalQuery, "tab").ShouldBeFalse();
        HasKey(Lab15Session.Open(En, "paths=100&t=40").CanonicalQuery, "t").ShouldBeFalse();
    }

    [Fact]
    public void ItemsPerUnit_IsStepCount()
    {
        // T = 0.5 at 52 steps a year: 26 steps a path.
        var computation = new WatchedComputation();
        var session = Live(PathsQuery + "&maturity=0.5", computation);
        session.StepCount.ShouldBe(26);
        var fills = computation.FillRequests.Count;

        // A refill plans whole paths of 26 path-steps each: all 100, or the 10 a cap of 260 allows.
        session.ApplyParameter(Lab15.VolOfVolId, 0.5);
        session.Refresh(Policy(), 16);
        computation.FillRequests[fills].ShouldBe((PathCount, PathCount * 26));

        session.ApplyParameter(Lab15.VolOfVolId, 0.6);
        session.Refresh(Policy(hold: 10 * 26), 32);
        computation.FillRequests[^1].ShouldBe((PathCount, 10 * 26));
        computation.Ready.ShouldBe(10);

        // On Smile a work item weighs SmileItemWeight path-steps: the 41 items fill with the hold cap.
        session.ApplyParameter(Lab15.TabId, Lab15.Smile);
        session.Refresh(Policy(), 48);
        computation.FillRequests[^1].ShouldBe((Items, Items * Lab15Session.SmileItemWeight));
    }

    [Fact]
    public void WorkTotal_IsPathsTimesStepCount()
    {
        var session = Lab15Session.Open(En, "tab=paths&paths=100&steps=52&maturity=2", workWarningLevel: 1);

        session.StepCount.ShouldBe(104);
        session.WorkTotal.ShouldBe(100L * 104);

        session.ApplyParameter(Lab15.MaturityId, 0.1);
        session.ApplyParameter(Lab15.StepsId, 12);
        session.StepCount.ShouldBe(1);
        session.WorkTotal.ShouldBe(100);

        session.ApplyParameter(Lab15.PathsId, 20_000);
        session.ApplyParameter(Lab15.MaturityId, 3);
        session.ApplyParameter(Lab15.StepsId, 504);
        session.WorkTotal.ShouldBe(20_000L * 1_512);

        // On Smile the work is the 41 weighted items.
        session.ApplyParameter(Lab15.TabId, Lab15.Smile);
        session.WorkTotal.ShouldBe(Lab15Session.SmileWorkWarningLevel);
    }

    [Fact]
    public void PathsWorkWarning_IsTheCopyFormatInPathSteps()
    {
        var level = (PathCount * Steps) - 1;
        var above = Lab15Session.Open(En, PathsQuery, workWarningLevel: level);

        above.WorkWarning.ShouldBe(En.Lab15.PathsWorkWarning(PathCount, Steps));
        above.WorkWarning!.ShouldContain("path-steps");

        // At the level, and on Smile, no warning.
        Lab15Session.Open(En, PathsQuery, workWarningLevel: level + 1).WorkWarning.ShouldBeNull();
        above.ApplyParameter(Lab15.TabId, Lab15.Smile);
        above.WorkWarning.ShouldBeNull();
    }

    [Fact]
    public void ModelDrag_PreviewsWhenTenPathsFitElseHolds()
    {
        // The preview cap lets 10 paths of 52 steps fit, or 9: the drag previews 10, or holds.
        foreach (var (preview, previews) in new[] { (10 * Steps, true), ((10 * Steps) - 1, false) })
        {
            var computation = new WatchedComputation();
            var session = Live(PathsQuery + "&t=100", computation, preview);
            var policy = Policy(preview, hold: 10 * Steps);
            var complete = session.Complete;
            session.PreviewPathCount.ShouldBe(preview / Steps);

            foreach (var id in new[]
                     {
                         Lab15.InitialVarianceId, Lab15.LongRunVarianceId, Lab15.MeanReversionId, Lab15.VolOfVolId,
                         Lab15.CorrelationId,
                     })
            {
                var value = session.Values[id] + Lab15Controls.Spec(id).Step;
                session.ApplyParameter(id, value, drag: true).Transition.ShouldBe(Transition.None, id);
                session.IsContinuousMove.ShouldBe(previews, id);
                session.Change.ShouldBe(previews ? FillChange.Continuous : FillChange.Held, id);

                var fill = session.Refresh(policy, 16);

                computation.ReadyAfterRetarget.ShouldBe(0, id);
                if (previews)
                {
                    fill.View.ShouldBe(FillView.Provisional, id);
                    session.IsProvisional.ShouldBeTrue(id);
                    session.Prefix.ShouldBe(10, id);
                    session.Shown!.Parameters.ShouldBe(session.Parameters, id);
                    session.HeldAxes.ShouldNotBeNull(id);
                }
                else
                {
                    fill.View.ShouldBe(FillView.Hold, id);
                    session.Shown.ShouldBeSameAs(complete, id);
                    session.HeldAxes.ShouldBeNull(id);
                }
            }

            session.DragEnd().ShouldBe(previews);
            var timestampMs = 16.0;
            RefreshUntilFinal(session, ref timestampMs, policy: policy);
            ShouldEqualFreshPaths(session);
        }

        // At the defaults the preview works (rule 1).
        var defaults = Lab15Session.Open(En, "tab=paths", workWarningLevel: 1);
        defaults.PreviewPathCount.ShouldBeGreaterThanOrEqualTo(Lab15Session.PreviewPathCountMin);
    }

    [Fact]
    public void ModelChange_MorphsAfterRefill()
    {
        var computation = new WatchedComputation();
        var session = Live(PathsQuery + "&t=100", computation);
        var complete = session.Complete;
        var policy = Policy(hold: 10 * Steps);

        session.ApplyParameter(Lab15.VolOfVolId, 0.5).Transition.ShouldBe(Transition.Morph);

        // The run re-simulates with the same draws under the hold; the old view stays until the refill ends.
        session.Refresh(policy, 16).View.ShouldBe(FillView.Hold);
        computation.ReadyAfterRetarget.ShouldBe(0);
        session.Shown.ShouldBeSameAs(complete);
        var timestampMs = 16.0;
        RefreshUntilFinal(session, ref timestampMs, policy: policy).ShouldBeGreaterThan(1);
        computation.Ready.ShouldBe(PathCount);
        ShouldEqualFreshPaths(session);
        session.TakePendingTransition().ShouldBe(Transition.Morph);

        // A model drag's release asks for the morph too, and clears the held axes.
        session.ApplyParameter(Lab15.CorrelationId, -0.5, drag: true);
        session.HeldAxes.ShouldNotBeNull();
        session.TakePendingTransition().ShouldBe(Transition.None);
        session.DragEnd().ShouldBeTrue();
        session.HeldAxes.ShouldBeNull();
        session.TakePendingTransition().ShouldBe(Transition.Morph);

        // A preset morphs on Paths.
        session.ApplyPreset("symmetric-smile").Transition.ShouldBe(Transition.Morph);
    }

    [Fact]
    public void S0RateChange_MorphsWithoutResimulating()
    {
        var computation = new WatchedComputation();
        var session = Live(PathsQuery + "&t=100", computation);
        var timestampMs = 0.0;

        foreach (var (id, value) in new[] { (Lab15.SpotId, 120.0), (Lab15.RateId, 0.05) })
        {
            var fills = computation.FillRequests.Count;

            session.ApplyParameter(id, value).Transition.ShouldBe(Transition.Morph, id);
            session.Refresh(Policy(), timestampMs += 16).View.ShouldBe(FillView.Final, id);

            computation.ReadyAfterRetarget.ShouldBe(PathCount, id);
            computation.FillRequests.Count.ShouldBe(fills, id);
            ShouldEqualFreshPaths(session);

            // A drag is continuous, holds the axes and re-simulates nothing either.
            session.ApplyParameter(id, value + Lab15Controls.Spec(id).Step, drag: true).Transition.ShouldBe(Transition.None, id);
            session.IsContinuousMove.ShouldBeTrue(id);
            session.HeldAxes.ShouldNotBeNull(id);
            session.Refresh(Policy(), timestampMs += 16).View.ShouldBe(FillView.Final, id);
            computation.ReadyAfterRetarget.ShouldBe(PathCount, id);
            computation.FillRequests.Count.ShouldBe(fills, id);
            session.DragEnd().ShouldBeTrue(id);
            session.TakePendingTransition().ShouldBe(Transition.Morph, id);
        }
    }

    [Fact]
    public void MaturityOrStepsChange_ResimulatesUnderHoldThenCrossFades()
    {
        foreach (var (id, value, other) in new[] { (Lab15.MaturityId, 0.5, 0.6), (Lab15.StepsId, 12.0, 26.0) })
        {
            var computation = new WatchedComputation();
            var session = Live(PathsQuery + "&t=100", computation);
            var complete = session.Complete;
            var policy = Policy(hold: 10 * 12);

            // A drag holds: the last full view, no axes, no preview.
            session.ApplyParameter(id, value, drag: true).Transition.ShouldBe(Transition.None, id);
            session.IsContinuousMove.ShouldBeFalse(id);
            session.Change.ShouldBe(FillChange.Held, id);
            session.HeldAxes.ShouldBeNull(id);
            session.Refresh(policy, 16).View.ShouldBe(FillView.Hold, id);
            computation.ReadyAfterRetarget.ShouldBe(0, id);
            session.Shown.ShouldBeSameAs(complete, id);

            session.DragEnd().ShouldBeFalse(id);
            var timestampMs = 16.0;
            RefreshUntilFinal(session, ref timestampMs, policy: policy);
            ShouldEqualFreshPaths(session);

            // A discrete change cross-fades: the point count changes.
            session.ApplyParameter(id, other).Transition.ShouldBe(Transition.CrossFade, id);
            session.Refresh(policy, timestampMs += 16).View.ShouldBe(FillView.Hold, id);
            computation.ReadyAfterRetarget.ShouldBe(0, id);
        }
    }

    [Fact]
    public void PathsChange_FillsOnlyNewPathsAndGrows()
    {
        var computation = new WatchedComputation();
        var session = Live(PathsQuery + "&t=100", computation);

        // A drag holds.
        session.ApplyParameter(Lab15.PathsId, 200, drag: true).Transition.ShouldBe(Transition.None);
        session.IsContinuousMove.ShouldBeFalse();
        session.Change.ShouldBe(FillChange.Held);
        session.DragEnd().ShouldBeFalse();

        session.ApplyParameter(Lab15.PathsId, 300).Transition.ShouldBe(Transition.Grow);
        session.Refresh(Policy(), 16).View.ShouldBe(FillView.Final);

        computation.ReadyAfterRetarget.ShouldBe(PathCount);
        computation.FillRequests[^1].ShouldBe((300, 200 * Steps));
        computation.Ready.ShouldBe(300);
        session.Playback.Max.ShouldBe(300);
    }

    [Fact]
    public void KStarDrag_IsContinuousAndResimulatesNothing()
    {
        var computation = new WatchedComputation();
        var session = Live(PathsQuery + "&t=100", computation);
        var shown = session.Shown!;
        var start = Lab15PathsChartModel.AxesFor(shown.Parameters, shown.Snapshot, computation);
        var fills = computation.FillRequests.Count;

        session.ApplyParameter(Lab15.CheckMoneynessId, 1.2, drag: true).Transition.ShouldBe(Transition.None);

        session.IsContinuousMove.ShouldBeTrue();
        session.HeldAxes.ShouldBe(start);
        session.Refresh(Policy(), 16).View.ShouldBe(FillView.Final);
        computation.ReadyAfterRetarget.ShouldBe(PathCount);
        computation.FillRequests.Count.ShouldBe(fills);
        session.Shown!.Parameters.CheckMoneyness.ShouldBe(1.2);
        ShouldEqualFreshPaths(session);

        // The release asks for none: the check and its marker redraw at once (DEC-582).
        session.DragEnd().ShouldBeTrue();
        session.HeldAxes.ShouldBeNull();
        session.TakePendingTransition().ShouldBe(Transition.None);
        session.ApplyParameter(Lab15.CheckMoneynessId, 0.9).Transition.ShouldBe(Transition.None);
    }

    [Fact]
    public void CanonicalQuery_IsLabLinkFormatOfCurrentStateWithoutT()
    {
        var session = Lab15Session.Open(En, "s=0badcafe&xi=0.5&rho=-0.3&kstar=1.2&paths=5000&t=9");

        session.CanonicalQuery.ShouldBe(LabLink.Format(Lab15.Definition, session.Values, session.Seed, 0));
        session.CanonicalQuery.ShouldStartWith("v=1&s=0badcafe&");
        session.CanonicalQuery.ShouldContain("xi=0.5");
        session.CanonicalQuery.ShouldContain("rho=-0.3");
        session.CanonicalQuery.ShouldContain("kstar=1.2");
        session.CanonicalQuery.ShouldContain("paths=5000");
        HasKey(session.CanonicalQuery, "t").ShouldBeFalse();
        HasKey(session.CanonicalQuery, "s0").ShouldBeFalse();
        HasKey(session.CanonicalQuery, "tab").ShouldBeFalse();
    }

    [Fact]
    public void ModelDrag_RecomputesSmileAndTermUnderTheCeilingAndLeavesSurfaceUncomputed()
    {
        var computation = new WatchedComputation();
        var session = Live(null, computation);
        var fills = computation.FillRequests.Count;
        var timestampMs = 0.0;

        foreach (var (id, value) in new[]
                 {
                     (Lab15.VolOfVolId, 0.35), (Lab15.CorrelationId, -0.6), (Lab15.MeanReversionId, 2.5),
                     (Lab15.InitialVarianceId, 0.045), (Lab15.LongRunVarianceId, 0.035), (Lab15.RateId, 0.04),
                     (Lab15.MaturityId, 0.9),
                 })
        {
            session.ApplyParameter(id, value, drag: true).Transition.ShouldBe(Transition.None, id);
            session.IsContinuousMove.ShouldBeTrue(id);
            session.Change.ShouldBe(FillChange.Continuous, id);

            // The model change drops the run to 0; frames fill the 40 maturity items under the
            // ceiling (DEC-565: several at the defaults), each one provisional.
            var frames = 0;
            do
            {
                frames++.ShouldBeLessThan(MaturityItems, id);
                session.Refresh(Policy(), timestampMs += 16).View.ShouldBe(FillView.Provisional, id);
                computation.ReadyAfterRetarget.ShouldBe(0, id);
            }
            while (computation.Ready < MaturityItems);

            frames.ShouldBeGreaterThan(1, id);
            computation.Ready.ShouldBe(MaturityItems, id);
            session.IsProvisional.ShouldBeTrue(id);
            session.Prefix.ShouldBe(MaturityItems, id);
            session.Shown!.Parameters.ShouldBe(session.Parameters, id);
            ShouldEqualFresh(session.Shown.Snapshot.Smile.ShouldNotBeNull(id), Fresh(session).Smile!);
            session.Shown.Snapshot.Surface.ShouldBeNull(id);

            // The next frame of the same values fills nothing: the surface waits for the release.
            var requests = computation.FillRequests.Count;
            session.Refresh(Policy(), timestampMs += 16).View.ShouldBe(FillView.Provisional, id);
            computation.FillRequests.Count.ShouldBe(requests, id);
            computation.Ready.ShouldBe(MaturityItems, id);
        }

        computation.FillRequests.Skip(fills).ShouldAllBe(request => request.MaxItems <= Lab15Session.PreviewItemsPerFrame);
    }

    [Fact]
    public void ModelDragRelease_ComputesTheSurface()
    {
        var computation = new WatchedComputation();
        var session = Live(null, computation);
        session.ApplyParameter(Lab15.VolOfVolId, 0.5, drag: true);
        session.Refresh(Policy(), 16).View.ShouldBe(FillView.Provisional);
        session.Shown!.Snapshot.Surface.ShouldBeNull();

        session.DragEnd().ShouldBeTrue();

        // The release is discrete (no AfterMove) and the hold cap fills the rest under the ceiling;
        // the surface item is a frame's fill of its own (DEC-566), one item's weight in path-steps.
        session.Change.ShouldBe(FillChange.Discrete);
        var timestampMs = 16.0;
        RefreshUntilFinal(session, ref timestampMs);
        computation.FillRequests[^1].ShouldBe((Items, Lab15Session.SmileItemWeight));
        computation.Ready.ShouldBe(Items);
        session.IsProvisional.ShouldBeFalse();
        session.Prefix.ShouldBe(Items);
        session.Shown!.Parameters.ShouldBe(session.Parameters);
        session.Shown.ShouldBeSameAs(session.Complete);
        var fresh = Fresh(session);
        ShouldEqualFresh(session.Shown.Snapshot.Smile!, fresh.Smile!);
        ShouldEqualFresh(session.Shown.Snapshot.Surface.ShouldNotBeNull(), fresh.Surface!);
    }

    [Fact]
    public void ModelDrag_HoldsTheAxes()
    {
        var session = Live(null);
        var shown = session.Shown!.Snapshot;
        var start = Lab15ChartModel.AxesFor(session.Parameters, shown, shown.Surface);

        session.ApplyParameter(Lab15.VolOfVolId, 1.2, drag: true);
        session.HeldAxes.ShouldBe(start);
        session.Refresh(Policy(), 16);
        session.ApplyParameter(Lab15.CorrelationId, 0.5, drag: true);
        session.Refresh(Policy(), 32);

        // The axes stay the drag-start ones while the values move them: the released state's differ.
        session.HeldAxes.ShouldBe(start);
        session.DragEnd().ShouldBeTrue();
        var timestampMs = 32.0;
        RefreshUntilFinal(session, ref timestampMs);
        var released = session.Shown!.Snapshot;
        Lab15ChartModel.AxesFor(session.Parameters, released, released.Surface).ShouldNotBe(start);

        // K*, the paths and the steps hold the last frame and no axes.
        foreach (var (id, value) in new[] { (Lab15.CheckMoneynessId, 1.2), (Lab15.PathsId, 5_000.0), (Lab15.StepsId, 52.0) })
        {
            var other = Live(null);
            other.ApplyParameter(id, value, drag: true);
            other.IsContinuousMove.ShouldBeFalse(id);
            other.Change.ShouldBe(FillChange.Held, id);
            other.HeldAxes.ShouldBeNull(id);
        }
    }

    [Fact]
    public void ModelDragEnd_ClearsHeldAxesAndAsksForMorph()
    {
        var session = Live(null);
        session.ApplyParameter(Lab15.VolOfVolId, 0.5, drag: true);
        session.HeldAxes.ShouldNotBeNull();
        session.TakePendingTransition().ShouldBe(Transition.None);

        session.DragEnd().ShouldBeTrue();

        session.HeldAxes.ShouldBeNull();
        session.TakePendingTransition().ShouldBe(Transition.Morph);

        // A held key move releases the same way, and so does a drag that ends where it began (DS-12).
        session.ApplyParameter(Lab15.SpotId, 120, drag: true);
        session.ApplyParameter(Lab15.SpotId, 100, drag: true);
        session.SliderKeyEnd().ShouldBeTrue();
        session.HeldAxes.ShouldBeNull();
        session.TakePendingTransition().ShouldBe(Transition.Morph);

        // A K* drag holds no axes, and its release asks for nothing.
        session.ApplyParameter(Lab15.CheckMoneynessId, 1.2, drag: true);
        session.DragEnd().ShouldBeFalse();
        session.HeldAxes.ShouldBeNull();
        session.TakePendingTransition().ShouldBe(Transition.None);

        // Opening clears held axes.
        session.ApplyParameter(Lab15.VolOfVolId, 0.6, drag: true);
        session.Reopen("xi=0.7").ShouldBeTrue();
        session.HeldAxes.ShouldBeNull();
    }

    [Fact]
    public void TransitionBetween_ModelAndPresetMorph_PathsKeysAskNone()
    {
        foreach (var (id, value) in new[]
                 {
                     (Lab15.SpotId, 120.0), (Lab15.RateId, 0.05), (Lab15.InitialVarianceId, 0.09),
                     (Lab15.LongRunVarianceId, 0.09), (Lab15.MeanReversionId, 3.0), (Lab15.VolOfVolId, 0.5),
                     (Lab15.CorrelationId, 0.0), (Lab15.MaturityId, 2.0),
                 })
        {
            Lab15Session.Open(En, null).ApplyParameter(id, value).Transition.ShouldBe(Transition.Morph, id);
        }

        foreach (var (id, value) in new[] { (Lab15.CheckMoneynessId, 1.2), (Lab15.PathsId, 5_000.0), (Lab15.StepsId, 52.0) })
        {
            Lab15Session.Open(En, null).ApplyParameter(id, value).Transition.ShouldBe(Transition.None, id);
        }

        foreach (var preset in Lab15.Definition.Presets)
        {
            Lab15Session.Open(En, "xi=0.9").ApplyPreset(preset.Id).Transition.ShouldBe(Transition.Morph, preset.Id);
        }
    }

    [Fact]
    public void TypedVarianceField_StoresVariance()
    {
        var session = Lab15Session.Open(En, null);

        session.ApplyTypedValue(Lab15.InitialVarianceId, "0.09").Applied.ShouldBeTrue();
        session.ApplyTypedValue(Lab15.LongRunVarianceId, "0.0625").Applied.ShouldBeTrue();
        session.Parameters.InitialVariance.ShouldBe(0.09);
        session.Parameters.LongRunVariance.ShouldBe(0.0625);
        session.CanonicalQuery.ShouldContain("v0=0.09");
        session.CanonicalQuery.ShouldContain("theta=0.0625");

        // A volatility typed into a variance field is a variance out of range, refused without a percent sign.
        var volatility = session.ApplyTypedValue(Lab15.InitialVarianceId, "30");
        volatility.Applied.ShouldBeFalse();
        volatility.Message.ShouldBe(Lab15Controls.Spec(Lab15.InitialVarianceId).RangeMessage(En.Lab, "v₀", 0.0025, 0.25));
        volatility.Message!.ShouldNotContain("%");
        session.Parameters.InitialVariance.ShouldBe(0.09);

        // The rate, by contrast, is typed in percent (DEC-396).
        session.ApplyTypedValue(Lab15.RateId, "3.1").Applied.ShouldBeTrue();
        session.Parameters.Rate.ShouldBe(0.031);
        session.ApplyTypedValue(Lab15.RateId, "11").Message!.ShouldContain("%");
    }

    [Fact]
    public void PathsKeysAndSeedChange_FillNothingOnSmile()
    {
        var computation = new WatchedComputation();
        var session = Live(null, computation);
        var timestampMs = 0.0;

        var changes = new (string Name, Func<Lab15Session, LabChange> Change)[]
        {
            ("kstar", s => s.ApplyParameter(Lab15.CheckMoneynessId, 1.2)),
            ("paths", s => s.ApplyParameter(Lab15.PathsId, 5_000)),
            ("steps", s => s.ApplyParameter(Lab15.StepsId, 52)),
            ("seed", s => s.ApplySeed(FakeNewSeed(7))),
        };

        foreach (var (name, change) in changes)
        {
            var filled = computation.ItemsFilled;

            change(session).Applied.ShouldBeTrue(name);
            var fill = session.Refresh(Policy(), timestampMs += 16);

            fill.View.ShouldBe(FillView.Final, name);
            computation.ReadyAfterRetarget.ShouldBe(Items, name);
            computation.ItemsFilled.ShouldBe(filled, name);
            session.IsProvisional.ShouldBeFalse(name);
            session.Shown!.Parameters.ShouldBe(session.Parameters, name);
        }
    }

    [Fact]
    public void Preset_SetsTheFiveVarianceProcessValuesKeepsTheRest()
    {
        var expected = new Dictionary<string, (double V0, double Theta, double Kappa, double Xi, double Rho)>
        {
            ["equity-skew"] = (0.04, 0.04, 2, 0.5, -0.7),
            ["symmetric-smile"] = (0.04, 0.04, 2, 0.8, 0),
            ["near-black-scholes"] = (0.04, 0.04, 2, 0.01, 0),
            ["rising-term"] = (0.02, 0.06, 1.5, 0.4, -0.5),
        };
        Lab15.Definition.Presets.Select(p => p.Id).ShouldBe(expected.Keys);

        foreach (var (id, process) in expected)
        {
            var session = Lab15Session.Open(
                En, "s=0000abcd&s0=50&rate=0.01&v0=0.1&theta=0.1&kappa=5&xi=0.9&rho=0.3&maturity=2&kstar=1.2"
                + "&paths=5000&steps=52");

            session.ApplyPreset(id).Transition.ShouldBe(Transition.Morph, id);

            session.Parameters.ShouldBe(
                new Lab15Parameters(
                    Lab15Tab.Smile, 50, 0.01, process.V0, process.Theta, process.Kappa, process.Xi, process.Rho, 2, 1.2,
                    5_000, 52),
                id);
            session.Seed.ShouldBe(new Seed(0xabcd), id);
        }
    }

    [Fact]
    public void TryThis_OffersOnlyActiveTabsItems()
    {
        var session = Lab15Session.Open(En, "paths=100&steps=52");

        session.TryThisOffered.Select(t => t.Id).ShouldBe(SmileTryThis);
        session.TryThisOffered.ShouldAllBe(t => (int)t.Values[Lab15.TabId] == Lab15.Smile);

        session.ApplyParameter(Lab15.TabId, Lab15.Paths);

        session.TryThisOffered.Select(t => t.Id).ShouldBe(PathsTryThis);
        session.TryThisOffered.ShouldAllBe(t => (int)t.Values[Lab15.TabId] == Lab15.Paths);
        Lab15.Definition.TryThis.Count.ShouldBe(6);
    }

    [Fact]
    public void TryThis_SetsItsTabAndEndsAtMax()
    {
        // Level 1: nothing fills synchronously. From the Smile tab the tab change cross-fades.
        var session = Lab15Session.Open(En, null, workWarningLevel: 1);

        session.ApplyTryThis("try-variance-hits-zero").Transition.ShouldBe(Transition.CrossFade);

        session.Tab.ShouldBe(Lab15Tab.Paths);
        session.Parameters.Paths.ShouldBe(Lab15.DefaultPaths);
        session.Parameters.VolOfVol.ShouldBe(1);
        session.Parameters.MeanReversion.ShouldBe(1);
        session.Playback.Max.ShouldBe(Lab15.DefaultPaths);
        session.Playback.Progress.ShouldBe(Lab15.DefaultPaths);
        session.Playback.State.ShouldBe(PlaybackState.Completed);
    }

    [Fact]
    public void TryThis_EveryPathsItem_IsAtOrBelowPathsWorkWarningLevel()
    {
        var paths = Lab15.Definition.TryThis.Where(t => (int)t.Values[Lab15.TabId] == Lab15.Paths).ToList();
        paths.Select(t => t.Id).ShouldBe(PathsTryThis);

        foreach (var tryThis in paths)
        {
            // Level 1 on opening, so nothing fills; the item's work is compared with the real level.
            var session = Lab15Session.Open(En, null, workWarningLevel: 1);

            session.ApplyTryThis(tryThis.Id).Applied.ShouldBeTrue(tryThis.Id);

            session.Tab.ShouldBe(Lab15Tab.Paths, tryThis.Id);
            session.WorkTotal.ShouldBeLessThanOrEqualTo(Lab15.PathsWorkWarningLevel, tryThis.Id);
        }
    }

    [Fact]
    public void DefaultPaths_IsLargestLadderRungAtOrBelowLevel()
    {
        // DEC-581: the largest of 2 000, 1 000, 500, 200 and 100 whose default year of steps stays at
        // or below the level, else 100; each one a rung of the paths ladder.
        int[] candidates = [2_000, 1_000, 500, 200, 100];
        candidates.ShouldAllBe(c => Lab15Controls.PathsLadder.Contains(c));
        var stepCount = Lab15.StepCount(
            Lab15.Definition.Parameter(Lab15.MaturityId).Default, Lab15.DefaultStepsPerYear);
        var expected = candidates.FirstOrDefault(c => (long)c * stepCount <= Lab15.PathsWorkWarningLevel, 100);

        Lab15.DefaultPaths.ShouldBe(expected);
        Lab15.Definition.Parameter(Lab15.PathsId).Default.ShouldBe(expected);
    }

    [Fact]
    public void TryThis_SetsTheListedValuesAndKeepsTheSeed()
    {
        foreach (var tryThis in Lab15Session.Open(En, null).TryThisOffered)
        {
            var session = Lab15Session.Open(En, "s=0000abcd&s0=50&xi=0.9&kstar=1.2&paths=5000");
            var before = session.Values;

            session.ApplyTryThis(tryThis.Id).Applied.ShouldBeTrue(tryThis.Id);

            foreach (var parameter in Lab15.Definition.Parameters)
            {
                var value = tryThis.Values.TryGetValue(parameter.Id, out var listed) ? listed : before[parameter.Id];
                session.Values[parameter.Id].ShouldBe(value, $"{tryThis.Id} {parameter.Id}");
            }

            session.Seed.ShouldBe(new Seed(0xabcd), tryThis.Id);
            session.HasProgress.ShouldBeFalse(tryThis.Id);
            session.Playback.Progress.ShouldBe(Items, tryThis.Id);
        }
    }

    [Fact]
    public void Caps_AreInPathSteps_SmileItemWeighted()
    {
        // The preview cap allows exactly the 40 maturity items, the hold cap at least the 41.
        (Lab15Session.PreviewItemsPerFrame % Lab15Session.SmileItemWeight).ShouldBe(0);
        (Lab15Session.PreviewItemsPerFrame / Lab15Session.SmileItemWeight).ShouldBe(MaturityItems);
        (Lab15Session.HoldItemsPerFrame / Lab15Session.SmileItemWeight).ShouldBeGreaterThanOrEqualTo(Items);
        Lab15Session.RefillItemsPerFrame.ShouldBe(Lab15Session.HoldItemsPerFrame);
        Lab15Session.SmileWorkWarningLevel.ShouldBe(Items * Lab15Session.SmileItemWeight);
        Lab15Session.SmileWorkWarningLevel.ShouldBeLessThan(Lab15.PathsWorkWarningLevel);
        Lab15Session.DragCharacteristicFunctionsPerFrame.ShouldBe(Lab15RunComputation.DefaultDragCharacteristicFunctionsPerFrame);
        Lab15Session.ReleaseCharacteristicFunctionsPerFrame.ShouldBe(Lab15RunComputation.DefaultReleaseCharacteristicFunctionsPerFrame);

        // A model drag's Smile frame asks for the 40 maturity items' path-steps; the run gets the 40.
        var computation = new WatchedComputation(characteristicFunctionsPerFrame: int.MaxValue - 1);
        var session = Live(null, computation);
        session.ApplyParameter(Lab15.VolOfVolId, 0.5, drag: true);
        session.Refresh(Policy(), 16);
        computation.FillRequests[^1].ShouldBe((Items, MaturityItems * Lab15Session.SmileItemWeight));
        computation.Ready.ShouldBe(MaturityItems);
    }

    [Fact]
    public void ModelDrag_PastTheCeiling_HoldsSmileAndTermUntilFortyItems()
    {
        // Every frame's fill finishes exactly one item (a ceiling now stops inside an item, spec
        // Q-071 rule 7, so the frame fills one whole item instead).
        var computation = new SteppedComputation { OneItemPerFrame = true };
        var session = Live(null, computation);
        var complete = session.Complete!;
        var model = Lab15ChartModel.Reusable().Update(complete.Snapshot, complete.Parameters);
        var timestampMs = 0.0;

        session.ApplyParameter(Lab15.VolOfVolId, 0.5, drag: true);

        for (var frame = 1; frame < MaturityItems; frame++)
        {
            session.Refresh(Policy(), timestampMs += 16).View.ShouldBe(FillView.Provisional, frame.ToString());
            session.Prefix.ShouldBe(frame);
            session.Shown!.Snapshot.Smile.ShouldBeNull();
            session.Complete.ShouldBeSameAs(complete);

            // The stage draws the last complete smile, term structure and surface, held together and marked.
            model.Update(session.Shown.Snapshot, session.Shown.Parameters, session.HeldAxes, markHeld: session.IsContinuousMove);
            model.HoldsSmile.ShouldBeTrue();
            model.MarksHeldSmile.ShouldBeTrue();
            model.MarksHeldSurface.ShouldBeTrue();
            model.Smile.ShouldBeSameAs(complete.Snapshot.Smile);
            model.Surface.ShouldBeSameAs(complete.Snapshot.Surface);
        }

        // The fortieth item completes the smile and the term structure; the surface stays held.
        session.Refresh(Policy(), timestampMs += 16).View.ShouldBe(FillView.Provisional);
        session.Prefix.ShouldBe(MaturityItems);
        ShouldEqualFresh(session.Shown!.Snapshot.Smile.ShouldNotBeNull(), Fresh(session).Smile!);
        model.Update(session.Shown.Snapshot, session.Shown.Parameters, session.HeldAxes, markHeld: session.IsContinuousMove);
        model.HoldsSmile.ShouldBeFalse();
        model.MarksHeldSurface.ShouldBeTrue();

        // Then nothing more until the release.
        session.Refresh(Policy(), timestampMs += 16);
        computation.Ready.ShouldBe(MaturityItems);
    }

    [Fact]
    public void Frame_StoppedMidItem_RequestsNextFrame()
    {
        // Spec Q-071 rules 7 and 15: a budget of one phi-equivalent stops each frame's fill inside
        // the first item. Such a frame advances no item, is not complete, so the stage asks for the
        // next frame, which resumes the item.
        var computation = new WatchedComputation(characteristicFunctionsPerFrame: 1);
        var session = Live(null, computation);
        var timestampMs = 0.0;
        session.ApplyParameter(Lab15.VolOfVolId, 0.5, drag: true);

        var frames = 0;
        do
        {
            var fill = session.Refresh(Policy(), timestampMs += 16);
            frames++;
            fill.IsComplete.ShouldBeFalse();
            fill.Failed.ShouldBeFalse();
            fill.View.ShouldBe(FillView.Provisional);
        }
        while (computation.Ready == 0);

        frames.ShouldBeGreaterThan(1);
        computation.Ready.ShouldBe(1);
        session.Prefix.ShouldBe(1);
        computation.FillRequests.Count.ShouldBeGreaterThanOrEqualTo(frames);
    }

    [Fact]
    public void OnMoveStarting_SetsComputationMoving()
    {
        // Spec Q-071 rule 7 (DEC-591): a continuous move tells the computation on both tabs; a
        // held drag does not.
        var smile = new WatchedComputation();
        var session = Live(null, smile);
        smile.IsMoving.ShouldBeFalse();
        session.ApplyParameter(Lab15.CheckMoneynessId, 1.2, drag: true);
        session.IsContinuousMove.ShouldBeFalse();
        smile.IsMoving.ShouldBeFalse();
        session.DragEnd();

        session.ApplyParameter(Lab15.VolOfVolId, 0.5, drag: true);
        session.IsContinuousMove.ShouldBeTrue();
        smile.IsMoving.ShouldBeTrue();

        var paths = new WatchedComputation();
        var onPaths = Live(PathsQuery + "&t=100", paths);
        paths.IsMoving.ShouldBeFalse();
        StartV0Drag(onPaths);
        paths.IsMoving.ShouldBeTrue();
    }

    [Fact]
    public void Release_ClearsComputationMoving()
    {
        var computation = new WatchedComputation();
        var session = Live(null, computation);
        session.ApplyParameter(Lab15.VolOfVolId, 0.5, drag: true);
        computation.IsMoving.ShouldBeTrue();

        session.DragEnd().ShouldBeTrue();
        computation.IsMoving.ShouldBeFalse();
        session.IsContinuousMove.ShouldBeFalse();

        // A slider key's release too, on Paths as on Smile.
        var paths = new WatchedComputation();
        var onPaths = Live(PathsQuery + "&t=100", paths);
        StartV0Drag(onPaths);
        onPaths.SliderKeyEnd().ShouldBeTrue();
        paths.IsMoving.ShouldBeFalse();
    }

    [Fact]
    public void Open_ClearsComputationMoving()
    {
        var computation = new WatchedComputation();
        var session = Live(null, computation);
        session.ApplyParameter(Lab15.VolOfVolId, 0.5, drag: true);
        computation.IsMoving.ShouldBeTrue();

        session.Reopen("xi=0.7").ShouldBeTrue();

        computation.IsMoving.ShouldBeFalse();
        session.IsContinuousMove.ShouldBeFalse();
    }

    [Fact]
    public void Refresh_ModelDragFrameFromThirtySevenItems_NeverReachesFinal()
    {
        // DEC-566: the provisional cap from 37 is 4, which takes in the surface; the ceiling,
        // lifted for that frame, would not stop it.
        var computation = new SteppedComputation();
        var session = Live(null, computation);
        var timestampMs = 0.0;
        session.ApplyParameter(Lab15.VolOfVolId, 0.5, drag: true);
        computation.Ceiling = 1;
        do
        {
            session.Refresh(Policy(), timestampMs += 16).View.ShouldBe(FillView.Provisional);
        }
        while (computation.Ready < 37);

        session.Prefix.ShouldBe(37);
        computation.Ceiling = int.MaxValue;

        for (var frame = 0; frame < 3; frame++)
        {
            session.Refresh(Policy(), timestampMs += 16).View.ShouldBe(FillView.Provisional, frame.ToString());
            session.Prefix.ShouldBe(MaturityItems, frame.ToString());
            session.Shown!.Snapshot.Surface.ShouldBeNull(frame.ToString());
        }

        session.DragEnd().ShouldBeTrue();
        RefreshUntilFinal(session, ref timestampMs).ShouldBe(1);
        session.Shown!.Snapshot.Surface.ShouldNotBeNull();
    }

    [Fact]
    public void Refresh_ModelDragOnPathsAtDefaults_PreviewsFirstPreviewPathCountPaths()
    {
        // At the defaults the preview cap fits 79 paths of 252 steps; the preview stops at 50 (question 25).
        var computation = new WatchedComputation();
        var session = Live($"tab=paths&t={Lab15.DefaultPaths}", computation);
        session.PreviewPathCount.ShouldBe(Lab15.DrawnPathCount);

        StartV0Drag(session);
        session.Refresh(PreviewPolicy, 16).View.ShouldBe(FillView.Provisional);

        session.IsProvisional.ShouldBeTrue();
        session.Prefix.ShouldBe(session.PreviewPathCount);
        session.Prefix.ShouldBe(50);
        computation.Ready.ShouldBe(50);
    }

    [Fact]
    public void Refresh_ModelDragOnPathsSecondFrame_StaysAtPreviewPathCount()
    {
        var computation = new WatchedComputation();
        var session = Live(PathsQuery + "&t=100", computation);
        session.PreviewPathCount.ShouldBe(Lab15.DrawnPathCount);
        StartV0Drag(session);
        session.Refresh(PreviewPolicy, 16);
        var requests = computation.FillRequests.Count;

        session.Refresh(PreviewPolicy, 32).View.ShouldBe(FillView.Provisional);

        computation.FillRequests.Count.ShouldBe(requests);
        computation.Ready.ShouldBe(session.PreviewPathCount);
        session.Prefix.ShouldBe(session.PreviewPathCount);
    }

    [Fact]
    public void Refresh_ModelDragOnPathsAtLargeStepCount_PreviewsFloorOfCapOverSteps()
    {
        // T = 3 at 504 steps a year: 1 512 steps, floor(20 000 / 1 512) = 13 paths, at or above 10.
        var computation = new WatchedComputation();
        var session = Lab15Session.Open(En, "tab=paths&paths=100&steps=504&maturity=3&t=100", computation);
        var timestampMs = 0.0;
        RefreshUntilFinal(session, ref timestampMs, policy: PreviewPolicy);
        session.StepCount.ShouldBe(1512);
        session.PreviewPathCount.ShouldBe(13);

        StartV0Drag(session);
        for (var frame = 1; frame <= 2; frame++)
        {
            session.Refresh(PreviewPolicy, timestampMs += 16).View.ShouldBe(FillView.Provisional, frame.ToString());
            session.Prefix.ShouldBe(13, frame.ToString());
            computation.Ready.ShouldBe(13, frame.ToString());
        }
    }

    [Fact]
    public void Refresh_ModelDragReleaseOnPaths_RefillsEveryPath()
    {
        var computation = new WatchedComputation();
        var session = Live(PathsQuery + "&t=100", computation);
        StartV0Drag(session);
        session.Refresh(PreviewPolicy, 16);
        session.Prefix.ShouldBe(session.PreviewPathCount);

        session.DragEnd().ShouldBeTrue();
        var timestampMs = 16.0;
        RefreshUntilFinal(session, ref timestampMs, policy: PreviewPolicy);

        computation.Ready.ShouldBe(PathCount);
        session.IsProvisional.ShouldBeFalse();
        ShouldEqualFreshPaths(session);
    }

    [Fact]
    public void Refresh_ModelDragOnSmile_IsNotLimited()
    {
        // The paths value would limit a Paths preview to 13; on Smile the drag fills the 40 maturity items.
        var computation = new WatchedComputation(characteristicFunctionsPerFrame: int.MaxValue - 1);
        var session = Live("paths=100&steps=504&maturity=3", computation);
        session.PreviewPathCount.ShouldBe(13);

        StartV0Drag(session);
        session.Refresh(PreviewPolicy, 16).View.ShouldBe(FillView.Provisional);

        computation.FillRequests[^1].Target.ShouldBe(Items);
        session.Prefix.ShouldBe(MaturityItems);
    }

    private static FillPolicy PreviewPolicy =>
        new(Lab15Session.PreviewItemsPerFrame, Lab15Session.HoldItemsPerFrame, Lab15Session.RefillItemsPerFrame);

    // A continuous v0 drag one step up.
    private static void StartV0Drag(Lab15Session session)
    {
        var value = session.Values[Lab15.InitialVarianceId] + Lab15Controls.Spec(Lab15.InitialVarianceId).Step;
        session.ApplyParameter(Lab15.InitialVarianceId, value, drag: true);
        session.IsContinuousMove.ShouldBeTrue();
    }

    // Lab15RunComputation with a ceiling the test sets between frames; a frame's path-steps are
    // weighted back into Smile items as Lab15RunComputation's.
    private sealed class SteppedComputation : ILab15Computation
    {
        private Lab15Run? _run;

        public int Ceiling { get; set; } = int.MaxValue;

        // A frame's fill finishes one whole item, with no ceiling.
        public bool OneItemPerFrame { get; set; }

        public bool IsMoving { get; set; }

        public int Ready => _run?.Ready ?? 0;

        public int Max => _run?.Max ?? 0;

        public void Retarget(Lab15Parameters parameters, Seed seed)
        {
            if (_run is null)
            {
                _run = Lab15Run.Unfilled(parameters, seed);
            }
            else
            {
                _run.Retarget(parameters, seed);
            }
        }

        public int Fill(int target, int maxItems) =>
            maxItems == int.MaxValue
                ? _run!.Fill(target, maxItems)
                : OneItemPerFrame
                    ? _run!.Fill(target, Math.Min(1, maxItems / Lab15Session.SmileItemWeight))
                    : _run!.Fill(target, maxItems / Lab15Session.SmileItemWeight, Ceiling);

        public Lab15Snapshot Snapshot(int progress) => _run!.Snapshot(progress);

        public Lab15Snapshot Provisional(int progress) => _run!.Provisional(progress);

        public double Spot(int path, int step) => PathsRun.Spot(path, step);

        public double Variance(int path, int step) => PathsRun.Variance(path, step);

        public bool ReachedZero(int path) => PathsRun.ReachedZero(path);

        private Lab15PathsRun PathsRun =>
            _run?.PathsRun ?? throw new NotSupportedException("This computation has no Paths run.");
    }

    // The default computation, watched: every fill request, the retargets, the items each fill
    // added, the ready count the last retarget left, and failures on demand. A ceiling given here
    // is both the drag and the release ceiling; without one, the session's two.
    internal sealed class WatchedComputation(int? characteristicFunctionsPerFrame = null)
        : ILab15Computation
    {
        private readonly Lab15RunComputation _inner = characteristicFunctionsPerFrame is { } ceiling
            ? new(ceiling, ceiling)
            : new();

        public bool IsMoving
        {
            get => _inner.IsMoving;
            set => _inner.IsMoving = value;
        }

        public bool ThrowOnFill { get; set; }

        public int Retargets { get; private set; }

        public long ItemsFilled { get; private set; }

        public int ReadyAfterRetarget { get; private set; }

        public List<(int Target, int MaxItems)> FillRequests { get; } = [];

        public int Ready => _inner.Ready;

        public int Max => _inner.Max;

        public void Retarget(Lab15Parameters parameters, Seed seed)
        {
            Retargets++;
            _inner.Retarget(parameters, seed);
            ReadyAfterRetarget = _inner.Ready;
        }

        public int Fill(int target, int maxItems)
        {
            FillRequests.Add((target, maxItems));
            if (ThrowOnFill)
            {
                throw new InvalidOperationException("Simulated fill failure.");
            }

            var before = _inner.Ready;
            var ready = _inner.Fill(target, maxItems);
            ItemsFilled += ready - before;
            return ready;
        }

        public Lab15Snapshot Snapshot(int progress) => _inner.Snapshot(progress);

        public Lab15Snapshot Provisional(int progress) => _inner.Provisional(progress);

        public double Spot(int path, int step) => _inner.Spot(path, step);

        public double Variance(int path, int step) => _inner.Variance(path, step);

        public bool ReachedZero(int path) => _inner.ReachedZero(path);
    }
}
