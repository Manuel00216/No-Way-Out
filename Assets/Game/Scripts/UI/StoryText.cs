using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace HollowHalls
{
    // Tagalog for the story text. The game keeps and saves English; text is translated only when shown.
    // Table: Assets/Game/Resources/Tagalog.txt, one "english<TAB>tagalog" per line, \n for line breaks.
    static class Loc
    {
        static Dictionary<string, string> table;

        // Same preference as the main menu: 0 = English, 1 = Tagalog.
        public static bool Tagalog => PlayerPrefs.GetInt("HollowHalls.Language", 0) == 1;

        // Sentences the game assembles at run time.
        static readonly (Regex pattern, Func<Match, string> build)[] Composed =
        {
            Rule(@"^\[(\w+)\] (.+)$", m => "[" + m.Groups[1].Value + "] " + Tr(m.Groups[2].Value)),
            Rule(@"^(.+)\nPress J to read collected clues\.$", m => Tr(m.Groups[1].Value) + "\nPindutin ang J para basahin ang mga nakuhang clue."),
            Rule(@"^Pick up (.+)$", m => "Kunin: " + Tr(m.Groups[1].Value)),
            Rule(@"^Coin - (.+)$", m => "Barya - " + m.Groups[1].Value),
            Rule(@"^Use (.+)$", m => "Gamitin: " + Tr(m.Groups[1].Value)),
            Rule(@"^(.+) unlocked$", m => "Bukas na: " + Tr(m.Groups[1].Value)),
            Rule(@"^You need (.+)\.$", m => "Kailangan mo ng " + m.Groups[1].Value + "."),
            Rule(@"^Health restored: (.+)$", m => "Naibalik ang kalusugan: " + m.Groups[1].Value),
            Rule(@"^You escaped\.\nENTER  Replay (\w+)     M  Main menu$", m => "Nakatakas ka.\nENTER  Ulitin ang " + Tr(m.Groups[1].Value) + "     M  Pangunahing menu"),
            Rule(@"^You were caught\.\nENTER  Restart (\w+)     M  Main menu$", m => "Nahuli ka.\nENTER  Ulitin ang " + Tr(m.Groups[1].Value) + "     M  Pangunahing menu"),
            Rule(@"^Level (\d+) complete\. Level (\d+) unlocked\.$", m => "Tapos na ang Level " + m.Groups[1].Value + ". Bukas na ang Level " + m.Groups[2].Value + "."),
            Rule(@"^(.+?)  ([0-9_]{4})   \(0-9, Backspace, Tab to cancel\)$", m => Tr(m.Groups[1].Value).ToUpperInvariant() + "  " + m.Groups[2].Value + "   (0-9, Backspace, Tab para umalis)"),
            Rule(@"^GYM PUZZLE  (\d+)s\n(.+)$", m => "PUZZLE SA GYM  " + m.Groups[1].Value + "s\n" + Tr(m.Groups[2].Value)),
            Rule(@"^GYM CIRCUIT  (\d+)s$", m => "CIRCUIT SA GYM  " + m.Groups[1].Value + "s"),
        };

        static (Regex, Func<Match, string>) Rule(string pattern, Func<Match, string> build) => (new Regex(pattern), build);

        public static string Tr(string source)
        {
            if (string.IsNullOrEmpty(source) || !Tagalog) return source;
            Load();
            if (table.TryGetValue(source, out var translated)) return translated;
            foreach (var (pattern, build) in Composed)
            {
                var match = pattern.Match(source);
                if (match.Success) return build(match);
            }
            return source;
        }

        static void Load()
        {
            if (table != null) return;
            table = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var asset = Resources.Load<TextAsset>("Tagalog");
            if (asset == null) return;
            foreach (var line in asset.text.Split('\n'))
            {
                var parts = line.TrimEnd('\r').Split('\t');
                if (parts.Length == 2) table[parts[0].Replace("\\n", "\n")] = parts[1].Replace("\\n", "\n");
            }
        }
    }
}
