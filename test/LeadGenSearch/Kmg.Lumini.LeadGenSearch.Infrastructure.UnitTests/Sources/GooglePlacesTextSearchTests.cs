using System.Net;
using System.Text;
using System.Text.Json;
using Kmg.Lumini.LeadGenSearch.Application.Sources;
using Kmg.Lumini.LeadGenSearch.Infrastructure.Sources;
using Kmg.Lumini.LeadGenSearch.Infrastructure.UnitTests.TestDoubles;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches;
using Microsoft.Extensions.Logging;

namespace Kmg.Lumini.LeadGenSearch.Infrastructure.UnitTests.Sources;

// Spec LG-005, rules 5, 6 and 14: one POST per page, the key in its header only, one field mask,
// absent fields left absent, every failure but the caller's cancellation a source failure.
public sealed class GooglePlacesTextSearchTests
{
    private const string Key = "test-key-0123";

    private static readonly BusinessSourceQuery Query = new("bakery in Amsterdam", 20);

    private readonly CapturingLoggerProvider _logs = new();

    private readonly ManualClock _clock = new(new DateTimeOffset(2026, 11, 8, 12, 0, 0, TimeSpan.Zero));

    private GooglePlacesTextSearch Source(ScriptedHandler handler, string apiKey = Key, int maxResponseBytes = PlacesOptions.DefaultMaxResponseBytes) =>
        new(
            new HttpClient(handler) { BaseAddress = new Uri("https://places.googleapis.com/") },
            new PlacesOptions { ApiKey = apiKey, MaxResponseBytes = maxResponseBytes },
            _clock,
            _logs.CreateLogger<GooglePlacesTextSearch>());

