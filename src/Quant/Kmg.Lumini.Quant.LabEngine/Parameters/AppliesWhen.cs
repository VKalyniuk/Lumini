namespace Kmg.Lumini.Quant.LabEngine.Parameters;

/// <summary>
/// The condition under which a parameter applies: only while the <see cref="ParameterKind.Choice"/>
/// parameter <see cref="ParameterId"/> holds one of <see cref="ChoiceIndexes"/>.
/// </summary>
public sealed record AppliesWhen(string ParameterId, IReadOnlyList<int> ChoiceIndexes);
