namespace Kmg.Lumini.BuildingBlocks.Sdk.Authorization;

/// <summary>
/// Admits the named service to a request, calling on its own behalf. Once per service admitted.
/// </summary>
/// <remarks>
/// <para>
/// A service is admitted by name, never through grants: it holds no roles, belongs to no
/// application and stands in no organization, so the permission tuple that decides for people
/// has nothing to work on. Naming the service in the contract is what says, where anybody can
/// read it, exactly what that service may do.
/// </para>
/// <para>
/// Silence is refusal, for services as for people: a request that does not name a service
/// refuses it, <see cref="NoPermissionRequiredAttribute"/> included - that one is open to any
/// person, and a service is not one. And it changes nothing for people: their
/// <see cref="RequiresPermissionAttribute"/> or <see cref="NoPermissionRequiredAttribute"/> still
/// governs them, and a request declaring neither refuses every person.
/// </para>
/// </remarks>
/// <param name="service">The service's name, as its token's <c>svc</c> claim carries it.</param>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = true, Inherited = true)]
public sealed class AllowsServiceAttribute(string service) : Attribute
{
    public string Service { get; } = service;
}
