namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

public class Fnv1aTests
{
    // The published FNV-1a 64 test vectors (Fowler/Noll/Vo, http://www.isthe.com/chongo/tech/comp/fnv/).
    [Theory]
    [InlineData("", 0xcbf29ce484222325UL)]
    [InlineData("a", 0xaf63dc4c8601ec8cUL)]
    [InlineData("foobar", 0x85944171f73967e8UL)]
    public void Hash_PublishedTestVectors_MatchExpectedValues(string text, ulong expected)
    {
        Fnv1a.Hash(text).ShouldBe(expected);
    }
}
