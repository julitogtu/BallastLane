using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace BallastLane.Application.Common;

public static class OffsetDateTimeFormat
{
    public static bool IsValid([NotNullWhen(true)] string? value) =>
        value is not null
        && HasExplicitOffset(value)
        && DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out _);

    // DateTimeOffset.TryParse silently assumes the local offset when none is present in the
    // source text, so offset presence must be checked against the raw string, not the parsed value.
    private static bool HasExplicitOffset(string value)
    {
        var trimmed = value.Trim();

        if (trimmed.EndsWith('Z') || trimmed.EndsWith('z'))
            return true;

        if (trimmed.Length < 6)
            return false;

        var tail = trimmed[^6..];
        return (tail[0] == '+' || tail[0] == '-') && tail[3] == ':';
    }
}
