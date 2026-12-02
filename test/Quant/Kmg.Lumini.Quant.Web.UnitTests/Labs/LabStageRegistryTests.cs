using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// The stage registry the bridge delegates through (spec Q-006, stage registry).
public class LabStageRegistryTests
{
    [Fact]
    public void Register_HandsOutDistinctNonZeroIds()
    {
        var registry = new LabStageRegistry();

        var first = registry.Register(Substitute.For<ILabStage>());
        var second = registry.Register(Substitute.For<ILabStage>());

        first.ShouldNotBe(0);
        second.ShouldNotBe(first);
        registry.Count.ShouldBe(2);
    }

    [Fact]
    public void Calls_KnownId_DelegateToTheStage()
    {
        var registry = new LabStageRegistry();
        var stage = Substitute.For<ILabStage>();
        stage.Frame(16, StageEnvironment.ReducedMotion).Returns(true);
        stage.Shortcut("Space", "body||").Returns(true);
        stage.SliderKey("mu", "ArrowUp").Returns(true);
        var id = registry.Register(stage);

        registry.Frame(id, 16, StageEnvironment.ReducedMotion).ShouldBeTrue();
        registry.Shortcut(id, "Space", "body||").ShouldBeTrue();
        registry.SliderKey(id, "mu", "ArrowUp").ShouldBeTrue();
    }

    [Fact]
    public void Calls_UnknownOrUnregisteredId_ReturnFalse()
    {
        var registry = new LabStageRegistry();
        var stage = Substitute.For<ILabStage>();
        stage.Frame(Arg.Any<double>(), Arg.Any<StageEnvironment>()).Returns(true);
        var id = registry.Register(stage);
        registry.Unregister(id);

        registry.Frame(id, 16, StageEnvironment.None).ShouldBeFalse();
        registry.Shortcut(99, "Space", "body||").ShouldBeFalse();
        registry.SliderKey(99, "mu", "ArrowUp").ShouldBeFalse();
        stage.DidNotReceiveWithAnyArgs().Frame(default, default);
    }

    [Fact]
    public void SliderKeyEnd_KnownId_DelegatesToStage()
    {
        var registry = new LabStageRegistry();
        var stage = Substitute.For<ILabStage>();
        stage.SliderKeyEnd("mu").Returns(true);
        var id = registry.Register(stage);

        registry.SliderKeyEnd(id, "mu").ShouldBeTrue();
        stage.Received(1).SliderKeyEnd("mu");
    }

    [Fact]
    public void SliderKeyEnd_UnknownId_ReturnsFalse()
    {
        var registry = new LabStageRegistry();
        var stage = Substitute.For<ILabStage>();
        stage.SliderKeyEnd(Arg.Any<string>()).Returns(true);
        var id = registry.Register(stage);
        registry.Unregister(id);

        registry.SliderKeyEnd(id, "mu").ShouldBeFalse();
        registry.SliderKeyEnd(99, "mu").ShouldBeFalse();
        stage.DidNotReceiveWithAnyArgs().SliderKeyEnd(default!);
    }

    [Fact]
    public void StageDrag_UnknownStage_ReturnsFalse()
    {
        var registry = new LabStageRegistry();
        var stage = Substitute.For<ILabStage>();
        stage.StageDrag(Arg.Any<int>(), Arg.Any<double>(), Arg.Any<double>(), Arg.Any<bool>()).Returns(true);
        var id = registry.Register(stage);
        registry.Unregister(id);

        registry.StageDrag(id, 0, 1, 2, false).ShouldBeFalse();
        registry.StageDrag(99, 0, 1, 2, true).ShouldBeFalse();
        stage.DidNotReceiveWithAnyArgs().StageDrag(default, default, default, default);
    }

    [Fact]
    public void StageDrag_StageWithDefaultMember_ReturnsFalse()
    {
        var registry = new LabStageRegistry();
        var id = registry.Register(new HandlelessStage());

        registry.StageDrag(id, 0, 1, 2, false).ShouldBeFalse();
        registry.StageDrag(id, 0, 1, 2, true).ShouldBeFalse();

        // A stage that implements it is called.
        var stage = Substitute.For<ILabStage>();
        stage.StageDrag(1, 0.5, -0.5, false).Returns(true);
        registry.StageDrag(registry.Register(stage), 1, 0.5, -0.5, false).ShouldBeTrue();
    }

    // A stage that leaves ILabStage.StageDrag to its default member, as every lab without handles.
    private sealed class HandlelessStage : ILabStage
    {
        public bool Frame(double timestampMs, StageEnvironment environment) => true;

        public bool Shortcut(string key, string focusKind) => true;

        public bool SliderKey(string parameterId, string key) => true;

        public bool SliderKeyEnd(string parameterId) => true;
    }

    [Fact]
    public void Register_AfterUnregister_NeverReusesAnId()
    {
        var registry = new LabStageRegistry();
        var first = registry.Register(Substitute.For<ILabStage>());
        registry.Unregister(first);

        registry.Register(Substitute.For<ILabStage>()).ShouldNotBe(first);
    }
}
