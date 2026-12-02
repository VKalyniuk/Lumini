namespace Kmg.Lumini.BuildingBlocks.Sdk.HttpClient;

[AttributeUsage(AttributeTargets.Interface)]
public sealed class RestResourceAttribute(string resource) : Attribute
{
    public string Resource { get; } = resource;
}
