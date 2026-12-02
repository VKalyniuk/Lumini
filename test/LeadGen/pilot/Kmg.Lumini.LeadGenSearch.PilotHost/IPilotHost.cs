namespace Kmg.Lumini.LeadGenSearch.PilotHost;

/// <summary>
/// The lifecycle of the hosted production service, without its entry point type, which is
/// internal to its assembly (spec LG-020, Contracts).
/// </summary>
internal interface IPilotHost : IAsyncDisposable
{
    /// <summary>The loopback address the service listens on once started.</summary>
    Uri Address { get; }

    /// <summary>
    /// Builds and starts the service on Kestrel, then checks the environment, content root, the two
    /// scripted ports, the scenario's switches and a phase's allowances it actually resolved, then
    /// writes the call observer's first summary.
    /// </summary>
    /// <exception cref="InvalidOperationException">The running service is not the composition this host promises.</exception>
    void Start();
}
