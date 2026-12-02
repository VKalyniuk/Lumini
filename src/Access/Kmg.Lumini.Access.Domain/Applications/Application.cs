using System.Text.Json;
using Kmg.Lumini.BuildingBlocks.Domain.Entities;
using Kmg.Lumini.Access.Domain.Applications.Events;
using Kmg.Lumini.Access.Domain.Organizations;

namespace Kmg.Lumini.Access.Domain.Applications;

/// <summary>
/// An application installed in an organization: the aggregate root and consistency
/// boundary for a single application. An application always belongs to exactly one
/// <see cref="Organization"/> (referenced by id) and is of one hardcoded
/// <see cref="ApplicationType"/>. Its <see cref="Settings"/> is opaque JSON whose
/// shape differs per application type.
/// </summary>
public sealed class Application : AggregateRoot<ApplicationId>
{
    /// <summary>Maximum length of an application's name.</summary>
    public const int NameMaxLength = 200;

    /// <summary>Settings value used when none is supplied.</summary>
    public const string EmptySettings = "{}";

    /// <summary>
    /// The settings the Quant application is seeded with: the languages Quant offers, in the
    /// order its language switcher lists them (spec Q-058, DEC-434). Written exactly as
    /// <see cref="ChangeSettings"/> would store it.
    /// </summary>
    public const string QuantDefaultSettings = "{\"languages\":[\"en\",\"es\",\"uk\"]}";

    /// <summary>Identity of the hardcoded Platform application seeded in the root organization.</summary>
    public static readonly ApplicationId PlatformApplicationId =
        new(new Guid("a2000000-0000-0000-0000-000000000001"));

    /// <summary>Identity of the hardcoded Quant application seeded in the Quant Platform organization.</summary>
    public static readonly ApplicationId QuantApplicationId =
        new(new Guid("a2000000-0000-0000-0000-000000000002"));

    /// <summary>Identity of the hardcoded LeadGen application seeded in the LeadGen Platform organization.</summary>
    public static readonly ApplicationId LeadGenApplicationId =
        new(new Guid("a2000000-0000-0000-0000-000000000003"));

    /// <summary>The organization this application belongs to.</summary>
    public OrganizationId OrganizationId { get; private set; }

    /// <summary>The hardcoded type of this application.</summary>
    public ApplicationType Type { get; private set; }

    public string Name { get; private set; }

    /// <summary>Application-specific configuration as a JSON document.</summary>
    public string Settings { get; private set; }

    private Application(ApplicationId id, OrganizationId organizationId, ApplicationType type, string name, string settings)
        : base(id)
    {
        OrganizationId = organizationId;
        Type = type;
        Name = name;
        Settings = settings;
    }

    // Required by EF Core to materialize the aggregate before setting its state.
    private Application()
    {
        Type = null!;
        Name = null!;
        Settings = null!;
    }

    /// <summary>
    /// Creates an application of the given type in the given organization. The
    /// application can only exist within an organization, so the owning
    /// <paramref name="organizationId"/> is required.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="type"/> is null.</exception>
    /// <exception cref="ArgumentException">The name is empty/too long, or the settings are not valid JSON.</exception>
    public static Application Create(OrganizationId organizationId, ApplicationType type, string name, string? settings)
    {
        ArgumentNullException.ThrowIfNull(type);

        var normalizedName = NormalizeName(name);
        var normalizedSettings = NormalizeSettings(settings);

        var application = new Application(ApplicationId.New(), organizationId, type, normalizedName, normalizedSettings);
        application.RaiseDomainEvent(
            new ApplicationCreatedDomainEvent(application.Id, organizationId, type.Id, normalizedName));

        return application;
    }

    /// <summary>Renames the application. A no-op when the name is unchanged.</summary>
    /// <exception cref="ArgumentException">The name is empty or exceeds <see cref="NameMaxLength"/>.</exception>
    public void Rename(string name)
    {
        var normalized = NormalizeName(name);
        if (normalized == Name)
        {
            return;
        }

        Name = normalized;
        RaiseDomainEvent(new ApplicationRenamedDomainEvent(Id, normalized));
    }

    /// <summary>Replaces the settings document. A no-op when unchanged.</summary>
    /// <exception cref="ArgumentException">The settings are not valid JSON.</exception>
    public void ChangeSettings(string? settings)
    {
        var normalized = NormalizeSettings(settings);
        if (normalized == Settings)
        {
            return;
        }

        Settings = normalized;
        RaiseDomainEvent(new ApplicationSettingsChangedDomainEvent(Id, normalized));
    }

    /// <summary>
    /// Records that the application is being deleted, so the deletion is published as
    /// a domain event within the same unit of work.
    /// </summary>
    public void MarkDeleted()
    {
        RaiseDomainEvent(new ApplicationDeletedDomainEvent(Id));
    }

    private static string NormalizeName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Application name must not be empty.", nameof(name));
        }

        var trimmed = name.Trim();
        if (trimmed.Length > NameMaxLength)
        {
            throw new ArgumentException($"Application name must be at most {NameMaxLength} characters.", nameof(name));
        }

        return trimmed;
    }

    private static string NormalizeSettings(string? settings)
    {
        if (string.IsNullOrWhiteSpace(settings))
        {
            return EmptySettings;
        }

        try
        {
            using var _ = JsonDocument.Parse(settings);
        }
        catch (JsonException)
        {
            throw new ArgumentException("Application settings must be valid JSON.", nameof(settings));
        }

        return settings.Trim();
    }
}
