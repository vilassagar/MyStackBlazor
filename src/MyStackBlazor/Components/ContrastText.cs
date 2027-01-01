using System.Globalization;

namespace MyStackBlazor;

/// <summary>
/// Picks black or white text for a background colour chosen at run time (calendar and scheduler items),
/// so the text always meets the 4.5:1 contrast of WCAG 1.4.3. Linked into MyStackBlazor.Calendar.
/// </summary>
internal static class ContrastText
{
    // Full class names are spelled out so Tailwind can find them.
    private const string Light = "text-white";
    private const string Dark = "text-black";

    /// <summary>
    /// The text class for a "#rgb", "#rrggbb" or "rgb(r,g,b)" background. White when it is readable, otherwise
    /// black. Other CSS colours (names, variables) can't be measured here and keep white text.
    /// </summary>
    public static string ClassFor(string? background) =>
        TryParse(background, out var r, out var g, out var b) && 1.05 / (Luminance(r, g, b) + 0.05) < 4.5 ? Dark : Light;

    private static double Luminance(byte r, byte g, byte b)
    {
        static double Channel(byte v)
        {
            var c = v / 255d;
            return c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }
        return 0.2126 * Channel(r) + 0.7152 * Channel(g) + 0.0722 * Channel(b);
    }

    private static bool TryParse(string? text, out byte r, out byte g, out byte b)
    {
        r = g = b = 0;
        var s = text?.Trim() ?? "";
        if (s.StartsWith('#'))
        {
            var hex = s[1..];
            if (hex.Length is 3 or 4) hex = string.Concat(hex.Select(c => new string(c, 2)));
            return hex.Length is 6 or 8
                && byte.TryParse(hex.AsSpan(0, 2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out r)
                && byte.TryParse(hex.AsSpan(2, 2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out g)
                && byte.TryParse(hex.AsSpan(4, 2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out b);
        }

        if (!s.StartsWith("rgb", StringComparison.OrdinalIgnoreCase) || !s.EndsWith(')')) return false;
        var open = s.IndexOf('(');
        if (open < 0) return false;
        var parts = s[(open + 1)..^1].Split([',', ' ', '/'], StringSplitOptions.RemoveEmptyEntries);
        return parts.Length >= 3
            && byte.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out r)
            && byte.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out g)
            && byte.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out b);
    }
}
