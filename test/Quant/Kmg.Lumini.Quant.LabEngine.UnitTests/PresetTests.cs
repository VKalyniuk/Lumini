using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Parameters;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

public class PresetTests
{
    [Fact]
    public void ApplyTo_OverwritesListedAndKeepsUnlistedValues()
    {
        var current = Lab01.Definition.Defaults()
            .With(Lab01.MuId, 3)
            .With(Lab01.SampleSizeId, 700)
            .With(Lab01.ProbabilityId, 0.9);
        var preset = Lab01.Definition.Presets.Single(p => p.Id == "coin-flips");

        var applied = preset.ApplyTo(current);

        applied[Lab01.DistributionId].ShouldBe((int)Lab01Distribution.Binomial);
        applied[Lab01.TrialsId].ShouldBe(20);
        applied[Lab01.ProbabilityId].ShouldBe(0.5);
        applied[Lab01.MuId].ShouldBe(3);
        applied[Lab01.SampleSizeId].ShouldBe(700);
        current[Lab01.ProbabilityId].ShouldBe(0.9);
    }

    [Fact]
    public void ApplyTo_EveryLab01PresetAndTryThis_FromAnyPresetState_IsValid()
    {
        var definition = Lab01.Definition;
        var states = LabDefinitionInvariants.ReachableStates(definition);

        foreach (var state in states)
        {
            foreach (var preset in definition.Presets)
            {
                definition.Violations(preset.ApplyTo(state)).ShouldBeEmpty(preset.Id);
            }

            foreach (var tryThis in definition.TryThis)
            {
                definition.Violations(tryThis.ApplyTo(state)).ShouldBeEmpty(tryThis.Id);
            }
        }
    }

    [Fact]
    public void ApplyTo_EveryLab02Preset_SetsOnlyTheDistributionAndItsParameters()
    {
        var definition = Lab02.Definition;
        var current = definition.Defaults()
            .With(Lab02.ObservationsId, 777)
            .With(Lab02.SequencesId, 13)
            .With(Lab02.XAxisId, (int)Lab02XAxis.Linear)
            .With(Lab02.BandId, 1);

        foreach (var preset in definition.Presets)
        {
            var applied = preset.ApplyTo(current);
            var distribution = (int)applied[Lab02.DistributionId];

            preset.Values.Keys.ShouldContain(Lab02.DistributionId, preset.Id);
            foreach (var id in preset.Values.Keys.Where(id => id != Lab02.DistributionId))
            {
                var parameter = definition.Parameter(id);
                parameter.Class.ShouldBe(ParameterClass.Model, $"{preset.Id}: {id}");
                parameter.AppliesWhen.ShouldNotBeNull($"{preset.Id}: {id}");
                parameter.AppliesWhen.ChoiceIndexes.ShouldContain(distribution, $"{preset.Id}: {id}");
            }

            // n, M, x and band are kept.
            foreach (var parameter in definition.Parameters.Where(p => !preset.Values.ContainsKey(p.Id)))
            {
                applied[parameter.Id].ShouldBe(current[parameter.Id], $"{preset.Id}: {parameter.Id}");
            }
        }
    }

    [Fact]
    public void ApplyTo_EveryLab02PresetAndTryThis_FromAnyPresetState_IsValid()
    {
        var definition = Lab02.Definition;
        var states = LabDefinitionInvariants.ReachableStates(definition);

        foreach (var state in states)
        {
            foreach (var preset in definition.Presets)
            {
                definition.Violations(preset.ApplyTo(state)).ShouldBeEmpty(preset.Id);
            }

            foreach (var tryThis in definition.TryThis)
            {
                definition.Violations(tryThis.ApplyTo(state)).ShouldBeEmpty(tryThis.Id);
            }
        }
    }

