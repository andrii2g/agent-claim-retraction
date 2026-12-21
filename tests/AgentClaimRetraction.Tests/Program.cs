using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;
using AgentClaimRetraction;
using AgentClaimRetraction.Reporting;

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

Run("The workshop retracts only C1 and C2 and preserves the earlier bulletin", () =>
{
    var history = SimulationRunner.Run(Scenario.LoadWorkshop());
    Check(history.Length == 5);
    Check(history[0].PublishedIds.SequenceEqual(["C1", "C3"]));
    Check(history[0].Reviews[1].Status == ClaimStatus.Pending);
    var before = history[^2];
    var after = history[^1];
    Check(before.PublishedIds.SequenceEqual(["C1", "C2", "C3", "C4", "C5"]));
    Check(before.ActiveObservations.Contains("O1") && before.Withdrawals.Count == 0);
    Check(before.Reviews[2].Decision.Sets.All(set => set.IsComplete));
    Check(after.Withdrawals["O1"] == after.Event.Reason);
    Check(after.ActiveObservations.Contains("O3"));
    Check(after.Reviews[1].Decision.Sets.Single().Missing.SequenceEqual(["O1"]));
    Check(after.PublishedIds.SequenceEqual(["C3", "C4", "C5"]));
    Check(after.Reviews.Select(r => r.Status).SequenceEqual([
        ClaimStatus.Retracted, ClaimStatus.Retracted,
        ClaimStatus.Retained, ClaimStatus.Retained, ClaimStatus.Retained]));
    Check(after.Reviews[2].Decision.Sets.Single(s => s.IsComplete).Required.SequenceEqual(["O2"]));
    Check(after.Reviews.All(r => !string.IsNullOrWhiteSpace(r.Explanation)));
});

Run("Withdrawing Leo's confirmation as well leaves only the opening time", () =>
{
    var workshop = Scenario.LoadWorkshop();
    var extra = new ScenarioEvent("withdraw", "O2", "Leo’s confirmation belongs to a different workshop.");
    var history = SimulationRunner.Run(workshop with { Events = [.. workshop.Events, extra] });
    Check(history[^1].PublishedIds.SequenceEqual(["C5"]));
    Check(history[^1].Reviews[2].Status == ClaimStatus.Retracted);
    Check(history[^1].Reviews[3].Status == ClaimStatus.Retracted);
});

Run("Replaying the same scenario yields identical decisions", () =>
{
    var scenario = Scenario.LoadWorkshop();
    string Replay() => JsonSerializer.Serialize(SimulationRunner.Run(scenario));
    Check(Replay() == Replay());
});

Run("An observation cannot be withdrawn before it is reported", () =>
{
    var scenario = Scenario.LoadWorkshop();
    try { SimulationRunner.Run(scenario with { Events = [scenario.Events[^1]] }); }
    catch (InvalidDataException) { return; }
    throw new InvalidOperationException("Expected InvalidDataException");
});

Run("The standalone report embeds every step and treats scenario text as data", () =>
{
    var scenario = Scenario.LoadWorkshop() with { Title = "Clay & </script><b>glaze</b>" };
    var html = HtmlReportWriter.Render(scenario, SimulationRunner.Run(scenario));
    Check(!html.Contains(scenario.Title));
    Check(!html.Contains("<script src") && !html.Contains("<link "));
    Check(html.Contains("function render()") && html.Contains("class=\"pottery\""));
    const string marker = "<script id=\"data\" type=\"application/json\">";
    var payload = html.Split(marker)[1].Split("</script>")[0];
    using var data = JsonDocument.Parse(payload);
    Check(data.RootElement.GetProperty("title").GetString() == scenario.Title);
    var steps = data.RootElement.GetProperty("history");
    Check(steps.GetArrayLength() == 5);
    Check(steps[3].GetProperty("publishedIds").GetArrayLength() == 5);
    Check(steps[4].GetProperty("publishedIds").GetArrayLength() == 3);
    Check(steps[4].GetProperty("reviews")[2].GetProperty("status").GetString() == "Retained");
});

Run("Each replay step includes its own evidence diagram", () =>
{
    var scenario = Scenario.LoadWorkshop();
    var history = SimulationRunner.Run(scenario);
    var html = HtmlReportWriter.Render(scenario, history);
    var diagrams = history.Select(step => EvidenceMap.Render(scenario, step)).ToArray();
    Check(diagrams.All(html.Contains));
    XNamespace svg = "http://www.w3.org/2000/svg";
    var before = XElement.Parse(diagrams[^2]);
    var after = XElement.Parse(diagrams[^1]);
    Check(!before.Descendants(svg + "path").Any(path => path.Attribute("stroke-dasharray") != null));
    Check(after.Descendants(svg + "path").Count(path => path.Attribute("stroke-dasharray") != null) == 6);
    Check(after.Value.Contains("O1 AND O3"));
    Check(after.Value.Contains("C3   ·   Retained"));
});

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
