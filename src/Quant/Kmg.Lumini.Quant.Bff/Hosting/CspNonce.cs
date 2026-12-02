namespace Kmg.Lumini.Quant.Bff.Hosting;

/// <summary>
/// The nonce a response's Content Security Policy admits its inline scripts by: 16 random
/// bytes, base64-encoded, fresh for every request.
/// </summary>
/// <remarks>
/// A Blazor Web App renders its document per response, import map included, so a nonce costs
/// nothing here, where Platform's static <c>index.html</c> has to be admitted by hash. A nonce
/// is only worth anything while an attacker cannot predict it: never reuse one across
/// responses, and never cache a page that carries one.
/// </remarks>
public static class CspNonce
{
    /// <summary>The <see cref="HttpContext.Items"/> key the request's nonce is stored under.</summary>
    public const string ItemsKey = "Kmg.Lumini.Quant.Bff.CspNonce";

    /// <summary>The number of random bytes in a nonce: 128 bits, as the CSP spec recommends.</summary>
    public const int ByteCount = 16;

    /// <summary>
    /// A nonce from <paramref name="fill"/>, which writes <see cref="ByteCount"/> bytes into the
    /// span it is given; production passes <see cref="System.Security.Cryptography.RandomNumberGenerator.Fill"/>.
    /// </summary>
    public static string Create(Action<Span<byte>> fill)
    {
        Span<byte> bytes = stackalloc byte[ByteCount];
        fill(bytes);
        return Convert.ToBase64String(bytes);
    }
}
