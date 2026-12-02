using Kmg.Lumini.Platform.Bff.Auth;
using Microsoft.AspNetCore.Http;

namespace Kmg.Lumini.Platform.Bff.UnitTests.Auth;

public class BearerTokenTests
{
    private const string Token = "AAECAwQFBgcICQoLDA0ODxAREhMUFRYXGBkaGxwdHh8";

    private static HttpRequest RequestWith(string? authorization)
    {
        var context = new DefaultHttpContext();
        if (authorization is not null)
        {
            context.Request.Headers.Authorization = authorization;
        }

        return context.Request;
    }

    [Fact]
    public void BearerToken_Read_WhenNoAuthorizationHeader_ReturnsNull()
    {
        BearerToken.Read(RequestWith(null)).ShouldBeNull();
    }

    [Theory]
    [InlineData("Basic dXNlcjpwYXNz")]
    [InlineData("Bearer2 " + Token)]
    [InlineData(Token)]
    public void BearerToken_Read_WhenSchemeIsNotBearer_ReturnsNull(string header)
    {
        BearerToken.Read(RequestWith(header)).ShouldBeNull();
    }

    [Theory]
    [InlineData("Bearer")]
    [InlineData("Bearer ")]
    [InlineData("Bearer    ")]
    public void BearerToken_Read_WhenBearerHasNoParameter_ReturnsNull(string header)
    {
        BearerToken.Read(RequestWith(header)).ShouldBeNull();
    }

    [Theory]
    [InlineData("bearer")]
    [InlineData("BEARER")]
    [InlineData("bEaReR")]
    public void BearerToken_Read_WhenSchemeDiffersOnlyInCase_ReturnsTheParameter(string scheme)
    {
        // RFC 9110 makes the scheme case-insensitive; refusing a client over it would be
        // refusing a correct request.
        BearerToken.Read(RequestWith($"{scheme} {Token}")).ShouldBe(Token);
    }

    [Fact]
    public void BearerToken_Read_WhenWellFormed_ReturnsTheParameterUnchanged()
    {
        // Verbatim, including case: the token is compared by hash, so any change to it is a
        // different token.
        BearerToken.Read(RequestWith($"Bearer {Token}")).ShouldBe(Token);
    }
}
