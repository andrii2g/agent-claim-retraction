namespace AgentClaimRetraction;

public sealed record SupportSetDecision(string[] Required, string[] Missing)
{
    public bool IsComplete => Required.Length > 0 && Missing.Length == 0;
}

public sealed record ClaimDecision(string ClaimId, SupportSetDecision[] Sets)
{
    public bool IsSupported => Sets.Any(set => set.IsComplete);
}

public static class SupportEvaluator
{
    public static ClaimDecision Evaluate(Claim claim, EvidenceStore evidence)
    {
        // Keep the missing members of each alternative separate for the Writer's explanation.
        var sets = claim.SupportSets.Select(set => new SupportSetDecision(
            set, set.Where(id => !evidence.IsActive(id)).ToArray()));
        return new ClaimDecision(claim.Id, sets.ToArray());
    }
}
