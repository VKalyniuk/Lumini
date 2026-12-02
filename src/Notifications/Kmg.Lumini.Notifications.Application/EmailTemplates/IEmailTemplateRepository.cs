using Kmg.Lumini.Notifications.Domain.Templates;

namespace Kmg.Lumini.Notifications.Application.EmailTemplates;

/// <summary>
/// Write-side access to the email template overrides, by organization and kind (spec 027).
/// </summary>
public interface IEmailTemplateRepository
{
    /// <summary>The organization's override of <paramref name="kind"/>, or <c>null</c> when it has none.</summary>
    Task<EmailTemplate?> GetAsync(Guid organizationId, TemplateKind kind, CancellationToken cancellationToken = default);

    /// <summary>The overrides of <paramref name="kind"/> held by any of <paramref name="organizationIds"/>.</summary>
    Task<IReadOnlyList<EmailTemplate>> ListForAsync(
        TemplateKind kind,
        IReadOnlyCollection<Guid> organizationIds,
        CancellationToken cancellationToken = default);

    /// <summary>Every override the organization holds, of any kind.</summary>
    Task<IReadOnlyList<EmailTemplate>> ListByOrganizationAsync(Guid organizationId, CancellationToken cancellationToken = default);

    Task AddAsync(EmailTemplate template, CancellationToken cancellationToken = default);

    void Remove(EmailTemplate template);
}
