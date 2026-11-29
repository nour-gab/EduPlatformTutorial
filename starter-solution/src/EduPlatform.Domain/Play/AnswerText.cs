namespace EduPlatform.Domain.Play;

/// <summary>
/// Normalizes a typed program output before comparing it with the expected one.
/// Forgiven: Windows line endings, trailing spaces on a line, blank lines before/after.
/// Not forgiven: anything inside a line — <c>[4,6]</c> is not <c>[4, 6]</c>, because reading code
/// carefully is the point of Guess the Output (§2.5).
/// </summary>
public static class AnswerText
{
    public static string Normalize(string? text)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;

        var lines = text.Replace("\r\n", "\n").Replace('\r', '\n')
                        .Split('\n')
                        .Select(l => l.TrimEnd())
                        .ToList();

        while (lines.Count > 0 && lines[0].Length == 0) lines.RemoveAt(0);
        while (lines.Count > 0 && lines[^1].Length == 0) lines.RemoveAt(lines.Count - 1);

        return string.Join('\n', lines);
    }

    public static bool Matches(string? given, string? expected) =>
        string.Equals(Normalize(given), Normalize(expected), StringComparison.Ordinal);
}
