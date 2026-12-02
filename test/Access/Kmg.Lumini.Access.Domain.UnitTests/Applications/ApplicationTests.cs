using Kmg.Lumini.Access.Domain.Applications;
using Kmg.Lumini.Access.Domain.Applications.Events;
using Kmg.Lumini.Access.Domain.Organizations;

namespace Kmg.Lumini.Access.Domain.UnitTests.Applications;

public class ApplicationTests
{
    private static readonly OrganizationId OrgId = new(new Guid("00000000-0000-0000-0000-000000000001"));

    [Fact]
    public void Create_SetsOrganizationTypeNameAndSettings()
    {
        var application = Application.Create(OrgId, ApplicationType.Platform, "Billing", """{"a":1}""");

        application.OrganizationId.ShouldBe(OrgId);
        application.Type.ShouldBe(ApplicationType.Platform);
        application.Name.ShouldBe("Billing");
        application.Settings.ShouldBe("""{"a":1}""");
        application.Id.Value.ShouldNotBe(Guid.Empty);
    }

    [Fact]
    public void QuantDefaultSettings_Normalized_IsUnchanged()
    {
        // The seed writes the constant as is; a save through the aggregate must store the same text.
        var application = Application.Create(OrgId, ApplicationType.Platform, "Quant", Application.QuantDefaultSettings);

        application.Settings.ShouldBe(Application.QuantDefaultSettings);
    }

    [Fact]
    public void Create_TrimsNameAndDefaultsEmptySettingsToEmptyObject()
    {
        var application = Application.Create(OrgId, ApplicationType.Platform, "  Billing  ", null);

        application.Name.ShouldBe("Billing");
        application.Settings.ShouldBe("{}");
    }

    [Fact]
    public void Create_RaisesCreatedEvent_WithFields()
    {
        var application = Application.Create(OrgId, ApplicationType.Platform, "Billing", null);

        var created = application.DomainEvents.OfType<ApplicationCreatedDomainEvent>().ShouldHaveSingleItem();
        created.ApplicationId.ShouldBe(application.Id);
        created.OrganizationId.ShouldBe(OrgId);
        created.TypeId.ShouldBe(ApplicationType.Platform.Id);
        created.Name.ShouldBe("Billing");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Create_WithEmptyName_Throws(string? name)
    {
        Should.Throw<ArgumentException>(() => Application.Create(OrgId, ApplicationType.Platform, name!, null));
    }

    [Fact]
    public void Create_WithNullType_Throws()
    {
        Should.Throw<ArgumentNullException>(() => Application.Create(OrgId, null!, "Billing", null));
    }

    [Fact]
    public void Create_WithInvalidJsonSettings_Throws()
    {
        Should.Throw<ArgumentException>(() => Application.Create(OrgId, ApplicationType.Platform, "Billing", "not json"));
    }

    [Fact]
    public void Rename_ChangesNameAndRaisesEvent()
    {
        var application = Application.Create(OrgId, ApplicationType.Platform, "Billing", null);

        application.Rename("Payments");

        application.Name.ShouldBe("Payments");
        application.DomainEvents.OfType<ApplicationRenamedDomainEvent>().ShouldHaveSingleItem().Name.ShouldBe("Payments");
    }

    [Fact]
    public void Rename_WithSameName_IsNoOp()
    {
        var application = Application.Create(OrgId, ApplicationType.Platform, "Billing", null);

        application.Rename("Billing");

        application.DomainEvents.OfType<ApplicationRenamedDomainEvent>().ShouldBeEmpty();
    }

    [Fact]
    public void ChangeSettings_UpdatesAndRaisesEvent()
    {
        var application = Application.Create(OrgId, ApplicationType.Platform, "Billing", null);

        application.ChangeSettings("""{"x":true}""");

        application.Settings.ShouldBe("""{"x":true}""");
        application.DomainEvents.OfType<ApplicationSettingsChangedDomainEvent>().ShouldHaveSingleItem();
    }

    [Fact]
    public void ChangeSettings_WithInvalidJson_Throws()
    {
        var application = Application.Create(OrgId, ApplicationType.Platform, "Billing", null);

        Should.Throw<ArgumentException>(() => application.ChangeSettings("nope"));
    }

    [Fact]
    public void MarkDeleted_RaisesDeletedEvent()
    {
        var application = Application.Create(OrgId, ApplicationType.Platform, "Billing", null);

        application.MarkDeleted();

        application.DomainEvents.OfType<ApplicationDeletedDomainEvent>().ShouldHaveSingleItem()
            .ApplicationId.ShouldBe(application.Id);
    }
}
