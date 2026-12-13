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
        // Rapport: nach RST/UR/RPRT, oder für sich allein in der typischen Form; N und T stehen für 9 und 0
        private static readonly Regex RstRe = new(@"\b(?:RST|UR|RPRT|RPT)(?:\s+(?:IS|RST|UR))*\s+([1-5][1-9NT][1-9NT])\b", RegexOptions.Compiled);
        private static readonly Regex NameRe = new(@"\b(?:NAME|NAME\s+IS|NM|OP|OPR|OP\s+IS)\s+(?:HR\s+|IS\s+)?([A-Z]{2,12})\b", RegexOptions.Compiled);
        private static readonly HashSet<string> NotNames = new(StringComparer.Ordinal) { "HR", "IS", "ES", "DE", "QTH", "RST", "UR", "TNX", "FER", "HW", "BK", "KN", "K" };

        /// <summary>Der zuletzt gegebene Rapport (5NN → 599), null wenn keiner im Text steht.</summary>
        public static string? Rst(string text)
        {
            string? last = null;
            foreach (Match m in RstRe.Matches((text ?? "").ToUpperInvariant())) last = m.Groups[1].Value;
            return last?.Replace('N', '9').Replace('T', '0');
        }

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

        // QTH: «QTH DRESDEN», «QTH IS BERNBURG», «QTH HR HALLE»; nur das erste Wort des Ortes
        private static readonly Regex QthRe = new(@"\bQTH(?:\s+(?:IS|HR))*\s+([A-Z]{2,20})\b", RegexOptions.Compiled);
        private static readonly HashSet<string> NotQth = new(StringComparer.Ordinal) { "HR", "IS", "ES", "DE", "NR", "NAME", "OP", "RST", "UR", "TNX", "FER", "HW", "BK", "KN", "K", "LOC", "QRA", "IN" };

        /// <summary>
        /// Das zuletzt genannte QTH, null wenn keins im Text steht. Wörter aus <paramref name="own"/> (eigenes QTH, Name,
        /// Rufzeichen, Locator) werden nie übernommen, auch mit einem falsch dekodierten Zeichen: die eigene Sendung,
        /// die der Decoder über den Mithörton mitliest, ist nicht die Angabe der Gegenstation.
        /// </summary>
        public static string? Qth(string text, IEnumerable<string>? own = null)
        {
            var mine = OwnWords(own);
            string? last = null;
            foreach (Match m in QthRe.Matches((text ?? "").ToUpperInvariant()))
                if (!NotQth.Contains(m.Groups[1].Value) && !IsOwn(m.Groups[1].Value, mine)) last = m.Groups[1].Value;
            return last;
        }

        /// <summary>Der zuletzt genannte Name, null wenn keiner im Text steht. Eigene Angaben wie bei <see cref="Qth"/> nie.</summary>
        public static string? Name(string text, IEnumerable<string>? own = null)
        {
            var mine = OwnWords(own);
            string? last = null;
            foreach (Match m in NameRe.Matches((text ?? "").ToUpperInvariant()))
                if (!NotNames.Contains(m.Groups[1].Value) && !IsOwn(m.Groups[1].Value, mine)) last = m.Groups[1].Value;
            return last;
        }

        /// <summary>Eigene Angaben in einzelne Wörter zerlegt («Brand-Erbisdorf» → BRAND, ERBISDORF), in Großbuchstaben.</summary>
        private static List<string> OwnWords(IEnumerable<string>? own)
        {
            var list = new List<string>();
            if (own == null) return list;
            foreach (var o in own)
                foreach (var w in Regex.Split((o ?? "").ToUpperInvariant(), "[^A-Z0-9]+"))
                    if (w.Length >= 2 && !list.Contains(w)) list.Add(w);
            return list;
        }

        /// <summary>Gleich einem eigenen Wort; ab 4 Buchstaben auch mit einem Zeichen Unterschied (DANIFL für DANIEL).</summary>
        private static bool IsOwn(string w, List<string> mine)
        {
            foreach (var o in mine)
                if (w == o || (o.Length >= 4 && w.Length >= 4 && Near(w, o))) return true;
            return false;
        }

        /// <summary>Zwei Wörter, die sich in höchstens einem Zeichen unterscheiden (vertauscht, mehr oder weniger).</summary>
        public static bool Near(string a, string b)
        {
            if (Math.Abs(a.Length - b.Length) > 1) return false;
            int i = 0, j = 0, diff = 0;
            while (i < a.Length && j < b.Length)
            {
                if (a[i] == b[j]) { i++; j++; continue; }
                if (++diff > 1) return false;
                if (a.Length > b.Length) i++; else if (b.Length > a.Length) j++; else { i++; j++; }
            }
            return diff + (a.Length - i) + (b.Length - j) <= 1;
        }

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
