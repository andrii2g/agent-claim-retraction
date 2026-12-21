namespace AgentClaimRetraction;

public enum ClaimStatus { Pending, Published, Retained, Retracted }

public sealed record ClaimReview(ClaimDecision Decision, ClaimStatus Status, string Explanation);

internal sealed class WriterAgent(Claim[] claims)
{
    public ClaimReview[] Review(EvidenceStore evidence, BulletinSnapshot? previous)
    {
        var published = previous?.PublishedIds ?? [];
        return claims.Select(claim =>
        {
            var decision = SupportEvaluator.Evaluate(claim, evidence);
            var status = (published.Contains(claim.Id), decision.IsSupported) switch
            {
                (false, true) => ClaimStatus.Published,
                (true, true) => ClaimStatus.Retained,
                (true, false) => ClaimStatus.Retracted,
                (false, false) => ClaimStatus.Pending
            };
            return new ClaimReview(decision, status, Explain(decision, status));
        }).ToArray();
    }

    private static string Explain(ClaimDecision decision, ClaimStatus status)
    {
        var complete = decision.Sets.Where(set => set.IsComplete).ToArray();
        var missing = decision.Sets.SelectMany(set => set.Missing).Distinct().ToArray();

        if (complete.Length > 0)
        {
            var support = string.Join(" and ", complete[0].Required);
            if (complete.Length > 1)
                return "Both alternatives provide complete support.";
            if (decision.Sets.Length > 1)
                return $"The claim has independent support from {support}, even without {string.Join(", ", missing)}.";
            return complete[0].Required.Length == 1
                ? $"The claim is supported by {support}."
                : $"All required observations are active ({support}).";
        }

        if (status == ClaimStatus.Pending)
            return $"No complete support set yet. Missing observations include {string.Join(", ", missing)}.";
        if (decision.Sets.Length == 1 && decision.Sets[0].Required.Length == 1)
            return $"{missing[0]} was the only source and has been withdrawn.";
        if (decision.Sets.Length == 1)
        {
            var remaining = decision.Sets[0].Required.Except(missing);
            return $"The remaining evidence ({string.Join(", ", remaining)}) is insufficient. The claim also requires {string.Join(", ", missing)}.";
        }

        return $"Every alternative is missing evidence ({string.Join(", ", missing)}).";
    }
}
