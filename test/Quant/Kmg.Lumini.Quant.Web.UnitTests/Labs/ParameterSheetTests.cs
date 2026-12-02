using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// The parameter panel's drawer and bottom sheet state (spec Q-006, Layout; DEC-27).
public class ParameterSheetTests
{
    [Fact]
    public void New_IsClosed()
    {
        var sheet = new ParameterSheet();

        sheet.Position.ShouldBe(SheetPosition.Closed);
        sheet.IsOpen.ShouldBeFalse();
    }

    [Theory]
    [InlineData(SheetPosition.Closed, SheetPosition.Half)]
    [InlineData(SheetPosition.Half, SheetPosition.Full)]
    [InlineData(SheetPosition.Full, SheetPosition.Closed)]
    public void Next_FollowsTheHandleCycle(SheetPosition from, SheetPosition expected) =>
        ParameterSheet.Next(from).ShouldBe(expected);

    [Fact]
    public void Cycle_ClosedHalfFullClosed()
    {
        var sheet = new ParameterSheet();

        sheet.Cycle().ShouldBe(SheetPosition.Half);
        sheet.IsOpen.ShouldBeTrue();
        sheet.Cycle().ShouldBe(SheetPosition.Full);
        sheet.IsOpen.ShouldBeTrue();
        sheet.Cycle().ShouldBe(SheetPosition.Closed);
        sheet.IsOpen.ShouldBeFalse();
    }

    [Fact]
    public void Toggle_Closed_OpensAtHalf()
    {
        var sheet = new ParameterSheet();

        sheet.Toggle().ShouldBeTrue();

        sheet.Position.ShouldBe(SheetPosition.Half);
    }

    [Fact]
    public void Toggle_Open_Closes()
    {
        var sheet = new ParameterSheet();
        sheet.Cycle();
        sheet.Cycle();

        sheet.Toggle().ShouldBeFalse();

        sheet.Position.ShouldBe(SheetPosition.Closed);
    }

    [Fact]
    public void Toggle_AfterClose_OpensAgain()
    {
        var sheet = new ParameterSheet();
        sheet.Toggle();
        sheet.Close();

        sheet.Toggle().ShouldBeTrue();

        sheet.Position.ShouldBe(SheetPosition.Half);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void Close_Open_ClosesAndReportsIt(int cycles)
    {
        var sheet = new ParameterSheet();
        for (var i = 0; i < cycles; i++)
        {
            sheet.Cycle();
        }

        sheet.Close().ShouldBeTrue();

        sheet.Position.ShouldBe(SheetPosition.Closed);
    }

    [Fact]
    public void Close_Closed_ReportsNothing()
    {
        var sheet = new ParameterSheet();

        sheet.Close().ShouldBeFalse();

        sheet.Position.ShouldBe(SheetPosition.Closed);
    }
}
