using System.Globalization;
using System.Net;
using Kmg.Lumini.BuildingBlocks.Domain.Entities;

namespace Kmg.Lumini.Notifications.Domain.Templates;

/// <summary>
/// The text of one kind of email as an organization overrides it: a subject, a plain-text body
/// and an optional HTML body, each of which may hold <c>{{Name}}</c> placeholders (specs 026, 027).
/// </summary>
/// <remarks>
/// <para>
/// An organization holds at most one override per kind. An email is sent with the override
/// nearest to its recipient's organization on the path to the root, or the built-in default
/// (<see cref="EmailTemplateResolution"/>). Removing an override reveals the next one up.
/// </para>
/// <para>
/// A template that could send a broken email cannot exist: every part is checked when it is
/// created or changed, so rendering never fails. The subject is held to a bound that keeps
/// every rendering of it within the delivery's 1000-character subject column.
/// </para>
/// </remarks>
public sealed class EmailTemplate : AggregateRoot<EmailTemplateId>
{
    /// <summary>The longest subject, after trimming.</summary>
    public const int SubjectMaxLength = 200;

    /// <summary>The longest plain-text or HTML body.</summary>
    public const int BodyMaxLength = 20_000;

    /// <summary>The recipient's first name.</summary>
    public const string FirstName = "FirstName";

    /// <summary>The address the email is sent to.</summary>
    public const string Email = "Email";

    /// <summary>The one-time link the email exists to carry.</summary>
    public const string Link = "Link";

    /// <summary>When the link expires, in UTC.</summary>
    public const string ExpiresAt = "ExpiresAt";

    /// <summary>Every placeholder a template may hold, by name.</summary>
    public static readonly IReadOnlyList<string> Placeholders = [FirstName, Email, Link, ExpiresAt];

    // A link or an address has no use in a subject and could be long; the other two may appear
    // once each. That bounds the rendered subject: 200 characters, one first name, one expiry.
    private static readonly IReadOnlyList<string> NotInSubject = [Link, Email];

    // The expiry as every email has stated it: in UTC, in the invariant culture.
    private const string ExpiresAtFormat = "d MMMM yyyy, HH:mm 'UTC'";

    /// <summary>The organization this override belongs to; empty for a built-in default.</summary>
    public Guid OrganizationId { get; private set; }

    public TemplateKind Kind { get; private set; }

    /// <summary>Whether this is a kind's built-in default rather than an organization's override.</summary>
    public bool IsBuiltIn => OrganizationId == Guid.Empty;

    public string Subject { get; private set; }

    public string TextBody { get; private set; }

    /// <summary>The HTML alternative, or <c>null</c> when the email has none.</summary>
    public string? HtmlBody { get; private set; }

    private EmailTemplate(
        EmailTemplateId id,
        Guid organizationId,
        TemplateKind kind,
        string subject,
        string textBody,
        string? htmlBody)
        : base(id)
    {
        OrganizationId = organizationId;
        Kind = kind;
        Subject = subject;
        TextBody = textBody;
        HtmlBody = htmlBody;
    }

    // Required by EF Core to materialize the aggregate before setting its state.
    private EmailTemplate()
    {
        Subject = null!;
        TextBody = null!;
    }

    /// <summary>An organization's override of <paramref name="kind"/>, checked as a whole.</summary>
    /// <exception cref="ArgumentException">
    /// The organization is empty, the kind is not defined, or a part would send a broken email;
    /// the message says which.
    /// </exception>
    public static EmailTemplate Create(
        Guid organizationId,
        TemplateKind kind,
        string subject,
        string textBody,
        string? htmlBody)
    {
        if (organizationId == Guid.Empty)
        {
            throw new ArgumentException("An email template override belongs to an organization.", nameof(organizationId));
        }

        return New(organizationId, kind, subject, textBody, htmlBody);
    }

    /// <summary>A kind's built-in default: checked like an override, belonging to no organization.</summary>
    internal static EmailTemplate BuiltIn(TemplateKind kind, string subject, string textBody, string? htmlBody) =>
        New(Guid.Empty, kind, subject, textBody, htmlBody);

    private static EmailTemplate New(
        Guid organizationId,
        TemplateKind kind,
        string subject,
        string textBody,
        string? htmlBody)
    {
        if (!Enum.IsDefined(kind))
        {
            throw new ArgumentException($"There is no email template kind {(int)kind}.", nameof(kind));
        }

        var (validSubject, validTextBody, validHtmlBody) = Validate(subject, textBody, htmlBody);
        return new EmailTemplate(EmailTemplateId.New(), organizationId, kind, validSubject, validTextBody, validHtmlBody);
    }

