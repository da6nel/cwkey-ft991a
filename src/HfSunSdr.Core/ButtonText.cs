// CWKey FT-991A Edition (DA6NEL) — Beschriftung der Knöpfe in Großbuchstaben
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Text;
using System.Text.RegularExpressions;

namespace HfSunSdr
{
    public static class ButtonText
    {
        // Einheiten hinter Zahlen und „QSOs“ behalten ihre Schreibweise: „80 m“ und „30 s“ wären groß etwas anderes
        private static readonly Regex Keep = new(@"(?<=\d[\s\u00A0]?)(?:kHz|MHz|Hz|dB|cm|mm|ms|m|s|W)(?!\p{L})|\bQSOs\b", RegexOptions.CultureInvariant);

        public static string Caps(string t)
        {
            var b = new StringBuilder(t.Length + 2);
            int at = 0;
            foreach (Match m in Keep.Matches(t))
            {
                b.Append(Up(t[at..m.Index])).Append(m.Value);
                at = m.Index + m.Length;
            }
            return b.Append(Up(t[at..])).ToString();
        }

        private static string Up(string t) => t.Replace("ß", "SS").ToUpperInvariant();
    }
}
