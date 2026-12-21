namespace AgentClaimRetraction;

public sealed record BulletinSnapshot(
    ScenarioEvent Event,
    string[] ActiveObservations,
    Dictionary<string, string> Withdrawals,
    ClaimReview[] Reviews)
{
    public string[] PublishedIds => Reviews
        .Where(review => review.Decision.IsSupported)
        .Select(review => review.Decision.ClaimId)
        .ToArray();
}

public static class SimulationRunner
{
    public static BulletinSnapshot[] Run(Scenario scenario)
    {
        var evidence = new EvidenceStore();
        var observer = new ObserverAgent(scenario.Observations);
        var writer = new WriterAgent(scenario.Claims);
        var history = new List<BulletinSnapshot>();

        foreach (var action in scenario.Events)
        {
            observer.Apply(action, evidence);
            var reviews = writer.Review(evidence, history.LastOrDefault());
            var active = scenario.Observations.Select(o => o.Id).Where(evidence.IsActive).ToArray();
            history.Add(new BulletinSnapshot(action, active, new(evidence.Withdrawals), reviews));
        }

        return history.ToArray();
    }
}
