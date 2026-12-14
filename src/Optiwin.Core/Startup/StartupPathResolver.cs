namespace Optiwin.Core.Startup;

public static class StartupPathResolver
{
    private static readonly string[] ExecutableExtensions = [".exe", ".bat", ".cmd", ".com", ".lnk", ".msc"];

    public static string ExtractExecutablePath(string? command)
    {
        if (string.IsNullOrWhiteSpace(command))
        {
            return string.Empty;
        }

        var trimmed = Environment.ExpandEnvironmentVariables(command.Trim());

        if (trimmed.StartsWith('"'))
        {
            var endQuote = trimmed.IndexOf('"', 1);
            if (endQuote > 1)
            {
                return trimmed[1..endQuote].Trim();
            }
        }

        foreach (var ext in ExecutableExtensions)
        {
            var idx = trimmed.IndexOf(ext, StringComparison.OrdinalIgnoreCase);
            if (idx >= 0)
            {
                var afterIdx = idx + ext.Length;
                if (afterIdx == trimmed.Length || char.IsWhiteSpace(trimmed[afterIdx]))
                {
                    return trimmed[..afterIdx].Trim();
                }
            }
        }

        var firstSpace = trimmed.IndexOf(' ');
        return firstSpace > 0 ? trimmed[..firstSpace].Trim() : trimmed;
    }
}
