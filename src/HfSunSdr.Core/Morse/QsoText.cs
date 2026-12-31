// CWKey FT-991A Edition (DA6NEL) — Rapport, Name, QTH und Rufzeichen aus dem dekodierten Text
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace HfSunSdr.Morse
{
    /// <summary>
    /// Liest aus dem dekodierten Text, was die Gegenstation gegeben hat: Rapport («UR RST 579», «5NN»), Name
    /// («NAME PETER», «OP PETER»), QTH («QTH DRESDEN») und die Rufzeichen, die darin vorkommen.
    /// </summary>
    public static class QsoText
    {
        /// <summary>Der gegebene Rapport (5NN → 599), null wenn keiner im Text steht. Regeln: <see cref="QsoAssist.QsoFacts"/>.</summary>
        public static string? Rst(string text) => QsoAssist.QsoFacts.Rst(text)?.Value;

        private static readonly Regex ExchRe = new(@"\b(?:[1-5][1-9NT][1-9NT]|5NN)\s+([A-Z0-9/]{1,6})(?:\s+([A-Z0-9/]{1,6}))?", RegexOptions.Compiled);
        private static readonly HashSet<string> NotExch = new(StringComparer.Ordinal) { "TU", "DE", "K", "KN", "BK", "TEST", "CQ", "QRZ", "AGN", "R", "NR", "UR", "RST", "ES", "QTH", "NAME", "OP", "HW", "TNX", "FER", "GL" };

        /// <summary>
        /// Contest-Austausch nach dem letzten Rapport im Text («5NN 117 R01» → «117 R01»), höchstens <paramref name="fields"/> Teile.
        /// Kurzzahlen in Nummern werden zurückübersetzt (T → 0, N → 9, O → 0).
        /// </summary>
        public static string? Exchange(string text, int fields)
        {
            Match? last = null;
            foreach (Match m in ExchRe.Matches((text ?? "").ToUpperInvariant())) last = m;
            if (last == null) return null;
            var parts = new List<string>();
            for (int g = 1; g <= 2 && parts.Count < Math.Max(1, fields); g++)
            {
                string w = last.Groups[g].Value;
                if (w.Length == 0 || NotExch.Contains(w)) break;
                // Nummer mit Kurzzahlen: nur Ziffern und T/N/O, mindestens eine Ziffer oder ganz aus T/N
                if (System.Linq.Enumerable.All(w, c => char.IsDigit(c) || c is 'T' or 'N' or 'O') && System.Linq.Enumerable.Any(w, char.IsDigit))
                    w = w.Replace('T', '0').Replace('O', '0').Replace('N', '9');
                parts.Add(w);
            }
            return parts.Count == 0 ? null : string.Join(' ', parts);
        }

        /// <summary>Rapport vor dem letzten Contest-Austausch («5NN 117» → 599), null wenn keiner.</summary>
        public static string? ExchangeRst(string text)
        {
            var m = Regex.Matches((text ?? "").ToUpperInvariant(), @"\b([1-5][1-9NT][1-9NT]|5NN)\s+[A-Z0-9/]{1,6}");
            return m.Count == 0 ? null : m[^1].Groups[1].Value.Replace('N', '9').Replace('T', '0');
        }

        /// <summary>Das genannte QTH, null wenn keins im Text steht. Wörter aus <paramref name="own"/> (eigene Angaben) nie.</summary>
        public static string? Qth(string text, IEnumerable<string>? own = null) => QsoAssist.QsoFacts.Qth(text, own)?.Value;

        /// <summary>Der genannte Name, null wenn keiner im Text steht. Eigene Angaben nie.</summary>
        public static string? Name(string text, IEnumerable<string>? own = null) => QsoAssist.QsoFacts.Name(text, own)?.Value;

        /// <summary>
        /// Wörter des Textes, die wie Rufzeichen aussehen und gültig sind, neueste zuerst, ohne Doppelte und ohne das
        /// eigene Rufzeichen. <paramref name="valid"/> prüft ein Wort (z. B. mit cty.dat).
        /// </summary>
        public static List<string> Calls(string text, Func<string, bool> valid, string myCall, int max = 4)
        {
            var found = new List<string>();
            string t = (text ?? "").ToUpperInvariant();
            int i = t.Length - 1;
            string me = (myCall ?? "").Trim().ToUpperInvariant();
            while (i >= 0 && found.Count < max)
            {
                while (i >= 0 && !In(t[i])) i--;
                int end = i;
                while (i >= 0 && In(t[i])) i--;
                if (end < 0) break;
                string w = t.Substring(i + 1, end - i).Trim('/');
                if (w.Length < 3 || w == me || found.Contains(w)) continue;
                bool digit = false, letter = false;
                foreach (char c in w) { if (char.IsAsciiDigit(c)) digit = true; else if (char.IsAsciiLetter(c)) letter = true; }
                if (!digit || !letter) continue;
                if (valid(w)) found.Add(w);
            }
            return found;
        }

        private static bool In(char c) => char.IsAsciiLetterOrDigit(c) || c == '/';
    }
}
