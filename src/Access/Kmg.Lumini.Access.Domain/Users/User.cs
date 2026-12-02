using Kmg.Lumini.BuildingBlocks.Domain.Entities;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Domain.Applications;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Domain.Roles;
using Kmg.Lumini.Access.Domain.Users.Events;

namespace Kmg.Lumini.Access.Domain.Users;

/// <summary>
/// A user of the Access service: the aggregate root and consistency boundary for
/// everything owned by a single user. A user belongs to no organization directly: they are
/// placed in the tree only by their <see cref="Memberships"/>, at most one per application
/// and always at least one, and hold a set of <see cref="UserIdentity"/> - the ways they can
/// prove who they are. Created through <see cref="Register"/>, which requires the first
/// membership and the first identity.
/// </summary>
public sealed class User : AggregateRoot<UserId>
{
    /// <summary>Maximum length of a user's first name, and of their last name.</summary>
    public const int NameMaxLength = 200;

    /// <summary>
    /// Maximum length of a user's email address: 64 characters of local part, an
    /// <c>@</c>, and 255 of domain, which is as long as an address can be.
    /// </summary>
    public const int EmailMaxLength = 320;

    /// <summary>First name of the seeded administrator in the Platform (root) organization.</summary>
    public const string PlatformAdministratorFirstName = "Platform";

    /// <summary>Last name of the seeded administrator.</summary>
    public const string PlatformAdministratorLastName = "Administrator";

    /// <summary>
    /// Address the seeded administrator signs in with until somebody changes it. A literal
    /// rather than a configured value, because the column is required and the row predates
    /// it: the migration has to fill it without asking anything.
    /// </summary>
    public const string PlatformAdministratorEmail = "admin@lumini.local";

    /// <summary>Identity of the seeded administrator.</summary>
    public static readonly UserId PlatformAdministratorId = new(new Guid("c1000000-0000-0000-0000-000000000001"));

    /// <summary>
    /// The seeded administrator's local subject. Its own id, because a subject must be
    /// opaque and stable: the sign-in handle belongs with the credential, where it can be
    /// changed without detaching the person from their account.
    /// </summary>
    public static readonly string PlatformAdministratorSubject = PlatformAdministratorId.Value.ToString();

    private readonly List<UserIdentity> _identities = [];
    private readonly List<UserRole> _roles = [];
    private readonly List<UserMembership> _memberships = [];
    private readonly List<UserActiveOrganization> _lastActiveOrganizations = [];

    /// <summary>The user's first name: always there, trimmed.</summary>
    public string FirstName { get; private set; }

    /// <summary>
    /// The user's last name, or <c>null</c> when they have none - some people have one name.
    /// Empty and whitespace are stored as <c>null</c>, so there is one way to have no last name.
    /// </summary>
    public string? LastName { get; private set; }

    /// <summary>
    /// The address this user signs in with: unique across the platform, normalized to lower
    /// case. It proves nothing until <see cref="EmailVerifiedAt"/> says otherwise, so no
    /// recovery flow may treat an unverified one as a way to reach the person.
    /// </summary>
    /// <remarks>
    /// Deliberately not the same value as <see cref="UserIdentity.Subject"/>: the subject is
    /// opaque and stays put, and this changes whenever somebody wants a different handle.
    /// </remarks>
    public string Email { get; private set; }

    /// <summary>
    /// When the person proved <see cref="Email"/> reaches them, by following an invitation
    /// sent to it; <c>null</c> while it has proven nothing. Cleared whenever the address changes.
    /// </summary>
    public DateTimeOffset? EmailVerifiedAt { get; private set; }

    /// <summary>Whether this user can be reached through the local issuer at all.</summary>
    public bool HasLocalIdentity =>
        _identities.Any(identity => string.Equals(identity.Issuer, UserIdentity.LocalIssuer, StringComparison.Ordinal));

    /// <summary>
    /// The ways this user can prove who they are. Never empty: a user with no identity is
    /// an account nobody can sign in to.
    /// </summary>
    public IReadOnlyCollection<UserIdentity> Identities => _identities.AsReadOnly();

