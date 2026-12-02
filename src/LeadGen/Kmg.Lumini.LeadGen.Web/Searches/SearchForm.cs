using Kmg.Lumini.LeadGenSearch.Sdk.Searches;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches.Commands;

namespace Kmg.Lumini.LeadGen.Web.Searches;

/// <summary>
/// The New search page's input: a query and a free-text location, validated here before
/// anything is sent (spec LG-007, R4, R18).
/// </summary>
/// <remarks>
/// A search is run, not edited, so the page offers Run search and Cancel and no Save. Both
/// fields are required and trimmed, at most <see cref="MaxLength"/> characters each. The
/// location goes to the service as the trimmed text - no country is added, nothing is
/// resolved or matched to an area; the provider interprets it (LG-DEC-20). The command names
/// no organization: the search is stored where the caller stands.
/// </remarks>
public sealed class SearchForm
{
    /// <summary>The service's own limit on each field.</summary>
    public const int MaxLength = 200;

    /// <summary>Where Cancel returns: the history.</summary>
    public const string CancelPath = SearchNavigation.List;

    /// <summary>
    /// A form filled with a stored search's query and entered location, for a rerun: only those
    /// two values, as stored - nothing else of the source, and the location is not resolved
    /// (spec LG-010, R3).
    /// </summary>
    public static SearchForm Prefilled(SearchDto source)
    {
        ArgumentNullException.ThrowIfNull(source);

        return new SearchForm { Query = source.Query, Location = source.Location };
    }

    public string Query { get; set; } = string.Empty;

    public string Location { get; set; } = string.Empty;

    /// <summary>Why the query was not accepted on the last attempt, or <c>null</c>.</summary>
    public string? QueryError { get; private set; }

    /// <summary>Why the location was not accepted on the last attempt, or <c>null</c>.</summary>
    public string? LocationError { get; private set; }

    /// <summary>
    /// The command to send, or <c>null</c> when the input is not valid - then the errors say
    /// why, and nothing is sent.
    /// </summary>
    public RunSearchCommand? ToCommand()
    {
        var query = Query.Trim();
        var location = Location.Trim();

        QueryError = Check(query, SearchMessages.QueryRequired);
        LocationError = Check(location, SearchMessages.LocationRequired);

        if (QueryError is not null || LocationError is not null)
        {
            return null;
        }

        return new RunSearchCommand { OrganizationId = null, Query = query, Location = location };
    }

    private static string? Check(string value, string required) =>
        value.Length == 0 ? required
        : value.Length > MaxLength ? SearchMessages.TooLong(MaxLength)
        : null;
}
