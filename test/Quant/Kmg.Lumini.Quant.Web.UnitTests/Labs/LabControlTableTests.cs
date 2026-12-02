using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Parameters;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// The control table every lab's controls forward to (spec Q-019, Contracts): the spec lookup, the
// slider moves, the static range labels, the Uniform stop and the product stop. LAB03's definition
// has both a constraint (a, b) and a product limit (n x R), so it is the table under test here.
public class LabControlTableTests
{
    private static readonly LabControlTable Table = new(
        Lab03.Definition,
        Lab03.Definition.Parameters.ToDictionary(p => p.Id, p => Lab03Controls.Spec(p.Id), StringComparer.Ordinal));

    [Fact]
    public void Spec_UnknownId_Throws()
    {
        Should.Throw<ArgumentException>(() => Table.Spec("unknown"));
        Should.Throw<ArgumentNullException>(() => Table.Spec(null!));
        Table.Spec(Lab03.ObservationsId).ShouldBe(Lab03Controls.Spec(Lab03.ObservationsId));
    }

    [Fact]
    public void UniformStop_OutsideEveryConstraint_ReturnsProposed()
    {
        Table.UniformStop(Lab03.ObservationsId, 10, 400, 0).ShouldBe(new ControlStop(400, false));
    }

    [Fact]
    public void UniformStop_InsideAConstraint_EqualsLabControlsUniformStop()
    {
        var constraint = Lab03.Definition.Constraints.Single();

        // a moving up past b = 2 stops short of b; b moving down past a = 2 stops short of a.
        Table.UniformStop(Lab03.AId, 1, 3, 2).ShouldBe(
            LabControls.UniformStop(Lab03Controls.Spec(Lab03.AId), constraint, true, 1, 3, 2));
        Table.UniformStop(Lab03.BId, 3, 1, 2).ShouldBe(
            LabControls.UniformStop(Lab03Controls.Spec(Lab03.BId), constraint, false, 3, 1, 2));
        Table.UniformStop(Lab03.AId, 1, 3, 2).AtLimit.ShouldBeTrue();
    }

    [Fact]
    public void ProductStop_UsesEffectiveMax()
    {
        // At n = 500 the effective maximum of R is 4 000: a move to 20 000 stops at that rung.
        var values = Lab03.Definition.Defaults().With(Lab03.ObservationsId, 500).With(Lab03.ReplicatesId, 1_000);
        var effectiveMax = Lab03.Definition.EffectiveMax(Lab03.ReplicatesId, values);

        Table.ProductStop(Lab03.ReplicatesId, 1_000, 20_000, values).ShouldBe(
            LabControls.ProductStop(Lab03Controls.Spec(Lab03.ReplicatesId), 1_000, 20_000, effectiveMax));
        Table.ProductStop(Lab03.ReplicatesId, 1_000, 20_000, values).ShouldBe(new ControlStop(4_000, true));
    }

    [Fact]
    public void ProductStop_AtOrBelowEffectiveMax_ReturnsProposed()
    {
        var values = Lab03.Definition.Defaults().With(Lab03.ObservationsId, 500).With(Lab03.ReplicatesId, 1_000);

        Table.ProductStop(Lab03.ReplicatesId, 1_000, 4_000, values).ShouldBe(new ControlStop(4_000, false));
        Table.ProductStop(Lab03.ReplicatesId, 1_000, 2_000, values).ShouldBe(new ControlStop(2_000, false));
    }

    [Fact]
    public void RangeLabels_AreStaticMinAndMax()
    {
        // n's static range, whatever R is.
        var parameter = Lab03.Definition.Parameter(Lab03.ObservationsId);
        Table.RangeLabels(Lab03.ObservationsId).ShouldBe((NumberFormat.Plain(parameter.Min), NumberFormat.Plain(parameter.Max)));
        Should.Throw<ArgumentException>(() => Table.RangeLabels("unknown"));
    }

    // The display scale (spec Q-044, rules 4 and 6): LAB08's table with one spec replaced, and
    // LAB02's for a constraint end (a, b).
    private static readonly string Minus = NumberFormat.Minus.ToString();
    private static readonly string Nbsp = NumberFormat.ProseGroupSeparator.ToString();

    private static LabControlTable Lab08TableWith(string id, ControlSpec spec)
    {
        var specs = Lab08.Definition.Parameters.ToDictionary(p => p.Id, p => Lab08Controls.Spec(p.Id), StringComparer.Ordinal);
        specs[id] = spec;
        return new LabControlTable(Lab08.Definition, specs);
    }

