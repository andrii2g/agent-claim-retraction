using System.Runtime.CompilerServices;
using System.Text;
using AgentClaimRetraction;

int failures = 0;

Run("Withdrawing the only source preserves the reason and removes support", () =>
{
    var evidence = Observe("O1");
    Check(Evaluate(evidence, ["O1"]).IsSupported);

    evidence.Withdraw("O1", "Outdated booking");
    Check(!evidence.IsActive("O1"));
    Check(evidence.Withdrawals["O1"] == "Outdated booking");
    Check(!Evaluate(evidence, ["O1"]).IsSupported);
});

Run("All observations in one set are required", () =>
{
    var evidence = Observe("O1", "O2", "O3");
    evidence.Withdraw("O3", "Unrelated change");
    Check(Evaluate(evidence, ["O1", "O2"]).IsSupported);

    evidence.Withdraw("O1", "Outdated booking");
    var decision = Evaluate(evidence, ["O1", "O2"]);
    Check(!decision.IsSupported);
    Check(decision.Sets.Single().Missing.SequenceEqual(["O1"]));
});

Run("Independent support survives until the last alternative is withdrawn", () =>
{
    var evidence = Observe("O1", "O2");
    evidence.Withdraw("O1", "Outdated booking");
    var decision = Evaluate(evidence, ["O1"], ["O2"]);
    Check(decision.IsSupported);
    Check(!decision.Sets[0].IsComplete);
    Check(decision.Sets[1].IsComplete);

    evidence.Withdraw("O2", "Instructor unavailable");
    Check(!Evaluate(evidence, ["O1"], ["O2"]).IsSupported);
});

Run("Partial alternatives cannot be combined into one complete set", () =>
{
    var evidence = Observe("O1", "O2", "O3", "O4");
    evidence.Withdraw("O1", "Outdated booking");
    Check(Evaluate(evidence, ["O1", "O2"], ["O3", "O4"]).IsSupported);

    evidence.Withdraw("O4", "Outdated schedule");
    var decision = Evaluate(evidence, ["O1", "O2"], ["O3", "O4"]);
    Check(!decision.IsSupported);
    Check(decision.Sets[0].Missing.SequenceEqual(["O1"]));
    Check(decision.Sets[1].Missing.SequenceEqual(["O4"]));
});

Run("A valid support set loads", () => LoadScenario("[[\"O1\"]]"));
foreach (var sets in new[] { "[]", "[[]]", "[[\"O1\"],[\"unknown\"]]" })
{
    Run($"Invalid support sets are rejected ({sets})", () =>
    {
        try { LoadScenario(sets); }
        catch (InvalidDataException) { return; }
        throw new InvalidOperationException("Expected InvalidDataException");
    });
}

return failures == 0 ? 0 : 1;

void Run(string name, Action test)
{
    try
    {
        test();
        Console.WriteLine($"PASS  {name}");
    }
    catch (Exception error)
    {
        failures++;
        Console.Error.WriteLine($"FAIL  {name} — {error.Message}");
    }
}

static void Check(bool condition, [CallerArgumentExpression(nameof(condition))] string? expression = null)
{
    if (!condition)
        throw new InvalidOperationException($"Expected {expression}");
}

static EvidenceStore Observe(params string[] ids)
{
    var evidence = new EvidenceStore();
    foreach (var id in ids)
        evidence.Observe(new Observation(id, $"Observation {id}", "Observer"));
    return evidence;
}

static ClaimDecision Evaluate(EvidenceStore evidence, params string[][] sets) =>
    SupportEvaluator.Evaluate(new Claim("C1", "Example claim", sets), evidence);

static void LoadScenario(string sets)
{
    var json = $$"""
        {
          "title": "Workshop",
          "observations": [{ "id": "O1", "text": "Doors open at 9 AM.", "source": "Manager" }],
          "claims": [{ "id": "C1", "text": "Doors open at 9 AM.", "supportSets": {{sets}} }],
          "events": [
            { "type": "observe", "observationId": "O1" },
            { "type": "withdraw", "observationId": "O1", "reason": "Old schedule" }
          ]
        }
        """;
    using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
    Scenario.Load(stream);
}
