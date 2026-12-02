using System.Buffers.Binary;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// A LAB12 session (spec Q-040, task 3): the hooks table, the caps, the two-level seam kept on
// reopen, the grid warning, the held axes of a model drag and the morph at its release, the Monte
// Carlo re-fold within the preview cap, the transitions, presets, Try this and the percent hooks.
// Sizes stay small (n <= 12, paths <= 20 000); the above-level states are reached through injected
// levels.
public class Lab12SessionTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private const string BaseUri = "https://quant.example/";

    // The injected work level: 1 000 paths sit exactly at it; 1 001 is above.
    private const int Level = 1_000;
    private const string AtLevel = "paths=1000";
    private const string AboveLevel = "paths=1001";

    // A small complete run at the default grid.
    private const string Small = "paths=2000";

    // Small caps for the tests that need several frames at small sizes: a preview of 500 paths, a
    // hold of 1 000, a refill of 2 000.
    private static FillPolicy SmallPolicy() => new(500, 1_000, 2_000);

    private static FillPolicy Policy() =>
        new(Lab12Session.PreviewItemsPerFrame, Lab12Session.HoldItemsPerFrame, Lab12Session.RefillItemsPerFrame);

    private static Seed FakeNewSeed(uint value) =>
        Seed.New(bytes => BinaryPrimitives.WriteUInt32LittleEndian(bytes, value));

    // Frames 16 ms apart until the result is final (at most limit frames), never provisional; returns the last.
    private static LabFrameFill FramesUntilFinal(Lab12Session session, FillPolicy policy, ref double timestampMs, int limit = 200)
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
    private static Lab12Session Live(string? query, WatchedComputation? computation = null, FillPolicy? policy = null)
    {
        var session = Lab12Session.Open(En, query, computation);
        session.Refresh(policy ?? Policy(), 0).View.ShouldBe(FillView.Final);
        return session;
    }

    // The exact result: a new run with the session's final inputs.
    private static Lab12Snapshot Fresh(Lab12Session session) =>
        new Lab12Run(session.Parameters, session.Seed).Snapshot(session.Parameters.Paths);

    private static void ShouldEqualEstimate(Estimate shown, Estimate fresh)
    {
        shown.IsDefined.ShouldBe(fresh.IsDefined);
        shown.Reason.ShouldBe(fresh.Reason);
        if (fresh.IsDefined)
        {
            shown.Value.ShouldBe(fresh.Value);
        }
    }

    private static void ShouldEqualFresh(Lab12Snapshot shown, Lab12Snapshot fresh)
    {
        shown.Progress.ShouldBe(fresh.Progress);
        shown.Prefix.ShouldBe(fresh.Prefix);
        ShouldEqualEstimate(shown.Strip.MaxNodeError, fresh.Strip.MaxNodeError);
        ShouldEqualEstimate(shown.Strip.MaxInterpolatedError, fresh.Strip.MaxInterpolatedError);
        for (var s = 0; s < Lab12.McStrikeCount; s++)
        {
            ShouldEqualEstimate(shown.McPrices[s], fresh.McPrices[s]);
            ShouldEqualEstimate(shown.McStandardErrors[s], fresh.McStandardErrors[s]);
        }
    }

    // A session opened small, then changed.
    private static Lab12Session Changed(string query, Func<Lab12Session, LabChange> change)
    {
        var session = Lab12Session.Open(En, query);
        change(session).Applied.ShouldBeTrue();
        return session;
    }

    private static bool HasKey(string query, string key) =>
        query.Split('&').Any(pair => pair.StartsWith(key + "=", StringComparison.Ordinal));

    [Fact]
    public void FromLink_OpensParsedState()
    {
        var link = LabLink.Parse(
            Lab12.Definition,
            "v=1&s=0000abcd&s0=120&rate=0.05&sigma=0.3&maturity=2&n=10&eta=0.5&damping=2&quad=trapezoid&interp=linear"
            + "&paths=2000&kstar=1.5");

        var session = Lab12Session.FromLink(En, link);

        session.Parameters.ShouldBe(new Lab12Parameters(
            120, 0.05, 0.3, 2, 10, 0.5, 2, Lab12Quadrature.Trapezoid, Lab12Interpolation.Linear, 2_000, 1.5));
        session.Seed.ShouldBe(new Seed(0xabcd));
        session.Playback.Progress.ShouldBe(2_000);
        session.Playback.Max.ShouldBe(2_000);
        session.Playback.State.ShouldBe(PlaybackState.Completed);
        session.WorkWarningLevel.ShouldBe(Lab12.WorkWarningLevel);
        session.GridWarningExponent.ShouldBe(Lab12.GridWarningExponent);
        session.HasResult.ShouldBeTrue();
        session.Shown!.Snapshot.Progress.ShouldBe(2_000);
        session.Shown.Snapshot.Prefix.ShouldBe(2_000);
        session.Shown.Parameters.ShouldBe(session.Parameters);
        session.HeldAxes.ShouldBeNull();
        session.Notices.ShouldBeEmpty();
    }

    [Fact]
    public void FromLink_InvalidKey_OpensDefaultWithNotice()
    {
        var link = LabLink.Parse(Lab12.Definition, "sigma=2&s0=150&paths=2000");

        var session = Lab12Session.FromLink(En, link);

        session.Parameters.Volatility.ShouldBe(0.2);
        session.Parameters.Spot.ShouldBe(150);
        session.Parameters.Paths.ShouldBe(2_000);
        session.Notices.ShouldBe(Lab12LinkNotices.For(link, En.Lab, En.Lab12));
        var notice = session.Notices.ShouldHaveSingleItem();
        notice.Kind.ShouldBe(LabNoticeKind.Rejected);
        notice.Text.ShouldContain(En.Lab12.ParameterLabel(Lab12.VolatilityId));
    }

    [Fact]
    public void Open_AtOrBelowLevel_FillsSynchronously()
    {
        var computation = new WatchedComputation();

        var session = Lab12Session.Open(En, AtLevel, computation, Level);

        session.WorkTotal.ShouldBe(Level);
        session.WorkWarningLevel.ShouldBe(Level);
        session.IsLive.ShouldBeFalse();
        computation.Ready.ShouldBe(1_000);
        computation.Max.ShouldBe(1_000);
        computation.FillRequests.ShouldBe([(1_000, int.MaxValue)]);
        session.HasResult.ShouldBeTrue();
        session.DrawState.ShouldBe(LabDrawState.Result);
        session.DrawPendingReason.ShouldBeNull();
        session.Complete!.Snapshot.Progress.ShouldBe(1_000);
        session.Shown.ShouldBeSameAs(session.Complete);
    }

    [Fact]
    public void Open_AboveLevel_DoesNotFillSynchronously()
    {
        var computation = new WatchedComputation();

        var session = Lab12Session.Open(En, AboveLevel, computation, Level);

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

        // The deterministic parts are drawn with no run (rule 2).
        session.Theory.ShouldBe(Lab12Theory.For(session.Parameters));
    }

    [Fact]
    public void ModelDragEnd_IsAfterMoveAndAsksForMorphWhenAxisMoved()
    {
        var session = Live(Small);
        session.ApplyParameter(Lab12.VolatilityId, 0.3, drag: true);
        session.HeldAxes.ShouldNotBeNull();
        session.TakePendingTransition().ShouldBe(Transition.None);

        session.DragEnd().ShouldBeTrue();

        session.Change.ShouldBe(FillChange.AfterMove);
        session.HeldAxes.ShouldBeNull();
        session.TakePendingTransition().ShouldBe(Transition.Morph);

        // A held key move releases the same way.
        session.ApplyParameter(Lab12.SpotId, 120, drag: true);
        session.SliderKeyEnd().ShouldBeTrue();
        session.Change.ShouldBe(FillChange.AfterMove);
        session.TakePendingTransition().ShouldBe(Transition.Morph);

        // A drag that ends where it began has no axes to morph to.
        var back = Lab12Session.Open(En, Small);
        back.ApplyParameter(Lab12.SpotId, 120, drag: true);
        back.ApplyParameter(Lab12.SpotId, 100, drag: true);
        back.DragEnd().ShouldBeTrue();
        back.HeldAxes.ShouldBeNull();
        back.TakePendingTransition().ShouldBe(Transition.None);

        // A paths or n drag holds no axes.
        var sizes = Lab12Session.Open(En, Small);
        sizes.ApplyParameter(Lab12.PathsId, 5_000, drag: true);
        sizes.ApplyParameter(Lab12.GridExponentId, 10, drag: true);
        sizes.HeldAxes.ShouldBeNull();
        sizes.DragEnd().ShouldBeFalse();
        sizes.TakePendingTransition().ShouldBe(Transition.None);
    }

    [Fact]
    public void TypedValue_GridSize_IsReadAsNAndRefusedOffTheLadder()
    {
        // DEC-376: the Grid size field shows and reads N; n = log2 N is stored and linked.
        var session = Lab12Session.Open(En, "paths=2000");

        session.Parameters.GridExponent.ShouldBe(12);
        session.ApplyTypedValue(Lab12.GridExponentId, "1024").Applied.ShouldBeTrue();
        session.Parameters.GridExponent.ShouldBe(10);
        session.Parameters.GridSize.ShouldBe(1_024);
        session.CanonicalQuery.ShouldContain("n=10");
        session.ApplyTypedValue(Lab12.GridExponentId, "65 536").Applied.ShouldBeTrue();
        session.Parameters.GridExponent.ShouldBe(16);

        // Not a power of two in 64..65 536 - the exponent itself included - is refused naming N's range.
        foreach (var text in new[] { "12", "4000", "32", "131072", "abc" })
        {
            var refused = session.ApplyTypedValue(Lab12.GridExponentId, text);
            refused.Applied.ShouldBeFalse(text);
            refused.Message.ShouldBe("N must be a power of two between 64 and 65 536.", text);
        }

        session.Parameters.GridExponent.ShouldBe(16);
    }

    [Fact]
    public void TypedValue_OutOfRange_IsRefusedKeepingLastValid()
    {
        var session = Lab12Session.Open(En, "s0=80&paths=2000");
        var before = session.Parameters;

        foreach (var (id, text, min, max) in new[]
                 {
                     (Lab12.SpotId, "5", 10.0, 300.0),
                     (Lab12.MaturityId, "0.01", 0.05, 3),
                     (Lab12.FrequencyStepId, "2", 0.01, 1),
                     (Lab12.DampingId, "0.05", 0.1, 5),
                     (Lab12.IntegrandStrikeId, "3", 0.5, 2),
                 })
        {
            var change = session.ApplyTypedValue(id, text);

            change.Applied.ShouldBeFalse(id);
            change.Message.ShouldBe(Lab12Controls.Spec(id).RangeMessage(En.Lab, En.Lab12.ParameterSymbol(id), min, max), id);
        }

        var grid = session.ApplyTypedValue(Lab12.GridExponentId, "17");
        var paths = session.ApplyTypedValue(Lab12.PathsId, "2.5");
        var unparsed = session.ApplyTypedValue(Lab12.SpotId, "abc");

        grid.Applied.ShouldBeFalse();
        grid.Message.ShouldBe(En.Lab12.GridSizeMessage);
        paths.Applied.ShouldBeFalse();
        paths.Message.ShouldBe(En.Lab.WholeNumberMessage(En.Lab12.ParameterLabel(Lab12.PathsId), 1_000, 200_000));
        unparsed.Applied.ShouldBeFalse();
        unparsed.Message.ShouldBe(Lab12Controls.Spec(Lab12.SpotId).NumberMessage(En.Lab, "S₀", 10, 300));
        session.ApplyTypedValue(Lab12.DampingId, "1,5").Message.ShouldBe(En.Lab.CommaDecimalMessage);
        Should.Throw<ArgumentException>(() => session.ApplyTypedValue(Lab12.QuadratureId, "1"));
        session.Parameters.ShouldBe(before);
    }

    [Fact]
    public void ShareUrl_IsAbsoluteLab12Link()
    {
        var session = Lab12Session.Open(En, "s=12345678&n=10&paths=2000");

        session.ShareUrl(BaseUri).ShouldBe(
            "https://quant.example/labs/carr-madan-and-fft-pricing?" + session.CanonicalQuery);
        session.ShareUrl("https://quant.example").ShouldBe(session.ShareUrl(BaseUri));
        Lab12Session.RelativePath.ShouldBe("labs/" + Lab12.Slug);
    }

    [Fact]
    public void ComputationError_SetsFailedAndKeepsLastSnapshot()
    {
        var computation = new WatchedComputation();
        var session = Lab12Session.Open(En, Small, computation);
        var last = session.Complete;
        computation.ThrowOnFill = true;

        session.ApplyParameter(Lab12.VolatilityId, 0.3);

        session.Complete.ShouldBeSameAs(last);
        session.Shown.ShouldBeSameAs(last);
        session.Playback.State.ShouldBe(PlaybackState.Failed);
        session.Playback.FailureReason.ShouldBe(Lab12Session.ComputationErrorReason);
        session.IsPartial.ShouldBeTrue();
        session.LastError.ShouldBeOfType<InvalidOperationException>();
    }

    [Fact]
    public void HasProgress_IsFalse()
    {
        var session = Lab12Session.Open(En, Small + "&t=5");

        session.HasProgress.ShouldBeFalse();
        session.Playback.State.ShouldBe(PlaybackState.Completed);
        session.Playback.Progress.ShouldBe(2_000);
        HasKey(session.CanonicalQuery, "t").ShouldBeFalse();

        // Playback adds nothing: a stray play is re-pinned.
        session.Playback.Play();
        session.Advance(0).ShouldBe(0);
        session.Advance(1_000).ShouldBe(0);
        session.Playback.Progress.ShouldBe(2_000);
        session.Playback.State.ShouldBe(PlaybackState.Completed);
    }

    [Fact]
    public void Open_EveryReachableState_SizeAgreesAndHasNoProgress()
    {
        // Small paths, the range ends (n <= 12), each choice, every preset and every Try this.
        const string Base = "paths=1000";
        var states = new List<Func<Lab12Session>>
        {
            () => Lab12Session.Open(En, Base),
            () => Lab12Session.Open(
                En, "s0=10&rate=-0.02&sigma=0&maturity=0.05&n=6&eta=0.01&damping=0.1&paths=1000&kstar=0.5"),
            () => Lab12Session.Open(
                En, "s0=300&rate=0.1&sigma=1&maturity=3&n=12&eta=1&damping=5&paths=1000&kstar=2&t=7"),
            () => Changed(Base, s => s.ApplyParameter(Lab12.QuadratureId, Lab12.Trapezoid)),
            () => Changed(Base, s => s.ApplyParameter(Lab12.InterpolationId, Lab12.Linear)),
            () => Changed(Base, s => s.ApplyParameter(Lab12.PathsId, 2_000)),
        };
        foreach (var preset in Lab12.Definition.Presets)
        {
            states.Add(() => Changed(Base, s => s.ApplyPreset(preset.Id)));
        }

        foreach (var tryThis in Lab12.Definition.TryThis)
        {
            states.Add(() => Changed(Base, s => s.ApplyTryThis(tryThis.Id)));
        }

        foreach (var open in states)
        {
            var session = open();
            session.Refresh();

            session.HasProgress.ShouldBeFalse();
            session.Playback.Max.ShouldBe(session.Parameters.Paths);
            session.Playback.Progress.ShouldBe(session.Parameters.Paths);
            session.Computation.Max.ShouldBe(session.Playback.Max);
            session.WorkTotal.ShouldBe(session.Playback.Max);
            session.Complete!.Snapshot.IsProvisional.ShouldBeFalse();
            HasKey(session.CanonicalQuery, "t").ShouldBeFalse();
        }
    }

    [Fact]
    public void ModelDrag_RefoldsMonteCarloWithinPreviewCapAndHoldsTheAxes()
    {
        // At most the preview cap: the re-fold fits one frame, every frame final.
        var computation = new WatchedComputation();
        var session = Live("paths=5000", computation);
        var start = Lab12ChartModel.AxesFor(session.Parameters);
        var fills = computation.FillRequests.Count;

        foreach (var (id, value) in new[]
                 {
                     (Lab12.VolatilityId, 0.3), (Lab12.SpotId, 110.0), (Lab12.RateId, 0.05), (Lab12.MaturityId, 2.0),
                 })
        {
            session.ApplyParameter(id, value, drag: true).Transition.ShouldBe(Transition.None);

            session.IsContinuousMove.ShouldBeTrue();
            session.Change.ShouldBe(FillChange.Continuous);
            session.HeldAxes.ShouldBe(start);

            // The model changes the payoffs, so the Monte Carlo re-folds from path 0.
            var fill = session.Refresh(Policy(), 16);
            computation.ReadyAfterRetarget.ShouldBe(0, id);
            fill.View.ShouldBe(FillView.Final);
            session.Shown!.Parameters.ShouldBe(session.Parameters);
            ShouldEqualFresh(session.Shown.Snapshot, Fresh(session));
        }

        computation.FillRequests.Skip(fills).ShouldAllBe(request => request.MaxItems <= Lab12Session.PreviewItemsPerFrame);
        Lab12ChartModel.AxesFor(session.Parameters).ShouldNotBe(start);

        // Above the preview cap the frame is provisional and the re-fold stops at the cap.
        var big = new WatchedComputation();
        var held = Live("paths=20000", big);
        var heldStart = Lab12ChartModel.AxesFor(held.Parameters);
        fills = big.FillRequests.Count;

        held.ApplyParameter(Lab12.VolatilityId, 0.3, drag: true);
        var provisional = held.Refresh(Policy(), 16);

        provisional.View.ShouldBe(FillView.Provisional);
        held.IsProvisional.ShouldBeTrue();
        held.Prefix.ShouldBe(Lab12Session.PreviewItemsPerFrame);
        held.Shown!.Snapshot.Progress.ShouldBe(20_000);
        held.Shown.Parameters.Volatility.ShouldBe(0.3);
        held.HeldAxes.ShouldBe(heldStart);
        held.HeldAxes.ShouldNotBe(Lab12ChartModel.AxesFor(held.Parameters));

        // The strip is exact in a provisional frame.
        ShouldEqualEstimate(held.Shown.Snapshot.Strip.MaxNodeError, Fresh(held).Strip.MaxNodeError);
        held.Refresh(Policy(), 32).View.ShouldBe(FillView.Provisional);
        held.Prefix.ShouldBe(Lab12Session.PreviewItemsPerFrame);
        big.FillRequests.Skip(fills).ShouldAllBe(request => request.MaxItems <= Lab12Session.PreviewItemsPerFrame);

        // The release refills with the refill cap: the other 10 000 paths fit one frame.
        held.DragEnd().ShouldBeTrue();
        held.Change.ShouldBe(FillChange.AfterMove);
        held.Refresh(Policy(), 48).View.ShouldBe(FillView.Final);
        big.FillRequests[^1].ShouldBe((20_000, 10_000));
        Lab12Session.RefillItemsPerFrame.ShouldBeGreaterThan(10_000);
        held.IsProvisional.ShouldBeFalse();
        ShouldEqualFresh(held.Shown!.Snapshot, Fresh(held));
    }

    [Fact]
    public void DampingOrStructureChange_FillsNothing()
    {
        var computation = new WatchedComputation();
        var session = Live(Small, computation);
        var timestampMs = 0.0;

        foreach (var (id, value) in new[]
                 {
                     (Lab12.DampingId, 2.0), (Lab12.GridExponentId, 10.0), (Lab12.FrequencyStepId, 0.5),
                     (Lab12.QuadratureId, (double)Lab12.Trapezoid), (Lab12.InterpolationId, (double)Lab12.Linear),
                     (Lab12.IntegrandStrikeId, 1.2),
                 })
        {
            var filled = computation.ItemsFilled;

            session.ApplyParameter(id, value).Applied.ShouldBeTrue(id);
            var fill = session.Refresh(Policy(), timestampMs += 16);

            // The Monte Carlo is kept: Ready is unchanged and the frame is final.
            fill.View.ShouldBe(FillView.Final, id);
            computation.ReadyAfterRetarget.ShouldBe(2_000, id);
            computation.ItemsFilled.ShouldBe(filled, id);
            session.IsProvisional.ShouldBeFalse(id);
            session.Shown!.Parameters.ShouldBe(session.Parameters, id);
            ShouldEqualFresh(session.Shown.Snapshot, Fresh(session));
        }
    }

    [Fact]
    public void StructureChange_CrossFades()
    {
        var session = Lab12Session.Open(En, Small);

        foreach (var (id, value) in new[]
                 {
                     (Lab12.GridExponentId, 10.0), (Lab12.FrequencyStepId, 0.5),
                     (Lab12.QuadratureId, (double)Lab12.Trapezoid), (Lab12.InterpolationId, (double)Lab12.Linear),
                 })
        {
            session.ApplyParameter(id, value).Transition.ShouldBe(Transition.CrossFade, id);
            session.TakePendingTransition().ShouldBe(Transition.CrossFade, id);
        }

        // A model value, the damping included, morphs instead.
        foreach (var (id, value) in new[]
                 {
                     (Lab12.SpotId, 120.0), (Lab12.RateId, 0.05), (Lab12.VolatilityId, 0.3), (Lab12.MaturityId, 2.0),
                     (Lab12.DampingId, 2.0),
                 })
        {
            session.ApplyParameter(id, value).Transition.ShouldBe(Transition.Morph, id);
            session.TakePendingTransition().ShouldBe(Transition.Morph, id);
        }

        // A structure change with a model change cross-fades.
        session.ApplyTryThis("try-coarse-grid").Transition.ShouldBe(Transition.CrossFade);
    }

    [Fact]
    public void SeedOrPathsChange_FillsUnderHoldThenCrossFadesMonteCarloOnly()
    {
        var computation = new WatchedComputation();
        var policy = SmallPolicy();
        var session = Live("paths=3000", computation, policy);
        var timestampMs = 0.0;

        foreach (var apply in new Func<LabChange>[]
                 {
                     () => session.ApplySeed(FakeNewSeed(4)),
                     () => session.ApplyParameter(Lab12.PathsId, 5_000),
                 })
        {
            var before = session.Shown!;

            apply().Transition.ShouldBe(Transition.CrossFade);
            session.TakePendingTransition().ShouldBe(Transition.CrossFade);

            // Filled under the hold view (DEC-46): no provisional frame, the last frame kept.
            var first = session.Refresh(policy, timestampMs += 16);
            first.View.ShouldNotBe(FillView.Provisional);
            first.View.ShouldNotBe(FillView.Final);
            session.Shown.ShouldBeSameAs(before);
            FramesUntilFinal(session, policy, ref timestampMs).View.ShouldBe(FillView.Final);
            session.IsProvisional.ShouldBeFalse();
            computation.FillRequests[^1].MaxItems.ShouldBeLessThanOrEqualTo(1_000);
            ShouldEqualFresh(session.Shown!.Snapshot, Fresh(session));

            // Only the Monte Carlo differs (R4): the strip is the same.
            var shown = session.Shown.Snapshot;
            shown.Strip.MaxNodeError.Value.ShouldBe(before.Snapshot.Strip.MaxNodeError.Value);
            shown.Strip.MaxInterpolatedError.Value.ShouldBe(before.Snapshot.Strip.MaxInterpolatedError.Value);
            shown.McPrices[3].Value.ShouldNotBe(before.Snapshot.McPrices[3].Value);
        }
    }

    [Fact]
    public void IntegrandStrikeDrag_IsContinuousWithoutTransition()
    {
        var computation = new WatchedComputation();
        var session = Live(Small, computation);
        var filled = computation.ItemsFilled;

        session.ApplyParameter(Lab12.IntegrandStrikeId, 1.3, drag: true).Transition.ShouldBe(Transition.None);

        session.IsContinuousMove.ShouldBeTrue();
        session.Change.ShouldBe(FillChange.Continuous);
        session.HeldAxes.ShouldBeNull();
        session.Refresh(Policy(), 16).View.ShouldBe(FillView.Final);
        session.Shown!.Parameters.IntegrandMoneyness.ShouldBe(1.3);
        computation.ItemsFilled.ShouldBe(filled);

        session.DragEnd().ShouldBeTrue();

        session.HeldAxes.ShouldBeNull();
        session.TakePendingTransition().ShouldBe(Transition.None);

        // A typed or clicked K* redraws at once too.
        session.ApplyParameter(Lab12.IntegrandStrikeId, 1.5).Transition.ShouldBe(Transition.None);
        session.TakePendingTransition().ShouldBe(Transition.None);
        session.Refresh(Policy(), 32).View.ShouldBe(FillView.Final);
        session.Shown!.Parameters.IntegrandMoneyness.ShouldBe(1.5);
        computation.ItemsFilled.ShouldBe(filled);
    }

    [Fact]
    public void Preset_SetsTheFourModelValuesKeepsTheRest()
    {
        var expected = new Dictionary<string, (double Spot, double Rate, double Volatility, double Maturity)>
        {
            ["standard"] = (100, 0.03, 0.2, 1),
            ["short-dated"] = (100, 0.03, 0.2, 0.05),
            ["long-dated"] = (100, 0.03, 0.2, 3),
            ["high-volatility"] = (100, 0.03, 0.6, 1),
        };

        foreach (var (id, model) in expected)
        {
            var session = Lab12Session.Open(
                En, "s=0000abcd&s0=50&rate=0.01&sigma=0.4&maturity=2&n=10&eta=0.5&damping=2&quad=trapezoid&interp=linear"
                + "&paths=2000&kstar=1.5");

            session.ApplyPreset(id).Transition.ShouldBe(Transition.Morph, id);

            session.Parameters.ShouldBe(
                new Lab12Parameters(
                    model.Spot, model.Rate, model.Volatility, model.Maturity, 10, 0.5, 2, Lab12Quadrature.Trapezoid,
                    Lab12Interpolation.Linear, 2_000, 1.5),
                id);
            session.Seed.ShouldBe(new Seed(0xabcd), id);
        }
    }

    [Fact]
    public void TryThis_SetsTheListedValuesAndKeepsTheSeed()
    {
        foreach (var tryThis in Lab12.Definition.TryThis)
        {
            var session = Lab12Session.Open(En, "s=0000abcd&s0=50&sigma=0.4&n=10&damping=2&paths=2000&kstar=1.5");
            var before = session.Values;

            session.ApplyTryThis(tryThis.Id).Applied.ShouldBeTrue(tryThis.Id);

            foreach (var parameter in Lab12.Definition.Parameters)
            {
                var value = tryThis.Values.TryGetValue(parameter.Id, out var listed) ? listed : before[parameter.Id];
                session.Values[parameter.Id].ShouldBe(value, $"{tryThis.Id} {parameter.Id}");
            }

            session.Seed.ShouldBe(new Seed(0xabcd), tryThis.Id);
            session.HasProgress.ShouldBeFalse(tryThis.Id);
            session.Playback.Progress.ShouldBe(session.Parameters.Paths, tryThis.Id);
        }
    }

    [Fact]
    public void WorkWarningAndGridWarning_AboveTheirLevels_AreShown()
    {
        var session = Lab12Session.Open(En, "paths=1001&n=12", workWarningLevel: Level, gridWarningExponent: 11);

        session.ShowsWorkWarning.ShouldBeTrue();
        session.WorkWarning.ShouldBe(En.Lab12.WorkWarning(1_001));
        session.GridWarning.ShouldBe(En.Lab12.GridWarning(4_096));

        // At their levels, and with the real levels, there is neither.
        var atLevels = Lab12Session.Open(En, "paths=1000&n=11", workWarningLevel: Level, gridWarningExponent: 11);
        atLevels.ShowsWorkWarning.ShouldBeFalse();
        atLevels.WorkWarning.ShouldBeNull();
        atLevels.GridWarning.ShouldBeNull();
        var byDefault = Lab12Session.Open(En, "paths=1000&n=12");
        byDefault.WorkWarningLevel.ShouldBe(Lab12.WorkWarningLevel);
        byDefault.GridWarningExponent.ShouldBe(Lab12.GridWarningExponent);
        byDefault.WorkWarning.ShouldBeNull();
        byDefault.GridWarning.ShouldBeNull();
    }

    [Fact]
    public void GridWarning_NeverGatesFillBeforeLive()
    {
        var computation = new WatchedComputation();

        var session = Lab12Session.Open(En, Small + "&n=12", computation, gridWarningExponent: 6);

        session.GridWarning.ShouldBe(En.Lab12.GridWarning(4_096));
        session.ShowsWorkWarning.ShouldBeFalse();
        session.IsLive.ShouldBeFalse();
        computation.FillRequests.ShouldBe([(2_000, int.MaxValue)]);
        session.HasResult.ShouldBeTrue();
        session.DrawState.ShouldBe(LabDrawState.Result);
    }

    [Fact]
    public void Reopen_KeepsBothInjectedLevels()
    {
        var session = Lab12Session.Open(En, AtLevel + "&n=8", workWarningLevel: Level, gridWarningExponent: 8);
        session.ApplyParameter(Lab12.VolatilityId, 0.3, drag: true);
        session.HeldAxes.ShouldNotBeNull();

        session.Reopen("paths=1001&n=9").ShouldBeTrue();

        session.WorkWarningLevel.ShouldBe(Level);
        session.GridWarningExponent.ShouldBe(8);
        session.ShowsWorkWarning.ShouldBeTrue();
        session.GridWarning.ShouldBe(En.Lab12.GridWarning(512));
        session.HasResult.ShouldBeFalse();
        session.HeldAxes.ShouldBeNull();
        session.Change.ShouldBe(FillChange.Discrete);
    }

    [Fact]
    public void CanonicalQuery_IsLabLinkFormatOfCurrentStateWithoutT()
    {
        var session = Lab12Session.Open(En, "s=0badcafe&sigma=0.25&n=10&quad=trapezoid&paths=2000&kstar=1.2&t=9");

        session.CanonicalQuery.ShouldBe(LabLink.Format(Lab12.Definition, session.Values, session.Seed, 0));
        session.CanonicalQuery.ShouldStartWith("v=1&s=0badcafe&");
        session.CanonicalQuery.ShouldContain("sigma=0.25");
        session.CanonicalQuery.ShouldContain("n=10");
        session.CanonicalQuery.ShouldContain("quad=trapezoid");
        session.CanonicalQuery.ShouldContain("paths=2000");
        session.CanonicalQuery.ShouldContain("kstar=1.2");
        HasKey(session.CanonicalQuery, "t").ShouldBeFalse();
        HasKey(session.CanonicalQuery, "s0").ShouldBeFalse();
    }

    [Fact]
    public void ItemsPerUnit_IsOne()
    {
        var computation = new WatchedComputation();
        var session = Lab12Session.Open(En, "paths=3000", computation);
        session.ApplySeed(FakeNewSeed(3));

        // 3 000 paths, below the hold cap: the plan's cap is the remaining paths, one item each.
        session.Refresh(Policy(), 0).View.ShouldBe(FillView.Final);

        computation.FillRequests[^1].ShouldBe((3_000, 3_000));

        session.ApplyParameter(Lab12.PathsId, 5_000);
        session.ApplySeed(FakeNewSeed(4));
        session.Refresh(Policy(), 16).View.ShouldBe(FillView.Final);

        computation.FillRequests[^1].ShouldBe((5_000, 5_000));
    }

    [Fact]
    public void Caps_AreTheDecidedValues()
    {
        Lab12Session.PreviewItemsPerFrame.ShouldBe(10_000);
        Lab12Session.HoldItemsPerFrame.ShouldBe(50_000);
        Lab12Session.RefillItemsPerFrame.ShouldBe(Lab12Session.HoldItemsPerFrame);
    }

    [Fact]
    public void TypedValue_RatePercent_IsReadInDisplayUnitsAndRefusedInPercent()
    {
        var session = Lab12Session.Open(En, Small);

        session.ApplyTypedValue(Lab12.RateId, "3.1").Applied.ShouldBeTrue();
        session.ApplyTypedValue(Lab12.VolatilityId, "25 %").Applied.ShouldBeTrue();
        session.Parameters.Rate.ShouldBe(0.031);
        session.Parameters.Volatility.ShouldBe(0.25);
        session.CanonicalQuery.ShouldContain("rate=0.031");
        session.CanonicalQuery.ShouldContain("sigma=0.25");

        var rate = session.ApplyTypedValue(Lab12.RateId, "11");
        var sigma = session.ApplyParameter(Lab12.VolatilityId, 1.5);
        var unparsed = session.ApplyTypedValue(Lab12.VolatilityId, "abc");

        rate.Applied.ShouldBeFalse();
        rate.Message.ShouldBe(Lab12Controls.Spec(Lab12.RateId).RangeMessage(En.Lab, "r", -0.02, 0.10));
        rate.Message!.ShouldContain("%");
        sigma.Applied.ShouldBeFalse();
        sigma.Message.ShouldBe(En.Lab.RangeMessage("σ", 0, 100, "%"));
        unparsed.Applied.ShouldBeFalse();
        unparsed.Message.ShouldBe(En.Lab.NumberMessage("σ", 0, 100, "%"));
        session.Parameters.Rate.ShouldBe(0.031);
        session.Parameters.Volatility.ShouldBe(0.25);

        // The spot and the maturity are typed in their own units.
        session.ApplyTypedValue(Lab12.SpotId, "120").Applied.ShouldBeTrue();
        session.ApplyTypedValue(Lab12.MaturityId, "0.5").Applied.ShouldBeTrue();
        session.Parameters.Spot.ShouldBe(120);
        session.Parameters.Maturity.ShouldBe(0.5);
    }

    // The default computation, watched: every fill request, the paths each fill added, the ready
    // count the last retarget left, the retargets, and failures on demand.
    internal sealed class WatchedComputation : ILab12Computation
    {
        private readonly Lab12RunComputation _inner = new();

        public bool ThrowOnFill { get; set; }

        public int Retargets { get; private set; }

        public long ItemsFilled { get; private set; }

        public int ReadyAfterRetarget { get; private set; }

        public List<(int Target, int MaxItems)> FillRequests { get; } = [];

        public int Ready => _inner.Ready;

        public int Max => _inner.Max;

        public void Retarget(Lab12Parameters parameters, Seed seed)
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

        public Lab12Snapshot Snapshot(int progress) => _inner.Snapshot(progress);

        public Lab12Snapshot Provisional(int progress) => _inner.Provisional(progress);
    }
}
