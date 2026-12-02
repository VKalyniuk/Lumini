namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// The paper section of a lab (spec Q-029, DEC-216; spec Q-048, DEC-418, DEC-419; spec Q-049, DEC-420: the year,
/// a historical essay of two to three paragraphs about the paper, and the paper's citation, no
/// link), which <c>LabPaper</c> renders as the island's second root, statically and without script.
/// </summary>
/// <param name="Year">The paper's year, for example 1900.</param>
/// <param name="Paragraphs">The essay, one string per paragraph, in order.</param>
/// <param name="Citation">The paper's citation, shown as plain text, as published in every language (DEC-445).</param>
/// <param name="CitationLanguage">
/// The language code of the published work, which the citation is written in (spec Q-060, R9;
/// DEC-445): <c>"en"</c>, or <c>"la"</c> for LAB02 and LAB03 and <c>"fr"</c> for LAB08. <c>LabPaper</c>
/// marks the whole citation with it whenever it differs from the page's language.
/// </param>
public sealed record LabPaperEntry(int Year, IReadOnlyList<string> Paragraphs, string Citation, string CitationLanguage = "en");
