using System.Buffers.Text;
using Kmg.Lumini.Access.Infrastructure.Domain.Users;

namespace Kmg.Lumini.Access.Infrastructure.UnitTests.Domain.Users;

public class InvitationTokensTests
{
    private readonly InvitationTokens _tokens = new();

    [Fact]
    public void InvitationTokens_NewToken_Is32BytesBase64Url()
    {
        var token = _tokens.NewToken();

        // Base64url has no '+', '/' or padding, so the token goes into a link as it is.
        token.ShouldNotContain('+');
        token.ShouldNotContain('/');
        token.ShouldNotContain('=');
        Base64Url.DecodeFromChars(token).Length.ShouldBe(32);
    }

    [Fact]
    public void InvitationTokens_Hash_IsDeterministicSha256()
    {
        // SHA-256 of "abc", the standard test vector.
        _tokens.Hash("abc").ShouldBe("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad");
        _tokens.Hash("abc").ShouldBe(_tokens.Hash("abc"));
    }
}
