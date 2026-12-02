using Kmg.Lumini.Notifications.Domain.Templates;
using Kmg.Lumini.Notifications.Sdk.EmailTemplates;

namespace Kmg.Lumini.Notifications.Application.EmailTemplates;

/// <summary>
/// Between the contract's kind and the domain's, which are equal by value and name (a unit test
/// pins them), and each kind's display name.
/// </summary>
internal static class TemplateKinds
{
    /// <summary>The domain's kind, or <c>null</c> for a value that is not a defined kind.</summary>
    /// <remarks>
    /// A route value binds leniently: a number binds, and a name that does not parse leaves 0. So
    /// every handler asks here before it does anything with the kind.
    /// </remarks>
    public static TemplateKind? ToDomain(EmailTemplateKind kind) =>
        Enum.IsDefined((TemplateKind)(int)kind) ? (TemplateKind)(int)kind : null;

    public static EmailTemplateKind ToContract(TemplateKind kind) => (EmailTemplateKind)(int)kind;

    /// <summary>What a person calls the kind.</summary>
    public static string NameOf(TemplateKind kind) => kind switch
    {
        TemplateKind.Invitation => "Invitation",
        TemplateKind.PasswordReset => "Password reset",
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "This kind of email has no name."),
    };
}
