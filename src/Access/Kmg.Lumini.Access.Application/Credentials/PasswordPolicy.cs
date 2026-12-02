namespace Kmg.Lumini.Access.Application.Credentials;

/// <summary>
/// What a password has to look like to be accepted. Enforced here rather than in the domain,
/// which never sees a password at all - only the hash of one.
/// </summary>
/// <remarks>
/// Length and nothing else. Composition rules - a digit, a symbol, mixed case - push people
/// towards <c>Password1!</c> and towards writing it down, and buy less than the minimum
/// length already does.
/// <para>
/// The minimum is the environment's decision, read from the <c>PasswordPolicy</c>
/// configuration section and defaulting to <see cref="DefaultMinimumLength"/> when nothing
/// says otherwise - so a deployment that configures nothing is a strict one, and a lost
/// Secret or a misspelled key can only leave the rule where it is. Dev sets it to 1: the
/// passwords there guard seeded data on one box, and the floor mostly produced a password
/// nobody bothered to remember.
/// </para>
/// <para>
/// <see cref="MaximumLength"/> is deliberately not configurable. It is a cost rule rather
/// than a security one - hashing is slow on purpose, so an unbounded input is a way to make
/// the server do arbitrary work per request - and relaxing it anywhere would remove a
/// denial-of-service guard rather than a password restriction.
/// </para>
/// Not checked here: whether the password appears in a breach list. That is a real
/// improvement and a real dependency, and it is absent rather than approximated.
/// </remarks>
internal sealed class PasswordPolicy
{
    public const string Section = "PasswordPolicy";

    public const int DefaultMinimumLength = 12;

    public const int MaximumLength = 256;

    public int MinimumLength { get; set; } = DefaultMinimumLength;

    /// <summary>
    /// Checks a password somebody is choosing. Bad requests, not business-rule conflicts:
    /// the caller sent something the contract does not accept.
    /// </summary>
    /// <exception cref="ArgumentException">The password is missing, too short or too long.</exception>
    public void EnsureAcceptable(string password, string parameterName)
    {
        // Refused however low the minimum goes: an empty password is not a weak password,
        // it is no authentication - and a required field a broken client left out would
        // otherwise arrive looking like somebody's deliberate choice.
        if (string.IsNullOrWhiteSpace(password))
        {
            throw new ArgumentException("A password must not be empty.", parameterName);
        }

        if (password.Length < MinimumLength)
        {
            // Names the minimum actually in force rather than a hardcoded one: a refusal
            // quoting a number the caller was not judged against cannot be acted on.
            throw new ArgumentException(
                $"A password must be at least {MinimumLength} characters.",
                parameterName);
        }

        if (password.Length > MaximumLength)
        {
            throw new ArgumentException(
                $"A password must be at most {MaximumLength} characters.",
                parameterName);
        }
    }
}
