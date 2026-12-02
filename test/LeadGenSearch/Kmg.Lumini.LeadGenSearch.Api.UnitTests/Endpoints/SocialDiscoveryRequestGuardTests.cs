using System.Net;
using Kmg.Lumini.BuildingBlocks.Api.DataBinder;
using Kmg.Lumini.BuildingBlocks.Api.Endpoints;
using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.LeadGenSearch.Api.Endpoints;
using Kmg.Lumini.LeadGenSearch.Sdk.SocialDiscovery.Commands;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Kmg.Lumini.LeadGenSearch.Api.UnitTests.Endpoints;

public class SocialDiscoveryRequestGuardTests
{
    private static readonly Guid RouteSearch = new("5e000000-0000-0000-0000-000000000001");
    private static readonly Guid BodySearch = new("5e000000-0000-0000-0000-000000000002");

    private static DefaultHttpContext Http(string query)
    {
        var services = new ServiceCollection();
        services.AddLogging();

        var http = new DefaultHttpContext { RequestServices = services.BuildServiceProvider() };
        http.Request.Method = HttpMethods.Post;
        http.Request.Path = $"/api/searches/{RouteSearch}/results/3/social-discovery";
        http.Request.QueryString = new QueryString(query);
        http.Request.RouteValues["id"] = RouteSearch.ToString();
        http.Request.RouteValues["rank"] = "3";
        return http;
    }

    private static DiscoverSocialProfilesCommand Body() =>
        new() { Id = BodySearch, Rank = 99, WebsiteUrl = "https://example.com/about" };

    /// <summary>The endpoint's filter order: the decorator outside, the guard inside it, then the handler.</summary>
    private static async Task<object?> Invoke(DefaultHttpContext http, DiscoverSocialProfilesCommand body, EndpointFilterDelegate handler)
    {
        var context = EndpointFilterInvocationContext.Create(http, body);
        var guard = new SocialDiscoveryRequestGuard();
        return await new ResponseDecorator().InvokeAsync(context, inner => guard.InvokeAsync(inner, handler));
    }

    [Fact]
    public async Task SocialDiscoveryRequestGuard_QueryWebsiteUrl_RejectsBeforeBindingAdmissionOrFetch()
    {
        foreach (var query in new[] { "?WebsiteUrl=https%3A%2F%2Fevil.example", "?id=" + BodySearch, "?" })
        {
            var http = Http(query);
            var reached = false;

            var answer = await Invoke(http, Body(), _ =>
            {
                // The binder, the mediator and so admission and fetch all run behind this point.
                reached = true;
                return ValueTask.FromResult<object?>("discovered");
            });

            reached.ShouldBeFalse();
            var failure = answer.ShouldBeOfType<Result<object>>();
            failure.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
            failure.ExceptionMessage.ShouldBe(SocialDiscoveryRequestGuard.QueryStringRefusedMessage);
            failure.ExceptionMessage!.ShouldNotContain("evil");
            http.Response.Headers.CacheControl.ToString().ShouldBe("no-store");
        }
    }

    [Fact]
    public async Task SocialDiscoveryRequestGuard_EmptyQuery_AllowsBodyBindingWithAuthoritativeRouteValues()
    {
        var http = Http(string.Empty);
        var accessor = Substitute.For<IHttpContextAccessor>();
        accessor.HttpContext.Returns(http);
        DiscoverSocialProfilesCommand? bound = null;

        var answer = await Invoke(http, Body(), async context =>
        {
            // What the mediated endpoint does with the body: the shared binder, unchanged.
            bound = await new HttpDataBinder(accessor).Bind(context.GetArgument<DiscoverSocialProfilesCommand>(0));
            return "discovered";
        });

        answer.ShouldBeOfType<Result<object>>().StatusCode.ShouldBe(HttpStatusCode.OK);
        bound.ShouldNotBeNull();
        bound.Id.ShouldBe(RouteSearch);
        bound.Rank.ShouldBe(3);
        bound.WebsiteUrl.ShouldBe("https://example.com/about");
        http.Response.Headers.CacheControl.ToString().ShouldBe("no-store");
    }
}
