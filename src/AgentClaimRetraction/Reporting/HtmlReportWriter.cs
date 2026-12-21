using System.Text.Json;
using System.Text.Json.Serialization;

namespace AgentClaimRetraction.Reporting;

public static class HtmlReportWriter
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter<ClaimStatus>() }
    };

    public static string Render(Scenario scenario, BulletinSnapshot[] history)
    {
        var data = JsonSerializer.Serialize(new
        {
            scenario.Title, scenario.Observations, scenario.Claims, history
        }, Options);

        // Insert data last. The default JSON encoder escapes HTML delimiters in scenario text.
        return Read("report.html")
            .Replace("/*STYLE*/", Read("report.css"))
            .Replace("<!--POTTERY-->", Read("pottery.svg"))
            .Replace("/*SCRIPT*/", Read("report.js"))
            .Replace("<!--DATA-->", data);
    }

    private static string Read(string name)
    {
        using var stream = typeof(HtmlReportWriter).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"Missing report resource '{name}'.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd().ReplaceLineEndings("\n");
    }
}
