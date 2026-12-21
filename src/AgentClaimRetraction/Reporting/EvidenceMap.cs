using System.Xml.Linq;

namespace AgentClaimRetraction.Reporting;

public static class EvidenceMap
{
    private static readonly XNamespace Svg = "http://www.w3.org/2000/svg";
    private const string Blue = "#2649ac", Rust = "#b34026", Green = "#137460", Grey = "#647184";
    private const string Ink = "#192b45", Paper = "#fffefa";

    public static string Render(Scenario scenario, BulletinSnapshot step)
    {
        const int rowHeight = 94;
        int height = 48 + rowHeight * scenario.Claims.Length;
        var links = new XElement(Svg + "g", new XAttribute("fill", "none"));
        var nodes = new XElement(Svg + "g");
        var diagram = new XElement(Svg + "svg",
            new XAttribute("viewBox", $"0 0 1080 {height}"),
            new XAttribute("role", "img"),
            new XAttribute("font-family", "Segoe UI, Arial, sans-serif"),
            new XElement(Svg + "title", $"{scenario.Title} · Evidence after {step.Event.ObservationId} was "
                + (step.Event.Type == "withdraw" ? "withdrawn" : "recorded")),
            Box(0, 0, 1080, height, Paper, Paper),
            Label(20, 30, "OBSERVATIONS", Blue, 13, true),
            Label(510, 30, "SUPPORT SETS", Blue, 13, true, true),
            Label(675, 30, "BULLETIN CLAIMS", Blue, 13, true),
            links, nodes);

        var sourceY = new Dictionary<string, int>();
        for (int i = 0; i < scenario.Observations.Length; i++)
        {
            var fact = scenario.Observations[i];
            int y = 42 + (2 * i + 1) * (height - 42) / (2 * scenario.Observations.Length);
            sourceY.Add(fact.Id, y);
            bool active = step.ActiveObservations.Contains(fact.Id);
            bool withdrawn = step.Withdrawals.ContainsKey(fact.Id);
            string state = active ? "Active" : withdrawn ? "Withdrawn" : "Pending";
            string color = active ? Blue : withdrawn ? Rust : Grey;
            nodes.Add(Box(14, y - 32, 307, 64, withdrawn ? "#fff2eb" : "#f4f6fc", color),
                Label(28, y - 7, $"{fact.Id}   ·   {state}", color, 14, true),
                Label(28, y + 16, fact.Text, Ink, 15));
        }

        for (int i = 0; i < step.Reviews.Length; i++)
        {
            var review = step.Reviews[i];
            var sets = review.Decision.Sets;
            int y = 42 + rowHeight * i + rowHeight / 2;
            var color = review.Status switch
            {
                ClaimStatus.Retained => Green,
                ClaimStatus.Published => Blue,
                ClaimStatus.Retracted => Rust,
                _ => Grey
            };
            nodes.Add(Box(660, y - 32, 406, 64, Paper, color),
                Label(675, y - 7, $"{review.Decision.ClaimId}   ·   {review.Status}", color, 14, true),
                Label(675, y + 16, scenario.Claims[i].Text, Ink, 16));

            // A separate incoming path per set makes the surviving alternative visible.
            if (sets.Length == 2)
                nodes.Add(Label(510, y + 4, "OR", Grey, 11, true, true));
            for (int j = 0; j < sets.Length; j++)
            {
                var set = sets[j];
                int setY = sets.Length == 1 ? y : y + (j == 0 ? -23 : 23);
                foreach (var id in set.Required)
                {
                    var missing = set.Missing.Contains(id);
                    var line = missing ? step.Withdrawals.ContainsKey(id) ? Rust : Grey : Blue;
                    links.Add(Path(321, sourceY[id], 447, setY, line, missing));
                }

                string tint = set.IsComplete ? Green : set.Missing.Any(step.Withdrawals.ContainsKey) ? Rust : Grey;
                links.Add(Path(573, setY, 660, y, tint, !set.IsComplete));
                nodes.Add(Box(447, setY - 14, 126, 28, set.IsComplete ? "#e8f5ef" : Paper, tint),
                    Label(510, setY + 5, string.Join(" AND ", set.Required), tint, 14, true, true));
            }
        }

        return diagram.ToString().ReplaceLineEndings("\n");
    }

    private static XElement Path(int x, int y, int endX, int endY, string color, bool dashed)
    {
        int mid = (x + endX) / 2;
        return new XElement(Svg + "path",
            new XAttribute("d", $"M{x} {y} C{mid} {y} {mid} {endY} {endX} {endY}"),
            new XAttribute("stroke", color), new XAttribute("stroke-width", 2),
            dashed ? new XAttribute("stroke-dasharray", "5 4") : null);
    }

    private static XElement Box(int x, int y, int width, int height, string fill, string stroke) =>
        new(Svg + "rect", new XAttribute("x", x), new XAttribute("y", y),
            new XAttribute("width", width), new XAttribute("height", height),
            new XAttribute("rx", 9), new XAttribute("fill", fill), new XAttribute("stroke", stroke));

    private static XElement Label(int x, int y, string text, string color, int size,
        bool bold = false, bool center = false) =>
        new(Svg + "text", new XAttribute("x", x), new XAttribute("y", y), new XAttribute("fill", color),
            new XAttribute("font-size", size), bold ? new XAttribute("font-weight", 600) : null,
            center ? new XAttribute("text-anchor", "middle") : null, text);
}