    private static ScriptedHandler Answering(string json, HttpStatusCode status = HttpStatusCode.OK) =>
        new(_ => new HttpResponseMessage(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") });

    private static JsonElement Body(ScriptedHandler.SentRequest request) => JsonDocument.Parse(request.Body).RootElement;

    [Fact]
    public async Task Search_Request_CarriesKeyHeaderMaskAndTextQuery()
    {
        var handler = Answering("""{"places":[]}""");

        await Source(handler).SearchAsync(Query, null, TestContext.Current.CancellationToken);

        var sent = handler.Sent.ShouldHaveSingleItem();
        sent.Method.ShouldBe(HttpMethod.Post);
        sent.Uri.ToString().ShouldBe("https://places.googleapis.com/v1/places:searchText");
        sent.Headers["X-Goog-Api-Key"].ShouldBe(Key);
        sent.Headers["X-Goog-FieldMask"].ShouldBe(GooglePlacesTextSearch.FieldMask);
        GooglePlacesTextSearch.FieldMask.Split(',').ShouldContain("places.id");
        GooglePlacesTextSearch.FieldMask.Split(',').ShouldContain("nextPageToken");

        var body = Body(sent);
        body.GetProperty("textQuery").GetString().ShouldBe("bakery in Amsterdam");
        body.GetProperty("pageSize").GetInt32().ShouldBe(20);
        body.TryGetProperty("pageToken", out _).ShouldBeFalse();
        body.EnumerateObject().Select(property => property.Name)
            .ShouldBe(["textQuery", "pageSize"], ignoreOrder: true);
    }

    [Fact]
    public async Task Search_KeyNeverInTheUrl()
    {
        var handler = Answering("""{"places":[]}""");

        await Source(handler).SearchAsync(Query, "next-token", TestContext.Current.CancellationToken);

        var sent = handler.Sent.ShouldHaveSingleItem();
        sent.Uri.ToString().ShouldNotContain(Key);
        sent.Body.ShouldNotContain(Key);
    }

    [Fact]
    public async Task Search_Json_MapsPresentFieldsAndLeavesAbsentOnesNull()
    {
        var handler = Answering(
            """
            {
              "places": [
                {
                  "id": "place-1",
                  "displayName": { "text": "Bakker Bart", "languageCode": "nl" },
                  "primaryTypeDisplayName": { "text": "Bakery" },
                  "formattedAddress": "Damrak 1, Amsterdam",
                  "internationalPhoneNumber": "+31 20 123 4567",
                  "websiteUri": "https://bart.example/",
                  "googleMapsUri": "https://maps.google.com/?cid=1",
                  "rating": 4.6,
                  "userRatingCount": 312,
                  "businessStatus": "OPERATIONAL"
                },
                {
                  "id": "place-2",
                  "displayName": { "text": "Corner Bakery" },
                  "websiteUri": ""
                }
              ]
            }
            """);

        var page = await Source(handler).SearchAsync(Query, null, TestContext.Current.CancellationToken);

        page.Businesses.Count.ShouldBe(2);

        var full = page.Businesses[0];
        full.Rank.ShouldBe(1);
        full.SourcePlaceId.ShouldBe("place-1");
        full.Name.ShouldBe("Bakker Bart");
        full.Category.ShouldBe("Bakery");
        full.Address.ShouldBe("Damrak 1, Amsterdam");
        full.Phone.ShouldBe("+31 20 123 4567");
        full.WebsiteUrl.ShouldBe("https://bart.example/");
        full.MapsUrl.ShouldBe("https://maps.google.com/?cid=1");
        full.Rating.ShouldBe(4.6);
        full.ReviewCount.ShouldBe(312);
        full.BusinessStatus.ShouldBe("OPERATIONAL");

        var sparse = page.Businesses[1];
        sparse.Rank.ShouldBe(2);
        sparse.SourcePlaceId.ShouldBe("place-2");
        sparse.Name.ShouldBe("Corner Bakery");
        sparse.Category.ShouldBeNull();
        sparse.Address.ShouldBeNull();
        sparse.Phone.ShouldBeNull();
        sparse.WebsiteUrl.ShouldBeNull();
        sparse.MapsUrl.ShouldBeNull();
        sparse.Rating.ShouldBeNull();
        sparse.ReviewCount.ShouldBeNull();
        sparse.BusinessStatus.ShouldBeNull();

        page.NextPageToken.ShouldBeNull();
    }

    [Fact]
    public async Task Search_NextPageToken_IsReturned()
    {
        var handler = Answering("""{"places":[{"id":"place-1","displayName":{"text":"A"}}],"nextPageToken":"page-2-token"}""");

        var page = await Source(handler).SearchAsync(Query, null, TestContext.Current.CancellationToken);

        page.NextPageToken.ShouldBe("page-2-token");
    }

    [Fact]
    public async Task Search_NextPage_SendsTheSameTextQueryAndThePageToken()
    {
        var handler = Answering("""{"places":[]}""");
        var source = Source(handler);

        await source.SearchAsync(Query, null, TestContext.Current.CancellationToken);
        await source.SearchAsync(Query, "page-2-token", TestContext.Current.CancellationToken);

        handler.Sent.Count.ShouldBe(2);
        var first = handler.Sent[0];
        var second = handler.Sent[1];

        second.Uri.ShouldBe(first.Uri);
        second.Headers["X-Goog-Api-Key"].ShouldBe(first.Headers["X-Goog-Api-Key"]);
        second.Headers["X-Goog-FieldMask"].ShouldBe(first.Headers["X-Goog-FieldMask"]);

        var body = Body(second);
        body.GetProperty("textQuery").GetString().ShouldBe("bakery in Amsterdam");
        body.GetProperty("pageSize").GetInt32().ShouldBe(20);
        body.GetProperty("pageToken").GetString().ShouldBe("page-2-token");
    }

    [Theory]
    [InlineData("403", LogLevel.Error)]
    [InlineData("400", LogLevel.Error)]
    [InlineData("429", LogLevel.Warning)]
    [InlineData("500", LogLevel.Warning)]
    [InlineData("503", LogLevel.Warning)]
    [InlineData("transport", LogLevel.Warning)]
    [InlineData("timeout", LogLevel.Warning)]
    [InlineData("not-json", LogLevel.Warning)]
    public async Task Search_Non2xxOrTransportOrTimeout_ThrowsSourceUnavailable(string failure, LogLevel expectedLevel)
    {
        const string secretBody = "secret-error-body";
        var handler = new ScriptedHandler(_ => failure switch
        {
            "transport" => throw new HttpRequestException("Connection refused."),

            // What HttpClient throws when its own Timeout passes: the caller's token is not cancelled.
            "timeout" => throw new TaskCanceledException("Timed out.", new TimeoutException()),
            "not-json" => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("<html>") },
            _ => new HttpResponseMessage((HttpStatusCode)int.Parse(failure)) { Content = new StringContent(secretBody) },
        });

        var exception = await Should.ThrowAsync<BusinessSourceUnavailableException>(
            () => Source(handler).SearchAsync(Query, null, TestContext.Current.CancellationToken));

        exception.Message.ShouldNotContain(Key);
        exception.Message.ShouldNotContain(secretBody);
        var entry = _logs.Entries.ShouldHaveSingleItem();
        entry.Level.ShouldBe(expectedLevel);
        entry.Message.ShouldNotContain(Key);
        entry.Message.ShouldNotContain(secretBody);
    }

    [Fact]
    public async Task GooglePlacesTextSearch_AttributionField_RequestsAndMapsEveryEntry()
    {
        var handler = Answering(
            """
            {
              "places": [
                {
                  "id": "place-1",
                  "displayName": { "text": "Bakker Bart" },
                  "attributions": [
                    { "provider": "Provider One", "providerUri": "https://one.example/" },
                    { "provider": "Provider Two" },
                    { "providerUri": "https://nameless.example/" }
                  ]
                },
                {
                  "id": "place-2",
                  "displayName": { "text": "Corner Bakery" },
                  "attributions": [
                    { "provider": "Provider Three", "providerUri": "https://three.example/" }
                  ]
                }
              ]
            }
            """);

        var page = await Source(handler).SearchAsync(Query, null, TestContext.Current.CancellationToken);

        GooglePlacesTextSearch.FieldMask.Split(',').ShouldContain("places.attributions");
        handler.Sent.ShouldHaveSingleItem().Headers["X-Goog-FieldMask"].ShouldContain("places.attributions");

        // Every entry, in order, with its own place; a nameless one is kept for the client to judge.
        page.Businesses[0].Attributions.ShouldNotBeNull().ShouldBe(
        [
            new PlaceAttributionDto("Provider One", "https://one.example/"),
            new PlaceAttributionDto("Provider Two", null),
            new PlaceAttributionDto(string.Empty, "https://nameless.example/"),
        ]);
        page.Businesses[1].Attributions.ShouldNotBeNull().ShouldBe(
            [new PlaceAttributionDto("Provider Three", "https://three.example/")]);
    }

    [Theory]
    [InlineData("""{"id":"place-1","displayName":{"text":"A"}}""")]
    [InlineData("""{"id":"place-1","displayName":{"text":"A"},"attributions":[]}""")]
    public async Task GooglePlacesTextSearch_AttributionAbsent_SetsCheckedEmptyCollection(string place)
    {
        var handler = Answering($$"""{"places":[{{place}}]}""");

        var page = await Source(handler).SearchAsync(Query, null, TestContext.Current.CancellationToken);

        page.Businesses.ShouldHaveSingleItem().Attributions.ShouldNotBeNull().ShouldBeEmpty();
    }

    [Fact]
    public async Task GooglePlacesTextSearch_AttributionStrings_PreservesWithoutHtmlInterpretation()
    {
        const string provider = "<b>Tom &amp; Jerry's</b> <script>alert(1)</script>";
        const string uri = " javascript:alert('x') ";
        var handler = Answering(JsonSerializer.Serialize(new
        {
            places = new[]
            {
                new
                {
                    id = "place-1",
                    displayName = new { text = "A" },
                    attributions = new[] { new { provider, providerUri = uri } },
                },
            },
        }));

        var page = await Source(handler).SearchAsync(Query, null, TestContext.Current.CancellationToken);

        // The raw strings, neither decoded, encoded, trimmed nor repaired: the client decides.
        var attribution = page.Businesses.ShouldHaveSingleItem().Attributions.ShouldNotBeNull().ShouldHaveSingleItem();
        attribution.Provider.ShouldBe(provider);
        attribution.ProviderUri.ShouldBe(uri);
    }

    // Spec LG-021, R1 and R3: a success that is not a JSON object of the expected shape rejects the page.
    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("""[{"id":"place-1","displayName":{"text":"A"}}]""")]
    [InlineData("42")]
    [InlineData("\"places\"")]
    [InlineData("true")]
    [InlineData("""{"places":[""")]
    [InlineData("""{"places":"none"}""")]
    [InlineData("""{"places":{}}""")]
    [InlineData("""{"places":[42]}""")]
    [InlineData("""{"places":[],"nextPageToken":5}""")]
    [InlineData("""{"places":[{"id":5,"displayName":{"text":"A"}}]}""")]
    [InlineData("""{"places":[{"id":"place-1","displayName":"A"}]}""")]
    [InlineData("""{"places":[{"id":"place-1","displayName":{"text":"A"},"userRatingCount":4.5}]}""")]
    [InlineData("""{"places":[{"id":"place-1","displayName":{"text":"A"},"rating":true}]}""")]
    [InlineData("""{"places":[{"id":"place-1","displayName":{"text":"A"},"attributions":"x"}]}""")]
    public async Task SearchAsync_InvalidSuccessEnvelope_ThrowsSourceUnavailable(string json)
    {
        var handler = Answering(json);

        await Should.ThrowAsync<BusinessSourceUnavailableException>(
            () => Source(handler).SearchAsync(Query, null, TestContext.Current.CancellationToken));

        _logs.Entries.ShouldHaveSingleItem().Level.ShouldBe(LogLevel.Warning);
    }

