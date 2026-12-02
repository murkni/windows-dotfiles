using System;
using System.Collections.Generic;
using System.Linq;

internal static class FuzzyCheck
{
    private static int failures;

    private static void Main()
    {
        var entries = new List<BindingEntry>
        {
            Entry("win  +  return", "Windows Terminal", "Open a new terminal", "Applications"),
            Entry("win  +  l", "Focus right", "Move focus to the window on the right", "Focus"),
            Entry("win  +  h", "Focus left", "Move focus to the window on the left", "Focus"),
            Entry("win  +  shift + f", "Toggle floating", "Switch between tiled and floating", "Window"),
            Entry("win  +  f", "Toggle maximize", "Maximize or restore the active window", "Window")
        };

        var terminal = FuzzySearch.Rank(entries, "wt");
        Check(terminal.Count > 0 && terminal[0].Entry.Action == "Windows Terminal", "wt ranks Windows Terminal first");

        var strict = FuzzySearch.Rank(entries, "term");
        Check(strict.Count == 1 && strict[0].Entry.Action == "Windows Terminal", "strict term drops fuzzy noise");

        var focus = FuzzySearch.Rank(entries, "focus left");
        Check(focus.Count >= 1 && focus[0].Entry.Action == "Focus left", "space-separated terms rank Focus left first");

        var toggle = FuzzySearch.Rank(entries, "tgl flt");
        Check(toggle.Count >= 1 && toggle[0].Entry.Action == "Toggle floating", "fuzzy subsequence finds Toggle floating");

        var none = FuzzySearch.Rank(entries, "zzzz");
        Check(none.Count == 0, "no false positives");

        int score;
        List<int> positions;
        Check(FuzzySearch.TryMatch("focus", "Focus left", out score, out positions), "TryMatch finds prefix");
        Check(positions != null && positions.SequenceEqual(new[] { 0, 1, 2, 3, 4 }), "positions are exact");
        Check(FuzzySearch.TryMatch("focus", "Focus left", out score, out positions), "TryMatch is case-insensitive by default");
        Check(!FuzzySearch.TryMatch("Focus", "focus left", out score, out positions), "uppercase query is case-sensitive");

        var russian = new List<BindingEntry>
        {
            Entry("win  +  f", "Развернуть окно", "Развернуть или восстановить активное окно", "Window")
        };
        Check(FuzzySearch.Rank(russian, "разв").Count == 1, "Cyrillic fuzzy search works");

        if (failures > 0)
            Environment.Exit(1);
        Console.WriteLine("fuzzy check: OK");
    }

    private static BindingEntry Entry(string input, string action, string description, string category)
    {
        return new BindingEntry
        {
            Input = input,
            RawInput = input,
            Action = action,
            Description = description,
            Category = category
        };
    }

    private static void Check(bool condition, string message)
    {
        if (condition)
            return;
        failures++;
        Console.WriteLine("FAIL: " + message);
    }
}