    /// <summary>The roles assigned on this user's memberships, each on one application's.
    /// What each one permits is read from the role itself, never copied here.</summary>
    public IReadOnlyCollection<UserRole> Roles => _roles.AsReadOnly();

    /// <summary>
    /// The organizations this user is a member of: at most one per application, which is
    /// where the user stands in that application and what they reach there.
    /// </summary>
    public IReadOnlyCollection<UserMembership> Memberships => _memberships.AsReadOnly();

    /// <summary>
    /// The membership the user joined first, wherever it stands now: the one an invitation was
    /// issued in, and the one whose organization picks an email's template (spec 027). The
    /// earliest <see cref="UserMembership.JoinedAt"/> decides, and the application id breaks a
    /// tie - memberships backfilled together share one instant.
    /// </summary>
    /// <remarks>A user always has a membership: the last one cannot be removed.</remarks>
    public UserMembership FirstMembership => _memberships
        .OrderBy(membership => membership.JoinedAt)
        .ThenBy(membership => membership.ApplicationId.Value)
        .First();

    /// <summary>
    /// The organization this user last switched to, per application: where the next sign-in
    /// starts. At most one per application.
    /// </summary>
    public IReadOnlyCollection<UserActiveOrganization> LastActiveOrganizations =>
        _lastActiveOrganizations.AsReadOnly();

    /// <summary>
    /// Moves on every change to what this user is a member of, which roles they hold there,
    /// or where they last switched to, so that two changes made from the same read cannot both
    /// commit. Without it, two memberships added at once could both land in one application,
    /// and a role assigned while its membership moved could stay off the new line.
    /// </summary>
    public int Version { get; private set; }

    private User(UserId id, string firstName, string? lastName, string email)
        : base(id)
    {
        FirstName = firstName;
        LastName = lastName;
        Email = email;
    }

    // Required by EF Core to materialize the aggregate before setting its state.
    private User()
    {
        FirstName = null!;
        Email = null!;
    }

    /// <summary>
    /// Registers a new user as a member of an organization in an application, with their
    /// first identity. Both are required at registration: a user with no membership is one
    /// nobody can see or administer, and a user with no identity is an account that exists
    /// and cannot be reached.
    /// </summary>
    /// <param name="organizationAncestry">
    /// The organization's path to the root, itself included - what the closure table stores.
    /// </param>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    /// <exception cref="ArgumentException">
    /// The first name, email, issuer or subject is empty, or any of them or the last name
    /// exceeds its maximum length.
    /// </exception>
    /// <exception cref="BusinessRuleException">
    /// The organization is not at or below the application's own organization.
    /// </exception>
    public static User Register(
        Application application,
        OrganizationId organizationId,
        IReadOnlyCollection<OrganizationId> organizationAncestry,
        string firstName,
        string? lastName,
        string email,
        string issuer,
        string subject,
        DateTimeOffset joinedAt) =>
        Register(
            application, organizationId, organizationAncestry, firstName, lastName, email,
            _ => (issuer, subject), joinedAt);

    /// <summary>
    /// Registers a new user who signs in with a local password, as a member of an
    /// organization in an application. Their only identity is
    /// (<see cref="UserIdentity.LocalIssuer"/>, own id) - what <see cref="EnsureLocalIdentity"/>
    /// would have given them - so the caller has no subject to make up, and cannot supply one
    /// that is a handle somebody types.
    /// </summary>
    /// <remarks>
    /// The password itself is not here: it is a <see cref="LocalCredential"/> of its own, which
    /// the application layer issues beside this user.
    /// </remarks>
    /// <param name="organizationAncestry">
    /// The organization's path to the root, itself included - what the closure table stores.
    /// </param>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    /// <exception cref="ArgumentException">
    /// The first name or email is empty, or either of them or the last name exceeds its
    /// maximum length.
    /// </exception>
    /// <exception cref="BusinessRuleException">
    /// The organization is not at or below the application's own organization.
    /// </exception>
    public static User RegisterLocal(
        Application application,
        OrganizationId organizationId,
        IReadOnlyCollection<OrganizationId> organizationAncestry,
        string firstName,
        string? lastName,
        string email,
        DateTimeOffset joinedAt) =>
        Register(
            application, organizationId, organizationAncestry, firstName, lastName, email,
            id => (UserIdentity.LocalIssuer, id.Value.ToString()), joinedAt);