    // Spec LG-021, R1: an object without places, or with places null, is the provider's empty page.
    [Theory]
    [InlineData("{}")]
    [InlineData("""{"places":null}""")]
    [InlineData("""{"places":[]}""")]
    [InlineData("""{"searchUri":"https://maps.example/","contextualContents":[{"x":1}]}""")]
    [InlineData("""{"places":null,"nextPageToken":null,"unknown":{"nested":[1,2,3]}}""")]
    public async Task SearchAsync_SparseEmptyObject_ReturnsEmptyPage(string json)
    {
        var handler = Answering(json);

        var page = await Source(handler).SearchAsync(Query, null, TestContext.Current.CancellationToken);

        page.Businesses.ShouldBeEmpty();
        page.NextPageToken.ShouldBeNull();
        _logs.Entries.ShouldBeEmpty();
    }

    // Spec LG-021, R2: null and unidentified entries are skipped; the siblings kept rank 1, 2, 3.
    [Fact]
    public async Task SearchAsync_NullOrUnidentifiedEntries_SkipsAndRanksValidSiblings()
    {
        var handler = Answering(
            """
            {
              "places": [
                null,
                { "id": "place-1", "displayName": { "text": "A" } },
                { "displayName": { "text": "No id" } },
                { "id": " ", "displayName": { "text": "Blank id" } },
                null,
                { "id": "place-2", "displayName": { "text": "B" } },
                { "id": "no-name" },
                { "id": "null-name", "displayName": null },
                { "id": "blank-name", "displayName": { "text": "  " } },
                { "id": "place-3", "displayName": { "text": "C" }, "unknown": true }
              ],
              "nextPageToken": "page-2-token"
            }
            """);

        var page = await Source(handler).SearchAsync(Query, null, TestContext.Current.CancellationToken);

        page.Businesses.Select(business => (business.Rank, business.SourcePlaceId, business.Name))
            .ShouldBe([(1, "place-1", "A"), (2, "place-2", "B"), (3, "place-3", "C")]);
        page.NextPageToken.ShouldBe("page-2-token");
    }

