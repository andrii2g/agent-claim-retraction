using System.Text;
using AgentClaimRetraction;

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
