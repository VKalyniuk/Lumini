namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

public class LogFactorialTests
{
    // ln(n!) as mpmath 1.4.1 loggamma(n + 1) at 50 digits, printed to 25 significant digits;
    // for n <= 1000 cross-checked against mpmath.log of Python's exact integer math.factorial(n)
    // (agreement better than 1e-40).
    [Theory]
    [InlineData(2, 0.6931471805599453094172321)]
    [InlineData(3, 1.791759469228055000812477)]
    [InlineData(5, 4.787491742782045994247701)]
    [InlineData(10, 15.10441257307551529522571)]
    [InlineData(20, 42.33561646075348502965988)]
    [InlineData(50, 148.4777669517730320675372)]
    [InlineData(100, 363.73937555556349014408)]
    [InlineData(170, 706.5730622457873471107223)]
    [InlineData(254, 1156.170837573242224641794)]
    [InlineData(255, 1161.71210111840065078804)]
    public void Of_SmallIntegers_MatchHighPrecisionValuesToRelative1e12(int n, double expected)
    {
        LogFactorial.Of(n).ShouldBe(expected, 1e-12 * expected);
    }

    [Fact]
    public void Of_ZeroAndOne_AreExactlyZero()
    {
        LogFactorial.Of(0).ShouldBe(0.0);
        LogFactorial.Of(1).ShouldBe(0.0);
    }

    [Fact]
    public void Of_TableToSeriesBoundary_AgreesToRelative1e12()
    {
        // 255 is the table's last entry, 256 the series' first: ln(256!) = ln(255!) + ln 256.
        var table = LogFactorial.Of(255);
        var series = LogFactorial.Of(256);

        series.ShouldBe(table + Math.Log(256), 1e-12 * series);
        // mpmath references (see above) on both sides of the boundary.
        table.ShouldBe(1161.71210111840065078804, 1e-12 * 1161.7);
        series.ShouldBe(1167.257278562880213263377, 1e-12 * 1167.3);
        LogFactorial.Of(257).ShouldBe(1172.806354647775433061729, 1e-12 * 1172.8);
    }

    // Same source as the small integers (mpmath loggamma(n + 1), 50 digits).
    [Theory]
    [InlineData(256, 1167.257278562880213263377)]
    [InlineData(257, 1172.806354647775433061729)]
    [InlineData(300, 1414.905849945067988546808)]
    [InlineData(1000, 5912.128178488163348878131)]
    [InlineData(10_000, 82108.92783681435345538503)]
    [InlineData(100_000, 1051299.221899121865129278)]
    [InlineData(1_000_000, 12815518.38465816962425108)]
    [InlineData(int.MaxValue, 43996705655.37852434274632)]
    public void Of_LargeIntegers_MatchHighPrecisionValuesToRelative1e12(int n, double expected)
    {
        LogFactorial.Of(n).ShouldBe(expected, 1e-12 * expected);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void Of_Negative_Throws(int n)
    {
        Should.Throw<ArgumentOutOfRangeException>(() => LogFactorial.Of(n)).ParamName.ShouldBe("n");
    }
}