    // Spec LG-021, R2: optional fields absent or null stay null; nothing is invented for them.
    [Theory]
    [InlineData("""{"id":"place-1","displayName":{"text":"A"}}""")]
    [InlineData("""{"id":"place-1","displayName":{"text":"A"},"primaryTypeDisplayName":null,"formattedAddress":null,"internationalPhoneNumber":null,"websiteUri":null,"googleMapsUri":null,"rating":null,"userRatingCount":null,"businessStatus":null,"attributions":null}""")]
    [InlineData("""{"id":"place-1","displayName":{"text":"A"},"primaryTypeDisplayName":{}}""")]
    public async Task SearchAsync_AbsentOptionalFields_PreservesNullValues(string place)
    {
        var handler = Answering($$"""{"places":[{{place}}]}""");

        var page = await Source(handler).SearchAsync(Query, null, TestContext.Current.CancellationToken);

        var business = page.Businesses.ShouldHaveSingleItem();
        business.Rank.ShouldBe(1);
        business.SourcePlaceId.ShouldBe("place-1");
        business.Name.ShouldBe("A");
        business.Category.ShouldBeNull();
        business.Address.ShouldBeNull();
        business.Phone.ShouldBeNull();
        business.WebsiteUrl.ShouldBeNull();
        business.MapsUrl.ShouldBeNull();
        business.Rating.ShouldBeNull();
        business.ReviewCount.ShouldBeNull();
        business.BusinessStatus.ShouldBeNull();
        business.Attributions.ShouldNotBeNull().ShouldBeEmpty();
        page.NextPageToken.ShouldBeNull();
    }

    // Spec LG-021, R3: a rejected page is one request, never retried, and its body is never repeated.
    [Theory]
    [InlineData("null")]
    [InlineData("""["secret-body-0123"]""")]
    [InlineData("""{"places":"secret-body-0123"}""")]
    [InlineData("""{"places":[{"id":"place-1","displayName":{"text":"secret-body-0123"},"rating":"secret-body-0123x"}]}""")]
    [InlineData("secret-body-0123")]
    public async Task SearchAsync_ProtocolFailure_MakesOneAttemptAndExcludesBody(string json)
    {
        const string secretBody = "secret-body-0123";
        var handler = Answering(json);

        var exception = await Should.ThrowAsync<BusinessSourceUnavailableException>(
            () => Source(handler).SearchAsync(Query, null, TestContext.Current.CancellationToken));

        handler.Sent.ShouldHaveSingleItem();
        exception.ToString().ShouldNotContain(secretBody);
        exception.ToString().ShouldNotContain(Key);
        var entry = _logs.Entries.ShouldHaveSingleItem();
        entry.Message.ShouldNotContain(secretBody);
        entry.Message.ShouldNotContain(Key);
    }

    // Spec LG-021, R3 and LG-025, R2: the caller's own cancellation is not a source failure,
    // whenever it happens; it goes on unwrapped and logs no failure event.
    [Theory]
    [InlineData("before-send")]
    [InlineData("during-send")]
    [InlineData("reading-body")]
    public async Task SearchAsync_CallerCancellation_PropagatesWithoutFailureEvent(string moment)
    {
        using var caller = new CancellationTokenSource();
        if (moment == "before-send")
        {
            await caller.CancelAsync();
        }

        var handler = new ScriptedHandler(_ =>
        {
            caller.Cancel();
            return moment == "during-send"
                ? throw new OperationCanceledException(caller.Token)
                : new HttpResponseMessage(HttpStatusCode.OK) { Content = new CancellingContent(caller.Token) };
        });

        var exception = await Record.ExceptionAsync(() => Source(handler).SearchAsync(Query, null, caller.Token));

        exception.ShouldBeAssignableTo<OperationCanceledException>();
        _logs.Entries.ShouldBeEmpty();
    }

