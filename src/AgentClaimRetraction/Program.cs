using AgentClaimRetraction;

var scenario = Scenario.LoadWorkshop();
Console.WriteLine(scenario.Title);
Console.WriteLine($"{scenario.Observations.Length} observations, {scenario.Claims.Length} claims, {scenario.Events.Length} events");
