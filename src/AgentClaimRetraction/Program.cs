using System.Text;
using AgentClaimRetraction;
using AgentClaimRetraction.Reporting;

Console.OutputEncoding = Encoding.UTF8;
var scenario = Scenario.LoadWorkshop();
var history = SimulationRunner.Run(scenario);

Console.WriteLine(scenario.Title);
foreach (var snapshot in history)
{
    var action = snapshot.Event;
    var observation = scenario.Observations.Single(o => o.Id == action.ObservationId);
    var message = action.Type == "observe"
        ? $"recorded. {observation.Text}"
        : $"withdrawn. {action.Reason}";
    Console.WriteLine($"\n[Observer] {observation.Id} {message}");
    Console.WriteLine($"[Writer]   {snapshot.PublishedIds.Length} claims in the bulletin.");
    if (action.Type == "withdraw")
    {
        foreach (var review in snapshot.Reviews)
            Console.WriteLine($"           {review.Decision.ClaimId} {review.Status,-10} {review.Explanation}");
    }
}

Directory.CreateDirectory("output");
var reportPath = Path.GetFullPath(Path.Combine("output", "report.html"));
File.WriteAllText(reportPath, HtmlReportWriter.Render(scenario, history));
Console.WriteLine($"\nReport saved to {reportPath}");
var mapPath = Path.Combine("output", "evidence.svg");
File.WriteAllText(mapPath, EvidenceMap.Render(scenario, history[^1]) + "\n");
Console.WriteLine($"Final evidence map saved to {Path.GetFullPath(mapPath)}");
