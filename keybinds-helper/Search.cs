using System;
using System.Collections.Generic;
using System.Linq;

internal sealed class SearchHit
{
    public BindingEntry Entry { get; set; }
    public int Score { get; set; }
    public int Order { get; set; }
    public Dictionary<string, List<int>> Matches { get; set; }
}

internal static class FuzzySearch
{
    private static readonly string[] Fields =
    {
        "Input",
        "Action",
        "Description",
        "Category",
        "RawInput"
    };

    public static List<SearchHit> Rank(IEnumerable<BindingEntry> source, string query)
    {
        var result = new List<SearchHit>();
        var terms = (query ?? string.Empty)
            .Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(item => item.Trim())
            .Where(item => item.Length > 0)
            .ToArray();
        var order = 0;

        foreach (var entry in source ?? Enumerable.Empty<BindingEntry>())
        {
            if (entry == null)
                continue;

            if (terms.Length == 0)
            {
                result.Add(new SearchHit
                {
                    Entry = entry,
                    Score = 0,
                    Order = order++,
                    Matches = new Dictionary<string, List<int>>(StringComparer.Ordinal)
                });
                continue;
            }

            var matches = new Dictionary<string, List<int>>(StringComparer.Ordinal);
            var total = 0;
            var complete = true;
            foreach (var term in terms)
            {
                var bestScore = int.MinValue;
                string bestField = null;
                List<int> bestPositions = null;
                foreach (var field in Fields)
                {
                    int score;
                    List<int> positions;
                    if (!TryMatch(term, FieldValue(entry, field), out score, out positions))
                        continue;
                    if (bestField == null || score > bestScore)
                    {
                        bestScore = score;
                        bestField = field;
                        bestPositions = positions;
                    }
                }

                if (bestField == null)
                {
                    complete = false;
                    break;
                }

                total += bestScore;
                Merge(matches, bestField, bestPositions);
            }

            if (!complete)
                continue;

            result.Add(new SearchHit
            {
                Entry = entry,
                Score = total,
                Order = order++,
                Matches = matches
            });
        }

        return result
            .OrderByDescending(hit => hit.Score)
            .ThenBy(hit => hit.Order)
            .ToList();
    }

    public static bool TryMatch(string query, string text, out int score, out List<int> positions)
    {
        score = 0;
        positions = null;
        if (string.IsNullOrEmpty(query))
        {
            positions = new List<int>();
            return true;
        }
        if (string.IsNullOrEmpty(text) || text.Length < query.Length)
            return false;

        var caseSensitive = query.Any(char.IsUpper);
        var bestScore = int.MinValue;
        List<int> best = null;

        for (var start = 0; start <= text.Length - query.Length; start++)
        {
            if (!CharEquals(text[start], query[0], caseSensitive))
                continue;

            var found = new List<int> { start };
            var previous = start;
            var current = 0;
            if (start == 0)
                current += 30;
            else if (IsBoundary(text, start))
                current += 18;

            var complete = true;
            for (var index = 1; index < query.Length; index++)
            {
                var next = -1;
                for (var cursor = previous + 1; cursor < text.Length; cursor++)
                {
                    if (!CharEquals(text[cursor], query[index], caseSensitive))
                        continue;
                    next = cursor;
                    break;
                }

                if (next < 0)
                {
                    complete = false;
                    break;
                }

                var gap = next - previous - 1;
                current += 10;
                if (gap == 0)
                    current += 18;
                else
                    current -= Math.Min(gap, 12);
                if (IsBoundary(text, next))
                    current += 14;
                found.Add(next);
                previous = next;
            }

            if (!complete)
                continue;

            var span = found[found.Count - 1] - found[0] + 1;
            var density = (float)found.Count / span;
            var acronym = true;
            foreach (var position in found)
            {
                if (!IsBoundary(text, position))
                {
                    acronym = false;
                    break;
                }
            }
            var minimumDensity = query.Length <= 2 ? 0.4F : 0.55F;
            var allowAcronym = query.Length <= 2;
            if ((!allowAcronym || !acronym) && density < minimumDensity)
                continue;

            if (start == 0)
                current += 25;
            if (text.Length == query.Length)
                current += 40;

            if (best == null || current > bestScore)
            {
                best = found;
                bestScore = current;
            }
        }

        if (best == null)
            return false;

        score = bestScore;
        positions = best;
        return true;
    }

    private static string FieldValue(BindingEntry entry, string field)
    {
        switch (field)
        {
            case "Input":
                return entry.Input;
            case "Action":
                return entry.Action;
            case "Description":
                return entry.Description;
            case "Category":
                return entry.Category;
            case "RawInput":
                return entry.RawInput;
            case "Command":
                return entry.Command;
            default:
                return null;
        }
    }

    private static void Merge(Dictionary<string, List<int>> matches, string field, List<int> positions)
    {
        List<int> existing;
        if (!matches.TryGetValue(field, out existing))
        {
            existing = new List<int>();
            matches[field] = existing;
        }
        foreach (var position in positions)
        {
            if (!existing.Contains(position))
                existing.Add(position);
        }
        existing.Sort();
    }

    private static bool CharEquals(char left, char right, bool caseSensitive)
    {
        if (left == right)
            return true;
        if (caseSensitive)
            return false;
        return char.ToLowerInvariant(left) == char.ToLowerInvariant(right);
    }

    private static bool IsBoundary(string text, int index)
    {
        if (index <= 0)
            return true;
        var previous = text[index - 1];
        if (char.IsWhiteSpace(previous) ||
            previous == '_' || previous == '-' || previous == '/' || previous == '\\' ||
            previous == '.' || previous == '+' || previous == ':' || previous == '|' ||
            previous == '(' || previous == '[')
            return true;
        return char.IsLower(previous) && char.IsUpper(text[index]);
    }
}