    [Fact]
    public void ApplyTo_EveryLab03Preset_SetsOnlyTheSourceAndItsParameters()
    {
        var definition = Lab03.Definition;
        var current = definition.Defaults()
            .With(Lab03.ObservationsId, 7)
            .With(Lab03.ReplicatesId, 13)
            .With(Lab03.ShowId, (int)Lab03Show.Mean);

        foreach (var preset in definition.Presets)
        {
            var applied = preset.ApplyTo(current);
            var distribution = (int)applied[Lab03.DistributionId];

            preset.Values.Keys.ShouldContain(Lab03.DistributionId, preset.Id);
            foreach (var id in preset.Values.Keys.Where(id => id != Lab03.DistributionId))
            {
                var parameter = definition.Parameter(id);
                parameter.Class.ShouldBe(ParameterClass.Model, $"{preset.Id}: {id}");
                parameter.AppliesWhen.ShouldNotBeNull($"{preset.Id}: {id}");
                parameter.AppliesWhen.ChoiceIndexes.ShouldContain(distribution, $"{preset.Id}: {id}");
            }

            // n, reps and show are kept.
            foreach (var parameter in definition.Parameters.Where(p => !preset.Values.ContainsKey(p.Id)))
            {
                applied[parameter.Id].ShouldBe(current[parameter.Id], $"{preset.Id}: {parameter.Id}");
            }

            applied[Lab03.ObservationsId].ShouldBe(7, preset.Id);
            applied[Lab03.ReplicatesId].ShouldBe(13, preset.Id);
            applied[Lab03.ShowId].ShouldBe((int)Lab03Show.Mean, preset.Id);
        }
    }

    [Fact]
    public void ApplyTo_EveryLab03PresetAndTryThis_FromAnyPresetState_IsValid()
    {
        var definition = Lab03.Definition;
        var states = LabDefinitionInvariants.ReachableStates(definition);

        foreach (var state in states)
        {
            foreach (var preset in definition.Presets)
            {
                definition.Violations(preset.ApplyTo(state)).ShouldBeEmpty(preset.Id);
            }

            foreach (var tryThis in definition.TryThis)
            {
                definition.Violations(tryThis.ApplyTo(state)).ShouldBeEmpty(tryThis.Id);
            }
        }
    }

    [Fact]
    public void ApplyTo_EveryLab04Preset_SetsOnlyConfidence()
    {
        var definition = Lab04.Definition;
        var current = definition.Defaults()
            .With(Lab04.MuId, -2.5)
            .With(Lab04.SigmaId, 3)
            .With(Lab04.ObservationsId, 7)
            .With(Lab04.ConfidenceId, 0.8)
            .With(Lab04.MethodId, (int)Lab04Method.NaiveZ)
            .With(Lab04.ReplicatesId, 13);

        foreach (var preset in definition.Presets)
        {
            preset.Values.Keys.ShouldBe([Lab04.ConfidenceId], preset.Id);

            var applied = preset.ApplyTo(current);

            applied[Lab04.ConfidenceId].ShouldBe(preset.Values[Lab04.ConfidenceId], preset.Id);
            foreach (var parameter in definition.Parameters.Where(p => p.Id != Lab04.ConfidenceId))
            {
                applied[parameter.Id].ShouldBe(current[parameter.Id], $"{preset.Id}: {parameter.Id}");
            }
        }
    }

    [Fact]
    public void ApplyTo_EveryLab04PresetAndTryThis_FromAnyPresetState_IsValid()
    {
        var definition = Lab04.Definition;
        var states = LabDefinitionInvariants.ReachableStates(definition);

        foreach (var state in states)
        {
            foreach (var preset in definition.Presets)
            {
                definition.Violations(preset.ApplyTo(state)).ShouldBeEmpty(preset.Id);
            }

            foreach (var tryThis in definition.TryThis)
            {
                definition.Violations(tryThis.ApplyTo(state)).ShouldBeEmpty(tryThis.Id);
            }
        }
    }

    [Fact]
    public void ApplyTo_EveryLab05Preset_SetsMu0SigmaAndMuOnly()
    {
        var definition = Lab05.Definition;
        var current = definition.Defaults()
            .With(Lab05.Mu0Id, -2.5)
            .With(Lab05.MuId, 3)
            .With(Lab05.SigmaId, 2.5)
            .With(Lab05.ObservationsId, 7)
            .With(Lab05.AlphaId, 0.01)
            .With(Lab05.ReplicatesId, 13)
            .With(Lab05.FamilySizeId, 7);
        string[] set = [Lab05.Mu0Id, Lab05.SigmaId, Lab05.MuId];

        foreach (var preset in definition.Presets)
        {
            preset.Values.Keys.ShouldBe(set, ignoreOrder: true, preset.Id);

            var applied = preset.ApplyTo(current);

            applied[Lab05.Mu0Id].ShouldBe(0, preset.Id);
            applied[Lab05.SigmaId].ShouldBe(1, preset.Id);
            applied[Lab05.MuId].ShouldBe(preset.Values[Lab05.MuId], preset.Id);

            // n, alpha, reps and family are kept.
            foreach (var parameter in definition.Parameters.Where(p => !set.Contains(p.Id)))
            {
                applied[parameter.Id].ShouldBe(current[parameter.Id], $"{preset.Id}: {parameter.Id}");
            }
        }
    }

