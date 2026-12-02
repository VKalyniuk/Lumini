using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Parameters;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// A slider's boundary cue (spec Q-025, F04, DEC-187): shown while the stop holds, set once per stop.
public class SliderCueTests
{
    private const string Message = "n can be at most 1000 with these replicates.";

    private static readonly ParameterValues AtStop = Lab03.Definition.Defaults();

    [Fact]
    public void Stop_SameBoundaryAgain_TextSetOnce()
    {
        var cue = new SliderCue();

        cue.Stop(AtStop, Message).ShouldBeTrue();
        cue.Stop(AtStop, Message).ShouldBeFalse();

        cue.Text(AtStop, Message).ShouldBe(Message);
    }

    [Fact]
    public void Text_ValueMovesNotStopped_IsNull()
    {
        var cue = new SliderCue();
        cue.Stop(AtStop, Message);

        var moved = AtStop.With(Lab03.ObservationsId, AtStop[Lab03.ObservationsId] - 1);

        cue.Text(moved, Message).ShouldBeNull();
        cue.Text(AtStop, Message).ShouldBeNull();
    }

    [Fact]
    public void Text_CoupledValueChanges_IsNull()
    {
        var cue = new SliderCue();
        cue.Stop(AtStop, Message);

        var coupled = AtStop.With(Lab03.ReplicatesId, AtStop[Lab03.ReplicatesId] + 1);

        cue.Text(coupled, Message).ShouldBeNull();
    }

    [Fact]
    public void Text_MessageChanges_IsNull()
    {
        var cue = new SliderCue();
        cue.Stop(AtStop, Message);

        cue.Text(AtStop, "a must stay below b.").ShouldBeNull();
    }

    [Fact]
    public void TypedApplied_AfterStop_Clears()
    {
        var cue = new SliderCue();
        cue.Stop(AtStop, Message);

        cue.TypedApplied();

        cue.Text(AtStop, Message).ShouldBeNull();
        cue.Stop(AtStop, Message).ShouldBeTrue();
    }
}
