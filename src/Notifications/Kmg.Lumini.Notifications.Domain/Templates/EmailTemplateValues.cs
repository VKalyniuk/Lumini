namespace Kmg.Lumini.Notifications.Domain.Templates;

/// <summary>
/// What a template's placeholders are filled with, for one email to one recipient.
/// </summary>
/// <param name="FirstName">The recipient's first name, for <c>{{FirstName}}</c>.</param>
/// <param name="Email">The address the email is sent to, for <c>{{Email}}</c>.</param>
/// <param name="Link">The one-time link, already built, for <c>{{Link}}</c>.</param>
/// <param name="ExpiresAt">When the link expires, for <c>{{ExpiresAt}}</c>.</param>
public sealed record EmailTemplateValues(string FirstName, string Email, string Link, DateTimeOffset ExpiresAt);