    [Fact]
    public void ApplyTo_EveryLab05PresetAndTryThis_FromAnyPresetState_IsValid()
    {
        var definition = Lab05.Definition;
        var states = LabDefinitionInvariants.ReachableStates(definition);

        foreach (var state in states)
        {
            foreach (var preset in definition.Presets)
            {
                definition.Violations(preset.ApplyTo(state)).ShouldBeEmpty(preset.Id);
            }

            foreach (var tryThis in definition.TryThis)
            {
                definition.Violations(tryThis.ApplyTo(state)).ShouldBeEmpty(tryThis.Id);
            }
        }
    }

    [Fact]
    public void ApplyTo_EveryLab06Preset_SetsPOnly()
    {
        var definition = Lab06.Definition;
        var current = definition.Defaults()
            .With(Lab06.UpProbabilityId, 0.3)
            .With(Lab06.StepsId, 7)
            .With(Lab06.PathsId, 13);

        foreach (var preset in definition.Presets)
        {
            preset.Values.Keys.ShouldBe([Lab06.UpProbabilityId], preset.Id);

            var applied = preset.ApplyTo(current);

            applied[Lab06.UpProbabilityId].ShouldBe(preset.Values[Lab06.UpProbabilityId], preset.Id);

            // steps and paths are kept.
            applied[Lab06.StepsId].ShouldBe(7, preset.Id);
            applied[Lab06.PathsId].ShouldBe(13, preset.Id);
        }
    }

    [Fact]
    public void ApplyTo_EveryLab06PresetAndTryThis_FromAnyPresetState_IsValid()
    {
        var definition = Lab06.Definition;
        var states = LabDefinitionInvariants.ReachableStates(definition);

        foreach (var state in states)
        {
            foreach (var preset in definition.Presets)
            {
                definition.Violations(preset.ApplyTo(state)).ShouldBeEmpty(preset.Id);
            }

            foreach (var tryThis in definition.TryThis)
            {
                definition.Violations(tryThis.ApplyTo(state)).ShouldBeEmpty(tryThis.Id);
            }
        }
    }

    [Fact]
    public void ApplyTo_EveryLab07Preset_SetsOnlyItsValues()
    {
        var definition = Lab07.Definition;
        var current = definition.Defaults()
            .With(Lab07.PointsId, 7)
            .With(Lab07.EstimatorId, (int)Lab07Estimator.MeanValue)
            .With(Lab07.ReplicatesId, 13);
        var expected = new Dictionary<string, string[]>
        {
            ["hit-or-miss"] = [Lab07.EstimatorId],
            ["mean-value"] = [Lab07.EstimatorId],
            ["few-points"] = [Lab07.PointsId],
            ["many-points"] = [Lab07.PointsId, Lab07.ReplicatesId],
        };

        definition.Presets.Select(p => p.Id).ShouldBe(expected.Keys, ignoreOrder: true);
        foreach (var preset in definition.Presets)
        {
            var set = expected[preset.Id];
            preset.Values.Keys.ShouldBe(set, ignoreOrder: true, preset.Id);

            var applied = preset.ApplyTo(current);

            foreach (var id in set)
            {
                applied[id].ShouldBe(preset.Values[id], $"{preset.Id}: {id}");
            }

            foreach (var parameter in definition.Parameters.Where(p => !set.Contains(p.Id)))
            {
                applied[parameter.Id].ShouldBe(current[parameter.Id], $"{preset.Id}: {parameter.Id}");
            }
        }
    }

