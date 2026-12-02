using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// A LAB11 session (spec Q-038, task 3): the hooks table, the caps, the held scales of a model drag
// and the morph at its release, the T* snap on opening and on applying (R4, DEC-334), the
// transitions, presets and Try this. Every state fills the whole run, 2 850 items, so the tests
// use the defaults or a few small changes from them.
public class Lab11SessionTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private const string BaseUri = "https://quant.example/";

    private const int Items = Lab11Grid.WorkItems;

    // Every stage but the implied volatilities: what one preview frame of a model drag completes.
    private const Lab11Stages Repriced =
        Lab11Stages.Forward | Lab11Stages.Quotes | Lab11Stages.Recovered | Lab11Stages.Repriced;

    private static FillPolicy Policy() =>
        new(Lab11Session.PreviewItemsPerFrame, Lab11Session.HoldItemsPerFrame, Lab11Session.RefillItemsPerFrame);

    // Frames 16 ms apart until the result is final (at most limit frames), never provisional; returns the last.
    private static LabFrameFill FramesUntilFinal(Lab11Session session, ref double timestampMs, int limit = 20)
    {
        LabFrameFill fill = default;
        for (var i = 0; i < limit; i++)
        {
            timestampMs += 16;
            fill = session.Refresh(Policy(), timestampMs);
            fill.View.ShouldNotBe(FillView.Provisional);
            if (fill.View == FillView.Final)
            {
                return fill;
            }
        }

        return fill;
    }

    // A live session with a complete first frame.
    private static Lab11Session Live(string? query, WatchedComputation? computation = null)
    {
        var session = Lab11Session.Open(En, query, computation);
        session.Refresh(Policy(), 0).View.ShouldBe(FillView.Final);
        return session;
    }

    // The exact result: a new run with the session's final inputs.
    private static Lab11Snapshot Fresh(Lab11Session session) =>
        new Lab11Run(session.Parameters, session.Seed).Snapshot(Items);

    // A few values of every stage, against a fresh run's.
    private static void ShouldEqualFresh(Lab11Snapshot shown, Lab11Snapshot fresh)
    {
        shown.IsProvisional.ShouldBeFalse();
        shown.InvalidCount.ShouldBe(fresh.InvalidCount);
        shown.SubstitutedCount.ShouldBe(fresh.SubstitutedCount);
        shown.MaxInteriorError.Value.ShouldBe(fresh.MaxInteriorError.Value);
        shown.MaxInteriorRepricingDifference.Value.ShouldBe(fresh.MaxInteriorRepricingDifference.Value);
        shown.Checks.ShouldBe(fresh.Checks);
        foreach (var (m, q) in new[] { (12, 17), (30, 5), (45, 40) })
        {
            shown.Price(m, q).ShouldBe(fresh.Price(m, q));
            shown.Quote(m, q).ShouldBe(fresh.Quote(m, q));
            shown.RecoveredStatus(m, q).ShouldBe(fresh.RecoveredStatus(m, q));
            shown.TryImpliedVolatility(m, q, out var implied).ShouldBe(fresh.TryImpliedVolatility(m, q, out var expected));
            implied.ShouldBe(expected);
        }
    }

    // A session opened at the defaults, then changed.
    private static Lab11Session Changed(Func<Lab11Session, LabChange> change)
    {
        var session = Lab11Session.Open(En, null);
        change(session).Applied.ShouldBeTrue();
        return session;
    }

    private static bool HasKey(string query, string key) =>
        query.Split('&').Any(pair => pair.StartsWith(key + "=", StringComparison.Ordinal));

    [Fact]
    public void FromLink_OpensParsedState()
    {
        var link = LabLink.Parse(
            Lab11.Definition,
            "s=0000abcd&sigma0=0.3&skew=-0.2&curv=0.2&slope=0.1&noise=0.01&smooth=2&tstar=1.02&surface=implied");

        var session = Lab11Session.FromLink(En, link);

        session.Parameters.ShouldBe(new Lab11Parameters(0.3, -0.2, 0.2, 0.1, 0.01, 2, 1.02, Lab11Surface.Implied));
        session.Seed.ShouldBe(new Seed(0xabcd));
        session.HasProgress.ShouldBeFalse();
        session.Playback.Max.ShouldBe(Items);
        session.Playback.Progress.ShouldBe(Items);
        session.Playback.State.ShouldBe(PlaybackState.Completed);
        session.WorkWarningLevel.ShouldBe(Lab11.WorkWarningLevel);
        session.HasResult.ShouldBeTrue();
        session.Shown!.Parameters.ShouldBe(session.Parameters);
        session.IsProvisional.ShouldBeFalse();
        session.HeldScales.ShouldBeNull();
        session.Notices.ShouldBeEmpty();
        session.Theory.ShouldBe(Lab11Theory.For(session.Parameters));
        ShouldEqualFresh(session.Shown.Snapshot, Fresh(session));
    }

    [Fact]
    public void FromLink_InvalidKey_OpensDefaultWithNotice()
    {
        var link = LabLink.Parse(Lab11.Definition, "sigma0=5&skew=0.2");

        var session = Lab11Session.FromLink(En, link);

        session.Parameters.BaseVolatility.ShouldBe(0.2);
        session.Parameters.Skew.ShouldBe(0.2);
        session.Notices.ShouldBe(Lab11LinkNotices.For(link, En.Lab, En.Lab11));
        var notice = session.Notices.ShouldHaveSingleItem();
        notice.Kind.ShouldBe(LabNoticeKind.Rejected);
        notice.Text.ShouldContain(En.Lab11.RejectedKeyLabel("sigma0", Lab11.BaseVolatilityId));
    }

    [Fact]
    public void Open_FillsSynchronously()
    {
        var computation = new WatchedComputation();

        var session = Lab11Session.Open(En, null, computation);

        session.WorkTotal.ShouldBe(Items);
        session.WorkTotal.ShouldBeLessThanOrEqualTo(session.WorkWarningLevel);
        session.ShowsWorkWarning.ShouldBeFalse();
        session.IsLive.ShouldBeFalse();
        computation.Ready.ShouldBe(Items);
        computation.Max.ShouldBe(Items);
        computation.FillRequests.ShouldBe([(Items, int.MaxValue)]);
        session.HasResult.ShouldBeTrue();
        session.DrawState.ShouldBe(LabDrawState.Result);
        session.Complete!.Snapshot.IsProvisional.ShouldBeFalse();
        session.Shown.ShouldBeSameAs(session.Complete);
    }

    [Fact]
    public void Open_EveryReachableState_SizeAgreesAndHasNoProgress()
    {
        // The defaults, each surface, the range ends, every preset and every Try this.
        var states = new List<Func<Lab11Session>>
        {
            () => Lab11Session.Open(En, null),
            () => Lab11Session.Open(En, "sigma0=0.05&skew=-0.5&curv=0&slope=-0.3&noise=0.05&smooth=10&tstar=0.02"),
            () => Lab11Session.Open(En, "sigma0=0.6&skew=0.5&curv=0.5&slope=0.5&tstar=1.98&t=7"),
        };
        foreach (var surface in Enum.GetValues<Lab11Surface>())
        {
            states.Add(() => Changed(s => s.ApplyParameter(Lab11.SurfaceId, (int)surface)));
        }

        foreach (var preset in Lab11.Definition.Presets)
        {
            states.Add(() => Changed(s => s.ApplyPreset(preset.Id)));
        }

        foreach (var tryThis in Lab11.Definition.TryThis)
        {
            states.Add(() => Changed(s => s.ApplyTryThis(tryThis.Id)));
        }

        foreach (var open in states)
        {
            var session = open();
            session.Refresh();

            session.HasProgress.ShouldBeFalse();
            session.Playback.Max.ShouldBe(Items);
            session.Playback.Progress.ShouldBe(Items);
            session.Computation.Max.ShouldBe(session.Playback.Max);
            session.WorkTotal.ShouldBe(session.Playback.Max);
            session.Complete!.Snapshot.IsProvisional.ShouldBeFalse();
            HasKey(session.CanonicalQuery, "t").ShouldBeFalse();
        }
    }

    [Fact]
    public void HasProgress_IsFalse()
    {
        var session = Lab11Session.Open(En, "t=5");

        session.HasProgress.ShouldBeFalse();
        session.Playback.State.ShouldBe(PlaybackState.Completed);
        HasKey(session.CanonicalQuery, "t").ShouldBeFalse();

        // Playback adds nothing: a stray play is re-pinned.
        session.Playback.Play();
        session.Advance(0).ShouldBe(0);
        session.Advance(1_000).ShouldBe(0);
        session.Playback.Progress.ShouldBe(Items);
        session.Playback.State.ShouldBe(PlaybackState.Completed);
    }

    [Fact]
    public void ModelDrag_IsContinuousAndGetsProvisionalFrames()
    {
        var computation = new WatchedComputation();
        var session = Live(null, computation);
        var start = Lab11ChartModel.ScalesFor(
            session.Theory, session.Shown!.Snapshot.MaxInteriorError, session.Parameters.SliceMaturity);
        var fills = computation.FillRequests.Count;

        var change = session.ApplyParameter(Lab11.SkewId, -0.1, drag: true);

        change.Transition.ShouldBe(Transition.None);
        session.IsContinuousMove.ShouldBeTrue();
        session.Change.ShouldBe(FillChange.Continuous);
        session.HeldScales.ShouldBe(start);

        // The preview cap ends exactly at the repricing stage: every stage but the implied volatilities.
        session.Refresh(Policy(), 16).View.ShouldBe(FillView.Provisional);
        session.IsProvisional.ShouldBeTrue();
        session.Shown!.Parameters.Skew.ShouldBe(-0.1);
        session.Shown.Snapshot.CompleteStages.ShouldBe(Repriced);
        computation.Ready.ShouldBe(Lab11Session.PreviewItemsPerFrame);

        // The next frame fills nothing more until the release; the scales stay held.
        session.ApplyParameter(Lab11.SkewId, 0, drag: true);
        session.Refresh(Policy(), 32).View.ShouldBe(FillView.Provisional);
        session.Refresh(Policy(), 48).View.ShouldBe(FillView.Provisional);
        computation.Ready.ShouldBe(Lab11Session.PreviewItemsPerFrame);
        computation.FillRequests.Skip(fills).ShouldAllBe(request => request.MaxItems <= Lab11Session.PreviewItemsPerFrame);
        session.HeldScales.ShouldBe(start);

        // Every model slider is continuous, and so is T*, which holds nothing; the surface is not.
        var other = Live(null);
        foreach (var id in Lab11Controls.SliderParameterIds)
        {
            var parameter = Lab11.Definition.Parameter(id);
            other.ApplyParameter(id, parameter.Min, drag: true);
            other.IsContinuousMove.ShouldBeTrue(id);
            (other.HeldScales is not null).ShouldBe(id != Lab11.SliceMaturityId, id);
            other.DragEnd().ShouldBeTrue(id);
        }

        other.ApplyParameter(Lab11.SurfaceId, (int)Lab11Surface.Error, drag: true);
        other.IsContinuousMove.ShouldBeFalse();
        other.Change.ShouldBe(FillChange.Held);
        other.HeldScales.ShouldBeNull();
    }

    [Fact]
    public void ModelDrag_Release_RequestsMorph()
    {
        var computation = new WatchedComputation();
        var session = Live(null, computation);
        session.ApplyParameter(Lab11.CurvatureId, 0.3, drag: true);
        session.Refresh(Policy(), 16).View.ShouldBe(FillView.Provisional);
        var fills = computation.FillRequests.Count;

        session.DragEnd().ShouldBeTrue();

        // The release is discrete (no AfterMove), clears the held scales and morphs (DEC-353).
        session.Change.ShouldBe(FillChange.Discrete);
        session.HeldScales.ShouldBeNull();
        session.TakePendingTransition().ShouldBe(Transition.Morph);
        var timestampMs = 16.0;
        FramesUntilFinal(session, ref timestampMs).View.ShouldBe(FillView.Final);
        computation.FillRequests.Skip(fills).ShouldAllBe(request => request.MaxItems <= Lab11Session.HoldItemsPerFrame);
        session.IsProvisional.ShouldBeFalse();
        ShouldEqualFresh(session.Shown!.Snapshot, Fresh(session));

        // A T* drag holds nothing, and its release asks for nothing.
        session.ApplyParameter(Lab11.SliceMaturityId, 1.02, drag: true);
        session.DragEnd().ShouldBeTrue();
        session.HeldScales.ShouldBeNull();
        session.TakePendingTransition().ShouldBe(Transition.None);
    }

    [Fact]
    public void NoiseOrSmoothingChange_KeepsForwardSolve()
    {
        foreach (var (id, value) in new[] { (Lab11.NoiseId, 0.01), (Lab11.SmoothingId, 4.0) })
        {
            var computation = new WatchedComputation();
            var session = Live(null, computation);
            computation.ItemsFilled = 0;

            session.ApplyParameter(id, value).Transition.ShouldBe(Transition.Morph, id);
            var timestampMs = 0.0;
            FramesUntilFinal(session, ref timestampMs).View.ShouldBe(FillView.Final, id);

            // The forward solve's 100 steps are kept: the run restarts at the quotes.
            computation.ReadyAfterRetarget.ShouldBe(Lab11Grid.MaturityStepCount, id);
            computation.ItemsFilled.ShouldBe(Items - Lab11Grid.MaturityStepCount, id);
            ShouldEqualFresh(session.Shown!.Snapshot, Fresh(session));
        }
    }

    [Fact]
    public void SurfaceChange_CrossFadesAndFillsNothing()
    {
        var computation = new WatchedComputation();
        var session = Live(null, computation);
        var before = session.Shown;
        computation.ItemsFilled = 0;

        session.ApplyParameter(Lab11.SurfaceId, (int)Lab11Surface.Implied).Transition.ShouldBe(Transition.CrossFade);

        session.TakePendingTransition().ShouldBe(Transition.CrossFade);
        session.Refresh(Policy(), 16).View.ShouldBe(FillView.Final);
        computation.ItemsFilled.ShouldBe(0);
        session.Shown.ShouldNotBeSameAs(before);
        session.Shown!.Snapshot.ShouldBeSameAs(before!.Snapshot); // a view change reuses the snapshot (FG-PERF)
        session.Shown.Parameters.Surface.ShouldBe(Lab11Surface.Implied);
        ShouldEqualFresh(session.Shown.Snapshot, Fresh(session));
    }

    [Fact]
    public void SliceMaturityChange_RedrawsWithoutTransitionAndFillsNothing()
    {
        var computation = new WatchedComputation();
        var session = Live(null, computation);
        var before = session.Shown;
        computation.ItemsFilled = 0;

        session.ApplyParameter(Lab11.SliceMaturityId, 1.02).Transition.ShouldBe(Transition.None);

        session.TakePendingTransition().ShouldBe(Transition.None);
        session.Refresh(Policy(), 16).View.ShouldBe(FillView.Final);
        session.Shown!.Snapshot.ShouldBeSameAs(before!.Snapshot); // a view change reuses the snapshot (FG-PERF)
        session.Shown.Parameters.SliceMaturity.ShouldBe(1.02);

        // A T* drag is continuous and every frame final: nothing to fill.
        session.ApplyParameter(Lab11.SliceMaturityId, 1.38, drag: true).Transition.ShouldBe(Transition.None);
        session.IsContinuousMove.ShouldBeTrue();
        session.Refresh(Policy(), 32).View.ShouldBe(FillView.Final);
        session.Shown!.Parameters.SliceMaturity.ShouldBe(1.38);
        session.DragEnd();
        computation.ItemsFilled.ShouldBe(0);
    }

    [Fact]
    public void ApplyTypedValue_OffGridTStar_AppliesSnappedValue()
    {
        var session = Lab11Session.Open(En, null);

        var change = session.ApplyTypedValue(Lab11.SliceMaturityId, "0.73");

        change.Applied.ShouldBeTrue();
        change.Message.ShouldBeNull();
        session.Values[Lab11.SliceMaturityId].ShouldBe(0.74);
        session.Parameters.SliceMaturity.ShouldBe(Lab11Controls.SliceMaturityStop(0.73));
        session.CanonicalQuery.ShouldContain("tstar=0.74");
        session.Shown!.Parameters.SliceMaturity.ShouldBe(0.74);

        // A slider position off a stop snaps the same way.
        session.ApplyParameter(Lab11.SliceMaturityId, 1.9).Applied.ShouldBeTrue();
        session.Values[Lab11.SliceMaturityId].ShouldBe(1.9);
        session.ApplyParameter(Lab11.SliceMaturityId, 1.91).Applied.ShouldBeTrue();
        session.Values[Lab11.SliceMaturityId].ShouldBe(1.9);
    }

    [Fact]
    public void ApplyTypedValue_Sigma0_ReadsPercentAndRefusesInDisplayUnits()
    {
        var session = Lab11Session.Open(En, null);
        var spec = Lab11Controls.Spec(Lab11.BaseVolatilityId);
        var symbol = En.Lab11.ParameterSymbol(Lab11.BaseVolatilityId);

        session.ApplyTypedValue(Lab11.BaseVolatilityId, "25").Applied.ShouldBeTrue();
        session.Parameters.BaseVolatility.ShouldBe(0.25);
        session.ApplyTypedValue(Lab11.BaseVolatilityId, "31 %").Applied.ShouldBeTrue();
        session.Parameters.BaseVolatility.ShouldBe(0.31);
        session.CanonicalQuery.ShouldContain("sigma0=0.31");

        var above = session.ApplyTypedValue(Lab11.BaseVolatilityId, "70");
        var fraction = session.ApplyTypedValue(Lab11.BaseVolatilityId, "0.3");
        var unparsed = session.ApplyTypedValue(Lab11.BaseVolatilityId, "abc");

        above.Applied.ShouldBeFalse();
        above.Message.ShouldBe(spec.RangeMessage(En.Lab, symbol, 0.05, 0.60));
        above.Message!.ShouldContain("%");
        fraction.Applied.ShouldBeFalse();
        fraction.Message.ShouldBe(above.Message);
        unparsed.Applied.ShouldBeFalse();
        unparsed.Message.ShouldBe(spec.NumberMessage(En.Lab, symbol, 0.05, 0.60));
        session.Parameters.BaseVolatility.ShouldBe(0.31);
    }

    [Fact]
    public void FromLink_OffGridTStar_OpensSnappedAndCanonicalQueryCarriesIt()
    {
        var link = LabLink.Parse(Lab11.Definition, "s=0000abcd&tstar=0.73");

        foreach (var session in new[] { Lab11Session.FromLink(En, link), Lab11Session.Open(
            En, "s=0000abcd&tstar=0.73") })
        {
            session.Values[Lab11.SliceMaturityId].ShouldBe(0.74);
            session.Parameters.SliceMaturity.ShouldBe(0.74);
            session.CanonicalQuery.ShouldContain("tstar=0.74");
            HasKey(session.CanonicalQuery, "tstar").ShouldBeTrue();
            session.Shown!.Parameters.SliceMaturity.ShouldBe(0.74);
            session.Notices.ShouldBeEmpty();
        }
    }

    [Fact]
    public void Reopen_OffGridTStar_OpensSnapped()
    {
        var session = Lab11Session.Open(En, null);

        session.Reopen("tstar=1.37").ShouldBeTrue();

        session.Values[Lab11.SliceMaturityId].ShouldBe(1.38);
        session.Parameters.SliceMaturity.ShouldBe(1.38);
        session.CanonicalQuery.ShouldContain("tstar=1.38");
        session.Shown!.Parameters.SliceMaturity.ShouldBe(1.38);
        session.HeldScales.ShouldBeNull();
    }

    [Fact]
    public void CanonicalQuery_SnappedTStar_ParsesBackToSameValues()
    {
        var session = Lab11Session.Open(En, null);

        for (var i = 0; i < Lab11Controls.SliderPositions(Lab11.SliceMaturityId); i++)
        {
            // A value between two stops, nearer stop i.
            var stop = Lab11Controls.SliderValue(Lab11.SliceMaturityId, i);
            session.ApplyParameter(Lab11.SliceMaturityId, i == 0 ? stop : stop - 0.013).Applied.ShouldBeTrue();

            session.Values[Lab11.SliceMaturityId].ShouldBe(stop);
            var parsed = LabLink.Parse(Lab11.Definition, session.CanonicalQuery);
            parsed.RejectedKeys.ShouldBeEmpty();
            parsed.Values.ShouldBe(session.Values);
            Lab11Session.Open(En, session.CanonicalQuery).Values.ShouldBe(session.Values);
        }
    }

    [Fact]
    public void ApplyParameter_OutOfRangeTStar_RefusedWithRangeMessage()
    {
        var session = Lab11Session.Open(En, "tstar=1.02");
        var message = Lab11Controls.Spec(Lab11.SliceMaturityId)
            .RangeMessage(En.Lab, En.Lab11.ParameterSymbol(Lab11.SliceMaturityId), 0.02, 1.98);

        foreach (var value in new[] { 0.01, 1.99 })
        {
            // Out of range before the snap, though its nearest stop is in range.
            var change = session.ApplyParameter(Lab11.SliceMaturityId, value);

            change.Applied.ShouldBeFalse();
            change.Message.ShouldBe(message);
            session.ApplyTypedValue(Lab11.SliceMaturityId, value.ToString(System.Globalization.CultureInfo.InvariantCulture))
                .Message.ShouldBe(message);
            session.Values[Lab11.SliceMaturityId].ShouldBe(1.02);
        }
    }

    [Fact]
    public void QuoteMaturityIndexOf_EverySliderValue_IsItsIndex()
    {
        Lab11Controls.SliderPositions(Lab11.SliceMaturityId).ShouldBe(Lab11Grid.QuoteMaturityCount);
        for (var i = 0; i < Lab11Grid.QuoteMaturityCount; i++)
        {
            var value = Lab11Controls.SliderValue(Lab11.SliceMaturityId, i);

            Lab11Grid.QuoteMaturityIndexOf(value).ShouldBe(i);
            Lab11Controls.SliceMaturityStop(value).ShouldBe(value);
            value.ShouldBe(Math.Round(0.02 + (0.04 * i), 2));
        }
    }

    [Fact]
    public void Preset_SetsTheFourModelValuesKeepsNoiseSmoothingViewsAndSeed()
    {
        var expected = new Dictionary<string, (double Sigma0, double Skew, double Curvature, double Slope)>
        {
            ["flat"] = (0.2, 0, 0, 0),
            ["equity-skew"] = (0.2, -0.3, 0.1, 0),
            ["smile"] = (0.2, 0, 0.4, 0),
            ["rising-term"] = (0.2, -0.3, 0.1, 0.4),
        };

        foreach (var (id, model) in expected)
        {
            var session = Lab11Session.Open(
                En, "s=0000abcd&sigma0=0.4&skew=0.2&curv=0.3&slope=-0.2&noise=0.01&smooth=2&tstar=1.02&surface=error");

            session.ApplyPreset(id).Transition.ShouldBe(Transition.Morph, id);

            var parameters = session.Parameters;
            (parameters.BaseVolatility, parameters.Skew, parameters.Curvature, parameters.TermSlope).ShouldBe(model, id);
            parameters.Noise.ShouldBe(0.01, id);
            parameters.Smoothing.ShouldBe(2, id);
            parameters.SliceMaturity.ShouldBe(1.02, id);
            parameters.Surface.ShouldBe(Lab11Surface.Error, id);
            session.Seed.ShouldBe(new Seed(0xabcd), id);
        }
    }

    [Fact]
    public void TryThis_SetsListedValuesAndKeepsSeed()
    {
        foreach (var tryThis in Lab11.Definition.TryThis)
        {
            var session = Lab11Session.Open(En, "s=0000abcd&sigma0=0.4&noise=0.02&smooth=1&tstar=1.38&surface=price");
            var before = session.Values;

            session.ApplyTryThis(tryThis.Id).Applied.ShouldBeTrue(tryThis.Id);

            foreach (var parameter in Lab11.Definition.Parameters)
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
    public void TypedValue_OutOfRange_IsRefusedKeepingLastValid()
    {
        var session = Lab11Session.Open(En, "skew=0.1&noise=0.01");
        var before = session.Parameters;

        foreach (var (id, text, min, max) in new[]
                 {
                     (Lab11.BaseVolatilityId, "4", 0.05, 0.60),
                     (Lab11.SkewId, "0.6", -0.5, 0.5),
                     (Lab11.CurvatureId, "-0.1", 0, 0.5),
                     (Lab11.TermSlopeId, "0.6", -0.3, 0.5),
                     (Lab11.NoiseId, "0.06", 0, 0.05),
                     (Lab11.SmoothingId, "11", 0, 10),
                     (Lab11.SliceMaturityId, "2", 0.02, 1.98),
                 })
        {
            var change = session.ApplyTypedValue(id, text);

            change.Applied.ShouldBeFalse(id);
            change.Message.ShouldBe(Lab11Controls.Spec(id).RangeMessage(En.Lab, En.Lab11.ParameterSymbol(id), min, max), id);
        }

        var unparsed = session.ApplyTypedValue(Lab11.SkewId, "abc");
        unparsed.Applied.ShouldBeFalse();
        unparsed.Message.ShouldBe(En.Lab.NumberMessage(En.Lab11.ParameterSymbol(Lab11.SkewId), -0.5, 0.5));
        session.ApplyTypedValue(Lab11.SkewId, "0,2").Message.ShouldBe(En.Lab.CommaDecimalMessage);
        Should.Throw<ArgumentException>(() => session.ApplyTypedValue(Lab11.SurfaceId, "1"));
        session.Parameters.ShouldBe(before);
    }

    [Fact]
    public void CanonicalQuery_IsLabLinkFormatOfCurrentStateWithoutProgress()
    {
        var session = Lab11Session.Open(En, "s=0badcafe&skew=-0.2&tstar=1.02&surface=error&t=9");

        session.CanonicalQuery.ShouldBe(LabLink.Format(Lab11.Definition, session.Values, session.Seed, 0));
        session.CanonicalQuery.ShouldStartWith("v=1&s=0badcafe&");
        session.CanonicalQuery.ShouldContain("skew=-0.2");
        session.CanonicalQuery.ShouldContain("tstar=1.02");
        session.CanonicalQuery.ShouldContain("surface=error");
        HasKey(session.CanonicalQuery, "t").ShouldBeFalse();
        HasKey(session.CanonicalQuery, "sigma0").ShouldBeFalse();
    }

    [Fact]
    public void ShareUrl_IsAbsoluteLab11Link()
    {
        var session = Lab11Session.Open(En, "s=12345678&curv=0.3");

        session.ShareUrl(BaseUri).ShouldBe(
            "https://quant.example/labs/dupire-and-local-volatility?" + session.CanonicalQuery);
        session.ShareUrl("https://quant.example").ShouldBe(session.ShareUrl(BaseUri));
        Lab11Session.RelativePath.ShouldBe("labs/" + Lab11.Slug);
    }

    [Fact]
    public void ComputationError_SetsFailedAndKeepsLastSnapshot()
    {
        var computation = new WatchedComputation();
        var session = Lab11Session.Open(En, null, computation);
        var last = session.Complete;
        computation.ThrowOnFill = true;

        session.ApplyParameter(Lab11.SkewId, -0.2);

        session.Complete.ShouldBeSameAs(last);
        session.Shown.ShouldBeSameAs(last);
        session.Playback.State.ShouldBe(PlaybackState.Failed);
        session.Playback.FailureReason.ShouldBe(Lab11Session.ComputationErrorReason);
        session.IsPartial.ShouldBeTrue();
        session.LastError.ShouldBeOfType<InvalidOperationException>();
    }

    [Fact]
    public void Caps_AreTheDecidedValues()
    {
        Lab11Session.PreviewItemsPerFrame.ShouldBe(300);
        Lab11Session.HoldItemsPerFrame.ShouldBe(250);
        Lab11Session.RefillItemsPerFrame.ShouldBe(250);

        // The preview cap is a stage boundary: from a model change it ends exactly at the repricing.
        var run = Lab11Run.Unfilled(Lab11Parameters.From(Lab11.Definition.Defaults()), Seed.Default);
        run.Fill(Items, Lab11Session.PreviewItemsPerFrame).ShouldBe(Lab11Session.PreviewItemsPerFrame);
        run.Provisional(Items).CompleteStages.ShouldBe(Repriced);
        run.Fill(Items, Lab11Session.PreviewItemsPerFrame - 1);
        run.Provisional(Items).CompleteStages.ShouldBe(Repriced);
    }

    // The default computation, watched: every fill request, the items each fill added, the ready
    // count the last retarget left, and failures on demand.
    internal sealed class WatchedComputation : ILab11Computation
    {
        private readonly Lab11RunComputation _inner = new();

        public bool ThrowOnFill { get; set; }

        public long ItemsFilled { get; set; }

        public int ReadyAfterRetarget { get; private set; }

        public List<(int Target, int MaxItems)> FillRequests { get; } = [];

        public int Ready => _inner.Ready;

        public int Max => _inner.Max;

        public void Retarget(Lab11Parameters parameters, Seed seed)
        {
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

        public Lab11Snapshot Snapshot(int progress) => _inner.Snapshot(progress);

        public Lab11Snapshot Provisional(int progress) => _inner.Provisional(progress);
    }
}