    private static User Register(
        Application application,
        OrganizationId organizationId,
        IReadOnlyCollection<OrganizationId> organizationAncestry,
        string firstName,
        string? lastName,
        string email,
        Func<UserId, (string Issuer, string Subject)> firstIdentity,
        DateTimeOffset joinedAt)
    {
        var first = NormalizeFirstName(firstName);
        var last = NormalizeLastName(lastName);

        var user = new User(UserId.New(), first, last, NormalizeEmail(email));
        var (issuer, subject) = firstIdentity(user.Id);
        var identity = UserIdentity.Create(user.Id, issuer, subject);
        user._identities.Add(identity);

        user.RaiseDomainEvent(new UserRegisteredDomainEvent(user.Id, first, last));
        user.RaiseDomainEvent(new UserIdentityAddedDomainEvent(user.Id, identity.Issuer, identity.Subject));

        user.AddMembership(application, organizationId, organizationAncestry, joinedAt);

        return user;
    }

    /// <summary>
    /// Changes this user's first and last name. A no-op when neither changes once normalized;
    /// otherwise raises <see cref="UserRenamedDomainEvent"/>. Their address, identities,
    /// memberships and roles are untouched.
    /// </summary>
    /// <exception cref="ArgumentException">
    /// The first name is empty, or either name exceeds <see cref="NameMaxLength"/>. The old
    /// names are kept.
    /// </exception>
    public void Rename(string firstName, string? lastName)
    {
        // Both validated before either is assigned, so a refusal leaves the old names whole.
        var first = NormalizeFirstName(firstName);
        var last = NormalizeLastName(lastName);

        if (first == FirstName && last == LastName)
        {
            return;
        }

        FirstName = first;
        LastName = last;
        RaiseDomainEvent(new UserRenamedDomainEvent(Id, first, last));
    }

    /// <summary>
    /// Replaces the address this user signs in with. Their identities, roles and grants are
    /// untouched: the handle is not what anything is keyed by.
    /// </summary>
    /// <remarks>
    /// This aggregate cannot tell whether the address already belongs to somebody else. That
    /// check is the application layer's, backed by the unique index.
    /// </remarks>
    /// <exception cref="ArgumentException">
    /// The email is empty or exceeds <see cref="EmailMaxLength"/>.
    /// </exception>
    public void ChangeEmail(string email)
    {
        var normalized = NormalizeEmail(email);
        if (normalized == Email)
        {
            return;
        }

        // The new address has proven nothing, whatever the old one had.
        Email = normalized;
        EmailVerifiedAt = null;
    }

    /// <summary>
    /// Records that the person proved <see cref="Email"/> reaches them. A no-op when it is
    /// already verified, so the first proof's time is the one kept.
    /// </summary>
    public void VerifyEmail(DateTimeOffset now) => EmailVerifiedAt ??= now;

    /// <summary>
    /// Attaches another way for this user to sign in — a second identity provider, say.
    /// A no-op when the user already holds this exact pair.
    /// </summary>
    /// <remarks>
    /// This aggregate can only see its own identities, so it cannot tell whether the pair
    /// already belongs to somebody else. That check is the application layer's, backed by a
    /// unique index.
    /// </remarks>
    /// <exception cref="ArgumentException">The issuer or subject is empty or too long.</exception>
    public void AddIdentity(string issuer, string subject)
    {
        var identity = UserIdentity.Create(Id, issuer, subject);

        if (_identities.Any(held => held.Matches(identity.Issuer, identity.Subject)))
        {
            return;
        }

        _identities.Add(identity);
        RaiseDomainEvent(new UserIdentityAddedDomainEvent(Id, identity.Issuer, identity.Subject));
    }

