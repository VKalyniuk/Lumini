namespace Kmg.Lumini.Notifications.Sdk.EmailTemplates;

/// <summary>Where the text an organization sends a kind of email with comes from (spec 027).</summary>
public enum EmailTemplateSource
{
    /// <summary>No organization on the path overrides it: the built-in text.</summary>
    Default = 0,

    /// <summary>An organization above overrides it, and this one does not.</summary>
    Inherited = 1,

    /// <summary>This organization overrides it itself.</summary>
    Overridden = 2,
}