    // A body whose read honours the caller's token, as a stream from the network does.
    private sealed class CancellingContent(CancellationToken token) : HttpContent
    {
        protected override Task SerializeToStreamAsync(Stream stream, System.Net.TransportContext? context)
        {
            token.ThrowIfCancellationRequested();
            return stream.WriteAsync("{}"u8.ToArray()).AsTask();
        }

        protected override Task SerializeToStreamAsync(Stream stream, System.Net.TransportContext? context, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return SerializeToStreamAsync(stream, context);
        }

        protected override bool TryComputeLength(out long length)
        {
            length = 0;
            return false;
        }
    }

    private const int Budget = 64;

    private static ScriptedHandler Answering(ProbeContent content) =>
        new(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = content });

    // Spec LG-022, R2: a declared length over the budget refuses the answer before its body is opened.
    [Fact]
    public async Task SearchAsync_DeclaredOversize_DoesNotReadBody()
    {
        var stream = new ProbeStream("""{"places":[]}"""u8.ToArray());
        var content = new ProbeContent(stream, declaredLength: Budget + 1);

        await Should.ThrowAsync<BusinessSourceUnavailableException>(
            () => Source(Answering(content), maxResponseBytes: Budget).SearchAsync(Query, null, TestContext.Current.CancellationToken));

        content.Opened.ShouldBeFalse();
        stream.BytesRead.ShouldBe(0);
        content.Disposed.ShouldBeTrue();
    }

    // Spec LG-022, R2: an absent or understated length is only advice; an endless body is read no
    // further than the budget plus the one byte that refuses it.
    [Theory]
    [InlineData(null)]
    [InlineData(10)]
    public async Task SearchAsync_UndeclaredOrUnderstatedLength_ReadsAtMostBudgetPlusOne(int? declared)
    {
        var stream = new ProbeStream([], endless: true);
        var content = new ProbeContent(stream, declared);

        await Should.ThrowAsync<BusinessSourceUnavailableException>(
            () => Source(Answering(content), maxResponseBytes: Budget).SearchAsync(Query, null, TestContext.Current.CancellationToken));

        stream.BytesRead.ShouldBeGreaterThan(Budget);
        stream.BytesRead.ShouldBeLessThanOrEqualTo(Budget + 1);
        stream.Disposed.ShouldBeTrue();
    }

    // Spec LG-022, R2: exactly the budget is allowed.
    [Fact]
    public async Task SearchAsync_ExactBudgetValidJson_AcceptsPage()
    {
        var json = """{"places":[{"id":"place-1","displayName":{"text":"Bart"}}]}""".PadRight(Budget);
        Encoding.UTF8.GetByteCount(json).ShouldBe(Budget);
        var stream = new ProbeStream(Encoding.UTF8.GetBytes(json));
        var content = new ProbeContent(stream, declaredLength: Budget);

        var page = await Source(Answering(content), maxResponseBytes: Budget).SearchAsync(Query, null, TestContext.Current.CancellationToken);

        stream.BytesRead.ShouldBe(Budget);
        page.Businesses.ShouldHaveSingleItem().SourcePlaceId.ShouldBe("place-1");
        page.NextPageToken.ShouldBeNull();
    }

    // Spec LG-022, R3: the adapter's own deadline covers the body; when it passes, the page is the
    // source being unavailable, and the stream and the response are disposed.
    [Fact]
    public async Task SearchAsync_BodyDeadlineExpires_DisposesAndThrowsSourceUnavailable()
    {
        var stream = new ProbeStream([], blocked: true);
        var content = new ProbeContent(stream);

        var search = Source(Answering(content)).SearchAsync(Query, null, TestContext.Current.CancellationToken);
        await stream.ReadStarted.Task;
        _clock.Advance(new PlacesOptions().RequestTimeout);

        await Should.ThrowAsync<BusinessSourceUnavailableException>(() => search);
        stream.Disposed.ShouldBeTrue();
        content.Disposed.ShouldBeTrue();
    }

    // Spec LG-022, R3: the caller's cancellation during the body goes on to the caller as itself.
    [Fact]
    public async Task SearchAsync_CallerCancelsBodyRead_DisposesAndPropagates()
    {
        using var caller = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        var stream = new ProbeStream([], blocked: true);
        var content = new ProbeContent(stream);

        var search = Source(Answering(content)).SearchAsync(Query, null, caller.Token);
        await stream.ReadStarted.Task;
        await caller.CancelAsync();

        var exception = await Record.ExceptionAsync(() => search);

        exception.ShouldBeAssignableTo<OperationCanceledException>();
        stream.Disposed.ShouldBeTrue();
        content.Disposed.ShouldBeTrue();
        _logs.Entries.ShouldBeEmpty();
    }

    // Spec LG-022, R4: an oversize body is the source being unavailable after one request, and
    // nothing of it reaches the exception or the log.
    [Fact]
    public async Task SearchAsync_OversizeBody_DisposesMakesOneAttemptAndExcludesContent()
    {
        const string secretBody = "secret-body-0123";
        var json = $$"""{"places":[{"id":"{{string.Concat(Enumerable.Repeat(secretBody, 10))}}"}]}""";
        var stream = new ProbeStream(Encoding.UTF8.GetBytes(json));
        var content = new ProbeContent(stream);
        var handler = Answering(content);

        var exception = await Should.ThrowAsync<BusinessSourceUnavailableException>(
            () => Source(handler, maxResponseBytes: Budget).SearchAsync(Query, null, TestContext.Current.CancellationToken));

        handler.Sent.ShouldHaveSingleItem();
        stream.Disposed.ShouldBeTrue();
        content.Disposed.ShouldBeTrue();
        exception.ToString().ShouldNotContain(secretBody);
        exception.ToString().ShouldNotContain(Key);
        var entry = _logs.Entries.ShouldHaveSingleItem();
        entry.Message.ShouldNotContain(secretBody);
        entry.Message.ShouldNotContain(Key);
    }

    /// <summary>A body that hands out its stream as it is, saying whether it was opened and disposed.</summary>
    private sealed class ProbeContent : HttpContent
    {
        private readonly ProbeStream _stream;

        public ProbeContent(ProbeStream stream, long? declaredLength = null)
        {
            _stream = stream;
            Headers.ContentLength = declaredLength;
        }

        public bool Opened { get; private set; }

        public bool Disposed { get; private set; }

        protected override Task<Stream> CreateContentReadStreamAsync()
        {
            Opened = true;
            return Task.FromResult<Stream>(_stream);
        }

        protected override Task SerializeToStreamAsync(Stream stream, System.Net.TransportContext? context)
        {
            Opened = true;
            return _stream.CopyToAsync(stream);
        }

        protected override bool TryComputeLength(out long length)
        {
            length = 0;
            return false;
        }

        protected override void Dispose(bool disposing)
        {
            Disposed = true;
            base.Dispose(disposing);
        }
    }

    /// <summary>
    /// A body stream that counts the bytes it hands out: its given bytes, then endless filler when
    /// <c>endless</c>, or nothing at all until its reader cancels when <c>blocked</c>.
    /// </summary>
    private sealed class ProbeStream(byte[] bytes, bool endless = false, bool blocked = false) : Stream
    {
        private int _position;

        public long BytesRead { get; private set; }

        public bool Disposed { get; private set; }

        public TaskCompletionSource ReadStarted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public override bool CanRead => true;

        public override bool CanSeek => false;

        public override bool CanWrite => false;

        public override long Length => throw new NotSupportedException();

        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            ReadStarted.TrySetResult();
            if (blocked)
            {
                await Task.Delay(Timeout.Infinite, cancellationToken);
            }

            return Read(buffer.Span);
        }

        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
            ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

        public override int Read(byte[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));

        public override int Read(Span<byte> buffer)
        {
            int read;
            if (_position < bytes.Length)
            {
                read = Math.Min(buffer.Length, bytes.Length - _position);
                bytes.AsSpan(_position, read).CopyTo(buffer);
                _position += read;
            }
            else if (endless)
            {
                read = buffer.Length;
                buffer.Fill((byte)' ');
            }
            else
            {
                read = 0;
            }

            BytesRead += read;
            return read;
        }

        public override void Flush()
        {
        }

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        protected override void Dispose(bool disposing)
        {
            Disposed = true;
            base.Dispose(disposing);
        }
    }

    /// <summary>A clock that moves only when told, and fires its timers when it passes them.</summary>
    private sealed class ManualClock(DateTimeOffset now) : TimeProvider
    {
        private readonly List<ManualTimer> _timers = [];
        private DateTimeOffset _now = now;

        public override DateTimeOffset GetUtcNow() => _now;

        public override long GetTimestamp() => _now.UtcTicks;

        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            var timer = new ManualTimer(this, callback, state);
            timer.Change(dueTime, period);
            lock (_timers)
                _timers.Add(timer);
            return timer;
        }

        public void Advance(TimeSpan by)
        {
            _now += by;
            ManualTimer[] due;
            lock (_timers)
                due = [.. _timers.Where(timer => timer.Due is { } at && at <= _now)];
            foreach (var timer in due)
                timer.Fire();
        }

        private sealed class ManualTimer(ManualClock clock, TimerCallback callback, object? state) : ITimer
        {
            public DateTimeOffset? Due { get; private set; }

            public bool Change(TimeSpan dueTime, TimeSpan period)
            {
                Due = dueTime == Timeout.InfiniteTimeSpan ? null : clock._now + dueTime;
                return true;
            }

            public void Fire()
            {
                Due = null;
                callback(state);
            }

            public void Dispose() => Due = null;

            public ValueTask DisposeAsync()
            {
                Dispose();
                return ValueTask.CompletedTask;
            }
        }
    }

    // Spec LG-025, R3: the one failure event, by its id, its template and its structured values -
    // the fixed source, the kind and, for a status only, the status - with no exception and no scope.
    private CapturingLoggerProvider.Entry SingleFailureEvent(BusinessSourceFailureKind kind, int? statusCode = null)
    {
        var entry = _logs.Entries.ShouldHaveSingleItem();
        entry.EventId.Id.ShouldBe(2101);
        entry.EventId.Name.ShouldBe("ProviderRequestFailed");
        entry.Exception.ShouldBeNull();
        entry.Scopes.ShouldBeEmpty();

        var values = entry.State.Where(pair => pair.Key != "{OriginalFormat}").ToDictionary(pair => pair.Key, pair => pair.Value);
        values["Source"].ShouldBe("google-places");
        values["FailureKind"].ShouldBe(kind);
        if (statusCode is null)
        {
            entry.Template.ShouldBe("Provider request failed: {Source} {FailureKind}.");
            values.Keys.ShouldBe(["Source", "FailureKind"], ignoreOrder: true);
        }
        else
        {
            entry.Template.ShouldBe("Provider request failed: {Source} {FailureKind} {StatusCode}.");
            values.Keys.ShouldBe(["Source", "FailureKind", "StatusCode"], ignoreOrder: true);
            values["StatusCode"].ShouldBe(statusCode.Value);
        }

        return entry;
    }

    private static string FixedMessage(BusinessSourceFailureKind kind) => new BusinessSourceUnavailableException(
        kind, kind == BusinessSourceFailureKind.HttpStatus ? 500 : null).Message;

    // Spec LG-025, R1/R3: every reachable failure is one classified exception and one event.
    [Theory]
    [InlineData("missing-key", BusinessSourceFailureKind.MissingConfiguration)]
    [InlineData("status", BusinessSourceFailureKind.HttpStatus)]
    [InlineData("transport", BusinessSourceFailureKind.Transport)]
    [InlineData("timeout", BusinessSourceFailureKind.RequestTimeout)]
    [InlineData("not-json", BusinessSourceFailureKind.InvalidResponse)]
    [InlineData("json-null", BusinessSourceFailureKind.InvalidResponse)]
    [InlineData("oversize", BusinessSourceFailureKind.ResponseTooLarge)]
    public async Task SearchAsync_ExpectedFailure_EmitsOneFiniteClassifiedEvent(string failure, BusinessSourceFailureKind expected)
    {
        var handler = new ScriptedHandler(_ => failure switch
        {
            "status" => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable) { Content = new StringContent("{}") },
            "transport" => throw new HttpRequestException("Connection refused."),

            // What HttpClient throws when its own Timeout passes: the caller's token is not cancelled.
            "timeout" => throw new TaskCanceledException("Timed out.", new TimeoutException()),
            "not-json" => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("<html>") },
            "json-null" => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("null") },
            "oversize" => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(new string(' ', Budget + 1)) },
            _ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("""{"places":[]}""") },
        });
        var source = Source(handler, apiKey: failure == "missing-key" ? " " : Key, maxResponseBytes: Budget);

        var exception = await Should.ThrowAsync<BusinessSourceUnavailableException>(
            () => source.SearchAsync(Query, null, TestContext.Current.CancellationToken));

        int? statusCode = expected == BusinessSourceFailureKind.HttpStatus ? 503 : null;
        exception.FailureKind.ShouldBe(expected);
        exception.StatusCode.ShouldBe(statusCode);
        exception.Message.ShouldBe(FixedMessage(expected));
        exception.InnerException.ShouldBeNull();
        SingleFailureEvent(expected, statusCode).Level.ShouldBe(LogLevel.Warning);
    }

    // Spec LG-025, R3: the existing predicate - Warning for 429 or 5xx, Error for every other
    // unsuccessful status, 3xx included.
    [Theory]
    [InlineData(301, LogLevel.Error)]
    [InlineData(304, LogLevel.Error)]
    [InlineData(400, LogLevel.Error)]
    [InlineData(403, LogLevel.Error)]
    [InlineData(404, LogLevel.Error)]
    [InlineData(429, LogLevel.Warning)]
    [InlineData(500, LogLevel.Warning)]
    [InlineData(503, LogLevel.Warning)]
    public async Task SearchAsync_NonSuccessStatus_UsesExistingSeverityPolicy(int status, LogLevel expectedLevel)
    {
        var handler = Answering("{}", (HttpStatusCode)status);

        var exception = await Should.ThrowAsync<BusinessSourceUnavailableException>(
            () => Source(handler).SearchAsync(Query, null, TestContext.Current.CancellationToken));

        exception.FailureKind.ShouldBe(BusinessSourceFailureKind.HttpStatus);
        exception.StatusCode.ShouldBe(status);
        exception.Message.ShouldNotContain(status.ToString(System.Globalization.CultureInfo.InvariantCulture));
        SingleFailureEvent(BusinessSourceFailureKind.HttpStatus, status).Level.ShouldBe(expectedLevel);
    }

    // Spec LG-025, R2/R4: secrets in the transport's message, the parser's input, the query, the
    // key, the URL and the page token reach neither the exception graph nor any logged value.
    [Theory]
    [InlineData("transport")]
    [InlineData("invalid-json")]
    [InlineData("wrong-shape")]
    [InlineData("status")]
    public async Task SearchAsync_AdversarialExceptionAndBody_ExcludesSecretsFromExceptionGraphAndStructuredLog(string failure)
    {
        const string sentinel = "sentinel-0123";
        const string secretKey = $"key-{sentinel}";
        const string secretToken = $"token-{sentinel}";
        var secretQuery = new BusinessSourceQuery($"query-{sentinel}", 20);
        var handler = new ScriptedHandler(request => failure switch
        {
            "transport" => throw new HttpRequestException(
                $"Connection to {request.RequestUri}?key={secretKey}&pageToken={secretToken} failed: body-{sentinel}",
                new IOException($"inner-{sentinel}")),
            "invalid-json" => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent($"body-{sentinel}") },
            "wrong-shape" => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent($$"""{"places":"body-{{sentinel}}"}""") },
            _ => new HttpResponseMessage(HttpStatusCode.Forbidden)
            {
                ReasonPhrase = $"reason-{sentinel}",
                Content = new StringContent($$$"""{"error":{"message":"API key {{{secretKey}}} invalid"}}"""),
            },
        });
        var source = new GooglePlacesTextSearch(
            new HttpClient(handler) { BaseAddress = new Uri($"https://url-{sentinel}.example/") },
            new PlacesOptions { ApiKey = secretKey },
            _clock,
            _logs.CreateLogger<GooglePlacesTextSearch>());

        var exception = await Should.ThrowAsync<BusinessSourceUnavailableException>(
            () => source.SearchAsync(secretQuery, secretToken, TestContext.Current.CancellationToken));

        handler.Sent.ShouldHaveSingleItem().Body.ShouldContain(sentinel);
        exception.InnerException.ShouldBeNull();
        exception.Data.Count.ShouldBe(0);
        exception.ToString().ShouldNotContain(sentinel);

        var entry = _logs.Entries.ShouldHaveSingleItem();
        entry.Exception.ShouldBeNull();
        entry.Scopes.ShouldBeEmpty();
        _logs.Scopes.ShouldBeEmpty();
        entry.Message.ShouldNotContain(sentinel);
        foreach (var (name, value) in entry.State)
        {
            name.ShouldNotContain(sentinel);
            Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture).ShouldNotBeNull().ShouldNotContain(sentinel);
        }
    }

    // Spec LG-025, R2: an exception the adapter does not expect - a programming error - goes on as
    // itself, neither wrapped nor logged as a source failure.
    [Fact]
    public async Task SearchAsync_UnexpectedProgrammingException_RemainsVisible()
    {
        var bug = new InvalidOperationException("A programming error.");
        var handler = new ScriptedHandler(_ => throw bug);

        var exception = await Should.ThrowAsync<InvalidOperationException>(
            () => Source(handler).SearchAsync(Query, null, TestContext.Current.CancellationToken));

        exception.ShouldBeSameAs(bug);
        _logs.Entries.ShouldBeEmpty();
    }

    // Spec LG-025, R3: a page that comes back logs no failure event.
    [Fact]
    public async Task SearchAsync_Success_EmitsNoFailureEvent()
    {
        var handler = Answering("""{"places":[{"id":"place-1","displayName":{"text":"A"}}],"nextPageToken":"next"}""");

        var page = await Source(handler).SearchAsync(Query, null, TestContext.Current.CancellationToken);

        page.Businesses.ShouldHaveSingleItem();
        _logs.Entries.ShouldBeEmpty();
    }

    // Spec LG-005, rule 15 and LG-025, R3: no key, no request; the one event says why.
    [Fact]
    public async Task SearchAsync_MissingConfiguration_DoesNotSendRequest()
    {
        var handler = Answering("""{"places":[]}""");

        var exception = await Should.ThrowAsync<BusinessSourceUnavailableException>(
            () => Source(handler, apiKey: " ").SearchAsync(Query, null, TestContext.Current.CancellationToken));

        handler.Sent.ShouldBeEmpty();
        exception.FailureKind.ShouldBe(BusinessSourceFailureKind.MissingConfiguration);
        exception.StatusCode.ShouldBeNull();
        SingleFailureEvent(BusinessSourceFailureKind.MissingConfiguration).Level.ShouldBe(LogLevel.Warning);
    }
}
