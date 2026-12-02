namespace Kmg.Lumini.LeadGenSearch.Application.Sources;

/// <summary>What a search asks its source, the same for every page.</summary>
/// <param name="TextQuery">The text the source reads: <c>"&lt;Query&gt; in &lt;Location&gt;"</c>, with no bias or region.</param>
/// <param name="PageSize">The most businesses one page holds.</param>
public sealed record BusinessSourceQuery(string TextQuery, int PageSize);