    /// <summary>
    /// Makes sure this user can be reached through the local issuer, adding
    /// (<see cref="UserIdentity.LocalIssuer"/>, own id) when they hold no local identity.
    /// A no-op when they already hold one, whatever its subject.
    /// </summary>
    /// <remarks>
    /// Called whenever a password is set, because a local credential without a local
    /// identity is a credential that verifies and produces no (issuer, subject) for the
    /// service seam to resolve: a password that works and an account nothing can reach.
    /// The subject is the user's own id, which is what the seeded administrator already
    /// uses — opaque, stable, and never the handle somebody types.
    /// </remarks>
    public void EnsureLocalIdentity()
    {
        if (HasLocalIdentity)
        {
            return;
        }

        AddIdentity(UserIdentity.LocalIssuer, Id.Value.ToString());
    }

    /// <summary>
    /// Detaches one of the user's identities. A no-op when the user does not hold it.
    /// </summary>
    /// <exception cref="ArgumentException">The issuer or subject is empty or too long.</exception>
    /// <exception cref="InvalidOperationException">
    /// It is the user's only identity. Removing it would leave an account nobody can sign
    /// in to, which is not a state worth being able to reach.
    /// </exception>
    public void RemoveIdentity(string issuer, string subject)
    {
        var candidate = UserIdentity.Create(Id, issuer, subject);

        var held = _identities.FirstOrDefault(identity => identity.Matches(candidate.Issuer, candidate.Subject));
        if (held is null)
        {
            return;
        }

        if (_identities.Count == 1)
        {
            throw new InvalidOperationException(
                "A user must keep at least one identity; removing the last one would leave the account unreachable.");
        }

        _identities.Remove(held);
        RaiseDomainEvent(new UserIdentityRemovedDomainEvent(Id, held.Issuer, held.Subject));
    }

    /// <summary>
    /// Assigns a role on this user's membership in an application. A no-op when that
    /// membership already holds it.
    /// </summary>
    /// <remarks>
    /// The role must lie on the membership's line of the tree: its organization is the
    /// membership's, one of its ancestors, or one of its descendants. Wherever it was
    /// defined, it applies at the membership's organization. Which ancestors the assigner may
    /// choose from is the gate's business, not this aggregate's. Takes the role rather than
    /// its id so the rule cannot be bypassed with a mismatched pair.
    /// </remarks>
    /// <param name="roleAncestry">The role's organization and everything above it.</param>
    /// <param name="membershipAncestry">
    /// The membership's organization and everything above it.
    /// </param>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    /// <exception cref="BusinessRuleException">
    /// The user has no membership in the application, or the role's organization is not on
    /// the membership's line.
    /// </exception>
    public void AssignRole(
        ApplicationId applicationId,
        Role role,
        IReadOnlyCollection<OrganizationId> roleAncestry,
        IReadOnlyCollection<OrganizationId> membershipAncestry)
    {
        ArgumentNullException.ThrowIfNull(role);
        ArgumentNullException.ThrowIfNull(roleAncestry);
        ArgumentNullException.ThrowIfNull(membershipAncestry);

        var membership = MembershipIn(applicationId);

        if (!IsOnTheLineOf(membership.OrganizationId, membershipAncestry, role.OrganizationId, roleAncestry))
        {
            throw new BusinessRuleException(
                "A role must come from the membership's organization, one above it, or one below it.");
        }

        if (_roles.Any(assignment => assignment.ApplicationId == applicationId && assignment.RoleId == role.Id))
        {
            return;
        }

        _roles.Add(UserRole.Assign(Id, applicationId, role.Id));
        Version++;

        RaiseDomainEvent(new RoleAssignedToUserDomainEvent(Id, applicationId, role.Id));
    }

    /// <summary>
    /// Takes a role off this user's membership in an application. A no-op when that
    /// membership does not hold it; the same role on another membership is untouched.
    /// </summary>
    /// <remarks>
    /// Takes an id rather than the role: removing needs no organization check, so requiring
    /// the whole aggregate would be loading it for nothing.
    /// </remarks>
    public void RemoveRole(ApplicationId applicationId, RoleId roleId)
    {
        var held = _roles.FirstOrDefault(assignment =>
            assignment.ApplicationId == applicationId && assignment.RoleId == roleId);
        if (held is null)
        {
            return;
        }

        _roles.Remove(held);
        Version++;

        RaiseDomainEvent(new RoleRemovedFromUserDomainEvent(Id, applicationId, roleId));
    }

