using System.Globalization;

namespace MyStackBlazor.Components.Form;

/// <summary>Number helpers shared by the double-based inputs and sliders.</summary>
internal static class NumericText
{
    /// <summary>HTML attributes and CSS always use a decimal point, whatever the app's culture.</summary>
    public static string Invariant(double value) => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>Parses the value a browser sends for a range input.</summary>
    public static bool TryParseInvariant(object? value, out double result) =>
        double.TryParse(value?.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out result);

    /// <summary>
    /// Adds in decimal so 0.1 + 0.2 gives 0.3, not 0.30000000000000004. Falls back to double
    /// for values decimal cannot hold exactly.
    /// </summary>
    public static double Add(double value, double delta)
    {
        if (TryToDecimal(value, out var a) && TryToDecimal(delta, out var b))
        {
            try { return (double)(a + b); }
            catch (OverflowException) { }
        }
        return value + delta;
    }

    // Goes through the shortest round-trip text because (decimal)double keeps only 15 digits.
    private static bool TryToDecimal(double value, out decimal result) =>
        decimal.TryParse(value.ToString("R", CultureInfo.InvariantCulture), NumberStyles.Float, CultureInfo.InvariantCulture, out result)
        && (double)result == value;
}