    [Fact]
    public void ApplyTo_EveryLab07PresetAndTryThis_FromAnyPresetState_IsValid()
    {
        var definition = Lab07.Definition;
        var states = LabDefinitionInvariants.ReachableStates(definition);

        foreach (var state in states)
        {
            foreach (var preset in definition.Presets)
            {
                definition.Violations(preset.ApplyTo(state)).ShouldBeEmpty(preset.Id);
            }

            foreach (var tryThis in definition.TryThis)
            {
                definition.Violations(tryThis.ApplyTo(state)).ShouldBeEmpty(tryThis.Id);
            }
        }
    }

    [Fact]
    public void ApplyTo_EveryLab08Preset_SetsTheFourModelValuesOnly()
    {
        var definition = Lab08.Definition;
        string[] model = [Lab08.InitialPriceId, Lab08.VolatilityId, Lab08.DriftId, Lab08.HorizonId];
        var current = definition.Defaults()
            .With(Lab08.InitialPriceId, 7)
            .With(Lab08.VolatilityId, 3)
            .With(Lab08.DriftId, -9)
            .With(Lab08.HorizonId, 2.5)
            .With(Lab08.StepsId, 17)
            .With(Lab08.PathsId, 13)
            .With(Lab08.GbmId, Lab08.On)
            .With(Lab08.IncrementsId, Lab08.On);

        foreach (var preset in definition.Presets)
        {
            preset.Values.Keys.ShouldBe(model, ignoreOrder: true, preset.Id);

            var applied = preset.ApplyTo(current);

            foreach (var id in model)
            {
                applied[id].ShouldBe(preset.Values[id], $"{preset.Id}: {id}");
            }

            // Sizes and view keys are kept.
            foreach (var parameter in definition.Parameters.Where(p => !model.Contains(p.Id)))
            {
                applied[parameter.Id].ShouldBe(current[parameter.Id], $"{preset.Id}: {parameter.Id}");
            }
        }
    }

    [Fact]
    public void ApplyTo_EveryLab08PresetAndTryThis_FromAnyPresetState_IsValid()
    {
        var definition = Lab08.Definition;
        var states = LabDefinitionInvariants.ReachableStates(definition);

        foreach (var state in states)
        {
            foreach (var preset in definition.Presets)
            {
                definition.Violations(preset.ApplyTo(state)).ShouldBeEmpty(preset.Id);
            }

            foreach (var tryThis in definition.TryThis)
            {
                definition.Violations(tryThis.ApplyTo(state)).ShouldBeEmpty(tryThis.Id);
            }
        }
    }

    [Fact]
    public void ApplyTo_EveryLab09Preset_SetsBetaAlphaAndIdiosyncraticOnly()
    {
        var definition = Lab09.Definition;
        string[] asset = [Lab09.BetaId, Lab09.AlphaId, Lab09.IdiosyncraticVolatilityId];
        var current = definition.Defaults()
            .With(Lab09.MarketMeanId, -0.01)
            .With(Lab09.MarketVolatilityId, 0.08)
            .With(Lab09.BetaId, -0.7)
            .With(Lab09.AlphaId, 0.015)
            .With(Lab09.IdiosyncraticVolatilityId, 0.09)
            .With(Lab09.RiskFreeId, 0.007)
            .With(Lab09.PeriodsId, 17)
            .With(Lab09.RawId, Lab09.On);

        foreach (var preset in definition.Presets)
        {
            preset.Values.Keys.ShouldBe(asset, ignoreOrder: true, preset.Id);

            var applied = preset.ApplyTo(current);

            foreach (var id in asset)
            {
                applied[id].ShouldBe(preset.Values[id], $"{preset.Id}: {id}");
            }

            // The market, R_f, n and the view are kept.
            foreach (var parameter in definition.Parameters.Where(p => !asset.Contains(p.Id)))
            {
                applied[parameter.Id].ShouldBe(current[parameter.Id], $"{preset.Id}: {parameter.Id}");
            }
        }
    }

    [Fact]
    public void ApplyTo_EveryLab09PresetAndTryThis_FromAnyPresetState_IsValid()
    {
        var definition = Lab09.Definition;
        var states = LabDefinitionInvariants.ReachableStates(definition);

        foreach (var state in states)
        {
            foreach (var preset in definition.Presets)
            {
                definition.Violations(preset.ApplyTo(state)).ShouldBeEmpty(preset.Id);
            }

            foreach (var tryThis in definition.TryThis)
            {
                definition.Violations(tryThis.ApplyTo(state)).ShouldBeEmpty(tryThis.Id);
            }
        }
    }