    /// <summary>
    /// Whether a role's organization lies on the line through a membership's organization:
    /// the organization itself, one above it, or one below it.
    /// </summary>
    /// <param name="membershipAncestry">The membership's organization and everything above it.</param>
    /// <param name="roleAncestry">The role's organization and everything above it.</param>
    public static bool IsOnTheLineOf(
        OrganizationId membership,
        IReadOnlyCollection<OrganizationId> membershipAncestry,
        OrganizationId roleOrganization,
        IReadOnlyCollection<OrganizationId> roleAncestry)
    {
        ArgumentNullException.ThrowIfNull(membershipAncestry);
        ArgumentNullException.ThrowIfNull(roleAncestry);

        return membershipAncestry.Contains(roleOrganization) || roleAncestry.Contains(membership);
    }

    /// <summary>
    /// Which of the roles held on a membership stay when it moves to a target: those whose
    /// organization lies on the target's line - the target itself, one above it, or one below
    /// it. The one rule for it, asked by whoever must decide before the move as well as by the
    /// move itself.
    /// </summary>
    /// <remarks>
    /// Decided from ancestries alone. A role is above the target, or is the target, exactly
    /// when its ancestry lies within the target's; it is below, or is the target, exactly when
    /// the target's ancestry lies within its own.
    /// </remarks>
    /// <param name="targetAncestry">The target organization and everything above it.</param>
    /// <param name="heldRoleAncestries">
    /// Each held role's organization and everything above it, by role.
    /// </param>
    public static IReadOnlyCollection<RoleId> RolesKeptOnMove(
        IReadOnlyCollection<OrganizationId> targetAncestry,
        IReadOnlyDictionary<RoleId, IReadOnlyCollection<OrganizationId>> heldRoleAncestries)
    {
        ArgumentNullException.ThrowIfNull(targetAncestry);
        ArgumentNullException.ThrowIfNull(heldRoleAncestries);

        return heldRoleAncestries
            .Where(held => held.Value.All(targetAncestry.Contains) || targetAncestry.All(held.Value.Contains))
            .Select(held => held.Key)
            .ToList();
    }

    /// <summary>
    /// Moves this user's membership in an application to another organization. A no-op when
    /// it is already there. The roles on the membership whose organization is off the
    /// target's line are removed; the rest come along and apply at the new organization.
    /// </summary>
    /// <remarks>
    /// Takes the application rather than its id, the way <see cref="AddMembership"/> does, so
    /// the organization rule cannot be bypassed with a mismatched pair. Who may move a
    /// membership, and when a move that keeps roles is allowed, is the caller's business.
    /// </remarks>
    /// <param name="targetAncestry">The target organization and everything above it.</param>
    /// <param name="heldRoleAncestries">
    /// The organization ancestry of every role held on the membership. The aggregate records
    /// only role ids, so it is told where each one lies.
    /// </param>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    /// <exception cref="ArgumentException">
    /// A role held on the membership is missing from <paramref name="heldRoleAncestries"/>.
    /// Nothing changes.
    /// </exception>
    /// <exception cref="BusinessRuleException">
    /// The user has no membership in the application, or the target is not at or below the
    /// application's own organization.
    /// </exception>
    public void MoveMembership(
        Application application,
        OrganizationId target,
        IReadOnlyCollection<OrganizationId> targetAncestry,
        IReadOnlyDictionary<RoleId, IReadOnlyCollection<OrganizationId>> heldRoleAncestries)
    {
        ArgumentNullException.ThrowIfNull(application);
        ArgumentNullException.ThrowIfNull(targetAncestry);
        ArgumentNullException.ThrowIfNull(heldRoleAncestries);

        var membership = MembershipIn(application.Id);

        if (membership.OrganizationId == target)
        {
            return;
        }

        if (!targetAncestry.Contains(target) || !targetAncestry.Contains(application.OrganizationId))
        {
            throw new BusinessRuleException(
                "A membership must be in an organization at or below the application's own organization.");
        }

        var held = _roles.Where(assignment => assignment.ApplicationId == application.Id).ToList();
        if (held.FirstOrDefault(assignment => !heldRoleAncestries.ContainsKey(assignment.RoleId)) is { } unknown)
        {
            throw new ArgumentException(
                $"Role '{unknown.RoleId.Value}' is held on the membership but its organization was not given.",
                nameof(heldRoleAncestries));
        }

        var kept = RolesKeptOnMove(
            targetAncestry,
            held.ToDictionary(assignment => assignment.RoleId, assignment => heldRoleAncestries[assignment.RoleId]));

        var from = membership.OrganizationId;
        membership.MoveTo(target);
        Version++;

        RaiseDomainEvent(new UserMembershipMovedDomainEvent(Id, application.Id, from, target));

        foreach (var assignment in held.Where(assignment => !kept.Contains(assignment.RoleId)))
        {
            _roles.Remove(assignment);
            RaiseDomainEvent(new RoleRemovedFromUserDomainEvent(Id, application.Id, assignment.RoleId));
        }
    }

