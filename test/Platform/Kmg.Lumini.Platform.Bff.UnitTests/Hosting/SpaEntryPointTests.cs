using Kmg.Lumini.Platform.Bff.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.FileProviders;

namespace Kmg.Lumini.Platform.Bff.UnitTests.Hosting;

public class SpaEntryPointTests
{
    [Fact]
    public void Options_OnPrepareResponse_TellsTheBrowserToRevalidate()
    {
        // A stale index.html names fingerprinted files a new build has removed, and the client
        // never starts. Without a Cache-Control the browser is free to reuse it unasked.
        var context = new DefaultHttpContext();

        SpaEntryPoint.Options().OnPrepareResponse(new StaticFileResponseContext(context, Substitute.For<IFileInfo>()));

        context.Response.Headers.CacheControl.ToString().ShouldBe("no-cache");
    }
}
