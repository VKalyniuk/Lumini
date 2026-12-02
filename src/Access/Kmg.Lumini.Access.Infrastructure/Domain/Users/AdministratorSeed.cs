namespace Kmg.Lumini.Access.Infrastructure.Domain.Users;

/// <summary>What the startup seeder should do about the administrator's password.</summary>
internal enum AdministratorSeedAction
{
    /// <summary>Nothing: the administrator already has a password somebody chose.</summary>
    None = 0,

    /// <summary>Set the configured password, and force a change.</summary>
    Apply = 1,

    /// <summary>
    /// Nothing, and say so loudly: there is no password configured and nobody can sign in.
    /// </summary>
    MissingConfiguration = 2
}

/// <summary>
/// The decision behind seeding the administrator's first password, separated from the
/// database work so it can be tested without one.
/// </summary>
internal static class AdministratorSeed
{
    /// <summary>
    /// Whether to apply the configured password.
    /// </summary>
    /// <remarks>
    /// Applied only when no usable hash exists, which is what makes it idempotent. Applying
    /// it on every start would make the configured value a permanent back door and would
    /// quietly undo the outcome it exists to serve: the administrator changes the password,
    /// the pod restarts, and the old one works again.
    ///
    /// An absent value is not a failure to start. Local runs and CI configure no secret, and
    /// there is nothing dangerous about a platform whose administrator has no password yet -
    /// only something worth a warning, since nobody can sign in.
    /// </remarks>
    public static AdministratorSeedAction Decide(bool hasUsablePassword, string? configuredPassword) =>
        hasUsablePassword
            ? AdministratorSeedAction.None
            : string.IsNullOrWhiteSpace(configuredPassword)
                ? AdministratorSeedAction.MissingConfiguration
                : AdministratorSeedAction.Apply;
}
