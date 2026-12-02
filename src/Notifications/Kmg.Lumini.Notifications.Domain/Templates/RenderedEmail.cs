namespace Kmg.Lumini.Notifications.Domain.Templates;

/// <summary>A template with its placeholders filled: what a delivery records.</summary>
/// <param name="HtmlBody">The HTML alternative, or <c>null</c> when the template has none.</param>
public sealed record RenderedEmail(string Subject, string TextBody, string? HtmlBody);
