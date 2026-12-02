namespace Kmg.Lumini.BuildingBlocks.Sdk.Authorization;

/// <summary>
/// Marks a request anybody may make. Required rather than implied: a request carrying no
/// attribute at all is refused, so that forgetting to decide fails closed. Saying "this one
/// is open" has to be an act, not an omission.
/// </summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
public sealed class NoPermissionRequiredAttribute : Attribute;
