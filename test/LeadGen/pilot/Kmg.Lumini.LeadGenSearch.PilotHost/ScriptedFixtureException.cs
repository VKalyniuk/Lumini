namespace Kmg.Lumini.LeadGenSearch.PilotHost;

/// <summary>
/// A pilot run asked a scripted port for something no script covers, or something tried to reach
/// a real external source. It is deliberately not a <c>BusinessSourceUnavailableException</c>: the
/// production handlers do not turn it into a partial outcome, so the request fails visibly instead
/// of passing as a scripted source failure.
/// </summary>
internal sealed class ScriptedFixtureException(string message) : InvalidOperationException(message);