    [Fact]
    public void ApplyTo_EveryLab10Preset_SetsTheContractValuesOnly()
    {
        var definition = Lab10.Definition;
        string[] contract =
        [
            Lab10.TypeId, Lab10.SpotId, Lab10.StrikeId, Lab10.MaturityId, Lab10.RateId, Lab10.VolatilityId,
        ];
        var current = definition.Defaults()
            .With(Lab10.TabId, (int)Lab10Tab.Hedging)
            .With(Lab10.TypeId, (int)OptionType.Put)
            .With(Lab10.SpotId, 250)
            .With(Lab10.StrikeId, 40)
            .With(Lab10.MaturityId, 2.5)
            .With(Lab10.RateId, -0.01)
            .With(Lab10.VolatilityId, 0.9)
            .With(Lab10.DriftId, -0.15)
            .With(Lab10.PathsId, 17)
            .With(Lab10.MeasureId, (int)Lab10Measure.P)
            .With(Lab10.HedgePathsId, 33)
            .With(Lab10.RebalancingId, (int)Lab10Rebalancing.Quarterly)
            .With(Lab10.HedgeVolatilityChoiceId, Lab10.Own)
            .With(Lab10.HedgeVolatilityId, 0.45)
            .With(Lab10.CostId, 0.007);

        foreach (var preset in definition.Presets)
        {
            preset.Values.Keys.ShouldBe(contract, ignoreOrder: true, preset.Id);

            var applied = preset.ApplyTo(current);

            foreach (var id in contract)
            {
                applied[id].ShouldBe(preset.Values[id], $"{preset.Id}: {id}");
            }

            // mu, the tab, the tab parameters and the sizes are kept (DEC-273).
            foreach (var parameter in definition.Parameters.Where(p => !contract.Contains(p.Id)))
            {
                applied[parameter.Id].ShouldBe(current[parameter.Id], $"{preset.Id}: {parameter.Id}");
            }
        }
    }

    [Fact]
    public void ApplyTo_EveryLab10PresetAndTryThis_FromAnyPresetState_IsValid()
    {
        var definition = Lab10.Definition;
        var states = LabDefinitionInvariants.ReachableStates(definition);

        foreach (var state in states)
        {
            foreach (var preset in definition.Presets)
            {
                definition.Violations(preset.ApplyTo(state)).ShouldBeEmpty(preset.Id);
            }

            foreach (var tryThis in definition.TryThis)
            {
                var applied = tryThis.ApplyTo(state);
                definition.Violations(applied).ShouldBeEmpty(tryThis.Id);

                // A Try this on the price tab has no progress and keeps it (spec Q-032, C4).
                if (definition.ProgressMaxOf(applied) is null)
                {
                    tryThis.Progress.ShouldBe(ProgressDirective.Keep, tryThis.Id);
                }
            }
        }
    }

    [Fact]
    public void ApplyTo_EveryLab11Preset_SetsTheFourModelValuesOnly()
    {
        var definition = Lab11.Definition;
        string[] model = [Lab11.BaseVolatilityId, Lab11.SkewId, Lab11.CurvatureId, Lab11.TermSlopeId];
        var current = definition.Defaults()
            .With(Lab11.BaseVolatilityId, 0.55)
            .With(Lab11.SkewId, 0.45)
            .With(Lab11.CurvatureId, 0.35)
            .With(Lab11.TermSlopeId, -0.25)
            .With(Lab11.NoiseId, 0.03)
            .With(Lab11.SmoothingId, 7)
            .With(Lab11.SliceMaturityId, 1.5)
            .With(Lab11.SurfaceId, (int)Lab11Surface.Error);

        foreach (var preset in definition.Presets)
        {
            preset.Values.Keys.ShouldBe(model, ignoreOrder: true, preset.Id);

            var applied = preset.ApplyTo(current);

            foreach (var id in model)
            {
                applied[id].ShouldBe(preset.Values[id], $"{preset.Id}: {id}");
            }

            // The noise, the smoothing and the views are kept (DEC-338).
            foreach (var parameter in definition.Parameters.Where(p => !model.Contains(p.Id)))
            {
                applied[parameter.Id].ShouldBe(current[parameter.Id], $"{preset.Id}: {parameter.Id}");
            }
        }
    }

