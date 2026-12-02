using Microsoft.Extensions.Configuration;

namespace Kmg.Lumini.Access.Application.PasswordResets;

/// <summary>
/// How long a password-reset link works, from the <c>PasswordReset</c> configuration section.
/// </summary>
internal sealed class PasswordResetOptions
{
    public const string Section = "PasswordReset";

    /// <summary>
    /// An hour: the person asking is waiting for the email, and the link opens an account that
    /// already exists, so it should not lie usable in an inbox for days.
    /// </summary>
    public static readonly TimeSpan DefaultLifetime = TimeSpan.FromHours(1);

    public TimeSpan Lifetime { get; init; } = DefaultLifetime;

    /// <summary>Reads the section, keeping the default for anything it does not say.</summary>
    /// <exception cref="InvalidOperationException">
    /// The lifetime is not positive: every link would be expired the moment it is sent.
    /// </exception>
    public static PasswordResetOptions Read(IConfiguration configuration)
    {
        var options = configuration.GetSection(Section).Get<PasswordResetOptions>() ?? new PasswordResetOptions();

        if (options.Lifetime <= TimeSpan.Zero)
        {
            throw new InvalidOperationException(
                $"{Section}:Lifetime is {options.Lifetime}; a password reset's lifetime must be positive.");
        }

        return options;
    }
}
