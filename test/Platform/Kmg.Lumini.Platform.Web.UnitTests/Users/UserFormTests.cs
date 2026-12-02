using Kmg.Lumini.Access.Sdk.Users;
using Kmg.Lumini.Platform.Web.Components;
using Kmg.Lumini.Platform.Web.Users;

namespace Kmg.Lumini.Platform.Web.UnitTests.Users;

// The user page's fields: what is sent from what was typed, and when Save can be pressed.
public class UserFormTests
{
    private static readonly Guid Id = new("0d000000-0000-0000-0000-000000000001");

    [Fact]
    public void FromUser_WithNoLastName_LeavesItEmpty()
    {
        var form = UserForm.FromUser(new UserDto(Id, "Dana", null, "dana@example.com"));

        form.FirstName.ShouldBe("Dana");
        form.LastName.ShouldBe(string.Empty);
    }

    [Fact]
    public void ToUpdateCommand_Always_TrimsTheNames()
    {
        var form = new UserForm { FirstName = "  Dana ", LastName = " Scully  " };

        var command = form.ToUpdateCommand(Id);

        command.Id.ShouldBe(Id);
        command.FirstName.ShouldBe("Dana");
        command.LastName.ShouldBe("Scully");
    }

    [Fact]
    public void ToUpdateCommand_WithABlankLastName_SendsNull()
    {
        var form = new UserForm { FirstName = "Dana", LastName = "   " };

        form.ToUpdateCommand(Id).LastName.ShouldBeNull();
    }

    [Fact]
    public void ToInviteCommand_FilledForm_CarriesNameAndEmailOnly()
    {
        var form = new UserForm { FirstName = " Dana ", LastName = " Scully ", Email = " dana@example.com " };

        var command = form.ToInviteCommand();

        // No organization - the user is created where the administrator stands - and nothing
        // that could be a password: the person chooses their own through the link.
        command.OrganizationId.ShouldBeNull();
        command.FirstName.ShouldBe("Dana");
        command.LastName.ShouldBe("Scully");
        command.Email.ShouldBe("dana@example.com");
    }

    [Fact]
    public void ToInviteCommand_WithABlankLastName_SendsNull()
    {
        var form = new UserForm { FirstName = "Dana", LastName = "", Email = "dana@example.com" };

        form.ToInviteCommand().LastName.ShouldBeNull();
    }

    [Fact]
    public void CanSave_InEdit_RequiresOnlyAFirstName()
    {
        new UserForm { FirstName = "Dana" }.CanSave(EntityPageMode.Edit).ShouldBeTrue();
        new UserForm { FirstName = "  ", LastName = "Scully" }.CanSave(EntityPageMode.Edit).ShouldBeFalse();
    }

    [Theory]
    [InlineData("Dana", "dana@example.com", true)]
    [InlineData("", "dana@example.com", false)]
    [InlineData("Dana", " ", false)]
    public void CanSave_InCreate_RequiresFirstNameAndEmail(string firstName, string email, bool canSave)
    {
        var form = new UserForm { FirstName = firstName, Email = email };

        form.CanSave(EntityPageMode.Create).ShouldBe(canSave);
    }
}
