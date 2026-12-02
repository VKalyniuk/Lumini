using Kmg.Lumini.Notifications.Sdk.EmailTemplates;

namespace Kmg.Lumini.Notifications.Application.EmailTemplates;

/// <summary>
/// Where an organization's text for a kind comes from, given the organization whose override is
/// nearest on its path - <c>null</c> when none is (spec 027).
/// </summary>
internal static class TemplateSources
{
    public static (EmailTemplateSource Source, Guid? Organization) Of(Guid organization, Guid? nearest) => nearest switch
    {
        null => (EmailTemplateSource.Default, null),
        { } here when here == organization => (EmailTemplateSource.Overridden, here),
        { } above => (EmailTemplateSource.Inherited, above),
    };
}
