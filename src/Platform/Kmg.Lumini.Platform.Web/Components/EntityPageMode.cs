namespace Kmg.Lumini.Platform.Web.Components;

/// <summary>What an entity's page is doing: showing it, editing it, or creating one.</summary>
public enum EntityPageMode
{
    /// <summary><c>/&lt;entities&gt;/{id}</c>: the entity, read-only.</summary>
    View = 0,

    /// <summary><c>/&lt;entities&gt;/{id}/edit</c>: the same page with its fields as inputs.</summary>
    Edit = 1,

    /// <summary><c>/&lt;entities&gt;/new</c>: the edit page with an empty entity.</summary>
    Create = 2
}
