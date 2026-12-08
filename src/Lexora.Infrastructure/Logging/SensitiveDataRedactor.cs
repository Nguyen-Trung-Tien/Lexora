using System.Text.RegularExpressions;

namespace Lexora.Infrastructure.Logging;

/// <summary>
/// Redacts potentially sensitive tokens, credentials, and user PII from log entries.
/// </summary>
public static partial class SensitiveDataRedactor
{
    [GeneratedRegex(@"(?i)(password|pwd|secret|token|apikey|api_key|authorization|bearer)\s*[:=]\s*([^\s,;""']+)", RegexOptions.Compiled)]
    private static partial Regex SecretKeyValueRegex();

    [GeneratedRegex(@"\b[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}\b", RegexOptions.Compiled)]
    private static partial Regex EmailRegex();

    public static string Redact(string? input)
    {
        if (string.IsNullOrEmpty(input))
        {
            return string.Empty;
        }

        var result = SecretKeyValueRegex().Replace(input, "$1=***REDACTED***");
        result = EmailRegex().Replace(result, "***@***.***");
        return result;
    }
}
