using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB11's default computation (spec Q-038, review round 1, FG-PERF): the last snapshot is handed
// back while the run has not moved and the model values, noise, smoothing and seed are unchanged;
// any fill that completes an item, or a retarget of those values, takes a new one.
public class Lab11RunComputationTests
{
    private const int Items = Lab11Grid.WorkItems;

    private static Lab11Parameters Defaults => Lab11Parameters.From(Lab11.Definition.Defaults());

    private static Lab11RunComputation Filled(Lab11Parameters parameters)
    {
        var computation = new Lab11RunComputation();
        computation.Retarget(parameters, Seed.Default);
        computation.Fill(Items, Items);
        return computation;
    }

    [Fact]
    public void Snapshot_ViewOnlyRetarget_ReturnsSameInstance()
    {
        var computation = Filled(Defaults);
        var before = computation.Snapshot(Items);

        computation.Retarget(Defaults with { SliceMaturity = 1.5, Surface = Lab11Surface.Error }, Seed.Default);
        computation.Fill(Items, Items);

        computation.Snapshot(Items).ShouldBeSameAs(before);
        computation.Provisional(Items).ShouldBeSameAs(before);
    }

    [Fact]
    public void Snapshot_ModelRetargetAndFill_ReturnsNewInstance()
    {
        var computation = Filled(Defaults);
        var before = computation.Snapshot(Items);

        computation.Retarget(Defaults with { Skew = Defaults.Skew + 0.1 }, Seed.Default);
        computation.Fill(Items, Items);
        var after = computation.Snapshot(Items);

        after.ShouldNotBeSameAs(before);
        after.Theory.Skew.ShouldBe(Defaults.Skew + 0.1);
    }

    [Fact]
    public void Snapshot_NoiseRetargetAndFill_ReturnsNewInstance()
    {
        var computation = Filled(Defaults);
        var before = computation.Snapshot(Items);

        computation.Retarget(Defaults with { Noise = 0.02 }, Seed.Default);
        computation.Fill(Items, Items);

        computation.Snapshot(Items).ShouldNotBeSameAs(before);
    }

    [Fact]
    public void Provisional_FurtherFill_ReturnsNewInstance()
    {
        var computation = new Lab11RunComputation();
        computation.Retarget(Defaults, Seed.Default);
        computation.Fill(Items, 100);
        var first = computation.Provisional(Items);
        computation.Provisional(Items).ShouldBeSameAs(first);

        computation.Fill(Items, 50);
        var second = computation.Provisional(Items);

        second.ShouldNotBeSameAs(first);
        Should.Throw<InvalidOperationException>(() => computation.Snapshot(Items));
    }
}
