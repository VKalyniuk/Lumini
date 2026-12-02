using System.Security.Cryptography;
using Kmg.Lumini.Platform.Bff.Auth;

namespace Kmg.Lumini.Platform.Bff.UnitTests.Auth;

public class SessionTokenTests
{
    // Fixed rather than random: the draw is the endpoint's, and a test that depended on it
    // could pass or fail by luck.
    private static readonly byte[] Bytes = Enumerable.Range(0, SessionToken.ByteLength).Select(i => (byte)i).ToArray();

    [Fact]
    public void SessionToken_Encode_ReturnsFortyThreeBase64UrlCharacters()
    {
        var token = SessionToken.Encode(Bytes);

        token.Length.ShouldBe(43);
        token.ShouldAllBe(c => char.IsAsciiLetterOrDigit(c) || c == '-' || c == '_');
    }

    [Fact]
    public void SessionToken_Hash_OfAnEncodedToken_IsSha256OfItsBytes()
    {
        SessionToken.Hash(SessionToken.Encode(Bytes)).ShouldBe(SHA256.HashData(Bytes));
    }

    [Theory]
    [InlineData("AAECAwQFBgcICQoLDA0ODxAREhMUFRYXGBkaGxwdHh+")] // '+' is base64, not base64url
    [InlineData("AAECAwQFBgcICQoLDA0ODxAREhMUFRYXGBkaGxwdHh!")]
    [InlineData("AAECAwQFBgcICQoLDA0ODxAREhMUFRYXGBkaGxwdHh ")]
    [InlineData("AAECAwQFBgcICQoLDA0ODxAREhMUFRYXGBkaGxwdHh9")] // padding bits set: not canonical
    public void SessionToken_Hash_WhenTokenIsNotBase64Url_ReturnsNull(string token)
    {
        SessionToken.Hash(token).ShouldBeNull();
    }

    [Theory]
    [InlineData("")]
    [InlineData("AAECAwQFBgcICQoLDA0ODxAREhMUFRYXGBkaGxwdHg")] // 31 bytes
    [InlineData("AAECAwQFBgcICQoLDA0ODxAREhMUFRYXGBkaGxwdHh8g")] // 33 bytes
    [InlineData("AAECAwQFBgcICQoLDA0ODxAREhMUFRYXGBkaGxwdHh8=")] // padded
    public void SessionToken_Hash_WhenTokenIsNotThirtyTwoBytes_ReturnsNull(string token)
    {
        SessionToken.Hash(token).ShouldBeNull();
    }

    [Fact]
    public void SessionToken_Hash_WhenOneCharacterChanges_ReturnsADifferentHash()
    {
        var token = SessionToken.Encode(Bytes);
        var altered = (token[0] == 'B' ? 'C' : 'B') + token[1..];

        SessionToken.Hash(altered).ShouldNotBeNull();
        SessionToken.Hash(altered).ShouldNotBe(SessionToken.Hash(token));
    }
}
