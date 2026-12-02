namespace Kmg.Lumini.Notifications.Application.Emails;

/// <summary>
/// One email as it is to be sent: to one address, a subject, a plain-text body and an optional
/// HTML alternative.
/// </summary>
/// <remarks>
/// There is no sender here on purpose: every email leaves from the configured <c>Email:From</c>,
/// so no caller can choose whom an email claims to be from.
/// </remarks>
public sealed record EmailMessage(string To, string Subject, string TextBody, string? HtmlBody);
