using Kmg.Lumini.BuildingBlocks.Sdk.Messaging;

namespace Kmg.Lumini.Access.Sdk.Messages;

/// <summary>
/// Access issued a password-reset link, first or again, to a verified address. Published once
/// the reset commits, so a consumer can email the link.
/// </summary>
/// <remarks>
/// Carries the raw token: Access stores only its hash, so this message and the email made from
/// it are the only places a working link exists. A consumer must not log or store it beyond
/// what sending the email takes.
/// </remarks>
/// <param name="UserId">The user whose password the link resets.</param>
/// <param name="Email">The normalized, verified address the link goes to.</param>
/// <param name="FirstName">What the email greets the person with.</param>
/// <param name="Token">The raw token the link carries.</param>
/// <param name="ExpiresAt">The first instant at which the link no longer works.</param>
/// <param name="OrganizationAncestry">
/// The organization of the recipient's first membership, then each organization above it, ending
/// at the root (spec 027): whose email template the email is sent with, the nearest override
/// winning. <c>null</c> or empty means the root - also what a message published before this field
/// existed deserializes to.
/// </param>
public sealed record PasswordResetRequestedMessage(
    Guid UserId,
    string Email,
    string FirstName,
    string Token,
    DateTimeOffset ExpiresAt,
    IReadOnlyList<Guid>? OrganizationAncestry = null) : IIntegrationMessage;
