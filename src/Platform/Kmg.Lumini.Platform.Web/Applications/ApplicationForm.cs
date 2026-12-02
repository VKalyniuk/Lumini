using Kmg.Lumini.Access.Sdk.Applications;
using Kmg.Lumini.Access.Sdk.Applications.Commands;
using Kmg.Lumini.Platform.Web.Components;

namespace Kmg.Lumini.Platform.Web.Applications;

/// <summary>
/// The application page's fields as typed, and what is sent from them. Kept in plain C# so
/// the trimming and the required fields are tested without rendering.
/// </summary>
public sealed class ApplicationForm
{
    /// <summary>Chosen on the create page only: an application's type never changes.</summary>
    public Guid TypeId { get; set; }

    public string Name { get; set; } = string.Empty;

    /// <summary>The settings JSON as typed; the service checks that it is valid.</summary>
    public string Settings { get; set; } = string.Empty;

    /// <summary>The edit page's starting point: the application as it is now.</summary>
    public static ApplicationForm FromApplication(ApplicationDto application) => new()
    {
        TypeId = application.TypeId,
        Name = application.Name,
        Settings = application.Settings
    };

    /// <summary>Whether Save can be pressed: a name, and on a create a type too.</summary>
    public bool CanSave(EntityPageMode mode) =>
        !string.IsNullOrWhiteSpace(Name)
        && (mode != EntityPageMode.Create || TypeId != Guid.Empty);

    // It names no organization: the application is created where the caller stands.
    public CreateApplicationCommand ToCreateCommand() => new()
    {
        OrganizationId = null,
        TypeId = TypeId,
        Name = Name.Trim(),
        Settings = SettingsOrNull()
    };

    public UpdateApplicationCommand ToUpdateCommand(Guid id) => new()
    {
        Id = id,
        Name = Name.Trim(),
        Settings = SettingsOrNull()
    };

    // A blank is sent as null, which the service stores as an empty document.
    private string? SettingsOrNull() => string.IsNullOrWhiteSpace(Settings) ? null : Settings.Trim();
}