    /// <summary>Replaces the three parts, or none of them.</summary>
    /// <exception cref="ArgumentException">A part would send a broken email; nothing changes.</exception>
    public void Update(string subject, string textBody, string? htmlBody)
    {
        (Subject, TextBody, HtmlBody) = Validate(subject, textBody, htmlBody);
    }

    /// <summary>
    /// The email this template makes for <paramref name="values"/>. Every value is HTML-encoded
    /// in the HTML body, and goes in as it is in the subject and the text body; the template's
    /// own HTML is sent as written.
    /// </summary>
    public RenderedEmail Render(EmailTemplateValues values)
    {
        ArgumentNullException.ThrowIfNull(values);

        var expiresAt = values.ExpiresAt.UtcDateTime.ToString(ExpiresAtFormat, CultureInfo.InvariantCulture);

        string ValueOf(string name) => name switch
        {
            FirstName => values.FirstName,
            Email => values.Email,
            Link => values.Link,
            ExpiresAt => expiresAt,
            _ => throw new InvalidOperationException($"Placeholder {name} has no value."),
        };

        return new RenderedEmail(
            PlaceholderText.Replace(Subject, ValueOf),
            PlaceholderText.Replace(TextBody, ValueOf),
            HtmlBody is null ? null : PlaceholderText.Replace(HtmlBody, name => WebUtility.HtmlEncode(ValueOf(name))));
    }

    private static (string Subject, string TextBody, string? HtmlBody) Validate(
        string subject,
        string textBody,
        string? htmlBody)
    {
        var trimmedSubject = ValidSubject(subject);

        if (string.IsNullOrWhiteSpace(textBody))
        {
            throw new ArgumentException("An email must have a plain-text body.", nameof(textBody));
        }

        RequireWithinLimit(textBody, "plain-text body", nameof(textBody));
        RequireLink(textBody, "plain-text body", nameof(textBody));

        // Empty or whitespace HTML is no HTML, as a delivery treats it.
        var html = string.IsNullOrWhiteSpace(htmlBody) ? null : htmlBody;
        if (html is not null)
        {
            RequireWithinLimit(html, "HTML body", nameof(htmlBody));
            RequireLink(html, "HTML body", nameof(htmlBody));
        }

        return (trimmedSubject, textBody, html);
    }

    private static string ValidSubject(string subject)
    {
        if (string.IsNullOrWhiteSpace(subject))
        {
            throw new ArgumentException("An email must have a subject.", nameof(subject));
        }

        var trimmed = subject.Trim();

        if (trimmed.Contains('\r') || trimmed.Contains('\n'))
        {
            throw new ArgumentException("A subject is one line; it cannot hold a line break.", nameof(subject));
        }

        if (trimmed.Length > SubjectMaxLength)
        {
            throw new ArgumentException($"A subject must be at most {SubjectMaxLength} characters.", nameof(subject));
        }

        var names = PlaceholderText.NamesIn(trimmed, "subject", nameof(subject));

        var forbidden = names.FirstOrDefault(NotInSubject.Contains);
        if (forbidden is not null)
        {
            throw new ArgumentException(
                $"A subject cannot hold {PlaceholderText.Written(forbidden)}.", nameof(subject));
        }

        var repeated = names.GroupBy(name => name).FirstOrDefault(group => group.Count() > 1);
        if (repeated is not null)
        {
            throw new ArgumentException(
                $"A subject can hold {PlaceholderText.Written(repeated.Key)} only once.", nameof(subject));
        }

        return trimmed;
    }

    private static void RequireWithinLimit(string body, string part, string paramName)
    {
        if (body.Length > BodyMaxLength)
        {
            throw new ArgumentException($"The {part} must be at most {BodyMaxLength} characters.", paramName);
        }
    }

    // Reading the names also checks every placeholder in the body: an unknown one or a stray
    // brace throws first.
    private static void RequireLink(string body, string part, string paramName)
    {
        if (!PlaceholderText.NamesIn(body, part, paramName).Contains(Link))
        {
            throw new ArgumentException(
                $"The {part} must hold {PlaceholderText.Written(Link)}: an email without its link is no use.",
                paramName);
        }
    }
}
