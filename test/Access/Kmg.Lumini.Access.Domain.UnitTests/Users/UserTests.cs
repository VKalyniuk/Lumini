using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Domain.Roles;
using Kmg.Lumini.Access.Domain.Users;
using Kmg.Lumini.Access.Domain.Users.Events;

namespace Kmg.Lumini.Access.Domain.UnitTests.Users;

public class UserTests
{
    private static readonly OrganizationId AnyOrganization =
        new(new Guid("00000000-0000-0000-0000-000000000001"));

    private const string LocalIssuer = "lumini:local";

    private static readonly Kmg.Lumini.Access.Domain.Applications.Application Platform =
        Kmg.Lumini.Access.Domain.Applications.Application.Create(
            AnyOrganization, Kmg.Lumini.Access.Domain.Applications.ApplicationType.Platform, "Platform", null);

    private static readonly DateTimeOffset Joined = new(2026, 9, 25, 10, 0, 0, TimeSpan.Zero);

    private static User Register(
        string firstName = "Alice",
        string? lastName = "Johnson",
        string email = "alice@example.com",
        string issuer = LocalIssuer,
        string subject = "alice") =>
        User.Register(Platform, AnyOrganization, [AnyOrganization], firstName, lastName, email, issuer, subject, Joined);

    [Fact]
    public void Register_WithFirstIdentity_SetsItAndRaisesEvent()
    {
        var user = Register();

        user.Id.Value.ShouldNotBe(Guid.Empty);

        var identity = user.Identities.ShouldHaveSingleItem();
        identity.UserId.ShouldBe(user.Id);
        identity.Issuer.ShouldBe(LocalIssuer);
        identity.Subject.ShouldBe("alice");

        var registered = user.DomainEvents.OfType<UserRegisteredDomainEvent>().ShouldHaveSingleItem();
        registered.UserId.ShouldBe(user.Id);

        // Registration attaches an identity, so it announces that too — anything listening
        // for identities must not have to special-case the first one.
        var added = user.DomainEvents.OfType<UserIdentityAddedDomainEvent>().ShouldHaveSingleItem();
        added.Issuer.ShouldBe(LocalIssuer);
        added.Subject.ShouldBe("alice");
    }

    private static User RegisterLocal() =>
        User.RegisterLocal(Platform, AnyOrganization, [AnyOrganization], "Alice", "Johnson", "alice@example.com", Joined);

    [Fact]
    public void RegisterLocal_Always_HoldsExactlyTheLocalIdentityWithItsOwnId()
    {
        // The subject is the user's own id - opaque, stable, and never a handle somebody types.
        var user = RegisterLocal();

        var identity = user.Identities.ShouldHaveSingleItem();
        identity.Issuer.ShouldBe(LocalIssuer);
        identity.Subject.ShouldBe(user.Id.Value.ToString());
        identity.UserId.ShouldBe(user.Id);
    }

    [Fact]
    public void RegisterLocal_Always_MakesTheUserAMemberOfTheOrganization()
    {
        var user = RegisterLocal();

        var membership = user.Memberships.ShouldHaveSingleItem();
        membership.ApplicationId.ShouldBe(Platform.Id);
        membership.OrganizationId.ShouldBe(AnyOrganization);
        membership.JoinedAt.ShouldBe(Joined);
    }

    [Fact]
    public void RegisterLocal_Always_RaisesTheSameEventsAsRegister()
    {
        var local = RegisterLocal();
        var registered = Register();

        local.DomainEvents.Select(domainEvent => domainEvent.GetType())
            .ShouldBe(registered.DomainEvents.Select(domainEvent => domainEvent.GetType()));
        local.DomainEvents.OfType<UserRegisteredDomainEvent>().ShouldHaveSingleItem().FirstName.ShouldBe("Alice");
        local.DomainEvents.OfType<UserIdentityAddedDomainEvent>().ShouldHaveSingleItem()
            .Subject.ShouldBe(local.Id.Value.ToString());
    }

