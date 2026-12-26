using System.Text.RegularExpressions;
using Microsoft.Extensions.Primitives;

namespace service_TODO_list.Utilities.Correlation;

public static partial class CorrelationIdGenerator
{
    private const int MaxLength = 128;

    public static string Generate() => Guid.NewGuid().ToString("N");

    public static bool TryNormalize(StringValues values, out string correlationId)
    {
        correlationId = string.Empty;

        var raw = values.ToString().Trim();
        if (string.IsNullOrEmpty(raw) || raw.Length > MaxLength)
            return false;

        if (!AllowedCharsRegex().IsMatch(raw))
            return false;

        correlationId = raw;
        return true;
    }

    [GeneratedRegex(@"^[A-Za-z0-9\-_.:]+$", RegexOptions.Compiled)]
    private static partial Regex AllowedCharsRegex();
}