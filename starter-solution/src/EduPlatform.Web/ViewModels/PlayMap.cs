using System.Globalization;
using System.Text;
using EduPlatform.Application.Play;

namespace EduPlatform.Web.ViewModels;

/// <summary>
/// UI-1 adventure maps. Drills are grouped into kid-friendly "worlds" by language; each world is a
/// winding path of levels. This is presentation only (names, colours, node positions), so it lives
/// in Web, not Application.
/// </summary>
public sealed record WorldInfo(string Key, string Name, string Tagline, string Emoji, string Color, string Finish);

public enum LevelState { Open, Next, Solved, Missed }

public sealed record LevelVm(int Number, PuzzleCardDto Card, LevelState State, double X, int Y)
{
    /// <summary>Label sits on the side with more room.</summary>
    public bool LabelLeft => X > 60;
}

public sealed record PlayWorldVm(WorldInfo Info, IReadOnlyList<LevelVm> Levels, int Height, string PathData, int FinishY)
{
    public int Solved => Levels.Count(l => l.State == LevelState.Solved);
    public int Done => Levels.Count(l => l.State is LevelState.Solved or LevelState.Missed);
    public int Points => Levels.Sum(l => l.Card.Points ?? 0);
    public LevelVm? Next => Levels.FirstOrDefault(l => l.State == LevelState.Next);
    public bool Complete => Levels.Count > 0 && Done == Levels.Count;
    public int PercentDone => Levels.Count == 0 ? 0 : Done * 100 / Levels.Count;
}

public sealed record PlayHomeVm(PlayHubDto Hub, IReadOnlyList<PlayWorldVm> Worlds, int Streak)
{
    public int Accuracy => Hub.Answered == 0 ? 0 : (int)Math.Round(100.0 * Hub.Correct / Hub.Answered);
    public int PercentDone => Hub.Puzzles.Count == 0 ? 0 : Hub.Answered * 100 / Hub.Puzzles.Count;
}

public sealed record PlayWorldPageVm(PlayWorldVm World, IReadOnlyList<PlayWorldVm> AllWorlds);

/// <summary>Where a puzzle sits on its map, for the breadcrumb and the "Next level" button.</summary>
public sealed record LevelContext(WorldInfo World, int Number, int Total, Guid? NextLevelId);

public static class PlayMap
{
    // Order here = order on the /play page.
    private static readonly WorldInfo[] Known =
    {
        new("python",     "Python Jungle",     "Slither through lists, loops and sneaky slices.", "🐍", "#DCEF8C", "🌴"),
        new("javascript", "JavaScript Island", "Where == plays tricks and arrays sort funny.",    "🏝️", "#FFE08A", "🥥"),
        new("sql",        "SQL Castle",        "Count the knights, beware the NULL ghosts.",      "🏰", "#D9BCFA", "👑"),
        new("csharp",     "C# Space Station",  "Types, numbers and zero-gravity division.",       "🚀", "#A8A4F2", "🪐"),
    };

    private static readonly double[] Wave = { 20, 50, 80, 50 }; // x (%) for level 1, 2, 3, 4, then repeat
    private const int Top = 120, Step = 130, Bottom = 70; // Top leaves room for "You are here" above level 1

    public static WorldInfo InfoFor(string language)
    {
        var key = (language ?? string.Empty).Trim().ToLowerInvariant();
        return Known.FirstOrDefault(w => w.Key == key)
               ?? new WorldInfo(key.Length == 0 ? "mystery" : key, $"{Title(key)} Land", "A brand-new world to explore.", "🗺️", "#EADCF8", "⭐");
    }

    public static IReadOnlyList<PlayWorldVm> Build(PlayHubDto hub)
    {
        var order = Known.Select((w, i) => (w.Key, i)).ToDictionary(t => t.Key, t => t.i);
        return hub.Puzzles
            .GroupBy(p => InfoFor(p.Language).Key)
            .OrderBy(g => order.TryGetValue(g.Key, out var i) ? i : int.MaxValue).ThenBy(g => g.Key)
            .Select(g => BuildWorld(InfoFor(g.First().Language), g.ToList()))
            .ToList();
    }

    public static LevelContext? Locate(IReadOnlyList<PlayWorldVm> worlds, Guid puzzleId)
    {
        foreach (var w in worlds)
        {
            var i = w.Levels.ToList().FindIndex(l => l.Card.Id == puzzleId);
            if (i < 0) continue;
            // "Next level": the next one along the path you haven't played yet, else simply the next one.
            var next = w.Levels.Skip(i + 1).FirstOrDefault(l => !l.Card.Answered)
                       ?? w.Levels.Take(i).FirstOrDefault(l => !l.Card.Answered);
            return new LevelContext(w.Info, i + 1, w.Levels.Count, next?.Card.Id);
        }
        return null;
    }

    private static PlayWorldVm BuildWorld(WorldInfo info, IReadOnlyList<PuzzleCardDto> cards)
    {
        var firstOpen = cards.FirstOrDefault(c => !c.Answered)?.Id;
        var levels = cards.Select((c, i) => new LevelVm(
            i + 1, c,
            c.Answered ? (c.Correct == true ? LevelState.Solved : LevelState.Missed)
                       : c.Id == firstOpen ? LevelState.Next : LevelState.Open,
            Wave[i % Wave.Length],
            Top + i * Step)).ToList();

        var finishY = Top + levels.Count * Step;
        var height = finishY + Bottom;

        // Smooth path: a vertical S-curve between consecutive nodes, ending at the finish flag (x = 50).
        var points = levels.Select(l => (l.X, (double)l.Y)).Append((50d, (double)finishY)).ToList();
        var d = new StringBuilder(FormattableString.Invariant($"M {points[0].Item1} {points[0].Item2}"));
        for (var i = 1; i < points.Count; i++)
        {
            var (x0, y0) = points[i - 1];
            var (x1, y1) = points[i];
            var my = (y0 + y1) / 2;
            d.Append(FormattableString.Invariant($" C {x0} {my}, {x1} {my}, {x1} {y1}"));
        }

        return new PlayWorldVm(info, levels, height, d.ToString(), finishY);
    }

    private static string Title(string s) =>
        s.Length == 0 ? "Mystery" : CultureInfo.InvariantCulture.TextInfo.ToTitleCase(s);
}
