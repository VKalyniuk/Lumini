using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Application.Commands;
using Kmg.Lumini.BuildingBlocks.Application.Queries;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.LeadGenSearch.Application.Database;
using Kmg.Lumini.LeadGenSearch.Application.Sources;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches.Queries;
using Kmg.Lumini.LeadGenSearch.Sdk.SocialDiscovery;
using Kmg.Lumini.LeadGenSearch.Sdk.SocialDiscovery.Commands;

namespace Kmg.Lumini.LeadGenSearch.Application.SocialDiscovery;

/// <summary>
/// Looks for social profile links on the homepage of the business at a rank of a stored search,
/// once, for this request only (spec LG-014, rules 1 to 4, 10 and 11).
/// </summary>
/// <remarks>
/// <para>
/// The gate has already checked Search Write over the caller's active organization. Before
/// anything about the search is read, the caller must also be allowed to read it, asked of the
/// same gate as a <see cref="GetSearchByIdQuery"/>; the search must then belong to that active
/// organization and hold a business at the rank. The source and place id come from that stored
/// result, never from the body; the submitted website stays untrusted and is not verified to
/// belong to the business.
/// </para>
/// <para>
/// A malformed request is refused before any of this. A disabled feature, a missing website or
/// an origin outside the allowlist is answered as not checked, and a refused admission as a
/// conflict to retry later - all without fetch. The stored search is only read and no repository
/// is written: the command's commit stores nothing, and a cancelled or failed inspection
/// leaves the search, the business and every lead as they were.
/// </para>
/// </remarks>
internal sealed class DiscoverSocialProfiles(
    IRequestAuthorizer authorizer,
    IReadDb db,
    ICallerContext callerContext,
    ISourceUsagePolicy sourceUsage,
    SocialDiscoveryOptions options,
    ISocialDiscoveryAdmission admission,
    IWebsiteSocialDiscovery discovery,
    TimeProvider clock) : ICommandHandler<DiscoverSocialProfilesCommand, SocialDiscoveryDto>
{
    public const string RetryLaterMessage =
        "Too many social profile checks are under way. Try again in a minute.";

    public async Task<SocialDiscoveryDto> Handle(DiscoverSocialProfilesCommand request, CancellationToken cancellationToken)
    {
        if (request.Id == Guid.Empty)
        {
            throw new ArgumentException("Choose the search the business was found in.");
        }

        if (request.Rank < 1)
        {
            throw new ArgumentException("Choose a business by its rank in the search, starting at 1.");
        }

        var (website, origin) = ValidatedWebsite(request.WebsiteUrl);

        // The same per-request context the gate resolved null from, so both mean one organization.
        var organizationId = await callerContext.ActiveOrganizationAsync(cancellationToken)
            ?? throw new ForbiddenException("The caller has no membership in this application.");

        // Asked before the search is read, so a caller who may not read it learns nothing of it.
        await authorizer.AuthorizeAsync(new GetSearchByIdQuery { Id = request.Id }, cancellationToken);

        var searches = await db.Searches
            .Where(search => search.Id == request.Id)
            .Select(search => search.OrganizationId)
            .ToPaginatedListAsync(skip: 0, take: 1, cancellationToken);

        // The gate found the search, so a missing one was deleted after it looked.
        if (searches.Items.Count == 0)
        {
            throw new NotFoundException("The search is no longer available.");
        }

        if (searches.Items[0] != organizationId)
        {
            throw new ForbiddenException("Social profiles can only be looked for from a search of the active organization.");
        }

        var results = await db.SearchResults
            .Where(result => result.SearchId == request.Id && result.Rank == request.Rank)
            .ToPaginatedListAsync(skip: 0, take: 1, cancellationToken);

        if (results.Items.Count == 0)
        {
            throw new NotFoundException($"The search has no business at rank {request.Rank}.");
        }

        var found = results.Items[0];
        var observed = await InspectAsync(organizationId, website, origin, cancellationToken);

        return new SocialDiscoveryDto(
            request.Id,
            request.Rank,
            found.Source,
            found.SourcePlaceId,
            observed.InspectedHomepage,
            observed.CheckedAt,
            WebsiteAssociationVerified: false,
            observed.Outcome,
            observed.Reason,
            [.. observed.Platforms.Select(check => new SocialPlatformCheckDto(
                check.Platform,
                check.Status,
                [.. check.Candidates.Select(url => new SocialLinkCandidateDto(url, SocialLinkConfidence.Unverified))],
                check.Truncated))]);
    }

    /// <summary>
    /// The trimmed website and its canonical origin, or two nulls when none was submitted.
    /// </summary>
    /// <exception cref="ArgumentException">The URL is too long or has an unacceptable shape; the message never echoes it.</exception>
    private static (string? Website, string? Origin) ValidatedWebsite(string? websiteUrl)
    {
        var website = websiteUrl?.Trim();
        if (string.IsNullOrEmpty(website))
        {
            return (null, null);
        }

        if (website.Length > SocialDiscoveryInput.MaxWebsiteUrlLength)
        {
            throw new ArgumentException($"A website URL is at most {SocialDiscoveryInput.MaxWebsiteUrlLength} characters.");
        }

        return SubmittedWebsite.TryGetOrigin(website, out var origin)
            ? (website, origin)
            : throw new ArgumentException(SubmittedWebsite.InvalidUrlMessage);
    }

    private async Task<SocialDiscoveryResult> InspectAsync(
        Guid organizationId,
        string? website,
        string? origin,
        CancellationToken cancellationToken)
    {
        // Rechecked on every request: a capability the browser saw earlier confers nothing.
        if (!sourceUsage.CanDiscoverSocialProfiles)
        {
            return SocialDiscoveryResult.NotChecked(SocialDiscoveryReason.FeatureDisabled);
        }

        if (website is null || origin is null)
        {
            return SocialDiscoveryResult.NotChecked(SocialDiscoveryReason.MissingWebsite);
        }

        if (!options.AllowedOrigins.Contains(origin, StringComparer.Ordinal))
        {
            return SocialDiscoveryResult.NotChecked(SocialDiscoveryReason.OriginNotAllowed);
        }

        // The one deadline starts before admission and covers the whole inspection.
        var deadline = clock.GetUtcNow() + options.Timeout;

        using var lease = admission.TryAdmit(organizationId)
            ?? throw new BusinessRuleException(RetryLaterMessage);

        return await discovery.DiscoverAsync(SocialDiscoveryInput.Create(website, deadline), cancellationToken);
    }
}
