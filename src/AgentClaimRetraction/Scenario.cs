using System.Text.Json;

namespace AgentClaimRetraction;

public sealed record Scenario(
    string Title, Observation[] Observations, Claim[] Claims, ScenarioEvent[] Events)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true
    };

    public static Scenario LoadWorkshop()
    {
        using var stream = typeof(Scenario).Assembly.GetManifestResourceStream("pottery-workshop.json")!;
        return Load(stream);
    }

    public static Scenario Load(Stream stream)
    {
        try
        {
            var scenario = JsonSerializer.Deserialize<Scenario>(stream, JsonOptions)
                ?? throw new InvalidDataException("Expected a scenario.");
            scenario.Validate();
            return scenario;
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException($"Invalid scenario JSON. {ex.Message}", ex);
        }
    }

    private void Validate()
    {
        if (string.IsNullOrWhiteSpace(Title) || Observations.Length == 0 || Claims.Length == 0 || Events.Length == 0)
            throw new InvalidDataException("A scenario needs a title, observations, claims and events.");

        var observations = new HashSet<string>();
        foreach (var observation in Observations)
        {
            if (observation is null || string.IsNullOrWhiteSpace(observation.Id)
                || string.IsNullOrWhiteSpace(observation.Text) || string.IsNullOrWhiteSpace(observation.Source)
                || !observations.Add(observation.Id))
                throw new InvalidDataException("Each observation needs a unique ID, text and source.");
        }

        var claims = new HashSet<string>();
        foreach (var claim in Claims)
        {
            if (claim is null || string.IsNullOrWhiteSpace(claim.Id)
                || string.IsNullOrWhiteSpace(claim.Text) || !claims.Add(claim.Id))
                throw new InvalidDataException("Each claim needs a unique ID and text.");

            if (claim.SupportSets.Length is < 1 or > 2)
                throw new InvalidDataException($"{claim.Id} needs one or two support sets.");

            foreach (var set in claim.SupportSets)
            {
                if (set is null || set.Length == 0 || !set.All(observations.Contains))
                    throw new InvalidDataException($"{claim.Id} has an empty set or an unknown observation.");
            }
        }

        foreach (var action in Events)
        {
            if (action is null || !observations.Contains(action.ObservationId))
                throw new InvalidDataException("Event refers to an unknown observation.");
            if (action.Type is not ("observe" or "withdraw"))
                throw new InvalidDataException($"Unknown event type '{action.Type}'.");
            if (action.Type == "withdraw" && string.IsNullOrWhiteSpace(action.Reason))
                throw new InvalidDataException($"Withdrawal of {action.ObservationId} needs a reason.");
        }
    }
}
