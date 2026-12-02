using Kmg.Lumini.LeadGenSearch.Application.Sources;

namespace Kmg.Lumini.LeadGenSearch.Application.UnitTests.Sources;

public class BusinessSourceUnavailableExceptionTests
{
    // Spec LG-025, R1/R2: each kind has one fixed message, the status is a property and never part
    // of the message, and no inner exception crosses the adapter boundary.
    [Theory]
    [InlineData(BusinessSourceFailureKind.MissingConfiguration, null, "Places source is not configured.")]
    [InlineData(BusinessSourceFailureKind.HttpStatus, 100, "Places source returned an unsuccessful status.")]
    [InlineData(BusinessSourceFailureKind.HttpStatus, 302, "Places source returned an unsuccessful status.")]
    [InlineData(BusinessSourceFailureKind.HttpStatus, 503, "Places source returned an unsuccessful status.")]
    [InlineData(BusinessSourceFailureKind.HttpStatus, 599, "Places source returned an unsuccessful status.")]
    [InlineData(BusinessSourceFailureKind.Transport, null, "Places source transport failed.")]
    [InlineData(BusinessSourceFailureKind.RequestTimeout, null, "Places source request timed out.")]
    [InlineData(BusinessSourceFailureKind.InvalidResponse, null, "Places source response was invalid.")]
    [InlineData(BusinessSourceFailureKind.ResponseTooLarge, null, "Places source response was too large.")]
    public void BusinessSourceUnavailableException_ClassifiedFailure_ContainsOnlyFixedSafeDetails(
        BusinessSourceFailureKind kind,
        int? statusCode,
        string expectedMessage)
    {
        var exception = new BusinessSourceUnavailableException(kind, statusCode);

        exception.Message.ShouldBe(expectedMessage);
        exception.FailureKind.ShouldBe(kind);
        exception.StatusCode.ShouldBe(statusCode);
        exception.InnerException.ShouldBeNull();
        exception.Data.Count.ShouldBe(0);
        if (statusCode is not null)
        {
            exception.Message.ShouldNotContain(statusCode.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }
    }

    // Spec LG-025, R1: the existing message/inner constructor keeps its behaviour and leaves the
    // new metadata null.
    [Fact]
    public void BusinessSourceUnavailableException_LegacyConstructor_PreservesSourceCompatibility()
    {
        var inner = new InvalidOperationException("inner");

        var withInner = new BusinessSourceUnavailableException("The source failed.", inner);
        var withoutInner = new BusinessSourceUnavailableException("The source failed.");

        withInner.Message.ShouldBe("The source failed.");
        withInner.InnerException.ShouldBeSameAs(inner);
        withInner.FailureKind.ShouldBeNull();
        withInner.StatusCode.ShouldBeNull();
        withoutInner.Message.ShouldBe("The source failed.");
        withoutInner.InnerException.ShouldBeNull();
        withoutInner.FailureKind.ShouldBeNull();
        withoutInner.StatusCode.ShouldBeNull();
    }

    // Spec LG-025, Contracts: undefined kinds are refused; a status is required in 100..599 for
    // HttpStatus and refused for every other kind.
    [Theory]
    [InlineData(-1, null)]
    [InlineData(6, null)]
    [InlineData((int)BusinessSourceFailureKind.HttpStatus, null)]
    [InlineData((int)BusinessSourceFailureKind.HttpStatus, 99)]
    [InlineData((int)BusinessSourceFailureKind.HttpStatus, 600)]
    [InlineData((int)BusinessSourceFailureKind.MissingConfiguration, 500)]
    [InlineData((int)BusinessSourceFailureKind.Transport, 502)]
    [InlineData((int)BusinessSourceFailureKind.RequestTimeout, 504)]
    [InlineData((int)BusinessSourceFailureKind.InvalidResponse, 200)]
    [InlineData((int)BusinessSourceFailureKind.ResponseTooLarge, 413)]
    public void BusinessSourceUnavailableException_InvalidClassification_RejectsInvalidKindOrStatus(int kind, int? statusCode)
    {
        Should.Throw<ArgumentOutOfRangeException>(
            () => new BusinessSourceUnavailableException((BusinessSourceFailureKind)kind, statusCode));
    }
}
