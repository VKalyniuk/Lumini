namespace Kmg.Lumini.Access.Sdk.Users;

/// <summary>
/// An application a membership can be added in: its id and name only. Narrow on purpose, since
/// it may name an application above the caller's reach, whose type and settings they are not
/// shown.
/// </summary>
public record MembershipApplicationDto(Guid Id, string Name);
