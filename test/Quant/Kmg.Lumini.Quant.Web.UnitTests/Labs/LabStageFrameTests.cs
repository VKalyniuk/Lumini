using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// The per-frame step LAB02-LAB07 share, on a scripted session: the morph of a re-fitted top
// (spec Q-045, A3b) and the release of a move, which swaps instantly (Q-009 rule 12).
public class LabStageFrameTests
{
    private sealed record Parameters(int Value);

    private sealed record Result(int Value);

    private sealed class Model : ILabChartModel
    {
        private readonly double[] _geometry = [0];
        private readonly int[] _layout = [0];

        public Lab01PackedChart Pack(bool updating = false) => new(_geometry, _layout);
    }

    // A live session whose every frame shows Shown in View, with the pending transition set.
    private sealed class ScriptedSession : ILabFrameSession<Parameters, Result>
    {
        public FillView View { get; set; } = FillView.Final;

        public Transition Pending { get; set; }

        public bool IsLive => true;

        public bool HasResult => true;

        public Result? Shown { get; set; } = new(0);

        public Parameters Parameters { get; } = new(0);

        public Playback Playback { get; } = new(1);

        public int Advance(double timestampMs) => 0;

        public LabFrameFill Refresh(FillPolicy policy, double timestampMs) => new(View, true, true, false);

        public Transition TakePendingTransition()
        {
            var pending = Pending;
            Pending = Transition.None;
            return pending;
        }
    }

    private sealed class Frame(ScriptedSession session)
        : LabStageFrame<ScriptedSession, Parameters, Result, Model>(session, new FillPolicy(1, 1, 1))
    {
        public bool RefitsTop { get; set; }

        protected override Model BuildModel(Result shown) => new();

        protected override Model NotComputedModel(Parameters parameters, int progress) => new();

        protected override bool Refitted(Model model) => RefitsTop;
    }

    private sealed class Recorder
    {
        public List<Transition> Transitions { get; } = [];

        public void Draw(ReadOnlySpan<double> geometry, ReadOnlySpan<int> layout, Transition transition) =>
            Transitions.Add(transition);
    }

    // A frame that drew its first result, with every later build re-fitting the top.
    private static (Frame Frame, Recorder Recorder) Started()
    {
        var frame = new Frame(new ScriptedSession());
        var recorder = new Recorder();
        frame.Step(0, StageEnvironment.None, recorder.Draw).Drew.ShouldBeTrue();
        recorder.Transitions.Clear();
        frame.RefitsTop = true;
        return (frame, recorder);
    }

    // A move's provisional draw, then its release's first final frame.
    private static void MoveAndRelease(Frame frame, Recorder recorder, ref double timestampMs)
    {
        frame.Session.View = FillView.Provisional;
        frame.Session.Shown = new(1);
        frame.Step(timestampMs += 16, StageEnvironment.None, recorder.Draw).Drew.ShouldBeTrue();
        frame.Session.View = FillView.Final;
        frame.Session.Shown = new(2);
        frame.Step(timestampMs += 16, StageEnvironment.None, recorder.Draw).Drew.ShouldBeTrue();
    }

    [Fact]
    public void Step_FinalDrawRefitsTop_DrawsMorph()
    {
        var (frame, recorder) = Started();
        frame.Session.Shown = new(1);

        frame.Step(16, StageEnvironment.None, recorder.Draw).Drew.ShouldBeTrue();

        recorder.Transitions.ShouldBe([Transition.Morph]);
    }

    [Fact]
    public void Step_ReleaseRefitsTop_FirstFinalDrawsWithoutTransition()
    {
        var (frame, recorder) = Started();
        var timestampMs = 0.0;

        MoveAndRelease(frame, recorder, ref timestampMs);

        recorder.Transitions.ShouldBe([Transition.None, Transition.None]);
    }

    [Fact]
    public void Step_RefitAfterRelease_DrawsMorph()
    {
        var (frame, recorder) = Started();
        var timestampMs = 0.0;
        MoveAndRelease(frame, recorder, ref timestampMs);
        frame.Session.Shown = new(3);

        frame.Step(timestampMs += 16, StageEnvironment.None, recorder.Draw).Drew.ShouldBeTrue();

        recorder.Transitions[^1].ShouldBe(Transition.Morph);
    }
}
