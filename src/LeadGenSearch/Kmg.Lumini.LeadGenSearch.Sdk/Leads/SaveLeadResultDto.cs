namespace Kmg.Lumini.LeadGenSearch.Sdk.Leads;

/// <summary>The lead a save answers with, and whether the save added it.</summary>
public record SaveLeadResultDto(Guid Id, SaveLeadOutcome Outcome);

/// <summary>What a save did.</summary>
public enum SaveLeadOutcome
{
    /// <summary>A new lead was saved.</summary>
    Added = 0,

    /// <summary>The organization already had a lead for the business; nothing changed.</summary>
    AlreadySaved = 1,
}