    private UserMembership MembershipIn(ApplicationId applicationId) =>
        _memberships.FirstOrDefault(membership => membership.ApplicationId == applicationId)
        ?? throw new BusinessRuleException("The user has no membership in this application.");

    /// <summary>
    /// Makes this user a member of an organization in an application. A user is a member of
    /// at most one organization per application, so an application they already belong to is
    /// refused, wherever that membership is - changing where they are is a move, not an add.
    /// </summary>
    /// <remarks>
    /// Takes the application rather than its id, the way <see cref="AssignRole"/> takes the
    /// role, so the organization rule cannot be bypassed with a mismatched pair. The
    /// duplicate is checked first: whatever else is wrong with the request, "already a
    /// member" is the answer that holds.
    /// </remarks>
    /// <param name="organizationAncestry">
    /// The organization's path to the root, itself included - what the closure table stores.
    /// </param>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    /// <exception cref="BusinessRuleException">
    /// The user is already a member of the application, or the organization is not at or
    /// below the application's own organization.
    /// </exception>
    public void AddMembership(
        Application application,
        OrganizationId organizationId,
        IReadOnlyCollection<OrganizationId> organizationAncestry,
        DateTimeOffset joinedAt)
    {
        ArgumentNullException.ThrowIfNull(application);
        ArgumentNullException.ThrowIfNull(organizationAncestry);

        // Names no organization: the membership held may be one the caller cannot see.
        if (_memberships.Any(membership => membership.ApplicationId == application.Id))
        {
            throw new BusinessRuleException("The user is already a member of this application.");
        }

        if (!organizationAncestry.Contains(organizationId) || !organizationAncestry.Contains(application.OrganizationId))
        {
            throw new BusinessRuleException(
                "A membership must be in an organization at or below the application's own organization.");
        }

        _memberships.Add(UserMembership.Join(Id, application.Id, organizationId, joinedAt));
        Version++;

        RaiseDomainEvent(new UserJoinedOrganizationDomainEvent(Id, application.Id, organizationId));
    }

    /// <summary>
    /// Ends this user's membership in an application, with the roles assigned on it. A no-op
    /// when they hold none there; the user can then no longer enter that application.
    /// </summary>
    /// <exception cref="BusinessRuleException">
    /// It is the user's last membership in any application: a user with none would be one
    /// nobody can see or administer.
    /// </exception>
    public void RemoveMembership(ApplicationId applicationId)
    {
        var held = _memberships.FirstOrDefault(membership => membership.ApplicationId == applicationId);
        if (held is null)
        {
            return;
        }

        if (_memberships.Count == 1)
        {
            throw new BusinessRuleException("A user must keep at least one membership.");
        }

        _memberships.Remove(held);
        Version++;

        RaiseDomainEvent(new UserLeftOrganizationDomainEvent(Id, applicationId, held.OrganizationId));

        // A role lives on its membership, so it goes with it.
        foreach (var assignment in _roles.Where(assignment => assignment.ApplicationId == applicationId).ToList())
        {
            _roles.Remove(assignment);
            RaiseDomainEvent(new RoleRemovedFromUserDomainEvent(Id, applicationId, assignment.RoleId));
        }
    }

