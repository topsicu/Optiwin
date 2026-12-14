namespace Optiwin.Core.Software;

public static class WingetOutputParser
{
    public static IReadOnlyList<WingetPackageEntry> ParseTable(string rawOutput)
    {
        if (string.IsNullOrWhiteSpace(rawOutput))
        {
            return Array.Empty<WingetPackageEntry>();
        }

        // Normalize CR spinner updates by trimming the line-ending CR first, then keeping text after any inline CR
        var rawLines = rawOutput.Split('\n');
        var cleanLines = new List<string>(rawLines.Length);
        foreach (var raw in rawLines)
        {
            var withoutEolCr = raw.TrimEnd('\r');
            var lastCr = withoutEolCr.LastIndexOf('\r');
            var line = (lastCr >= 0 ? withoutEolCr[(lastCr + 1)..] : withoutEolCr).TrimEnd();
            cleanLines.Add(line);
        }

        var separatorIndex = -1;
        for (var i = 1; i < cleanLines.Count; i++)
        {
            var trimmed = cleanLines[i].Trim();
            if (trimmed.Length >= 10 && trimmed.All(c => c == '-'))
            {
                separatorIndex = i;
                break;
            }
        }

        if (separatorIndex <= 0)
        {
            return Array.Empty<WingetPackageEntry>();
        }

        var header = cleanLines[separatorIndex - 1];
        var idStart = header.IndexOf("Id", StringComparison.Ordinal);
        var versionStart = header.IndexOf("Version", StringComparison.Ordinal);
        if (idStart <= 0 || versionStart <= idStart)
        {
            return Array.Empty<WingetPackageEntry>();
        }

        var availableStart = header.IndexOf("Available", StringComparison.Ordinal);
        var matchStart = header.IndexOf("Match", StringComparison.Ordinal);
        var sourceStart = header.IndexOf("Source", StringComparison.Ordinal);

        var entries = new List<WingetPackageEntry>();
        for (var i = separatorIndex + 1; i < cleanLines.Count; i++)
        {
            var line = cleanLines[i];
            if (string.IsNullOrWhiteSpace(line) || line.TrimStart().StartsWith('<'))
            {
                continue;
            }

            // Ignore summary footers like "3 upgrades available."
            if (line.Length <= idStart || !line.Contains(' '))
            {
                continue;
            }

            var name = SafeSlice(line, 0, idStart);
            var id = SafeSlice(line, idStart, versionStart);

            int versionEnd;
            if (availableStart > versionStart)
            {
                versionEnd = availableStart;
            }
            else if (matchStart > versionStart)
            {
                versionEnd = matchStart;
            }
            else if (sourceStart > versionStart)
            {
                versionEnd = sourceStart;
            }
            else
            {
                versionEnd = line.Length;
            }

            var version = SafeSlice(line, versionStart, versionEnd);
            string? available = null;
            if (availableStart > versionStart)
            {
                var availEnd = sourceStart > availableStart ? sourceStart : line.Length;
                available = SafeSlice(line, availableStart, availEnd);
                if (string.IsNullOrWhiteSpace(available))
                {
                    available = null;
                }
            }

            string? source = null;
            if (sourceStart > versionStart)
            {
                source = SafeSlice(line, sourceStart, line.Length);
                if (string.IsNullOrWhiteSpace(source))
                {
                    source = null;
                }
            }

            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(id) || id.Contains(' '))
            {
                continue;
            }

            entries.Add(new WingetPackageEntry(name, id, version, available, source));
        }

        return entries;
    }

    private static string SafeSlice(string line, int start, int end)
    {
        if (start >= line.Length)
        {
            return string.Empty;
        }

        var clampedEnd = Math.Min(end, line.Length);
        if (clampedEnd <= start)
        {
            return string.Empty;
        }

        return line[start..clampedEnd].Trim();
    }
}
