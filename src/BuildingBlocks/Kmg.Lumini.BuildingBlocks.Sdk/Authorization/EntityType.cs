namespace Kmg.Lumini.BuildingBlocks.Sdk.Authorization;

/// <summary>
/// The kinds of entity access can be granted over, mirroring the domain's hardcoded
/// catalog so a contract can name one without reaching into the domain.
/// </summary>
/// <remarks>
/// The values are the catalog's stable ids and must stay equal to it. A unit test pins the
/// two together: a mirror free to drift from what it mirrors is worse than no mirror,
/// because the drift decides who gets in.
/// </remarks>
public enum EntityType
{
    Organization = 1,

    User = 2,

    Application = 3,

    Role = 4,

    Subscription = 5,

    EmailTemplate = 6,

    Search = 7,

    Lead = 8,
}