    [Fact]
    public void ApplyTo_EveryLab11PresetAndTryThis_FromAnyPresetState_IsValid()
    {
        var definition = Lab11.Definition;
        var states = LabDefinitionInvariants.ReachableStates(definition);

        foreach (var state in states)
        {
            foreach (var preset in definition.Presets)
            {
                definition.Violations(preset.ApplyTo(state)).ShouldBeEmpty(preset.Id);
            }

            foreach (var tryThis in definition.TryThis)
            {
                var applied = tryThis.ApplyTo(state);
                definition.Violations(applied).ShouldBeEmpty(tryThis.Id);

                // No LAB11 state has progress, so every Try this keeps it (spec Q-032, C4).
                definition.ProgressMaxOf(applied).ShouldBeNull(tryThis.Id);
                tryThis.Progress.ShouldBe(ProgressDirective.Keep, tryThis.Id);
            }
        }
    }

    [Fact]
    public void ApplyTo_EveryLab12Preset_SetsTheFourModelValuesOnly()
    {
        var definition = Lab12.Definition;
        string[] model = [Lab12.SpotId, Lab12.RateId, Lab12.VolatilityId, Lab12.MaturityId];
        var current = definition.Defaults()
            .With(Lab12.SpotId, 250)
            .With(Lab12.RateId, -0.01)
            .With(Lab12.VolatilityId, 0.45)
            .With(Lab12.MaturityId, 2.5)
            .With(Lab12.GridExponentId, 9)
            .With(Lab12.FrequencyStepId, 0.4)
            .With(Lab12.DampingId, 3)
            .With(Lab12.QuadratureId, Lab12.Trapezoid)
            .With(Lab12.InterpolationId, Lab12.Linear)
            .With(Lab12.PathsId, 7_000)
            .With(Lab12.IntegrandStrikeId, 1.7);

        foreach (var preset in definition.Presets)
        {
            preset.Values.Keys.ShouldBe(model, ignoreOrder: true, preset.Id);

            var applied = preset.ApplyTo(current);

            foreach (var id in model)
            {
                applied[id].ShouldBe(preset.Values[id], $"{preset.Id}: {id}");
            }

            // The grid, the damping, the method choices, the paths and kstar are kept (question 10).
            foreach (var parameter in definition.Parameters.Where(p => !model.Contains(p.Id)))
            {
                applied[parameter.Id].ShouldBe(current[parameter.Id], $"{preset.Id}: {parameter.Id}");
            }
        }
    }

    [Fact]
    public void ApplyTo_EveryLab12PresetAndTryThis_FromAnyPresetState_IsValid()
    {
        var definition = Lab12.Definition;
        var states = LabDefinitionInvariants.ReachableStates(definition);

        foreach (var state in states)
        {
            foreach (var preset in definition.Presets)
            {
                definition.Violations(preset.ApplyTo(state)).ShouldBeEmpty(preset.Id);
            }

            foreach (var tryThis in definition.TryThis)
            {
                var applied = tryThis.ApplyTo(state);
                definition.Violations(applied).ShouldBeEmpty(tryThis.Id);

                // No LAB12 state has progress, so every Try this keeps it (spec Q-032, C4).
                definition.ProgressMaxOf(applied).ShouldBeNull(tryThis.Id);
                tryThis.Progress.ShouldBe(ProgressDirective.Keep, tryThis.Id);
            }
        }
    }

    [Fact]
    public void ApplyTo_EveryLab13Preset_SetsFamilyAndRhoOnly()
    {
        var definition = Lab13.Definition;
        string[] model = [Lab13.FamilyId, Lab13.CorrelationId];
        var current = definition.Defaults()
            .With(Lab13.FamilyId, Lab13.Parabola)
            .With(Lab13.CorrelationId, -0.3)
            .With(Lab13.ScaleXId, 1.7)
            .With(Lab13.ScaleYId, 0.6)
            .With(Lab13.PointsId, 77)
            .With(Lab13.SliceCentreId, -2)
            .With(Lab13.IndependentId, Lab13.IndependentOn)
            .With(Lab13.EllipseId, Lab13.EllipseOff);

        foreach (var preset in definition.Presets)
        {
            preset.Values.Keys.ShouldBe(model, ignoreOrder: true, preset.Id);

            var applied = preset.ApplyTo(current);

            foreach (var id in model)
            {
                applied[id].ShouldBe(preset.Values[id], $"{preset.Id}: {id}");
            }

            // The scales, n, x0 and the views are kept.
            foreach (var parameter in definition.Parameters.Where(p => !model.Contains(p.Id)))
            {
                applied[parameter.Id].ShouldBe(current[parameter.Id], $"{preset.Id}: {parameter.Id}");
            }
        }
    }

