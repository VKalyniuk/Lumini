using Kmg.Lumini.Platform.Web.Components;

namespace Kmg.Lumini.Platform.Web.UnitTests.Components;

// The detail page's rule, without rendering it: what it offers in each mode, where Save and
// Cancel go, and where a caller who may not write is sent.
public class EntityPageModelTests
{
    private static readonly EntityRoutes Routes = new("users");
    private static readonly Guid Id = new("0d000000-0000-0000-0000-000000000001");
    private static readonly Guid NewId = new("0d000000-0000-0000-0000-000000000002");

    private static EntityPageModel Viewing(bool canWrite) => new(Routes, EntityPageMode.View, Id.ToString(), canWrite);

    private static EntityPageModel Editing(bool canWrite = true) => new(Routes, EntityPageMode.Edit, Id.ToString(), canWrite);

    private static EntityPageModel Creating(bool canWrite = true) => new(Routes, EntityPageMode.Create, null, canWrite);

    [Fact]
    public void ShowsEdit_InViewWithWrite_IsTrue()
    {
        Viewing(canWrite: true).ShowsEdit.ShouldBeTrue();
    }

    [Fact]
    public void ShowsEdit_InViewWithoutWrite_IsFalse()
    {
        Viewing(canWrite: false).ShowsEdit.ShouldBeFalse();
    }

    [Fact]
    public void ShowsEdit_InEditOrCreate_IsFalse()
    {
        Editing().ShowsEdit.ShouldBeFalse();
        Creating().ShowsEdit.ShouldBeFalse();
    }

    [Fact]
    public void ShowsActions_InViewWithWrite_IsTrue()
    {
        Viewing(canWrite: true).ShowsActions.ShouldBeTrue();
    }

    [Fact]
    public void ShowsActions_InViewWithoutWrite_IsFalse()
    {
        Viewing(canWrite: false).ShowsActions.ShouldBeFalse();
    }

    [Fact]
    public void ShowsActions_InEditOrCreate_IsFalse()
    {
        Editing().ShowsActions.ShouldBeFalse();
        Creating().ShowsActions.ShouldBeFalse();
    }

    [Fact]
    public void AfterSave_FromEdit_GoesToTheDetail()
    {
        Editing().AfterSave(Id).ShouldBe($"users/{Id}");
    }

    [Fact]
    public void AfterSave_FromCreate_GoesToTheNewEntitysDetail()
    {
        Creating().AfterSave(NewId).ShouldBe($"users/{NewId}");
    }

    [Fact]
    public void AfterCancel_FromEdit_GoesToTheDetail()
    {
        Editing().AfterCancel.ShouldBe($"users/{Id}");
    }

    [Fact]
    public void AfterCancel_FromCreate_GoesToTheList()
    {
        Creating().AfterCancel.ShouldBe("users");
    }

    [Fact]
    public void RedirectWithoutWrite_FromEdit_GoesToTheDetail()
    {
        Editing(canWrite: false).RedirectWithoutWrite.ShouldBe($"users/{Id}");
    }

    [Fact]
    public void RedirectWithoutWrite_EditWithAStringKey_GoesToTheDetail()
    {
        var model = new EntityPageModel(new EntityRoutes("email-templates"), EntityPageMode.Edit, "Invitation", CanWrite: false);

        model.RedirectWithoutWrite.ShouldBe("email-templates/Invitation");
        model.AfterCancel.ShouldBe("email-templates/Invitation");
    }

    [Fact]
    public void RedirectWithoutWrite_FromCreate_GoesToTheList()
    {
        Creating(canWrite: false).RedirectWithoutWrite.ShouldBe("users");
    }

    [Fact]
    public void RedirectWithoutWrite_FromView_StaysPut()
    {
        Viewing(canWrite: false).RedirectWithoutWrite.ShouldBeNull();
    }
}
