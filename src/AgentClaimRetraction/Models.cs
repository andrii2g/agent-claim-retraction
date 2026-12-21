namespace AgentClaimRetraction;

public sealed record Observation(string Id, string Text, string Source);

// Each inner array is one sufficient set. Every member of that set is required.
public sealed record Claim(string Id, string Text, string[][] SupportSets);

public sealed record ScenarioEvent(string Type, string ObservationId, string? Reason = null);
