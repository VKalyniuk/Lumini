namespace Kmg.Lumini.LeadGenSearch.Application.Sources;

/// <summary>
/// Why a source adapter could not answer, as a finite classification that is safe to log
/// (spec LG-025, R1). It is internal diagnostics only: never serialized, persisted or exposed
/// through the SDK - a run still reports only the coarse SourceUnavailable reason.
/// </summary>
public enum BusinessSourceFailureKind
{
    /// <summary>No key to call the source with; no request was sent.</summary>
    MissingConfiguration = 0,

    /// <summary>The source answered with an unsuccessful HTTP status.</summary>
    HttpStatus = 1,

    /// <summary>The request failed in transport before an answer arrived.</summary>
    Transport = 2,

    /// <summary>The adapter's own request timeout elapsed; not a cancellation by the caller.</summary>
    RequestTimeout = 3,

    /// <summary>The answer could not be read as a valid page (spec LG-021).</summary>
    InvalidResponse = 4,

    /// <summary>The answer exceeded the adapter's response budget (spec LG-022).</summary>
    ResponseTooLarge = 5,
}
