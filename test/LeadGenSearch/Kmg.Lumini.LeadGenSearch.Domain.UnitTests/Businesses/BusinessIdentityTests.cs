using Kmg.Lumini.LeadGenSearch.Domain.Businesses;

namespace Kmg.Lumini.LeadGenSearch.Domain.UnitTests.Businesses;

public class BusinessIdentityTests
{
    [Fact]
    public void BusinessIdentity_ValidReference_KeepsInternalAndProviderIdentifiersDistinct()
    {
        // A place id that parses as a GUID must still not become the internal id.
        const string placeId = "1b4e28ba-2fa1-11d2-883f-0016d3cca427";

        var identity = BusinessIdentity.Create("Google-Places", placeId);
        var other = BusinessIdentity.Create("Google-Places", placeId);

        identity.Source.ShouldBe("Google-Places");
        identity.SourcePlaceId.ShouldBe(placeId);
        identity.Id.Value.ShouldNotBe(Guid.Empty);
        identity.Id.Value.ShouldNotBe(Guid.Parse(placeId));
        identity.Id.ShouldNotBe(other.Id);
        identity.DomainEvents.ShouldBeEmpty();
        BusinessIdentity.Create("google-places", "ChIJ-Case").SourcePlaceId.ShouldBe("ChIJ-Case");
    }

    [Theory]
    [InlineData("", "ChIJ1")]
    [InlineData("   ", "ChIJ1")]
    [InlineData(null, "ChIJ1")]
    [InlineData("google-places", "")]
    [InlineData("google-places", " \t")]
    [InlineData("google-places", null)]
    public void BusinessIdentity_BlankReference_IsRejected(string? source, string? sourcePlaceId)
    {
        Should.Throw<ArgumentException>(() => BusinessIdentity.Create(source!, sourcePlaceId!));
    }
}