    [Fact]
    public void ApplyTo_EveryLab13PresetAndTryThis_FromAnyPresetState_IsValid()
    {
        var definition = Lab13.Definition;
        var states = LabDefinitionInvariants.ReachableStates(definition);

        foreach (var state in states)
        {
            foreach (var preset in definition.Presets)
            {
                definition.Violations(preset.ApplyTo(state)).ShouldBeEmpty(preset.Id);
            }

            foreach (var tryThis in definition.TryThis)
            {
                var applied = tryThis.ApplyTo(state);
                definition.Violations(applied).ShouldBeEmpty(tryThis.Id);

                // Every Try this ends progress at its n, which never exceeds the work level.
                tryThis.Progress.ShouldBe(ProgressDirective.End, tryThis.Id);
                definition.ProgressMaxOf(applied).ShouldBe((int)applied[Lab13.PointsId], tryThis.Id);
                applied[Lab13.PointsId].ShouldBeLessThanOrEqualTo(Lab13.WorkWarningLevel, tryThis.Id);
            }
        }
    }

    [Fact]
    public void ApplyTo_EveryLab14Preset_SetsSlopeNoiseAndHeteroskedasticityOnly()
    {
        var definition = Lab14.Definition;
        string[] noise = [Lab14.SlopeId, Lab14.NoiseId, Lab14.HeteroskedasticityId];
        var current = definition.Defaults()
            .With(Lab14.InterceptId, -2.5)
            .With(Lab14.SlopeId, -1.7)
            .With(Lab14.NoiseId, 2.2)
            .With(Lab14.HeteroskedasticityId, 0.4)
            .With(Lab14.PointsId, 77)
            .With(Lab14.TrialInterceptId, 3.5)
            .With(Lab14.TrialSlopeId, -1.25)
            .With(Lab14.ExtraId, Lab14.On)
            .With(Lab14.ExtraXId, -4)
            .With(Lab14.ExtraYId, 12)
            .With(Lab14.SquaresId, Lab14.On)
            .With(Lab14.ReverseId, Lab14.On);

        foreach (var preset in definition.Presets)
        {
            preset.Values.Keys.ShouldBe(noise, ignoreOrder: true, preset.Id);

            var applied = preset.ApplyTo(current);

            foreach (var id in noise)
            {
                applied[id].ShouldBe(preset.Values[id], $"{preset.Id}: {id}");
            }

            // b0, n, the trial line, the extra point and the views are kept.
            foreach (var parameter in definition.Parameters.Where(p => !noise.Contains(p.Id)))
            {
                applied[parameter.Id].ShouldBe(current[parameter.Id], $"{preset.Id}: {parameter.Id}");
            }
        }
    }

    [Fact]
    public void ApplyTo_EveryLab14PresetAndTryThis_FromAnyPresetState_IsValid()
    {
        var definition = Lab14.Definition;
        var states = LabDefinitionInvariants.ReachableStates(definition);

        foreach (var state in states)
        {
            foreach (var preset in definition.Presets)
            {
                definition.Violations(preset.ApplyTo(state)).ShouldBeEmpty(preset.Id);
            }

            foreach (var tryThis in definition.TryThis)
            {
                var applied = tryThis.ApplyTo(state);
                definition.Violations(applied).ShouldBeEmpty(tryThis.Id);

                // Every Try this ends progress at its n, which never exceeds the work level.
                tryThis.Progress.ShouldBe(ProgressDirective.End, tryThis.Id);
                definition.ProgressMaxOf(applied).ShouldBe((int)applied[Lab14.PointsId], tryThis.Id);
                applied[Lab14.PointsId].ShouldBeLessThanOrEqualTo(Lab14.WorkWarningLevel, tryThis.Id);
            }
        }
    }

