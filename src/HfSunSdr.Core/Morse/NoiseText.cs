// HF-Sun-SDR — decodificatore e keyer CW per SunSDR2 DX via TCI
// Copyright (C) 2026 IZ0JNY
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Collections.Generic;

namespace HfSunSdr.Morse
{
    /// <summary>
    /// Riconosce il «testo» che il decodificatore tira fuori dal rumore o dai disturbi: righe fatte quasi solo di segni
    /// brevissimi (E I T S A N M), di lettere sparse una alla volta, o di uno stesso pezzetto ripetuto all'infinito
    /// (le portanti: «ESIESIESIE», «NSNSNSNS»). Queste righe non si mostrano nello skimmer.
    /// </summary>
    public static class NoiseText
    {
        private const string Short = "EITSANM*";

        /// <param name="hasCall">nella riga c'è un nominativo: allora bastano meno parole per tenerla</param>
        public static bool IsNoise(string? text, bool hasCall = false)
        {
            if (string.IsNullOrWhiteSpace(text)) return true;
            if (Junk(text, hasCall)) return true;
            var words = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            int chars = 0, shortChars = 0, single = 0;
            foreach (var w in words)
            {
                chars += w.Length;
                if (w.Length == 1) single++;
                foreach (char ch in w) if (Short.IndexOf(char.ToUpperInvariant(ch)) >= 0) shortChars++;
            }
            if (!hasCall && chars < 5) return true;
            if (chars < 3) return true;
            double avgWord = (double)chars / words.Length;
            // quasi solo segni brevi, in parole corte
            if (shortChars >= chars * 0.75 && avgWord <= 2.6) return true;
            // lettere sparse: più di metà delle parole è una lettera sola
            if (words.Length >= 3 && single * 2 > words.Length) return true;
            // portante: lo stesso pezzetto ripetuto (poche sequenze di tre lettere diverse)
            string joined = string.Concat(words);
            if (Repetitive(joined)) return true;
            // senza nominativo: lo stesso blocco ripetuto uguale (beacon automatici, o l'altro tono di un beacon FSK
            // che esce come lettere a caso ma sempre uguali). Un CQ vero ha il nominativo e resta.
            if (!hasCall && Periodic(joined)) return true;
            return false;
        }

        /// <summary>
        /// Rumore largo o QRM che DeepCW «legge» come lettere incerte: tanti «*» (carattere non riconosciuto) e «<HH>»
        /// (errore), oppure quasi solo E I T S H N 5 anche in parole lunghe («HH>5***<HH>I**SI5»).
        /// </summary>
        internal static bool Junk(string text, bool hasCall)
        {
            int chars = 0, unknown = 0, weak = 0;
            for (int i = 0; i < text.Length; i++)
            {
                char ch = char.ToUpperInvariant(text[i]);
                if (ch == ' ') continue;
                if (ch == '<' && i + 3 < text.Length && text[i + 3] == '>' && char.ToUpperInvariant(text[i + 1]) == 'H' && char.ToUpperInvariant(text[i + 2]) == 'H')
                { chars += 4; unknown += 4; weak += 4; i += 3; continue; }
                chars++;
                if (ch == '*') { unknown++; weak++; }
                else if ("EITSHN5<>".IndexOf(ch) >= 0) weak++;
            }
            if (chars < 8) return false;
            if (unknown >= chars * (hasCall ? 0.30 : 0.20)) return true;
            return weak >= chars * 0.85;
        }

        /// <summary>Il testo è un blocco di 6–60 caratteri ripetuto almeno due volte (quasi) uguale.</summary>
        internal static bool Periodic(string s)
        {
            if (s.Length < 20) return false;
            for (int p = 6; p <= Math.Min(60, s.Length / 2); p++)
            {
                int n = s.Length - p, same = 0;
                for (int i = 0; i < n; i++) if (s[i] == s[i + p]) same++;
                if (same >= n * 0.85) return true;
            }
            return false;
        }

        private static bool Repetitive(string s)
        {
            if (s.Length < 14) return false;
            var tri = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i + 3 <= s.Length; i++) tri.Add(s.Substring(i, 3));
            return tri.Count < (s.Length - 2) * 0.3;
        }
    }
}
