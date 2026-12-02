using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// The one slot of a playing card preview (spec Q-007, Preview island; DEC-33).
public class CardPreviewSlotTests
{
    [Fact]
    public void Claim_SecondStage_ReturnsFirstAsPrevious()
    {
        var slot = new CardPreviewSlot();

        slot.Claim(1).ShouldBeNull();
        slot.Claim(2).ShouldBe(1);

        slot.Owns(2).ShouldBeTrue();
        slot.Owns(1).ShouldBeFalse();
    }

    [Fact]
    public void Claim_ByOwner_ReturnsNoPrevious()
    {
        var slot = new CardPreviewSlot();
        slot.Claim(1);

        slot.Claim(1).ShouldBeNull();
        slot.Owns(1).ShouldBeTrue();
    }

    [Fact]
    public void Release_ByNonOwner_KeepsOwner()
    {
        var slot = new CardPreviewSlot();
        slot.Claim(1);

        slot.Release(2);

        slot.Owns(1).ShouldBeTrue();
    }

    [Fact]
    public void Release_ByOwner_FreesTheSlot()
    {
        var slot = new CardPreviewSlot();
        slot.Claim(1);

        slot.Release(1);

        slot.Owns(1).ShouldBeFalse();
        slot.Claim(2).ShouldBeNull();
    }
}
