using System.Buffers.Binary;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.LabEngine.Parameters;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// A LAB01 session (spec Q-006): link, changes and their transitions, messages, query and Share.
public class Lab01SessionTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private const string BaseUri = "https://quant.example/";

    // A fake "New seed" source: fixed bytes, no randomness.
    private static Seed FakeNewSeed(uint value) =>
        Seed.New(bytes => BinaryPrimitives.WriteUInt32LittleEndian(bytes, value));

    private static Lab01Session AtProgress(int progress, string query = "")
    {
        var session = Lab01Session.Open(En, query);
        session.Playback.Seek(progress);
        return session;
    }

    [Fact]
    public void FromLink_OpensParsedState()
    {
        var link = LabLink.Parse(Lab01.Definition, "v=1&s=0000abcd&dist=binom&m=50&p=0.25&n=2000&t=300");

        var session = Lab01Session.FromLink(En, link);

        session.Parameters.Distribution.ShouldBe(Lab01Distribution.Binomial);
        session.Parameters.Trials.ShouldBe(50);
        session.Parameters.Probability.ShouldBe(0.25);
        session.Parameters.SampleSize.ShouldBe(2_000);
        session.Seed.ShouldBe(new Seed(0xabcd));
        session.Playback.Progress.ShouldBe(300);
        session.Playback.Max.ShouldBe(2_000);
        session.Playback.State.ShouldBe(PlaybackState.Paused);
        session.Snapshot.Progress.ShouldBe(300);
        session.Snapshot.IsDiscrete.ShouldBeTrue();
        session.Notices.ShouldBeEmpty();
    }

    [Fact]
    public void FromLink_ProgressAboveSize_ClampsSilentlyToCompleted()
    {
        var session = Lab01Session.Open(En, "n=100&t=5000");

        session.Playback.Progress.ShouldBe(100);
        session.Playback.State.ShouldBe(PlaybackState.Completed);
        session.Notices.ShouldBeEmpty();
        session.CanonicalQuery.ShouldEndWith("&t=100");
    }

    [Fact]
    public void ModelChange_KeepsSeedAndProgressWithMorphTransition()
    {
        var session = AtProgress(1_000);
        var seed = session.Seed;

        var change = session.ApplyParameter(Lab01.MuId, 2.5);

        change.ShouldBe(LabChange.To(Transition.Morph));
        session.Parameters.Mu.ShouldBe(2.5);
        session.Seed.ShouldBe(seed);
        session.Playback.Progress.ShouldBe(1_000);
        session.Snapshot.Progress.ShouldBe(1_000);
        session.TakePendingTransition().ShouldBe(Transition.Morph);
        session.TakePendingTransition().ShouldBe(Transition.None);
    }

    [Fact]
    public void SizeChange_ClampsProgressWithGrowTransition()
    {
        var session = AtProgress(3_000);

        var change = session.ApplyParameter(Lab01.SampleSizeId, 2_000);

        change.Transition.ShouldBe(Transition.Grow);
        session.Playback.Max.ShouldBe(2_000);
        session.Playback.Progress.ShouldBe(2_000);
        session.Playback.State.ShouldBe(PlaybackState.Completed);
        session.Snapshot.Progress.ShouldBe(2_000);
    }

    [Fact]
    public void StructureChange_KeepsProgressWithCrossFade()
    {
        var session = AtProgress(1_000);

        var change = session.ApplyParameter(Lab01.DistributionId, (int)Lab01Distribution.Poisson);

        change.Transition.ShouldBe(Transition.CrossFade);
        session.Playback.Progress.ShouldBe(1_000);
        session.Snapshot.IsDiscrete.ShouldBeTrue();
        session.Snapshot.Progress.ShouldBe(1_000);
    }

    [Fact]
    public void ViewChange_MorphsWithoutNewDraws()
    {
        var session = AtProgress(1_000);
        var before = session.Snapshot;

        var bins = session.ApplyParameter(Lab01.BinsId, 80);
        var yAxis = session.ApplyParameter(Lab01.YAxisId, (int)Lab01YAxis.Frequency);
        var after = session.Snapshot;

        bins.Transition.ShouldBe(Transition.Morph);
        yAxis.Transition.ShouldBe(Transition.Morph);
        after.Continuous!.Counts.Length.ShouldBe(80);
        after.Statistics.Mean.Value.ShouldBe(before.Statistics.Mean.Value);
        after.Statistics.Variance.Value.ShouldBe(before.Statistics.Variance.Value);
        after.Recent.ShouldBe(before.Recent);
    }

    [Fact]
    public void NewSeed_UsesTheGivenSeedKeepsProgressWithCrossFade()
    {
        var session = AtProgress(1_000);
        var before = session.Snapshot;
        var seed = FakeNewSeed(0x12345678);

        var change = session.ApplySeed(seed);

        change.Transition.ShouldBe(Transition.CrossFade);
        session.Seed.ShouldBe(new Seed(0x12345678));
        session.Playback.Progress.ShouldBe(1_000);
        session.Snapshot.Progress.ShouldBe(1_000);
        session.Snapshot.Recent.ShouldNotBe(before.Recent);
        session.CanonicalQuery.ShouldContain("s=12345678");
    }

    [Fact]
    public void TypedSeed_Invalid_IsRefusedWithMessageAndKeepsSeed()
    {
        var session = Lab01Session.Open(En, null);
        var seed = session.Seed;

        var change = session.ApplyTypedSeed("xyz");

        change.ShouldBe(LabChange.Refused("Seed must be 1 to 8 hex characters (0-9, a-f)."));
        session.Seed.ShouldBe(seed);
        session.ApplyTypedSeed("ABC").Applied.ShouldBeTrue();
        session.Seed.ShouldBe(new Seed(0xabc));
    }

    [Fact]
    public void TypedValue_OutOfRange_IsNotAppliedAndReportsRangeMessage()
    {
        var session = Lab01Session.Open(En, null);

        var change = session.ApplyTypedValue(Lab01.MuId, "11");

        change.Applied.ShouldBeFalse();
        change.Message.ShouldBe("μ must be between −10 and 10.");
        session.Parameters.Mu.ShouldBe(0);
        session.ApplyTypedValue(Lab01.MuId, "abc").Message.ShouldBe(En.Lab.NumberMessage("μ", -10, 10));
        session.ApplyTypedValue(Lab01.MuId, "−0.37").ShouldBe(LabChange.To(Transition.Morph));
        session.Parameters.Mu.ShouldBe(-0.37);
    }

    [Fact]
    public void ApplyTypedValue_CommaDecimal_RefusedWithCommaDecimalMessage()
    {
        var session = Lab01Session.Open(En, null);

        var change = session.ApplyTypedValue(Lab01.MuId, "1,5");

        change.Applied.ShouldBeFalse();
        change.Message.ShouldBe(En.Lab.CommaDecimalMessage);
        session.Parameters.Mu.ShouldBe(0);
    }

    [Fact]
    public void ApplyTypedValue_NotANumber_RefusedWithNumberMessage()
    {
        var session = Lab01Session.Open(En, null);

        var change = session.ApplyTypedValue(Lab01.MuId, "");

        change.Applied.ShouldBeFalse();
        change.Message.ShouldBe(En.Lab.NumberMessage("μ", -10, 10));
        session.Parameters.Mu.ShouldBe(0);
    }

    [Fact]
    public void ApplyTypedValue_WholeNumberParameterWithComma_RefusedWithWholeNumberMessage()
    {
        var session = Lab01Session.Open(En, "dist=binom");

        var change = session.ApplyTypedValue(Lab01.TrialsId, "2,5");

        change.Applied.ShouldBeFalse();
        change.Message.ShouldBe(En.Lab.WholeNumberMessage("m", 1, 200));
        session.Parameters.Trials.ShouldBe(20);
    }

    [Fact]
    public void TypedValue_NonInteger_IsNotAppliedAndReportsWholeNumberMessage()
    {
        var session = Lab01Session.Open(En, "dist=binom");

        var change = session.ApplyTypedValue(Lab01.TrialsId, "2.5");

        change.Applied.ShouldBeFalse();
        change.Message.ShouldBe("m must be a whole number between 1 and 200.");
        session.Parameters.Trials.ShouldBe(20);
        session.ApplyTypedValue(Lab01.TrialsId, "201").Message.ShouldBe(change.Message);
        session.ApplyTypedValue(Lab01.SampleSizeId, "0").Message
            .ShouldBe(En.Lab.WholeNumberMessage("n", 1, 100_000));
    }

    [Fact]
    public void TypedValue_UniformGapViolation_ReportsGapMessage()
    {
        var session = Lab01Session.Open(En, "dist=uniform");

        var change = session.ApplyTypedValue(Lab01.BId, "0.005");

        change.Applied.ShouldBeFalse();
        change.Message.ShouldBe("b must be at least 0.01 greater than a.");
        session.Parameters.B.ShouldBe(1);
        session.ApplyTypedValue(Lab01.BId, "0.01").Applied.ShouldBeTrue();
        session.Parameters.B.ShouldBe(0.01);
    }

    [Fact]
    public void Preset_AppliesValuesAndKeepsProgress()
    {
        var session = AtProgress(1_200);

        var change = session.ApplyPreset("coin-flips");

        change.Transition.ShouldBe(Transition.CrossFade);
        session.Parameters.Distribution.ShouldBe(Lab01Distribution.Binomial);
        session.Parameters.Trials.ShouldBe(20);
        session.Parameters.Probability.ShouldBe(0.5);
        session.Playback.Progress.ShouldBe(1_200);
        session.Playback.State.ShouldBe(PlaybackState.Paused);
    }

    [Fact]
    public void TryThis_EndSetsProgressToNewSizeAndDoesNotPlay()
    {
        var session = Lab01Session.Open(En, null);

        var change = session.ApplyTryThis("try-small-sample");

        change.Applied.ShouldBeTrue();
        session.Parameters.SampleSize.ShouldBe(50);
        session.Parameters.Bins.ShouldBe(20);
        session.Playback.Progress.ShouldBe(50);
        session.Playback.State.ShouldBe(PlaybackState.Completed);
        session.Snapshot.Progress.ShouldBe(50);

        session.ApplyTryThis("try-large-sample");
        session.Playback.Progress.ShouldBe(50);
        session.Playback.State.ShouldBe(PlaybackState.Paused);
    }

    [Fact]
    public void Reset_RestoresDefaultsKeepsSeedAndClampsProgress()
    {
        var session = AtProgress(8_000, "s=00000042&dist=exp&lambda=2&n=10000");

        var change = session.Reset();

        change.Transition.ShouldBe(Transition.CrossFade);
        session.Values.ShouldBe(Lab01.Definition.Defaults());
        session.Seed.ShouldBe(new Seed(0x42));
        session.Playback.Progress.ShouldBe(5_000);
        session.Playback.State.ShouldBe(PlaybackState.Completed);
    }

    [Fact]
    public void DistributionSwitchBack_RestoresPreviousValues()
    {
        var session = Lab01Session.Open(En, null);
        session.ApplyParameter(Lab01.MuId, 3);
        session.ApplyParameter(Lab01.SigmaId, 0.5);

        session.ApplyParameter(Lab01.DistributionId, (int)Lab01Distribution.Uniform);
        session.ApplyParameter(Lab01.BId, 4);
        session.ApplyParameter(Lab01.DistributionId, (int)Lab01Distribution.Normal);

        session.Parameters.Mu.ShouldBe(3);
        session.Parameters.Sigma.ShouldBe(0.5);
        session.Parameters.B.ShouldBe(4);
    }

    [Fact]
    public void CanonicalQuery_IsLabLinkFormatOfCurrentState()
    {
        var session = AtProgress(77, "s=0badcafe&mu=1.5");
        session.ApplyParameter(Lab01.SigmaId, 2);

        session.CanonicalQuery.ShouldBe(LabLink.Format(Lab01.Definition, session.Values, session.Seed, 77));
        session.CanonicalQuery.ShouldBe("v=1&s=0badcafe&mu=1.5&sigma=2&t=77");
    }

    [Fact]
    public void ShareUrl_IsAbsoluteCanonicalWithCurrentProgress()
    {
        var session = AtProgress(1_234, "s=0badcafe");

        var url = session.ShareUrl(BaseUri);

        url.ShouldBe("https://quant.example/labs/distributions?v=1&s=0badcafe&t=1234");
        Uri.IsWellFormedUriString(url, UriKind.Absolute).ShouldBeTrue();
        session.ShareUrl("https://quant.example").ShouldBe(url);
    }

    [Fact]
    public void SameCanonicalQueryAgain_DoesNotReopenButEarlierLinkDoes()
    {
        var session = Lab01Session.Open(En, "?mu=2&bins=5");
        session.ApplyParameter(Lab01.MuId, 4);

        session.Reopen("?" + session.CanonicalQuery).ShouldBeFalse();

        session.Parameters.Mu.ShouldBe(4);
        session.Notices.Count.ShouldBe(1);

        // The link the session opened from differs canonically from the changed state (spec Q-053, B2a).
        session.Reopen("mu=2&bins=5").ShouldBeTrue();

        session.Parameters.Mu.ShouldBe(2);
    }

    [Fact]
    public void Reopen_EmptyQueryAfterChangeFromBarePathOpen_ReopensAtDefaultsKeepingSpeed()
    {
        var session = Lab01Session.Open(En, "");
        var opens = session.OpenCount;
        session.Playback.Speed = 8;
        session.ApplyParameter(Lab01.MuId, 2);
        session.ApplySeed(FakeNewSeed(0x1234));
        session.Playback.Seek(50);

        session.Reopen("").ShouldBeTrue();

        var bare = Lab01Session.Open(En, "");
        session.OpenCount.ShouldBe(opens + 1);
        session.Values.ShouldBe(Lab01.Definition.Defaults());
        session.Seed.ShouldBe(bare.Seed);
        session.Playback.Progress.ShouldBe(bare.Playback.Progress);
        session.CanonicalQuery.ShouldBe(bare.CanonicalQuery);
        session.Playback.Speed.ShouldBe(8);
    }

    [Fact]
    public void Reopen_EmptyQueryAtDefaultsOpenedFromLink_ReturnsFalse()
    {
        var session = Lab01Session.Open(En, "mu=2");
        session.Reset();
        var opens = session.OpenCount;
        var playback = session.Playback;

        session.Reopen("").ShouldBeFalse();

        session.OpenCount.ShouldBe(opens);
        session.Playback.ShouldBeSameAs(playback);
        session.LastAppliedQuery.ShouldBe("mu=2");
        session.TakePendingTransition().ShouldNotBe(Transition.CrossFade);
    }

    [Fact]
    public void Reopen_QueryCanonicallyEqualToCurrentState_ReturnsFalse()
    {
        var session = AtProgress(77, "s=0badcafe&mu=1.5");
        session.ApplyParameter(Lab01.SigmaId, 2);
        var opens = session.OpenCount;
        var playback = session.Playback;
        var values = session.Values;
        var query = session.CanonicalQuery;

        // The canonical query itself, and the same state spelled another way.
        session.Reopen("?" + query).ShouldBeFalse();
        session.Reopen("t=77&sigma=2&mu=1.5&s=0badcafe").ShouldBeFalse();

        session.OpenCount.ShouldBe(opens);
        session.Playback.ShouldBeSameAs(playback);
        session.Values.ShouldBe(values);
        session.CanonicalQuery.ShouldBe(query);
    }

    [Fact]
    public void Reopen_EarlierQueryAfterReset_ReopensEarlierState()
    {
        var session = Lab01Session.Open(En, "mu=2&t=40");
        session.Reset();

        session.Reopen("mu=2&t=40").ShouldBeTrue();

        session.Parameters.Mu.ShouldBe(2);
        session.Playback.Progress.ShouldBe(40);
        session.CanonicalQuery.ShouldBe(Lab01Session.Open(En, "mu=2&t=40").CanonicalQuery);
    }

    // Spec Q-060, R4: a session opened with the Spanish bundle words its notices in Spanish.
    [Fact]
    public void Open_SpanishBundle_RejectedNoticeIsSpanish()
    {
        var spanish = QuantText.For(QuantLanguage.Es);

        var session = Lab01Session.Open(spanish, "mu=99");

        var notice = session.Notices.ShouldHaveSingleItem();
        notice.Kind.ShouldBe(LabNoticeKind.Rejected);
        notice.Text.ShouldBe(spanish.Lab.RejectedNotice([spanish.Lab01.ParameterLabel(Lab01.MuId)]));
        notice.Text.ShouldNotBe(En.Lab.RejectedNotice([En.Lab01.ParameterLabel(Lab01.MuId)]));
    }

    [Fact]
    public void DifferentQuery_ReopensAndShowsNotices()
    {
        var session = Lab01Session.Open(En, "mu=2&bins=5");
        session.DismissNotice(session.Notices[0]);
        session.Playback.Speed = 8;

        var reopened = session.Reopen("dist=pois&lambda=99&t=10&v=3");

        reopened.ShouldBeTrue();
        session.Parameters.Distribution.ShouldBe(Lab01Distribution.Poisson);
        session.Parameters.PoissonRate.ShouldBe(4);
        session.Parameters.Mu.ShouldBe(0);
        session.Playback.Progress.ShouldBe(10);
        session.Playback.Speed.ShouldBe(8);
        session.Notices.Select(n => n.Kind).ShouldBe([LabNoticeKind.Version, LabNoticeKind.Rejected]);
        session.LastAppliedQuery.ShouldBe("dist=pois&lambda=99&t=10&v=3");
        session.Reopen("dist=pois&lambda=99&t=10&v=3").ShouldBeFalse();
    }

    [Fact]
    public void ComputationError_SetsFailedAndKeepsLastSnapshot()
    {
        var fail = false;
        var run = new Lab01Run(Lab01Parameters.From(Lab01.Definition.Defaults()), Seed.Default);
        Lab01Snapshot Compute(Lab01Parameters parameters, Seed seed, int progress)
        {
            if (fail)
            {
                throw new InvalidOperationException("Simulated failure.");
            }

            run.Update(parameters, seed);
            return run.Snapshot(progress);
        }

        var session = Lab01Session.Open(En, "t=500", Compute);
        var last = session.Snapshot;
        fail = true;

        session.ApplyParameter(Lab01.MuId, 1);

        session.Snapshot.ShouldBeSameAs(last);
        session.Playback.State.ShouldBe(PlaybackState.Failed);
        session.Playback.FailureReason.ShouldBe(Lab01Session.ComputationErrorReason);
        session.Playback.Progress.ShouldBe(500);
        session.IsPartial.ShouldBeTrue();
        session.LastError.ShouldBeOfType<InvalidOperationException>();
    }

    // Spec Q-009: the session on the run pattern - continuous moves, frames, holds, failures.
    private const string Large = "n=100000&t=100000";

    private static FillPolicy Policy() =>
        new(Lab01Session.PreviewItemsPerFrame, Lab01Session.HoldItemsPerFrame, Lab01Session.RefillItemsPerFrame);

    // Frames 16 ms apart until the result is final (at most limit frames); returns the last.
    private static Lab01FrameFill FramesUntilFinal(Lab01Session session, FillPolicy policy, ref double timestampMs, int limit = 100)
    {
        Lab01FrameFill fill = default;
        for (var i = 0; i < limit; i++)
        {
            timestampMs += 16;
            fill = session.Refresh(policy, timestampMs);
            if (fill.View == FillView.Final)
            {
                return fill;
            }
        }

        return fill;
    }

    private static Lab01Snapshot FreshSnapshot(ParameterValues values, Seed seed, int progress) =>
        new Lab01Run(Lab01Parameters.From(values), seed).Snapshot(progress);

    [Theory]
    [InlineData(Lab01.MuId, 1.0)]
    [InlineData(Lab01.SigmaId, 2.0)]
    [InlineData(Lab01.BinsId, 60.0)]
    public void ContinuousMove_ModelOrBinsDrag_IsSet(string id, double value)
    {
        var session = Lab01Session.Open(En, null);

        session.ApplyParameter(id, value, drag: true).Applied.ShouldBeTrue();

        session.IsContinuousMove.ShouldBeTrue();
        session.Change.ShouldBe(FillChange.Continuous);
    }

    [Fact]
    public void ContinuousMove_SizeDrag_IsNotSet()
    {
        var session = Lab01Session.Open(En, null);

        session.ApplyParameter(Lab01.SampleSizeId, 2_000, drag: true).Applied.ShouldBeTrue();

        session.IsContinuousMove.ShouldBeFalse();
        session.Change.ShouldBe(FillChange.Held);
        session.ApplyParameter(Lab01.MuId, 1).Applied.ShouldBeTrue();
        session.IsContinuousMove.ShouldBeFalse();
        session.Change.ShouldBe(FillChange.Discrete);
    }

    [Fact]
    public void ContinuousMove_DragEndOrSliderKeyEnd_Clears()
    {
        var session = Lab01Session.Open(En, null);

        session.ApplyParameter(Lab01.MuId, 1, drag: true);
        session.ApplySeed(FakeNewSeed(7));
        session.IsContinuousMove.ShouldBeTrue();
        session.DragEnd().ShouldBeTrue();
        session.IsContinuousMove.ShouldBeFalse();
        session.Change.ShouldBe(FillChange.Discrete);
        session.DragEnd().ShouldBeFalse();

        session.ApplyParameter(Lab01.BinsId, 50, drag: true);
        session.SliderKeyEnd().ShouldBeTrue();
        session.IsContinuousMove.ShouldBeFalse();
        session.SliderKeyEnd().ShouldBeFalse();

        session.ApplyParameter(Lab01.SampleSizeId, 3_000, drag: true);
        session.DragEnd().ShouldBeFalse();
        session.Change.ShouldBe(FillChange.Discrete);
    }

    // Task 15b: the fill after a continuous move that began on a complete result is AfterMove.
    [Fact]
    public void DragEnd_MoveBeganOnCompleteResult_ChangeIsAfterMove()
    {
        var session = Lab01Session.Open(En, Large);
        var policy = Policy();
        session.ApplyParameter(Lab01.MuId, 1, drag: true);
        session.Refresh(policy, 0);

        session.DragEnd().ShouldBeTrue();

        session.Change.ShouldBe(FillChange.AfterMove);
        session.IsContinuousMove.ShouldBeFalse();

        // The release fill runs at the refill cap and AfterMove ends with it.
        var ready = session.Ready;
        session.Refresh(policy, 16).View.ShouldBe(FillView.Hold);
        session.Ready.ShouldBe(ready + Lab01Session.RefillItemsPerFrame);
        var timestampMs = 16.0;
        FramesUntilFinal(session, policy, ref timestampMs).View.ShouldBe(FillView.Final);
        session.Change.ShouldBe(FillChange.Discrete);
    }

    [Fact]
    public void SliderKeyEnd_MoveBeganOnCompleteResult_ChangeIsAfterMove()
    {
        var session = Lab01Session.Open(En, Large);
        session.ApplyParameter(Lab01.BinsId, 60, drag: true);
        session.Refresh(Policy(), 0);

        session.SliderKeyEnd().ShouldBeTrue();

        session.Change.ShouldBe(FillChange.AfterMove);
    }

    [Fact]
    public void DragEnd_MoveBeganOnIncompleteResult_ChangeIsDiscrete()
    {
        // A seed change leaves the run incomplete; a move from there has items past the ready
        // prefix with no cached uniforms, so its release fills at the hold cap.
        var session = Lab01Session.Open(En, Large);
        var policy = Policy();
        session.ApplySeed(FakeNewSeed(5));
        session.Refresh(policy, 0);
        session.Ready.ShouldBeLessThan(100_000);

        session.ApplyParameter(Lab01.MuId, 1, drag: true);
        session.Refresh(policy, 16);
        session.DragEnd().ShouldBeTrue();

        session.Change.ShouldBe(FillChange.Discrete);
        var ready = session.Ready;
        session.Refresh(policy, 33);
        session.Ready.ShouldBe(ready + Lab01Session.HoldItemsPerFrame);
    }

    [Fact]
    public void DiscreteChange_AfterMove_ChangeIsDiscrete()
    {
        // Every non-drag change after the release leaves AfterMove: it never outlives the release fill.
        var changes = new (string Name, Action<Lab01Session> Apply)[]
        {
            ("seed", s => s.ApplySeed(FakeNewSeed(11))),
            ("typed seed", s => s.ApplyTypedSeed("abc")),
            ("distribution", s => s.ApplyParameter(Lab01.DistributionId, (int)Lab01Distribution.Poisson)),
            ("preset", s => s.ApplyPreset(Lab01.Definition.Presets[0].Id)),
            ("try this", s => s.ApplyTryThis(Lab01.Definition.TryThis[0].Id)),
            ("reset", s => s.Reset()),
            ("typed value", s => s.ApplyTypedValue(Lab01.MuId, "3")),
            ("key press", s => s.ApplyParameter(Lab01.MuId, 3)),
            ("playback", s => { s.Playback.Play(); s.Advance(0); s.Advance(100); }),
            ("step", s => s.Playback.Step()),
            ("restart", s => s.Playback.Restart()),
            ("run to end", s => s.Playback.RunToEnd()),
            ("scrubber", s => s.Playback.Seek(60_000)),
            ("reopen", s => s.Reopen("dist=pois&t=10")),
        };

        foreach (var (name, apply) in changes)
        {
            var session = Lab01Session.Open(En, "n=100000&t=50000");
            session.ApplyParameter(Lab01.MuId, 1, drag: true);
            session.Refresh(Policy(), 0);
            session.DragEnd();
            session.Change.ShouldBe(FillChange.AfterMove, name);

            apply(session);

            session.Change.ShouldBe(FillChange.Discrete, name);
        }
    }

    [Fact]
    public void SizeDrag_AfterMove_ChangeIsHeld()
    {
        var session = Lab01Session.Open(En, Large);
        session.ApplyParameter(Lab01.MuId, 1, drag: true);
        session.Refresh(Policy(), 0);
        session.DragEnd();

        session.ApplyParameter(Lab01.SampleSizeId, 50_000, drag: true);

        session.Change.ShouldBe(FillChange.Held);
    }

    [Fact]
    public void Scrub_NeverSetsContinuousMove()
    {
        var session = Lab01Session.Open(En, Large);
        var policy = Policy();
        session.Refresh(policy, 0).View.ShouldBe(FillView.Final);
        session.ApplySeed(FakeNewSeed(9));

        session.Playback.Seek(50_000);
        var fill = session.Refresh(policy, 16);
        session.Playback.Seek(40_000);
        session.Playback.Step();
        session.Playback.Restart();
        session.Playback.RunToEnd();

        fill.View.ShouldBe(FillView.Hold);
        session.IsContinuousMove.ShouldBeFalse();
        session.Change.ShouldBe(FillChange.Discrete);
        session.IsProvisional.ShouldBeFalse();
    }

    [Fact]
    public void IsProvisional_ReadyBelowProgress_IsTrue()
    {
        var session = Lab01Session.Open(En, Large);

        session.ApplyParameter(Lab01.MuId, 1, drag: true);
        var fill = session.Refresh(Policy(), 0);

        fill.View.ShouldBe(FillView.Provisional);
        fill.ShownChanged.ShouldBeTrue();
        fill.IsComplete.ShouldBeFalse();
        session.Ready.ShouldBe(Lab01Session.PreviewItemsPerFrame);
        session.IsProvisional.ShouldBeTrue();
        session.Prefix.ShouldBe(Lab01Session.PreviewItemsPerFrame);
        session.Shown.Snapshot.Progress.ShouldBe(100_000);
        session.Shown.Parameters.Mu.ShouldBe(1);
        session.Complete.Parameters.Mu.ShouldBe(0);
        session.Snapshot.ShouldBeSameAs(session.Complete.Snapshot);
    }

    [Fact]
    public void IsProvisional_FilledToProgress_IsFalse()
    {
        var session = Lab01Session.Open(En, Large);
        var policy = Policy();
        var timestampMs = 0.0;
        session.ApplyParameter(Lab01.MuId, 1, drag: true);
        session.Refresh(policy, timestampMs).View.ShouldBe(FillView.Provisional);
        session.DragEnd();

        var fill = FramesUntilFinal(session, policy, ref timestampMs);

        fill.View.ShouldBe(FillView.Final);
        fill.ShownChanged.ShouldBeTrue();
        fill.IsComplete.ShouldBeTrue();
        session.IsProvisional.ShouldBeFalse();
        session.Prefix.ShouldBe(100_000);
        session.Shown.ShouldBeSameAs(session.Complete);
        session.Complete.Parameters.Mu.ShouldBe(1);
    }

    [Fact]
    public void Snapshot_StageNotLive_FillsCompletelyAndIsFinal()
    {
        var session = Lab01Session.Open(En, Large);

        session.ApplyParameter(Lab01.MuId, 1, drag: true);
        var snapshot = session.Snapshot;

        session.IsLive.ShouldBeFalse();
        session.Ready.ShouldBe(100_000);
        snapshot.IsProvisional.ShouldBeFalse();
        snapshot.Prefix.ShouldBe(100_000);
        snapshot.StatisticsPrefix.ShouldBe(100_000);
        session.IsProvisional.ShouldBeFalse();
        session.Shown.ShouldBeSameAs(session.Complete);
        session.Complete.Parameters.Mu.ShouldBe(1);
        snapshot.Statistics.Mean.Value.ShouldBe(FreshSnapshot(session.Values, session.Seed, 100_000).Statistics.Mean.Value);
    }

    [Fact]
    public void Refresh_ContinuousPrefixDrawn_KeepsShown()
    {
        // Task 15a: once one preview cap is drawn for the current inputs, the frames until the
        // next input fill nothing and take no new snapshot, so the stage skips its draw.
        var session = Lab01Session.Open(En, Large);
        var policy = Policy();
        session.ApplyParameter(Lab01.MuId, 1, drag: true);

        session.Refresh(policy, 0).ShownChanged.ShouldBeTrue();
        var shownFirst = session.Shown;
        var second = session.Refresh(policy, 16);
        var third = session.Refresh(policy, 33);

        second.View.ShouldBe(FillView.Provisional);
        second.ShownChanged.ShouldBeFalse();
        third.ShownChanged.ShouldBeFalse();
        third.IsComplete.ShouldBeFalse();
        session.Shown.ShouldBeSameAs(shownFirst);
        session.Ready.ShouldBe(Lab01Session.PreviewItemsPerFrame);
        session.Prefix.ShouldBe(Lab01Session.PreviewItemsPerFrame);
    }

    [Fact]
    public void Refresh_NextInputOrRelease_Recomputes()
    {
        var session = Lab01Session.Open(En, Large);
        var policy = Policy();
        session.ApplyParameter(Lab01.MuId, 1, drag: true);
        session.Refresh(policy, 0);
        var shownFirst = session.Shown;

        session.ApplyParameter(Lab01.MuId, 2, drag: true);
        var next = session.Refresh(policy, 16);

        next.View.ShouldBe(FillView.Provisional);
        next.ShownChanged.ShouldBeTrue();
        session.Shown.ShouldNotBeSameAs(shownFirst);
        session.Shown.Parameters.Mu.ShouldBe(2);
        session.Prefix.ShouldBe(Lab01Session.PreviewItemsPerFrame);

        // The release ends the move: the fill goes on at the refill cap until the result is final.
        session.DragEnd();
        var timestampMs = 16.0;
        var final = FramesUntilFinal(session, policy, ref timestampMs);
        final.View.ShouldBe(FillView.Final);
        final.ShownChanged.ShouldBeTrue();
        session.Refresh(policy, timestampMs + 16).ShownChanged.ShouldBeFalse();
    }

    [Fact]
    public void Refresh_NeverAsksBeyondReady()
    {
        var computation = new WatchedComputation();
        var session = Lab01Session.Open(En, Large, computation);
        var policy = Policy();
        var timestampMs = 0.0;

        session.ApplyParameter(Lab01.MuId, 1, drag: true);
        session.Refresh(policy, timestampMs += 16);
        session.ApplyParameter(Lab01.MuId, 2, drag: true);
        session.Refresh(policy, timestampMs += 16);
        session.DragEnd();
        session.ApplySeed(FakeNewSeed(3));
        session.Refresh(policy, timestampMs += 16);
        session.Playback.Seek(70_000);
        session.Refresh(policy, timestampMs += 16);
        FramesUntilFinal(session, policy, ref timestampMs);
        session.ApplyParameter(Lab01.BinsId, 80, drag: true);
        session.Refresh(policy, timestampMs += 16);
        session.DragEnd();
        FramesUntilFinal(session, policy, ref timestampMs).View.ShouldBe(FillView.Final);

        computation.SnapshotRequests.Count.ShouldBeGreaterThan(1);
        computation.SnapshotRequests.ShouldAllBe(request => request.Progress <= request.Ready);
    }

    [Fact]
    public void Refresh_RetargetThrows_SetsFailedAndKeepsLastSnapshot()
    {
        var computation = new WatchedComputation();
        var session = Lab01Session.Open(En, "t=500", computation);
        var last = session.Complete;
        computation.ThrowOnRetarget = true;

        session.ApplyParameter(Lab01.MuId, 1);

        session.Snapshot.ShouldBeSameAs(last.Snapshot);
        session.Shown.ShouldBeSameAs(last);
        session.Playback.State.ShouldBe(PlaybackState.Failed);
        session.Playback.FailureReason.ShouldBe(Lab01Session.ComputationErrorReason);
        session.IsPartial.ShouldBeTrue();
        session.LastError.ShouldBeOfType<ArgumentException>();
    }

    [Fact]
    public void Refresh_SeamThrows_SetsFailedAndKeepsLastSnapshot()
    {
        var computation = new WatchedComputation();
        var session = Lab01Session.Open(En, Large, computation);
        var policy = Policy();
        session.Refresh(policy, 0).View.ShouldBe(FillView.Final);
        var last = session.Shown;
        computation.ThrowOnFill = true;

        session.ApplyParameter(Lab01.MuId, 1, drag: true);
        var fill = session.Refresh(policy, 16);
        var steps = computation.Steps;
        var again = session.Refresh(policy, 32);

        fill.Failed.ShouldBeTrue();
        again.Failed.ShouldBeTrue();
        computation.Steps.ShouldBe(steps);
        session.Shown.ShouldBeSameAs(last);
        session.Snapshot.ShouldBeSameAs(last.Snapshot);
        session.Playback.State.ShouldBe(PlaybackState.Failed);
        session.IsPartial.ShouldBeTrue();
        session.LastError.ShouldBeOfType<InvalidOperationException>();
    }

    [Fact]
    public void NewerInputsDuringFill_NeverShowsStaleResult()
    {
        var session = Lab01Session.Open(En, Large);
        var policy = Policy();
        var timestampMs = 0.0;
        session.Refresh(policy, timestampMs).View.ShouldBe(FillView.Final);
        var original = session.Shown;

        // A discrete change superseded during its hold: only the newest inputs are ever shown.
        session.ApplySeed(FakeNewSeed(0xa));
        session.Refresh(policy, timestampMs += 16).View.ShouldBe(FillView.Hold);
        session.Shown.ShouldBeSameAs(original);
        session.ApplySeed(FakeNewSeed(0xb));
        var final = false;
        for (var i = 0; i < 100 && !final; i++)
        {
            final = session.Refresh(policy, timestampMs += 16).View == FillView.Final;
            if (!final)
            {
                session.Shown.ShouldBeSameAs(original);
            }
        }

        final.ShouldBeTrue();
        session.Complete.Snapshot.Recent.ShouldBe(FreshSnapshot(session.Values, new Seed(0xb), 100_000).Recent);

        // A continuous move: the provisional result is of the newest value only.
        session.ApplyParameter(Lab01.MuId, 1, drag: true);
        session.Refresh(policy, timestampMs += 16);
        session.ApplyParameter(Lab01.MuId, 2, drag: true);
        session.Refresh(policy, timestampMs += 16);

        session.Shown.Parameters.Mu.ShouldBe(2);
        session.Prefix.ShouldBe(Lab01Session.PreviewItemsPerFrame);
        var fresh = new Lab01Run(Lab01Parameters.From(session.Values), session.Seed);
        session.Shown.Snapshot.Statistics.Mean.Value.ShouldBe(fresh.Snapshot(5_000).Statistics.Mean.Value);
        session.Shown.Snapshot.Recent.ShouldBe(fresh.Snapshot(100_000).Recent);
    }

    [Fact]
    public void Readouts_DuringHold_ShowHeldSnapshotWithItsParameters()
    {
        var session = Lab01Session.Open(En, Large);
        var policy = Policy();
        session.Refresh(policy, 0).View.ShouldBe(FillView.Final);
        var held = session.Shown;

        session.ApplyParameter(Lab01.MuId, 1);
        var fill = session.Refresh(policy, 16);

        fill.View.ShouldBe(FillView.Hold);
        fill.ShownChanged.ShouldBeFalse();
        session.Shown.ShouldBeSameAs(held);
        session.Shown.Parameters.Mu.ShouldBe(0);
        session.Shown.Snapshot.IsProvisional.ShouldBeFalse();
        session.Parameters.Mu.ShouldBe(1);
        session.Snapshot.ShouldBeSameAs(held.Snapshot);
    }

    [Fact]
    public void CanonicalQuery_WhileProvisional_IsTheCurrentInputs()
    {
        var session = Lab01Session.Open(En, "s=0badcafe&" + Large);

        session.ApplyParameter(Lab01.MuId, 1.5, drag: true);
        session.Refresh(Policy(), 0).View.ShouldBe(FillView.Provisional);

        session.IsProvisional.ShouldBeTrue();
        session.CanonicalQuery.ShouldBe(LabLink.Format(Lab01.Definition, session.Values, session.Seed, 100_000));
        session.CanonicalQuery.ShouldBe("v=1&s=0badcafe&mu=1.5&n=100000&t=100000");
    }

    [Fact]
    public void ShareUrl_TranslatedPage_CarriesLanguagePrefix()
    {
        var spanish = Lab01Session.Open(QuantText.For(QuantLanguage.Es), "s=12345678");
        var english = Lab01Session.Open(En, "s=12345678");

        spanish.ShareUrl(BaseUri).ShouldBe(english.ShareUrl(BaseUri).Replace("/labs/", "/es/labs/", StringComparison.Ordinal));
        spanish.ShareUrl(BaseUri).ShouldStartWith("https://quant.example/es/labs/distributions?");
    }

    [Fact]
    public void ShareUrl_WhileHolding_CarriesTheCurrentInputs()
    {
        var session = Lab01Session.Open(En, "s=0badcafe&" + Large);
        var policy = Policy();
        session.Refresh(policy, 0).View.ShouldBe(FillView.Final);

        session.ApplySeed(new Seed(0x12345678));
        session.Playback.Seek(70_000);
        session.Refresh(policy, 16).View.ShouldBe(FillView.Hold);

        session.ShareUrl(BaseUri).ShouldBe("https://quant.example/labs/distributions?v=1&s=12345678&n=100000&t=70000");
    }

    // The default computation, watched: every complete snapshot request with the ready prefix at
    // that moment, and failures on demand.
    private sealed class WatchedComputation : ILab01Computation
    {
        private readonly Lab01RunComputation _inner = new();

        public bool ThrowOnRetarget { get; set; }

        public bool ThrowOnFill { get; set; }

        public int Steps { get; private set; }

        public List<(int Progress, int Ready)> SnapshotRequests { get; } = [];

        public int Ready => _inner.Ready;

        public int Max => _inner.Max;

        public void Retarget(Lab01Parameters parameters, Seed seed)
        {
            Steps++;
            if (ThrowOnRetarget)
            {
                throw new ArgumentException("Simulated retarget failure.");
            }

            _inner.Retarget(parameters, seed);
        }

        public int Fill(int target, int maxItems)
        {
            Steps++;
            if (ThrowOnFill)
            {
                throw new InvalidOperationException("Simulated fill failure.");
            }

            return _inner.Fill(target, maxItems);
        }

        public Lab01Snapshot Snapshot(int progress)
        {
            SnapshotRequests.Add((progress, _inner.Ready));
            return _inner.Snapshot(progress);
        }

        public Lab01Snapshot Provisional(int progress) => _inner.Provisional(progress);
    }
}
