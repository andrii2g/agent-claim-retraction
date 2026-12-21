namespace AgentClaimRetraction;

public sealed class EvidenceStore
{
    private readonly HashSet<string> active = [];
    private readonly Dictionary<string, string> withdrawals = [];

    public IReadOnlyDictionary<string, string> Withdrawals => withdrawals;

    public bool IsActive(string id) => active.Contains(id);

    public void Observe(Observation observation)
    {
        if (!active.Add(observation.Id))
            throw new InvalidDataException($"{observation.Id} is already active.");

        withdrawals.Remove(observation.Id);
    }

    public void Withdraw(string id, string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
            throw new InvalidDataException($"Withdrawal of {id} needs a reason.");
        if (!active.Remove(id))
            throw new InvalidDataException($"Cannot withdraw inactive observation {id}.");

        withdrawals.Add(id, reason);
    }
}
