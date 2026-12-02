using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// The tab strip's keys and roving tab order (spec Q-042, rule 4).
public class LabTabsModelTests
{
    [Fact]
    public void Key_ArrowsWrapHomeEndGoToEnds()
    {
        LabTabsModel.Key(0, 3, "ArrowRight").ShouldBe((true, (int?)1));
        LabTabsModel.Key(2, 3, "ArrowRight").ShouldBe((true, (int?)0));
        LabTabsModel.Key(1, 3, "ArrowLeft").ShouldBe((true, (int?)0));
        LabTabsModel.Key(0, 3, "ArrowLeft").ShouldBe((true, (int?)2));
        LabTabsModel.Key(2, 3, "Home").ShouldBe((true, (int?)0));
        LabTabsModel.Key(0, 3, "End").ShouldBe((true, (int?)2));
    }

    [Fact]
    public void Key_RepeatIsHandledWithoutMove()
    {
        foreach (var key in new[] { "Repeat+ArrowRight", "Repeat+ArrowLeft", "Repeat+Home", "Repeat+End" })
        {
            LabTabsModel.Key(1, 3, key).ShouldBe((true, (int?)null), key);
        }
    }

    [Fact]
    public void Key_UpDownSpaceEnterTabAndOthers_NotHandled()
    {
        foreach (var key in new[] { "ArrowUp", "ArrowDown", "Repeat+ArrowUp", "Space", " ", "Enter", "Tab", "PageUp", "PageDown", "a" })
        {
            LabTabsModel.Key(1, 3, key).ShouldBe((false, (int?)null), key);
        }
    }

    [Fact]
    public void TabIndex_ActiveZeroOthersMinusOne()
    {
        LabTabsModel.TabIndex(1, 1).ShouldBe(0);
        LabTabsModel.TabIndex(0, 1).ShouldBe(-1);
        LabTabsModel.TabIndex(2, 1).ShouldBe(-1);
    }
}
