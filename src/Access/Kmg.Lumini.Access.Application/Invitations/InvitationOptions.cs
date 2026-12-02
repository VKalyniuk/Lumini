using Microsoft.Extensions.Configuration;

namespace Kmg.Lumini.Access.Application.Invitations;

/// <summary>
/// How long an invitation link works, from the <c>Invitation</c> configuration section.
/// </summary>
internal sealed class InvitationOptions
{
    public const string Section = "Invitation";

    /// <summary>A week: long enough to survive a weekend and a holiday-sized inbox.</summary>
    public static readonly TimeSpan DefaultLifetime = TimeSpan.FromDays(7);

    public TimeSpan Lifetime { get; init; } = DefaultLifetime;

    /// <summary>Reads the section, keeping the default for anything it does not say.</summary>
    /// <exception cref="InvalidOperationException">
    /// The lifetime is not positive: every invitation would be expired the moment it is sent.
    /// </exception>
    public static InvitationOptions Read(IConfiguration configuration)
    {
        var options = configuration.GetSection(Section).Get<InvitationOptions>() ?? new InvitationOptions();

        if (options.Lifetime <= TimeSpan.Zero)
        {
            throw new InvalidOperationException(
                $"{Section}:Lifetime is {options.Lifetime}; an invitation's lifetime must be positive.");
        }

        return options;
    }
}
