using Kmg.Lumini.Notifications.Application.EmailTemplates.ReadModels;

namespace Kmg.Lumini.Notifications.Application.Database;

/// <summary>
/// Read-side query surface for the Notifications service. Implemented by the read DbContext in
/// Infrastructure; exposes read models as <see cref="IQueryable{T}"/> so query handlers compose
/// them without depending on a concrete DbContext.
/// </summary>
public interface IReadDb
{
    IQueryable<EmailTemplateReadModel> EmailTemplates { get; }
}
