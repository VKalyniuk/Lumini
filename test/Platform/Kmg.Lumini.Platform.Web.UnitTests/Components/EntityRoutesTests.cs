using Kmg.Lumini.Platform.Web.Components;

namespace Kmg.Lumini.Platform.Web.UnitTests.Components;

// Every entity page's address derives from its list, and the page's mode from its address.
public class EntityRoutesTests
{
    private static readonly Guid Id = new("0d000000-0000-0000-0000-000000000001");

    [Fact]
    public void EntityRoutes_Paths_AreListNewDetailAndEdit()
    {
        var routes = new EntityRoutes("users");

        routes.List.ShouldBe("users");
        routes.New.ShouldBe("users/new");
        routes.Detail(Id).ShouldBe($"users/{Id}");
        routes.Edit(Id).ShouldBe($"users/{Id}/edit");
    }

    [Fact]
    public void Detail_GuidKey_FormatsAsBefore()
    {
        // Every existing entity page keeps its address: a Guid key is the id as it always was.
        var routes = new EntityRoutes("users");

        routes.Detail(Id).ShouldBe("users/0d000000-0000-0000-0000-000000000001");
        routes.Detail(Id).ShouldBe(routes.Detail(Id.ToString()));
        routes.Edit(Id).ShouldBe("users/0d000000-0000-0000-0000-000000000001/edit");
    }

    [Fact]
    public void Detail_StringKey_IsTheSegment()
    {
        var routes = new EntityRoutes("email-templates");

        routes.Detail("Invitation").ShouldBe("email-templates/Invitation");
        routes.Edit("Invitation").ShouldBe("email-templates/Invitation/edit");
    }

    [Fact]
    public void ModeOf_WithNoId_IsCreate()
    {
        EntityRoutes.ModeOf(null, "users/new").ShouldBe(EntityPageMode.Create);
    }

    [Fact]
    public void ModeOf_WithAnIdAndNoEditSegment_IsView()
    {
        EntityRoutes.ModeOf(Id.ToString(), $"users/{Id}").ShouldBe(EntityPageMode.View);
    }

    [Fact]
    public void ModeOf_WithAnIdAndTheEditSegment_IsEdit()
    {
        EntityRoutes.ModeOf(Id.ToString(), $"users/{Id}/edit").ShouldBe(EntityPageMode.Edit);
    }

    // ToBaseRelativePath keeps the query string and the fragment; neither may hide the segment.
    [Theory]
    [InlineData("?tab=1")]
    [InlineData("#top")]
    [InlineData("/?tab=1#top")]
    public void ModeOf_WithAQueryStringOrFragmentAfterEdit_IsEdit(string suffix)
    {
        EntityRoutes.ModeOf(Id.ToString(), $"users/{Id}/edit{suffix}").ShouldBe(EntityPageMode.Edit);
    }
}
