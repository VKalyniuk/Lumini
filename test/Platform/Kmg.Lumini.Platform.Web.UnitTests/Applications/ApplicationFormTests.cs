using Kmg.Lumini.Access.Sdk.Applications;
using Kmg.Lumini.Platform.Web.Applications;
using Kmg.Lumini.Platform.Web.Components;

namespace Kmg.Lumini.Platform.Web.UnitTests.Applications;

// The application page's fields: what is sent from what was typed, and when Save can be pressed.
public class ApplicationFormTests
{
    private static readonly Guid Id = new("0e000000-0000-0000-0000-000000000001");
    private static readonly Guid OrganizationId = new("0a000000-0000-0000-0000-000000000001");
    private static readonly Guid TypeId = new("0f000000-0000-0000-0000-000000000001");

    [Fact]
    public void FromApplication_Always_CopiesNameAndSettings()
    {
        var form = ApplicationForm.FromApplication(
            new ApplicationDto(Id, OrganizationId, TypeId, "Platform", "Billing", """{"a":1}"""));

        form.Name.ShouldBe("Billing");
        form.Settings.ShouldBe("""{"a":1}""");
        form.TypeId.ShouldBe(TypeId);
    }

    [Fact]
    public void ToCreateCommand_Always_NamesNoOrganization()
    {
        var form = new ApplicationForm { TypeId = TypeId, Name = "Billing" };

        form.ToCreateCommand().OrganizationId.ShouldBeNull();
    }

    [Fact]
    public void ToCreateCommand_Always_TrimsTheNameAndSettings()
    {
        var form = new ApplicationForm { TypeId = TypeId, Name = "  Billing ", Settings = """ {"a":1}  """ };

        var command = form.ToCreateCommand();

        command.TypeId.ShouldBe(TypeId);
        command.Name.ShouldBe("Billing");
        command.Settings.ShouldBe("""{"a":1}""");
    }

    [Fact]
    public void ToCreateCommand_WithBlankSettings_SendsNull()
    {
        var form = new ApplicationForm { TypeId = TypeId, Name = "Billing", Settings = "   " };

        form.ToCreateCommand().Settings.ShouldBeNull();
    }

    [Fact]
    public void ToUpdateCommand_Always_TrimsTheNameAndSettings()
    {
        var form = new ApplicationForm { Name = " Billing  ", Settings = """  {"a":1} """ };

        var command = form.ToUpdateCommand(Id);

        command.Id.ShouldBe(Id);
        command.Name.ShouldBe("Billing");
        command.Settings.ShouldBe("""{"a":1}""");
    }

    [Fact]
    public void ToUpdateCommand_WithBlankSettings_SendsNull()
    {
        var form = new ApplicationForm { Name = "Billing", Settings = string.Empty };

        form.ToUpdateCommand(Id).Settings.ShouldBeNull();
    }

    [Fact]
    public void CanSave_InEdit_RequiresOnlyAName()
    {
        new ApplicationForm { Name = "Billing" }.CanSave(EntityPageMode.Edit).ShouldBeTrue();
        new ApplicationForm { Name = "  " }.CanSave(EntityPageMode.Edit).ShouldBeFalse();
    }

    [Fact]
    public void CanSave_InCreate_RequiresANameAndAType()
    {
        new ApplicationForm { TypeId = TypeId, Name = "Billing" }.CanSave(EntityPageMode.Create).ShouldBeTrue();
        new ApplicationForm { Name = "Billing" }.CanSave(EntityPageMode.Create).ShouldBeFalse();
        new ApplicationForm { TypeId = TypeId, Name = " " }.CanSave(EntityPageMode.Create).ShouldBeFalse();
    }
}
