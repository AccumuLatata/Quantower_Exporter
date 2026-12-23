namespace Exporter.Core;

public static class ElliottLookup
{
    public static bool SameSymbol(string left, string right) =>
        string.Equals(NormalizeSymbol(left), NormalizeSymbol(right), StringComparison.OrdinalIgnoreCase);

    public static bool LooksLikeThirtyMinutes(string period)
    {
        string text = period.Replace(" ", "", StringComparison.Ordinal).ToLowerInvariant();
        return text.Contains("30", StringComparison.Ordinal)
            && (text.Contains("min", StringComparison.Ordinal) || text.Contains("m", StringComparison.Ordinal) || text == "30");
    }

    public static string NormalizeSymbol(string symbol)
    {
        Span<char> buffer = stackalloc char[symbol.Length];
        int n = 0;
        foreach (char c in symbol)
        {
            if (c is '/' or '-' or '_' or ' ')
                continue;
            buffer[n++] = c;
        }
        return new string(buffer[..n]);
    }
}
