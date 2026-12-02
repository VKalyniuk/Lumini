namespace Kmg.Lumini.LeadGenSearch.Application.Sources;

/// <summary>
/// The source failed or could not be reached: a transport error, an answer other than 2xx, a
/// request that timed out, or no key to call it with (spec LG-005, rule 6). Its message never
/// carries the key or the answer's body.
/// </summary>
/// <remarks>
/// The classified constructor (spec LG-025, R1/R2) carries only a fixed message chosen by the
/// <see cref="FailureKind"/>, an optional numeric <see cref="StatusCode"/> and no inner
/// exception, so nothing from the transport, the parser or the provider crosses the adapter
/// boundary. The legacy constructor stays for source compatibility and leaves both null; it makes
/// no claim that the message or inner exception it is given is safe.
/// </remarks>
public sealed class BusinessSourceUnavailableException : Exception
{
    public BusinessSourceUnavailableException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }

    public BusinessSourceUnavailableException(BusinessSourceFailureKind failureKind, int? statusCode = null)
        : base(MessageFor(failureKind, statusCode))
    {
        FailureKind = failureKind;
        StatusCode = statusCode;
    }

    /// <summary>The classification, or null when the legacy constructor was used.</summary>
    public BusinessSourceFailureKind? FailureKind { get; }

    /// <summary>The HTTP status, set only for <see cref="BusinessSourceFailureKind.HttpStatus"/>.</summary>
    public int? StatusCode { get; }

    // Validates the classification and picks its fixed message; the status is never part of it.
    private static string MessageFor(BusinessSourceFailureKind failureKind, int? statusCode)
    {
        var message = failureKind switch
        {
            BusinessSourceFailureKind.MissingConfiguration => "Places source is not configured.",
            BusinessSourceFailureKind.HttpStatus => "Places source returned an unsuccessful status.",
            BusinessSourceFailureKind.Transport => "Places source transport failed.",
            BusinessSourceFailureKind.RequestTimeout => "Places source request timed out.",
            BusinessSourceFailureKind.InvalidResponse => "Places source response was invalid.",
            BusinessSourceFailureKind.ResponseTooLarge => "Places source response was too large.",
            _ => throw new ArgumentOutOfRangeException(nameof(failureKind), "Unknown source failure kind."),
        };

        if (failureKind == BusinessSourceFailureKind.HttpStatus)
        {
            if (statusCode is not (>= 100 and <= 599))
            {
                throw new ArgumentOutOfRangeException(nameof(statusCode), "An HTTP status failure needs a status in 100..599.");
            }
        }
        else if (statusCode is not null)
        {
            throw new ArgumentOutOfRangeException(nameof(statusCode), "Only an HTTP status failure carries a status.");
        }

        return message;
    }
}
