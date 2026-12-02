using Kmg.Lumini.BuildingBlocks.Domain.ValueObjects;

namespace Kmg.Lumini.Access.Domain.Applications;

/// <summary>
/// The kind of an <see cref="Application"/>. Application types are a fixed,
/// hardcoded catalog (not stored in a table): the set of products the platform
/// knows about. An application references one type; the type's stable
/// <see cref="Id"/> is what gets persisted.
/// </summary>
public sealed class ApplicationType : ValueObject
{
    /// <summary>The built-in Platform application type.</summary>
    public static readonly ApplicationType Platform =
        new(new Guid("a1000000-0000-0000-0000-000000000001"), "Platform", isSingleInstance: false);

    /// <summary>The built-in Quant application type. It is single-instance.</summary>
    public static readonly ApplicationType Quant =
        new(new Guid("a1000000-0000-0000-0000-000000000002"), "Quant", isSingleInstance: true);

    /// <summary>The built-in LeadGen application type. It is single-instance.</summary>
    public static readonly ApplicationType LeadGen =
        new(new Guid("a1000000-0000-0000-0000-000000000003"), "LeadGen", isSingleInstance: true);

    /// <summary>Every known application type. Extend this catalog to add a new type.</summary>
    public static readonly IReadOnlyCollection<ApplicationType> All = [Platform, Quant, LeadGen];

    public Guid Id { get; }

    public string Name { get; }

    /// <summary>
    /// True when the type has exactly its seeded application and no other application
    /// of this type is created.
    /// </summary>
    public bool IsSingleInstance { get; }

    private ApplicationType(Guid id, string name, bool isSingleInstance)
    {
        Id = id;
        Name = name;
        IsSingleInstance = isSingleInstance;
    }

    /// <summary>Resolves a type by its id, or null when the id is not a known type.</summary>
    public static ApplicationType? FromId(Guid id) => All.FirstOrDefault(type => type.Id == id);

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Id;
    }

    public override string ToString() => Name;
}
