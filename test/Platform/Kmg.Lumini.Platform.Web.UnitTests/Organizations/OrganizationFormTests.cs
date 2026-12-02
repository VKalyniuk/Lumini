using Kmg.Lumini.Access.Sdk.Organizations;
using Kmg.Lumini.Platform.Web.Organizations;

namespace Kmg.Lumini.Platform.Web.UnitTests.Organizations;

// The organization page's fields: what is sent from what was typed, where a create goes, and
// when Save can be pressed.
public class OrganizationFormTests
{
    private static readonly Guid Id = new("0a000000-0000-0000-0000-000000000002");
    private static readonly Guid ParentId = new("0a000000-0000-0000-0000-000000000001");

    [Fact]
    public void FromOrganization_Always_CopiesTheName()
    {
        var form = OrganizationForm.FromOrganization(new OrganizationDto(Id, "Acme Netherlands", 3, ParentId));

        form.Name.ShouldBe("Acme Netherlands");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void ForNewChild_WithNoValue_NamesNoParent(string? parent)
    {
        var form = OrganizationForm.ForNewChild(parent);

        form.ParentId.ShouldBeNull();
        form.HasUnreadableParent.ShouldBeFalse();
    }

    [Fact]
    public void ForNewChild_WithAGuid_HoldsIt()
    {
        var form = OrganizationForm.ForNewChild(ParentId.ToString("D"));

        form.ParentId.ShouldBe(ParentId);
        form.HasUnreadableParent.ShouldBeFalse();
    }

    [Theory]
    [InlineData("acme")]
    [InlineData("0a000000-0000")]
    public void ForNewChild_WithAValueThatIsNotAGuid_IsUnreadable(string parent)
    {
        var form = OrganizationForm.ForNewChild(parent);

        form.HasUnreadableParent.ShouldBeTrue();
        form.ParentId.ShouldBeNull();
    }

    [Fact]
    public void ToCreateCommand_WithNoParent_NamesNoParent()
    {
        var form = OrganizationForm.ForNewChild(null);
        form.Name = "Sales";

        form.ToCreateCommand().ParentId.ShouldBeNull();
    }

    [Fact]
    public void ToCreateCommand_WithAParent_NamesIt()
    {
        var form = OrganizationForm.ForNewChild(ParentId.ToString("D"));
        form.Name = "Sales";

        form.ToCreateCommand().ParentId.ShouldBe(ParentId);
    }

    [Fact]
    public void ToCreateCommand_Always_TrimsTheName()
    {
        var form = OrganizationForm.ForNewChild(null);
        form.Name = "  Sales  ";

        form.ToCreateCommand().Name.ShouldBe("Sales");
    }

    [Fact]
    public void ToUpdateCommand_Always_TrimsTheName()
    {
        var form = OrganizationForm.FromOrganization(new OrganizationDto(Id, "Acme", 3, ParentId));
        form.Name = "  Acme NL  ";

        var command = form.ToUpdateCommand(Id);

        command.Id.ShouldBe(Id);
        command.Name.ShouldBe("Acme NL");
    }

    [Theory]
    [InlineData("", false)]
    [InlineData("   ", false)]
    [InlineData("Sales", true)]
    public void CanSave_Always_RequiresAName(string name, bool expected)
    {
        var form = OrganizationForm.ForNewChild(null);
        form.Name = name;

        form.CanSave().ShouldBe(expected);
    }
}
