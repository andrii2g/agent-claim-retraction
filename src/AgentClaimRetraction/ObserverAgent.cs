namespace AgentClaimRetraction;

internal sealed class ObserverAgent(Observation[] observations)
{
    private readonly Dictionary<string, Observation> byId = observations.ToDictionary(o => o.Id);

    public void Apply(ScenarioEvent action, EvidenceStore evidence)
    {
        switch (action.Type)
        {
            case "observe":
                evidence.Observe(byId[action.ObservationId]);
                break;
            case "withdraw":
                evidence.Withdraw(action.ObservationId, action.Reason!);
                break;
            default:
                throw new InvalidDataException($"Unknown event type '{action.Type}'.");
        }
    }
}