    /// <summary>
    /// Whether an organization is within this user's reach in an application: some
    /// membership of theirs there lies on the organization's path to the root.
    /// </summary>
    /// <param name="targetAncestry">The target's path to the root, itself included.</param>
    public bool Reaches(ApplicationId applicationId, IReadOnlyCollection<OrganizationId> targetAncestry) =>
        Reaches(
            _memberships
                .Where(membership => membership.ApplicationId == applicationId)
                .Select(membership => membership.OrganizationId),
            targetAncestry);

    /// <summary>
    /// Remembers the organization this user switched to in an application, so the next
    /// sign-in starts there. Any organization within reach is accepted, not only one the user
    /// is a direct member of. A no-op when it is already the one remembered.
    /// </summary>
    /// <param name="targetAncestry">The organization's path to the root, itself included.</param>
    /// <exception cref="BusinessRuleException">The organization is not within reach.</exception>
    public void ActivateOrganization(
        ApplicationId applicationId,
        OrganizationId organizationId,
        IReadOnlyCollection<OrganizationId> targetAncestry)
    {
        ArgumentNullException.ThrowIfNull(targetAncestry);

        if (!targetAncestry.Contains(organizationId) || !Reaches(applicationId, targetAncestry))
        {
            throw new BusinessRuleException("Only an organization within the user's reach can be made active.");
        }

        var remembered = _lastActiveOrganizations.FirstOrDefault(active => active.ApplicationId == applicationId);
        if (remembered?.OrganizationId == organizationId)
        {
            return;
        }

        if (remembered is null)
        {
            _lastActiveOrganizations.Add(UserActiveOrganization.Remember(Id, applicationId, organizationId));
        }
        else
        {
            remembered.MoveTo(organizationId);
        }

        Version++;
        RaiseDomainEvent(new ActiveOrganizationChangedDomainEvent(Id, applicationId, organizationId));
    }

    /// <summary>
    /// The same rule over raw membership organizations, for a read path that never loads the
    /// aggregate. One rule, so the two sides cannot disagree about who reaches what.
    /// </summary>
    /// <param name="memberOf">The user's membership organizations in one application.</param>
    /// <param name="targetAncestry">The target's path to the root, itself included.</param>
    public static bool Reaches(IEnumerable<OrganizationId> memberOf, IReadOnlyCollection<OrganizationId> targetAncestry)
    {
        ArgumentNullException.ThrowIfNull(memberOf);
        ArgumentNullException.ThrowIfNull(targetAncestry);

        return memberOf.Any(targetAncestry.Contains);
    }

    /// <summary>
    /// The stored form of an address: trimmed and lower-cased. Public because a lookup has
    /// to normalize the same way a write does - two implementations of this rule would
    /// eventually disagree, and the one that lost would be a sign-in that fails for a
    /// person whose row is right there.
    /// </summary>
    /// <exception cref="ArgumentException">The email is empty or too long.</exception>
    public static string NormalizeEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new ArgumentException("User email must not be empty.", nameof(email));
        }

        var normalized = email.Trim().ToLowerInvariant();
        if (normalized.Length > EmailMaxLength)
        {
            throw new ArgumentException($"User email must be at most {EmailMaxLength} characters.", nameof(email));
        }

        return normalized;
    }

    private static string NormalizeFirstName(string firstName)
    {
        if (string.IsNullOrWhiteSpace(firstName))
        {
            throw new ArgumentException("User first name must not be empty.", nameof(firstName));
        }

        var trimmed = firstName.Trim();
        if (trimmed.Length > NameMaxLength)
        {
            throw new ArgumentException(
                $"User first name must be at most {NameMaxLength} characters.",
                nameof(firstName));
        }

        return trimmed;
    }

    private static string? NormalizeLastName(string? lastName)
    {
        if (string.IsNullOrWhiteSpace(lastName))
        {
            return null;
        }

        var trimmed = lastName.Trim();
        if (trimmed.Length > NameMaxLength)
        {
            throw new ArgumentException(
                $"User last name must be at most {NameMaxLength} characters.",
                nameof(lastName));
        }

        return trimmed;
    }
}