    private static LabControlTable Lab02TableWith(string id, ControlSpec spec)
    {
        var specs = Lab02.Definition.Parameters.ToDictionary(p => p.Id, p => Lab02Controls.Spec(p.Id), StringComparer.Ordinal);
        specs[id] = spec;
        return new LabControlTable(Lab02.Definition, specs);
    }

    [Fact]
    public void RangeLabels_ScaledSpec_ShowsDisplayUnits()
    {
        // nu's static range -50..50 at scale 0.01 in percent.
        var table = Lab08TableWith(Lab08.DriftId, new ControlSpec(1, 10, 0, null, 0.01, "%"));

        table.RangeLabels(Lab08.DriftId).ShouldBe((Minus + "0.5" + Nbsp + "%", "0.5" + Nbsp + "%"));
    }

    [Fact]
    public void RangeLabels_DefaultSpec_AreUnchanged()
    {
        var table = new LabControlTable(
            Lab08.Definition,
            Lab08.Definition.Parameters.ToDictionary(p => p.Id, p => Lab08Controls.Spec(p.Id), StringComparer.Ordinal));

        foreach (var parameter in Lab08.Definition.Parameters.Where(p => p.Kind != ParameterKind.Choice))
        {
            table.RangeLabels(parameter.Id).ShouldBe(
                (NumberFormat.Plain(parameter.Min), NumberFormat.Plain(parameter.Max)), parameter.Id);
        }
    }

    [Fact]
    public void Ctor_ScaledIntegerParameter_Throws() =>
        Should.Throw<ArgumentException>(() => Lab08TableWith(Lab08.StepsId, new ControlSpec(1, 3, 0, null, 100)));

    [Fact]
    public void Ctor_ScaledChoiceParameter_Throws() =>
        Should.Throw<ArgumentException>(() => Lab08TableWith(Lab08.GbmId, new ControlSpec(1, 1, 0, null, 100)));

    [Fact]
    public void Ctor_ScaledSpecWithLadder_Throws() =>
        Should.Throw<ArgumentException>(() => Lab08TableWith(Lab08.DriftId, new ControlSpec(1, 3, 0, [-50, 0, 50], 100)));

    [Fact]
    public void Ctor_UnitOnIntegerParameter_Throws() =>
        Should.Throw<ArgumentException>(() =>
            Lab08TableWith(Lab08.StepsId, new ControlSpec(1, 3, 0, Lab08Controls.StepsLadder, 1, "steps")));

    [Fact]
    public void Ctor_UnitOnChoiceParameter_Throws() =>
        Should.Throw<ArgumentException>(() => Lab08TableWith(Lab08.GbmId, new ControlSpec(1, 1, 0, null, 1, "%")));

    [Fact]
    public void Ctor_UnitOnConstraintEnd_Throws() =>
        Should.Throw<ArgumentException>(() => Lab02TableWith(Lab02.AId, Lab02Controls.Spec(Lab02.AId) with { DisplayUnit = "%" }));

    [Fact]
    public void Ctor_ScaledConstraintEnd_Throws() =>
        Should.Throw<ArgumentException>(() => Lab02TableWith(Lab02.BId, Lab02Controls.Spec(Lab02.BId) with { DisplayScale = 100 }));

    [Fact]
    public void Ctor_UnitAtScaleOne_IsAllowed()
    {
        var table = Lab08TableWith(Lab08.DriftId, new ControlSpec(1, 10, 0, null, 1, "%"));

        table.RangeLabels(Lab08.DriftId).ShouldBe((Minus + "50" + Nbsp + "%", "50" + Nbsp + "%"));
    }

    [Fact]
    public void SliderValueAndPositionOf_EqualLabControls()
    {
        foreach (var parameter in Lab03.Definition.Parameters.Where(p => p.Kind != ParameterKind.Choice))
        {
            var spec = Lab03Controls.Spec(parameter.Id);
            var positions = LabControls.SliderPositions(spec, parameter.Min, parameter.Max);
            Table.SliderPositions(parameter.Id).ShouldBe(positions, parameter.Id);

            foreach (var index in new[] { 0, positions / 2, positions - 1 })
            {
                Table.SliderValue(parameter.Id, index).ShouldBe(
                    LabControls.SliderValue(spec, parameter.Min, parameter.Max, index), parameter.Id);
            }

            Table.PositionOf(parameter.Id, parameter.Default).ShouldBe(
                LabControls.PositionOf(spec, parameter.Min, parameter.Max, parameter.Default), parameter.Id);
        }
    }
}
