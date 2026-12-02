using System.Buffers.Binary;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// A LAB13 session (spec Q-064, task 3): the fill with one item per point (rule 1, R2), the model
// drag over held axes and the x0 drag that fill nothing over a complete run (DEC-218), the fill
// before live through the level seam (rule 3, DEC-54), transitions, the disabled controls with
// their kept values (rule 5, LAB13-4), query and Share. Sizes stay small (n <= 500) or the
// defaults; the above-level state is reached through an injected level.
public class Lab13SessionTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private const string BaseUri = "https://quant.example/";

    // The injected level: n 60 sits exactly at it; n 61 is above.
    private const int Level = 60;
    private const string AtLevel = "n=60&t=60";
    private const string AboveLevel = "n=61&t=61";

    // A small complete run.
    private const string Small = "n=120&t=120";

    private static Seed FakeNewSeed(uint value) =>
        Seed.New(bytes => BinaryPrimitives.WriteUInt32LittleEndian(bytes, value));

    private static FillPolicy Policy() =>
        new(Lab13Session.PreviewItemsPerFrame, Lab13Session.HoldItemsPerFrame, Lab13Session.RefillItemsPerFrame);

    // The exact result: a new run with the session's final inputs.
    private static Lab13Snapshot Fresh(Lab13Session session) =>
        new Lab13Run(session.Parameters, session.Seed).Snapshot(session.Playback.Progress);

    private static void ShouldEqualEstimate(Estimate shown, Estimate fresh)
    {
        shown.IsDefined.ShouldBe(fresh.IsDefined);
        shown.Reason.ShouldBe(fresh.Reason);
        if (fresh.IsDefined)
        {
            shown.Value.ShouldBe(fresh.Value);
        }
    }

    private static void ShouldEqualFresh(Lab13Snapshot shown, Lab13Snapshot fresh)
    {
        shown.Progress.ShouldBe(fresh.Progress);
        shown.Prefix.ShouldBe(fresh.Prefix);
        ShouldEqualEstimate(shown.Covariance, fresh.Covariance);
        ShouldEqualEstimate(shown.Correlation, fresh.Correlation);
        ShouldEqualEstimate(shown.VarianceX, fresh.VarianceX);
        ShouldEqualEstimate(shown.VarianceY, fresh.VarianceY);
        ShouldEqualEstimate(shown.SampleL11, fresh.SampleL11);
        ShouldEqualEstimate(shown.SampleL21, fresh.SampleL21);
        ShouldEqualEstimate(shown.SampleL22, fresh.SampleL22);
        shown.SliceCount.ShouldBe(fresh.SliceCount);
        ShouldEqualEstimate(shown.SliceMean, fresh.SliceMean);
        ShouldEqualEstimate(shown.SliceStandardDeviation, fresh.SliceStandardDeviation);
        shown.MarginalX.Counts.ToArray().ShouldBe(fresh.MarginalX.Counts.ToArray());
        shown.MarginalY.Counts.ToArray().ShouldBe(fresh.MarginalY.Counts.ToArray());
        shown.SliceHistogram.Counts.ToArray().ShouldBe(fresh.SliceHistogram.Counts.ToArray());
        shown.Theory.ShouldBe(fresh.Theory);
    }

    [Fact]
    public void FromLink_OpensParsedState()
    {
        var link = LabLink.Parse(
            Lab13.Definition, "v=1&s=0000abcd&rho=0.3&sx=1.5&sy=0.8&n=200&x0=-0.5&z=on&ellipse=off&t=100");

        var session = Lab13Session.FromLink(En, link);

        session.Parameters.ShouldBe(new Lab13Parameters(Lab13Family.Normal, 0.3, 1.5, 0.8, 200, -0.5, true, false));
        session.Seed.ShouldBe(new Seed(0xabcd));
        session.Playback.Progress.ShouldBe(100);
        session.Playback.Max.ShouldBe(200);
        session.Playback.State.ShouldBe(PlaybackState.Paused);
        session.WorkWarningLevel.ShouldBe(Lab13.WorkWarningLevel);
        session.HasResult.ShouldBeTrue();
        session.Shown!.Snapshot.Progress.ShouldBe(100);
        session.Shown.Snapshot.Prefix.ShouldBe(100);
        session.Shown.Parameters.ShouldBe(session.Parameters);
        session.HeldAxes.ShouldBeNull();
        session.Notices.ShouldBeEmpty();
    }

    [Fact]
    public void FromLink_InvalidKey_OpensDefaultWithNotice()
    {
        var link = LabLink.Parse(Lab13.Definition, "sx=0&n=60&t=10");

        var session = Lab13Session.FromLink(En, link);

        session.Parameters.ScaleX.ShouldBe(1);
        session.Parameters.Points.ShouldBe(60);
        session.Playback.Progress.ShouldBe(10);
        session.Notices.ShouldBe(Lab13LinkNotices.For(link, En.Lab, En.Lab13));
        var notice = session.Notices.ShouldHaveSingleItem();
        notice.Kind.ShouldBe(LabNoticeKind.Rejected);
        notice.Text.ShouldContain("Scale σₓ");
    }

    [Fact]
    public void Open_AtOrBelowLevel_FillsSynchronously()
    {
        var computation = new WatchedComputation();

        var session = Lab13Session.Open(En, AtLevel, computation, Level);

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

        var session = Lab13Session.Open(En, AboveLevel, computation, Level);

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
        session.WorkWarning.ShouldBe(En.Lab13.WorkWarning(61));

        // The axes, the ellipses and the slice theory are drawn with no run (rule 3).
        session.Theory.ShouldBe(Lab13Theory.For(session.Parameters));
    }

    [Fact]
    public void ModelDrag_IsContinuousFillsNothingAndHoldsTheDragStartAxes()
    {
        var computation = new WatchedComputation();
        var session = Lab13Session.Open(En, Small, computation);
        var policy = Policy();
        session.Refresh(policy, 0).View.ShouldBe(FillView.Final);
        var fills = computation.FillRequests.Count;
        var timestampMs = 0.0;
        var start = Lab13ChartModel.AxesFor(session.Parameters);

        foreach (var (id, value) in new[] { (Lab13.CorrelationId, -0.4), (Lab13.ScaleXId, 1.5), (Lab13.ScaleYId, 0.7) })
        {
            session.ApplyParameter(id, value, drag: true).Transition.ShouldBe(Transition.None);

            session.IsContinuousMove.ShouldBeTrue();
            session.Change.ShouldBe(FillChange.Continuous);
            session.HeldAxes.ShouldBe(start);

            // A model change keeps every computed point (R2): every frame is final and fills nothing.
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

        // The scales moved the axes: the release is AfterMove and morphs to the new ones.
        session.DragEnd().ShouldBeTrue();

        session.Change.ShouldBe(FillChange.AfterMove);
        session.HeldAxes.ShouldBeNull();
        session.TakePendingTransition().ShouldBe(Transition.Morph);

        // A rho drag alone leaves the axes where they were: nothing to morph to.
        session.ApplyParameter(Lab13.CorrelationId, 0.2, drag: true);
        session.DragEnd().ShouldBeTrue();
        session.TakePendingTransition().ShouldBe(Transition.None);
    }

    [Fact]
    public void FamilyChange_MorphsTheSamePoints()
    {
        var computation = new WatchedComputation();
        var session = Lab13Session.Open(En, "n=120&t=60", computation);
        var fills = computation.FillRequests.Count;

        foreach (var family in new[] { Lab13.StudentT, Lab13.Mixture, Lab13.Parabola, Lab13.Normal })
        {
            var change = session.ApplyParameter(Lab13.FamilyId, family);

            change.Applied.ShouldBeTrue();
            change.Transition.ShouldBe(Transition.Morph);
            session.TakePendingTransition().ShouldBe(Transition.Morph);
            session.Shown!.Parameters.Family.ShouldBe((Lab13Family)family);
            session.Playback.Progress.ShouldBe(60);
            ShouldEqualFresh(session.Shown.Snapshot, Fresh(session));
        }

        // The same draws under another family: no point is computed again.
        computation.FillRequests.Skip(fills).ShouldAllBe(request => request.Target <= computation.Ready);
    }

    [Fact]
    public void IndependentToggle_MorphsWithSamePointCount()
    {
        var computation = new WatchedComputation();
        var session = Lab13Session.Open(En, "n=120&t=60", computation);
        var before = session.Shown!.Snapshot;
        var fills = computation.FillRequests.Count;

        var on = session.ApplyParameter(Lab13.IndependentId, Lab13.IndependentOn);

        on.Applied.ShouldBeTrue();
        on.Transition.ShouldBe(Transition.Morph);
        session.TakePendingTransition().ShouldBe(Transition.Morph);
        session.Shown!.Parameters.IndependentView.ShouldBeTrue();
        session.Shown.Snapshot.Progress.ShouldBe(before.Progress);
        session.Shown.Snapshot.Prefix.ShouldBe(before.Prefix);
        computation.FillRequests.Skip(fills).ShouldAllBe(request => request.Target <= computation.Ready);
        ShouldEqualFresh(session.Shown.Snapshot, Fresh(session));

        session.ApplyParameter(Lab13.IndependentId, Lab13.IndependentOff).Transition.ShouldBe(Transition.Morph);
        session.Shown!.Parameters.IndependentView.ShouldBeFalse();

        // Outside the normal family the switch does not apply: no view changes, no transition.
        session.ApplyParameter(Lab13.FamilyId, Lab13.StudentT);
        session.TakePendingTransition();
        session.ApplyParameter(Lab13.IndependentId, Lab13.IndependentOn).Transition.ShouldBe(Transition.None);
        session.Parameters.ShowsIndependent.ShouldBeTrue();
        session.Shown!.Parameters.IndependentView.ShouldBeFalse();
    }

    [Fact]
    public void SliceCentreDrag_FillsNothing()
    {
        var computation = new WatchedComputation();
        var session = Lab13Session.Open(En, Small, computation);
        var policy = Policy();
        session.Refresh(policy, 0).View.ShouldBe(FillView.Final);
        var fills = computation.FillRequests.Count;
        var timestampMs = 0.0;

        foreach (var x0 in new[] { 0.5, -1.25, 2.5 })
        {
            session.ApplyParameter(Lab13.SliceCentreId, x0, drag: true).Transition.ShouldBe(Transition.None);

            session.IsContinuousMove.ShouldBeTrue();
            session.Change.ShouldBe(FillChange.Continuous);
            session.HeldAxes.ShouldBeNull();
            session.Refresh(policy, timestampMs += 16).View.ShouldBe(FillView.Final);
            session.Prefix.ShouldBe(120);
            session.Shown!.Parameters.SliceCentre.ShouldBe(x0);
            ShouldEqualFresh(session.Shown.Snapshot, Fresh(session));
        }

        computation.FillRequests.Skip(fills).ShouldAllBe(request => request.MaxItems == 0);
        computation.Ready.ShouldBe(120);

        session.DragEnd().ShouldBeTrue();

        session.Change.ShouldBe(FillChange.AfterMove);
        session.TakePendingTransition().ShouldBe(Transition.None);
    }

    [Fact]
    public void SliceCentreOrEllipseChange_AsksForNoTransition()
    {
        var session = Lab13Session.Open(En, "n=120&t=60");

        session.ApplyParameter(Lab13.SliceCentreId, -1).Transition.ShouldBe(Transition.None);
        session.TakePendingTransition().ShouldBe(Transition.None);
        session.ApplyTypedValue(Lab13.SliceCentreId, "0.5").Transition.ShouldBe(Transition.None);
        session.TakePendingTransition().ShouldBe(Transition.None);
        session.ApplyParameter(Lab13.EllipseId, Lab13.EllipseOff).Transition.ShouldBe(Transition.None);
        session.TakePendingTransition().ShouldBe(Transition.None);

        session.Parameters.SliceCentre.ShouldBe(0.5);
        session.Parameters.ShowsEllipses.ShouldBeFalse();
        session.Playback.Progress.ShouldBe(60);
        ShouldEqualFresh(session.Shown!.Snapshot, Fresh(session));
    }

    [Fact]
    public void NonNormalFamily_KeepsSwitchValuesForNormal()
    {
        var session = Lab13Session.Open(En, "n=120&z=on&ellipse=off");

        foreach (var family in new[] { Lab13.StudentT, Lab13.Mixture, Lab13.Parabola })
        {
            session.ApplyParameter(Lab13.FamilyId, family);

            session.Parameters.ShowsIndependent.ShouldBeTrue();
            session.Parameters.ShowsEllipses.ShouldBeFalse();
            session.Parameters.IndependentView.ShouldBeFalse();
            session.Shown!.Parameters.IndependentView.ShouldBeFalse();

            // A key that does not apply is not written to the link (Q-063).
            session.CanonicalQuery.ShouldNotContain("z=");
            session.CanonicalQuery.ShouldNotContain("ellipse=");
        }

        session.ApplyParameter(Lab13.FamilyId, Lab13.Normal);

        session.Parameters.IndependentView.ShouldBeTrue();
        session.Parameters.ShowsEllipses.ShouldBeFalse();
        session.CanonicalQuery.ShouldContain("z=on");
        session.CanonicalQuery.ShouldContain("ellipse=off");
    }

    [Fact]
    public void PointsChange_Grows()
    {
        var session = Lab13Session.Open(En, "n=200&t=100");

        session.ApplyParameter(Lab13.PointsId, 500).Transition.ShouldBe(Transition.Grow);
        session.ApplyParameter(Lab13.PointsId, 120).Transition.ShouldBe(Transition.Grow);

        session.TakePendingTransition().ShouldBe(Transition.Grow);
        session.Shown!.Parameters.Points.ShouldBe(120);
        session.Playback.Progress.ShouldBe(100);
        ShouldEqualFresh(session.Shown.Snapshot, Fresh(session));
    }

    [Fact]
    public void Parabola_DisablesRhoAndKeepsItsValue()
    {
        var session = Lab13Session.Open(En, "rho=0.3&n=120");
        session.IsDisabled(Lab13.CorrelationId).ShouldBeFalse();
        session.DisabledNote(Lab13.CorrelationId).ShouldBeNull();

        session.ApplyParameter(Lab13.FamilyId, Lab13.Parabola);

        session.IsDisabled(Lab13.CorrelationId).ShouldBeTrue();
        session.DisabledNote(Lab13.CorrelationId).ShouldBe(En.Lab13.CorrelationParabolaNote);
        session.DisabledNote(Lab13.CorrelationId).ShouldBe("Correlation is 0 for this family.");
        session.Parameters.Correlation.ShouldBe(0.3);
        session.Theory.Correlation.ShouldBe(0);
        session.CanonicalQuery.ShouldNotContain("rho=");
        foreach (var id in new[] { Lab13.ScaleXId, Lab13.ScaleYId, Lab13.PointsId, Lab13.SliceCentreId, Lab13.FamilyId })
        {
            session.IsDisabled(id).ShouldBeFalse(id);
        }

        session.ApplyParameter(Lab13.FamilyId, Lab13.Normal);

        session.IsDisabled(Lab13.CorrelationId).ShouldBeFalse();
        session.Parameters.Correlation.ShouldBe(0.3);
        session.Theory.Correlation.ShouldBe(0.3);
    }

    [Fact]
    public void NonNormalFamily_DisablesBothSwitches()
    {
        var session = Lab13Session.Open(En, "n=120");
        session.IsDisabled(Lab13.IndependentId).ShouldBeFalse();
        session.IsDisabled(Lab13.EllipseId).ShouldBeFalse();

        foreach (var family in new[] { Lab13.StudentT, Lab13.Mixture, Lab13.Parabola })
        {
            session.ApplyParameter(Lab13.FamilyId, family);

            foreach (var id in new[] { Lab13.IndependentId, Lab13.EllipseId })
            {
                session.IsDisabled(id).ShouldBeTrue(id);
                session.DisabledNote(id).ShouldBe(En.Lab13.NormalFamilyOnlyNote, id);
                session.DisabledNote(id).ShouldBe("Shown for the normal family only.", id);
            }

            session.IsDisabled(Lab13.CorrelationId).ShouldBe(family == Lab13.Parabola);
        }

        session.ApplyParameter(Lab13.FamilyId, Lab13.Normal);

        foreach (var parameter in Lab13.Definition.Parameters)
        {
            session.IsDisabled(parameter.Id).ShouldBeFalse(parameter.Id);
            session.DisabledNote(parameter.Id).ShouldBeNull(parameter.Id);
        }
    }

    [Fact]
    public void SeedChange_CrossFadesAndKeepsProgress()
    {
        var session = Lab13Session.Open(En, "n=120&t=60");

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
        var session = Lab13Session.Open(En, Small);
        session.ApplyParameter(Lab13.ScaleXId, 2, drag: true);
        session.HeldAxes.ShouldNotBeNull();

        session.Reopen("rho=0.2&n=60").ShouldBeTrue();

        session.HeldAxes.ShouldBeNull();
        session.Change.ShouldBe(FillChange.Discrete);
    }

    [Fact]
    public void Playback_OneX_AddsTwentyFivePointsPerSecond()
    {
        var session = Lab13Session.Open(En, "n=500");
        session.Playback.Speed.ShouldBe(1);
        session.Playback.Play().ShouldBeTrue();

        var added = session.Advance(0);
        for (var timestampMs = 10.0; timestampMs <= 2_000; timestampMs += 10)
        {
            added += session.Advance(timestampMs);
        }

        Lab13Session.PointsPerSecond.ShouldBe(25);
        added.ShouldBe(50);
        session.Playback.Progress.ShouldBe(50);
    }

    [Fact]
    public void Preset_SetsFamilyAndRhoKeepsTheRest()
    {
        var session = Lab13Session.Open(
            En, "s=0000abcd&rho=0.2&sx=1.5&sy=0.8&n=200&x0=0.5&z=on&t=100");

        var change = session.ApplyPreset("heavy-tails");

        change.Transition.ShouldBe(Transition.Morph);
        session.Parameters.ShouldBe(new Lab13Parameters(Lab13Family.StudentT, 0.6, 1.5, 0.8, 200, 0.5, true, true));
        session.Seed.ShouldBe(new Seed(0xabcd));
        session.Playback.Progress.ShouldBe(100);
    }

    [Fact]
    public void TryThis_End_SetsProgressToNewN()
    {
        var session = Lab13Session.Open(En, "sx=1.5&n=120&t=10");

        session.ApplyTryThis("try-small-sample").Applied.ShouldBeTrue();

        session.Parameters.ShouldBe(new Lab13Parameters(Lab13Family.Normal, 0, 1, 1, 20, 1, false, true));
        session.Playback.Max.ShouldBe(20);
        session.Playback.Progress.ShouldBe(20);
        session.Playback.State.ShouldBe(PlaybackState.Completed);
    }

    [Fact]
    public void TypedValue_OutOfRange_IsRefusedKeepingLastValid()
    {
        var session = Lab13Session.Open(En, "rho=0.3&n=120");

        var rho = session.ApplyTypedValue(Lab13.CorrelationId, "1");
        var scale = session.ApplyTypedValue(Lab13.ScaleXId, "3");
        var points = session.ApplyTypedValue(Lab13.PointsId, "2.5");
        var largePoints = session.ApplyTypedValue(Lab13.PointsId, "5001");
        var unparsed = session.ApplyTypedValue(Lab13.SliceCentreId, "abc");

        rho.Applied.ShouldBeFalse();
        rho.Message.ShouldBe(En.Lab.RangeMessage("ρ", -0.99, 0.99));
        scale.Applied.ShouldBeFalse();
        scale.Message.ShouldBe(En.Lab.RangeMessage("σₓ", 0.5, 2));
        points.Applied.ShouldBeFalse();
        points.Message.ShouldBe(En.Lab.WholeNumberMessage("n", 2, 5_000));
        largePoints.Applied.ShouldBeFalse();
        largePoints.Message.ShouldBe(En.Lab.WholeNumberMessage("n", 2, 5_000));
        unparsed.Applied.ShouldBeFalse();
        unparsed.Message.ShouldBe(En.Lab.NumberMessage("x₀", -2.5, 2.5));
        session.Parameters.ShouldBe(new Lab13Parameters(Lab13Family.Normal, 0.3, 1, 1, 120, 1, false, true));
    }

    [Fact]
    public void CanonicalQuery_IsLabLinkFormatOfCurrentState()
    {
        var session = Lab13Session.Open(En, "s=0badcafe&rho=0.3&n=60&z=on&t=10");

        session.CanonicalQuery.ShouldBe(LabLink.Format(Lab13.Definition, session.Values, session.Seed, 10));
        session.CanonicalQuery.ShouldBe("v=1&s=0badcafe&rho=0.3&n=60&z=on&t=10");
    }

    [Fact]
    public void ShareUrl_IsAbsoluteLab13Link()
    {
        var session = Lab13Session.Open(En, "s=12345678&n=60&t=30");

        session.ShareUrl(BaseUri).ShouldBe(
            "https://quant.example/labs/joint-distributions-covariance-and-correlation?v=1&s=12345678&n=60&t=30");
        session.ShareUrl("https://quant.example").ShouldBe(session.ShareUrl(BaseUri));
    }

    [Fact]
    public void ComputationError_SetsFailedAndKeepsLastSnapshot()
    {
        var computation = new WatchedComputation();
        var session = Lab13Session.Open(En, "n=120&t=60", computation);
        var last = session.Complete;
        computation.ThrowOnFill = true;

        session.ApplyParameter(Lab13.PointsId, 240);

        session.Complete.ShouldBeSameAs(last);
        session.Shown.ShouldBeSameAs(last);
        session.Playback.State.ShouldBe(PlaybackState.Failed);
        session.Playback.FailureReason.ShouldBe(Lab13Session.ComputationErrorReason);
        session.Playback.Progress.ShouldBe(60);
        session.IsPartial.ShouldBeTrue();
        session.LastError.ShouldBeOfType<InvalidOperationException>();
    }

    [Fact]
    public void ItemsPerUnit_IsOne()
    {
        var computation = new WatchedComputation();
        var session = Lab13Session.Open(En, "n=120&t=120", computation);
        session.ApplySeed(FakeNewSeed(3));

        // 120 points = 120 items, below the hold cap: the plan's cap is the remaining items.
        session.Refresh(Policy(), 0).View.ShouldBe(FillView.Final);

        computation.FillRequests[^1].ShouldBe((120, 120));

        session.ApplyParameter(Lab13.PointsId, 240);
        session.Playback.Seek(240);
        session.ApplySeed(FakeNewSeed(4));
        session.Refresh(Policy(), 16).View.ShouldBe(FillView.Final);

        computation.FillRequests[^1].ShouldBe((240, 240));
    }

    [Fact]
    public void Caps_AreTheDecidedValues()
    {
        var maxPoints = (int)Lab13.Definition.Parameter(Lab13.PointsId).Max;

        maxPoints.ShouldBe(5_000);
        Lab13Session.PreviewItemsPerFrame.ShouldBe(5_000);
        Lab13Session.HoldItemsPerFrame.ShouldBe(5_000);
        Lab13Session.RefillItemsPerFrame.ShouldBe(Lab13Session.HoldItemsPerFrame);
        Lab13Session.HoldItemsPerFrame.ShouldBeGreaterThanOrEqualTo(maxPoints);
    }

    // The default computation, watched: every fill request and failures on demand.
    internal sealed class WatchedComputation : ILab13Computation
    {
        private readonly Lab13RunComputation _inner = new();

        public bool ThrowOnFill { get; set; }

        public int? MaxPointsPerFill { get; set; }

        public int Retargets { get; private set; }

        public List<(int Target, int MaxItems)> FillRequests { get; } = [];

        public int Ready => _inner.Ready;

        public int Max => _inner.Max;

        public void Retarget(Lab13Parameters parameters, Seed seed)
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

            var limited = MaxPointsPerFill is { } most ? Math.Min(target, _inner.Ready + most) : target;
            return _inner.Fill(limited, maxItems);
        }

        public Lab13Snapshot Snapshot(int progress) => _inner.Snapshot(progress);

        public Lab13Snapshot Provisional(int progress) => _inner.Provisional(progress);

        public double X(int point) => _inner.X(point);

        public double Y(int point) => _inner.Y(point);

        public double IndependentX(int point) => _inner.IndependentX(point);

        public double IndependentY(int point) => _inner.IndependentY(point);

        public bool InSlice(int point) => _inner.InSlice(point);
    }
}