    [Fact]
    public void ApplyTo_EveryLab15Preset_SetsTheFiveVarianceProcessValuesOnly()
    {
        var definition = Lab15.Definition;
        string[] varianceProcess =
        [
            Lab15.InitialVarianceId, Lab15.LongRunVarianceId, Lab15.MeanReversionId, Lab15.VolOfVolId,
            Lab15.CorrelationId,
        ];
        var current = definition.Defaults()
            .With(Lab15.TabId, Lab15.Paths)
            .With(Lab15.SpotId, 250)
            .With(Lab15.RateId, -0.01)
            .With(Lab15.InitialVarianceId, 0.2)
            .With(Lab15.LongRunVarianceId, 0.01)
            .With(Lab15.MeanReversionId, 7)
            .With(Lab15.VolOfVolId, 1.4)
            .With(Lab15.CorrelationId, 0.9)
            .With(Lab15.MaturityId, 2.5)
            .With(Lab15.CheckMoneynessId, 1.7)
            .With(Lab15.PathsId, 333)
            .With(Lab15.StepsId, 50);

        foreach (var preset in definition.Presets)
        {
            preset.Values.Keys.ShouldBe(varianceProcess, ignoreOrder: true, preset.Id);

            var applied = preset.ApplyTo(current);

            foreach (var id in varianceProcess)
            {
                applied[id].ShouldBe(preset.Values[id], $"{preset.Id}: {id}");
            }

            // S0, r, T, the Paths tab's values and the tab are kept.
            foreach (var parameter in definition.Parameters.Where(p => !varianceProcess.Contains(p.Id)))
            {
                applied[parameter.Id].ShouldBe(current[parameter.Id], $"{preset.Id}: {parameter.Id}");
            }
        }
    }

    [Fact]
    public void ApplyTo_EveryLab15PresetAndTryThis_FromAnyPresetState_IsValid()
    {
        var definition = Lab15.Definition;
        var states = LabDefinitionInvariants.ReachableStates(definition);

        foreach (var state in states)
        {
            foreach (var preset in definition.Presets)
            {
                definition.Violations(preset.ApplyTo(state)).ShouldBeEmpty(preset.Id);
            }

            foreach (var tryThis in definition.TryThis)
            {
                var applied = tryThis.ApplyTo(state);
                definition.Violations(applied).ShouldBeEmpty(tryThis.Id);

                // A Smile item has no progress and keeps it; a Paths item ends at its paths (DEC-532).
                if ((int)applied[Lab15.TabId] == Lab15.Smile)
                {
                    definition.ProgressMaxOf(applied).ShouldBeNull(tryThis.Id);
                    tryThis.Progress.ShouldBe(ProgressDirective.Keep, tryThis.Id);
                }
                else
                {
                    definition.ProgressMaxOf(applied).ShouldBe((int)applied[Lab15.PathsId], tryThis.Id);
                    tryThis.Progress.ShouldBe(ProgressDirective.End, tryThis.Id);
                }

                applied[Lab15.PathsId].ShouldBeLessThanOrEqualTo(definition.Defaults()[Lab15.PathsId], tryThis.Id);
                applied[Lab15.StepsId].ShouldBeLessThanOrEqualTo(definition.Defaults()[Lab15.StepsId], tryThis.Id);
            }
        }
    }

    [Fact]
    public void ProgressAfter_End_IsNewSize()
    {
        var tryThis = new TryThis("t", new Dictionary<string, double>(), ProgressDirective.End);

        tryThis.ProgressAfter(10, 50).ShouldBe(50);
        tryThis.ProgressAfter(5_000, 50).ShouldBe(50);
        tryThis.ProgressAfter(0, 100_000).ShouldBe(100_000);
    }

    [Fact]
    public void ProgressAfter_Keep_IsClampedToNewSize()
    {
        var tryThis = new TryThis("t", new Dictionary<string, double>(), ProgressDirective.Keep);

        tryThis.ProgressAfter(10, 50).ShouldBe(10);
        tryThis.ProgressAfter(5_000, 50).ShouldBe(50);
        tryThis.ProgressAfter(-1, 50).ShouldBe(0);
        Should.Throw<ArgumentOutOfRangeException>(() => tryThis.ProgressAfter(0, -1));
    }
}
