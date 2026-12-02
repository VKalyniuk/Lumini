using Kmg.Lumini.Quant.Bff.Hosting;

namespace Kmg.Lumini.Quant.Bff.UnitTests.Hosting;

public class CspNonceTests
{
    [Fact]
    public void Create_FromByteSource_ReturnsBase64OfSixteenBytes()
    {
        var nonce = CspNonce.Create(bytes =>
        {
            for (var i = 0; i < bytes.Length; i++)
            {
                bytes[i] = (byte)(i + 1);
            }
        });

        nonce.ShouldBe(Convert.ToBase64String(Enumerable.Range(1, 16).Select(i => (byte)i).ToArray()));
        Convert.FromBase64String(nonce).Length.ShouldBe(16);
    }

    [Fact]
    public void Create_ReadsExactlySixteenBytes()
    {
        var requested = new List<int>();

        CspNonce.Create(bytes => requested.Add(bytes.Length));

        requested.ShouldBe([16]);
    }
}