    [Fact]
    public void Rename_WithNewNames_StoresThemAndRaisesUserRenamed()
    {
        var user = Register();
        user.ClearDomainEvents();

        user.Rename(" Alicia ", " Jones ");

        user.FirstName.ShouldBe("Alicia");
        user.LastName.ShouldBe("Jones");
        var renamed = user.DomainEvents.OfType<UserRenamedDomainEvent>().ShouldHaveSingleItem();
        renamed.UserId.ShouldBe(user.Id);
        renamed.FirstName.ShouldBe("Alicia");
        renamed.LastName.ShouldBe("Jones");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public void Rename_WithNoLastName_ClearsIt(string? lastName)
    {
        var user = Register();

        user.Rename("Alice", lastName);

        user.LastName.ShouldBeNull();
    }

    [Fact]
    public void Rename_WithTheSameNamesAfterTrimming_RaisesNothing()
    {
        var user = Register();
        user.ClearDomainEvents();

        user.Rename("  Alice ", " Johnson ");

        user.DomainEvents.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Rename_WithAnEmptyFirstName_ThrowsAndKeepsTheOldNames(string? firstName)
    {
        var user = Register();
        user.ClearDomainEvents();

        Should.Throw<ArgumentException>(() => user.Rename(firstName!, "Jones"));

        user.FirstName.ShouldBe("Alice");
        user.LastName.ShouldBe("Johnson");
        user.DomainEvents.ShouldBeEmpty();
    }

    [Fact]
    public void Rename_WithLastNameOverTheMaximum_ThrowsAndKeepsTheOldNames()
    {
        var user = Register();
        user.ClearDomainEvents();

        Should.Throw<ArgumentException>(() => user.Rename("Alicia", new string('a', User.NameMaxLength + 1)));

        user.FirstName.ShouldBe("Alice");
        user.LastName.ShouldBe("Johnson");
        user.DomainEvents.ShouldBeEmpty();
    }

    [Fact]
    public void Register_TrimsSurroundingWhitespace()
    {
        var user = User.Register(Platform, AnyOrganization, [AnyOrganization], "Bob", "Smith", "  bob@example.com  ", "  lumini:local  ", "  bob  ", Joined);

        var identity = user.Identities.ShouldHaveSingleItem();
        identity.Issuer.ShouldBe(LocalIssuer);
        identity.Subject.ShouldBe("bob");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Register_WithoutAnEmail_Throws(string? email)
    {
        // The address is the sign-in handle, so a user without one is an account nobody can
        // reach — the same reason registration demands an identity.
        Should.Throw<ArgumentException>(() => Register(email: email!));
    }

    [Fact]
    public void Register_NormalizesTheEmailToLowerCase()
    {
        // "Alice@..." and "alice@..." are one account. Left as typed they would be two rows
        // the unique index is perfectly happy to keep apart.
        var user = Register(email: "  Alice.Johnson@Example.COM  ");

        user.Email.ShouldBe("alice.johnson@example.com");
    }

    [Fact]
    public void EnsureLocalIdentity_WhenAbsent_AddsOneWithTheUsersOwnIdAsSubject()
    {
        // A user who arrived through an external provider can still be given a password.
        // Without a local identity that password would verify and produce no pair the
        // service seam can resolve.
        var user = Register(issuer: "google", subject: "108374");

        user.EnsureLocalIdentity();

        var local = user.Identities
            .Where(identity => identity.Issuer == LocalIssuer)
            .ShouldHaveSingleItem();
        local.Subject.ShouldBe(user.Id.Value.ToString());
        local.UserId.ShouldBe(user.Id);

        var added = user.DomainEvents.OfType<UserIdentityAddedDomainEvent>()
            .Where(raised => raised.Issuer == LocalIssuer)
            .ShouldHaveSingleItem();
        added.Subject.ShouldBe(user.Id.Value.ToString());
    }

    [Fact]
    public void EnsureLocalIdentity_WhenPresent_ChangesNothing()
    {
        // Whatever subject the local identity already carries stays: it is what the seam
        // resolves and what the person's account hangs off.
        var user = Register(issuer: LocalIssuer, subject: "alice");
        var eventsBefore = user.DomainEvents.Count;

        user.EnsureLocalIdentity();

        var identity = user.Identities.ShouldHaveSingleItem();
        identity.Issuer.ShouldBe(LocalIssuer);
        identity.Subject.ShouldBe("alice");
        user.DomainEvents.Count.ShouldBe(eventsBefore);
    }

    [Fact]
    public void ChangeEmail_ReplacesTheHandleAndLeavesIdentitiesUntouched()
    {
        var user = Register();
        var before = user.Identities.Single();

        user.ChangeEmail("Alice.New@Example.com");

        user.Email.ShouldBe("alice.new@example.com");

        // Nothing is keyed by the handle: the subject stays put, which is what keeps the
        // person attached to their account across a change of address.
        var after = user.Identities.ShouldHaveSingleItem();
        after.Issuer.ShouldBe(before.Issuer);
        after.Subject.ShouldBe(before.Subject);
        user.Roles.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Register_WithEmptyFirstName_Throws(string? firstName)
    {
        Should.Throw<ArgumentException>(() => Register(firstName: firstName!))
            .ParamName.ShouldBe("firstName");
    }

    [Fact]
    public void Register_WithFirstAndLastName_TrimsAndStoresBoth()
    {
        var user = Register(firstName: "  Alice ", lastName: " Johnson  ");

        user.FirstName.ShouldBe("Alice");
        user.LastName.ShouldBe("Johnson");
    }

    [Fact]
    public void Register_WithNoLastName_StoresNull()
    {
        // Some people have one name.
        var user = Register(firstName: "Madonna", lastName: null);

        user.FirstName.ShouldBe("Madonna");
        user.LastName.ShouldBeNull();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Register_WithAWhitespaceLastName_StoresNull(string lastName)
    {
        // One way to have no last name, so nothing downstream has to tell "" from null.
        var user = Register(lastName: lastName);

        user.LastName.ShouldBeNull();
    }

    [Fact]
    public void Register_Always_RaisesUserRegisteredWithBothNames()
    {
        var user = Register(firstName: " Alice ", lastName: " Johnson ");

        var registered = user.DomainEvents.OfType<UserRegisteredDomainEvent>().ShouldHaveSingleItem();
        registered.FirstName.ShouldBe("Alice");
        registered.LastName.ShouldBe("Johnson");
    }

    [Theory]
    [InlineData("", "alice")]
    [InlineData("   ", "alice")]
    [InlineData(null, "alice")]
    [InlineData(LocalIssuer, "")]
    [InlineData(LocalIssuer, "   ")]
    [InlineData(LocalIssuer, null)]
    public void Register_WithEmptyIssuerOrSubject_Throws(string? issuer, string? subject)
    {
        Should.Throw<ArgumentException>(() => Register(issuer: issuer!, subject: subject!));
    }

    [Fact]
    public void Register_WithFirstNameOverTheMaximum_Throws()
    {
        Should.Throw<ArgumentException>(() => Register(firstName: new string('a', User.NameMaxLength + 1)))
            .ParamName.ShouldBe("firstName");
    }

    [Fact]
    public void Register_WithLastNameOverTheMaximum_Throws()
    {
        Should.Throw<ArgumentException>(() => Register(lastName: new string('a', User.NameMaxLength + 1)))
            .ParamName.ShouldBe("lastName");
    }

    [Fact]
    public void Register_WithSubjectExceedingMaxLength_Throws()
    {
        Should.Throw<ArgumentException>(() => Register(subject: new string('a', UserIdentity.SubjectMaxLength + 1)));
    }

    [Fact]
    public void Register_WithNameAtMaxLength_IsAllowed()
    {
        var user = Register(firstName: new string('a', User.NameMaxLength), lastName: new string('b', User.NameMaxLength));

        user.FirstName.Length.ShouldBe(User.NameMaxLength);
        user.LastName!.Length.ShouldBe(User.NameMaxLength);
    }

    [Fact]
    public void AddIdentity_WhenNotHeld_AddsIdentityAndRaisesEvent()
    {
        var user = Register();
        user.ClearDomainEvents();

        user.AddIdentity("accounts.google.com", "1089");

        user.Identities.Count.ShouldBe(2);
        var added = user.DomainEvents.OfType<UserIdentityAddedDomainEvent>().ShouldHaveSingleItem();
        added.UserId.ShouldBe(user.Id);
        added.Issuer.ShouldBe("accounts.google.com");
        added.Subject.ShouldBe("1089");
    }

    [Fact]
    public void AddIdentity_WhenAlreadyHeld_IsNoOpAndRaisesNoEvent()
    {
        var user = Register();
        user.ClearDomainEvents();

        user.AddIdentity(LocalIssuer, "alice");

        user.Identities.ShouldHaveSingleItem();
        user.DomainEvents.ShouldBeEmpty();
    }

    [Fact]
    public void AddIdentity_FromASecondProvider_LeavesTheFirstIntact()
    {
        // The whole point of modelling identities as a collection: a second provider is a
        // row, and the one the person already signs in with keeps working.
        var user = Register();

        user.AddIdentity("accounts.google.com", "1089");

        user.Identities.ShouldContain(identity =>
            identity.Issuer == LocalIssuer && identity.Subject == "alice");
        user.Identities.ShouldContain(identity =>
            identity.Issuer == "accounts.google.com" && identity.Subject == "1089");
    }

    [Fact]
    public void RemoveIdentity_WhenHeld_RemovesIdentityAndRaisesEvent()
    {
        var user = Register();
        user.AddIdentity("accounts.google.com", "1089");
        user.ClearDomainEvents();

        user.RemoveIdentity("accounts.google.com", "1089");

        var identity = user.Identities.ShouldHaveSingleItem();
        identity.Issuer.ShouldBe(LocalIssuer);
        var removed = user.DomainEvents.OfType<UserIdentityRemovedDomainEvent>().ShouldHaveSingleItem();
        removed.Issuer.ShouldBe("accounts.google.com");
        removed.Subject.ShouldBe("1089");
    }

    [Fact]
    public void RemoveIdentity_WhenNotHeld_IsNoOpAndRaisesNoEvent()
    {
        var user = Register();
        user.AddIdentity("accounts.google.com", "1089");
        user.ClearDomainEvents();

        user.RemoveIdentity("accounts.google.com", "nobody");

        user.Identities.Count.ShouldBe(2);
        user.DomainEvents.ShouldBeEmpty();
    }

    [Fact]
    public void RemoveIdentity_WhenItIsTheOnlyOne_Throws()
    {
        // An account nobody can sign in to is not a state worth being able to reach.
        var user = Register();

        Should.Throw<InvalidOperationException>(() => user.RemoveIdentity(LocalIssuer, "alice"));
        user.Identities.ShouldHaveSingleItem();
    }

    [Fact]
    public void Identity_ComparedOrdinally_DiffersByCase()
    {
        // Subjects are opaque provider-issued strings. Case-folding them would merge two
        // distinct identities, and which of the two people that lets in is not a question
        // to leave to a comparison default.
        var user = Register(subject: "alice");

        user.AddIdentity(LocalIssuer, "Alice");

        user.Identities.Count.ShouldBe(2);
    }

    private static readonly DateTimeOffset Verified = new(2026, 10, 12, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void VerifyEmail_Unverified_SetsVerifiedAt()
    {
        var user = RegisterLocal();
        user.EmailVerifiedAt.ShouldBeNull();

        user.VerifyEmail(Verified);

        user.EmailVerifiedAt.ShouldBe(Verified);
    }

    [Fact]
    public void VerifyEmail_AlreadyVerified_KeepsFirstVerifiedAt()
    {
        var user = RegisterLocal();
        user.VerifyEmail(Verified);

        user.VerifyEmail(Verified.AddDays(1));

        user.EmailVerifiedAt.ShouldBe(Verified);
    }

    [Fact]
    public void ChangeEmail_DifferentAddress_ClearsVerification()
    {
        var user = RegisterLocal();
        user.VerifyEmail(Verified);

        user.ChangeEmail("alice@elsewhere.example");

        user.Email.ShouldBe("alice@elsewhere.example");
        user.EmailVerifiedAt.ShouldBeNull();
    }

    [Fact]
    public void ChangeEmail_SameAddressDifferentCase_KeepsVerification()
    {
        var user = RegisterLocal();
        user.VerifyEmail(Verified);

        // Normalized, it is the address that was proven.
        user.ChangeEmail(" Alice@Example.COM ");

        user.EmailVerifiedAt.ShouldBe(Verified);
    }

    [Fact]
    public void HasLocalIdentity_RegisteredLocal_ReturnsTrue() =>
        RegisterLocal().HasLocalIdentity.ShouldBeTrue();

    [Fact]
    public void HasLocalIdentity_ExternalOnly_ReturnsFalse() =>
        Register(issuer: "https://login.example", subject: "ext-42").HasLocalIdentity.ShouldBeFalse();
}
