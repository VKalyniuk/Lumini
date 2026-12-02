using Microsoft.Extensions.Configuration;

namespace Kmg.Lumini.Notifications.Infrastructure.Emails;

/// <summary>How the connection to the SMTP server is made.</summary>
public enum SmtpSecurity
{
    /// <summary>Plain text - only for a catcher such as Mailpit.</summary>
    None = 0,

    /// <summary>Connect in plain text, then upgrade with STARTTLS before anything is sent.</summary>
    StartTls = 1,

    /// <summary>TLS from the first byte (SMTPS).</summary>
    SslOnConnect = 2,
}

/// <summary>
/// The SMTP server the service sends through, from the <c>Smtp</c> section. Each value has a default
/// that applies when it is absent; a deployed environment overrides any of them in its values file.
/// </summary>
public sealed class SmtpOptions
{
    public const string Section = "Smtp";

    public string Host { get; set; } = string.Empty;

    public int Port { get; set; } = 25;

    public SmtpSecurity Security { get; set; } = SmtpSecurity.StartTls;

    /// <summary>The account to authenticate as; no authentication when absent.</summary>
    public string? Username { get; set; }

    public string? Password { get; set; }

    /// <summary>How long one SMTP operation may take before the server counts as unreachable.</summary>
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>Reads the <c>Smtp</c> section, keeping the default of anything it leaves out.</summary>
    public static SmtpOptions Read(IConfiguration configuration)
    {
        var options = new SmtpOptions();
        configuration.GetSection(Section).Bind(options);

        return options;
    }
}
