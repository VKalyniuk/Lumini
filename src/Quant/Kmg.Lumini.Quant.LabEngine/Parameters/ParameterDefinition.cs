namespace Kmg.Lumini.Quant.LabEngine.Parameters;

/// <summary>
/// One parameter of a lab. <see cref="Id"/> is internal and stable; <see cref="Key"/> is its URL
/// key. A <see cref="ParameterKind.Choice"/> parameter's <see cref="Min"/> is 0, its
/// <see cref="Max"/> is <c>Choices.Count - 1</c> and its <see cref="Default"/> is the index of
/// its default choice; <see cref="Choices"/> holds the lowercase URL values and is empty for any
/// other kind. A null <see cref="AppliesWhen"/> means the parameter always applies. Values are
/// not snapped to a step: steps are a control's concern.
/// </summary>
public sealed record ParameterDefinition(
    string Id,
    string Key,
    ParameterKind Kind,
    ParameterClass Class,
    double Min,
    double Max,
    double Default,
    IReadOnlyList<string> Choices,
    AppliesWhen? AppliesWhen);
