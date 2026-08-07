using System.Text.Json;

namespace BallastLane.Api.Tests.TestSupport;

// ProblemDetails bodies include a per-request "traceId" that legitimately differs between any two requests; compare everything else.
public static class ProblemDetailsAssert
{
    public static void AssertEquivalentIgnoringTraceId(string expectedJson, string actualJson)
    {
        using var expectedDoc = JsonDocument.Parse(expectedJson);
        using var actualDoc = JsonDocument.Parse(actualJson);

        Assert.Equal(Normalize(expectedDoc.RootElement), Normalize(actualDoc.RootElement));
    }

    private static string Normalize(JsonElement element)
    {
        var fields = new SortedDictionary<string, string>(StringComparer.Ordinal);

        foreach (var property in element.EnumerateObject())
        {
            if (property.NameEquals("traceId"))
                continue;

            fields[property.Name] = property.Value.ToString();
        }

        return string.Join(";", fields.Select(kv => $"{kv.Key}={kv.Value}"));
    }
}
