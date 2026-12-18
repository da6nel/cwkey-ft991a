// HF-Sun-SDR — decodificatore e keyer CW per SunSDR2 DX via TCI
// Copyright (C) 2026 IZ0JNY
// Anpassung für Yaesu FT-991A (CAT-Protokoll), 2026
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace HfSunSdr.Yaesu
{
    /// <summary>
    /// Yaesu-CAT-Protokoll des FT-991/FT-991A (ASCII-Befehle „XX…;“), ohne Schnittstelle: Befehle bauen,
    /// Antworten zerlegen, Betriebsarten und S-Meter umrechnen. Die serielle Verbindung steckt in <see cref="Ft991Client"/>.
    /// </summary>
    public static class YaesuCat
    {
        /// <summary>Antwort auf «ID;»: 0670 = FT-991A, 0570 = FT-991.</summary>
        public static string ModelName(string id) => id switch
        {
            "0670" => "FT-991A",
            "0570" => "FT-991",
            "0650" => "FT-891",
            "0681" => "FT-DX101D",
            "0682" => "FT-DX101MP",
            "0761" => "FTDX10",
            "0800" => "FT-710",
            _ => "Yaesu (ID " + id + ")",
        };

        public const long MinHz = 30_000;
        public const long MaxHz = 470_000_000;

        /// <summary>«FA014025000;» – Frequenz in Hz, 9 Stellen.</summary>
        public static string SetFreq(char vfo, long hz) =>
            "F" + vfo + Math.Clamp(hz, MinHz, MaxHz).ToString("D9", CultureInfo.InvariantCulture) + ";";

        /// <summary>
        /// Betriebsart aus dem MD-Code in die Namen des Programms (wie TCI): 1 LSB, 2 USB, 3 CW-U, 4 FM, 5 AM, 6 RTTY-LSB,
        /// 7 CW-L, 8 DATA-LSB, 9 RTTY-USB, A DATA-FM, B FM-N, C DATA-USB, D AM-N, E C4FM.
        /// </summary>
        public static string ModeName(char code) => char.ToUpperInvariant(code) switch
        {
            '1' => "lsb",
            '2' => "usb",
            '3' => "cw",
            '4' => "fm",
            '5' => "am",
            '6' => "digl",
            '7' => "cw",
            '8' => "digl",
            '9' => "digu",
            'A' => "fm",
            'B' => "nfm",
            'C' => "digu",
            'D' => "am",
            'E' => "fm",
            _ => "",
        };

        /// <summary>CW-L (Code 7): Signale unter der Anzeige klingen höher.</summary>
        public static bool IsLowerSideband(char code) => char.ToUpperInvariant(code) is '1' or '6' or '7' or '8';

        /// <summary>MD-Code für eine Betriebsart des Programms; <paramref name="cwLower"/> wählt CW-L statt CW-U.</summary>
        public static char? ModeCode(string mode, bool cwLower = false) => (mode ?? "").Trim().ToLowerInvariant() switch
        {
            "lsb" => '1',
            "usb" => '2',
            "cw" => cwLower ? '7' : '3',
            "cwu" => '3',
            "cwl" or "cwr" => '7',
            "fm" or "wfm" => '4',
            "nfm" => 'B',
            "am" or "sam" or "dsb" => '5',
            "digl" => '8',
            "digu" or "data" => 'C',
            _ => null,
        };

        /// <summary>
        /// S-Meter «SM0nnn» (0…255) in dBm. Stützpunkte wie in Hamlib für den FT-991 (130 = S9 = −73 dBm,
        /// 0 = S0, 220 = S9+60); dazwischen linear.
        /// </summary>
        public static float SMeterDbm(int raw)
        {
            ReadOnlySpan<(int raw, float db)> cal = stackalloc (int, float)[]
            {
                (0, -54), (12, -48), (27, -42), (40, -36), (55, -30), (65, -24), (80, -18),
                (95, -12), (112, -6), (130, 0), (150, 10), (172, 20), (190, 30), (200, 40), (210, 50), (220, 60), (255, 70),
            };
            raw = Math.Clamp(raw, 0, 255);
            for (int i = 1; i < cal.Length; i++)
            {
                if (raw <= cal[i].raw)
                {
                    var (r0, d0) = cal[i - 1];
                    var (r1, d1) = cal[i];
                    float db = d0 + (d1 - d0) * (raw - r0) / Math.Max(1, r1 - r0);
                    return -73 + db;
                }
            }
            return -73 + 70;
        }

        /// <summary>Stützpunkte (Rohwert 0…255 → Wert) linear verbinden.</summary>
        private static double Interp((int raw, double v)[] cal, int raw)
        {
            raw = Math.Clamp(raw, 0, 255);
            for (int i = 1; i < cal.Length; i++)
                if (raw <= cal[i].raw)
                {
                    var (r0, v0) = cal[i - 1];
                    var (r1, v1) = cal[i];
                    return v0 + (v1 - v0) * (raw - r0) / Math.Max(1, r1 - r0);
                }
            return cal[^1].v;
        }

        /// <summary>«RM5nnn»: Ausgangsleistung in Watt (Näherung, Stützpunkte wie in Hamlib für den FT-991).</summary>
        public static double PowerW(int raw) => Interp(PowerCal, raw);
        private static readonly (int raw, double v)[] PowerCal = { (0, 0), (10, 0.8), (50, 8), (100, 26), (150, 54), (200, 92), (250, 140), (255, 154) };

        /// <summary>«RM6nnn»: Stehwellenverhältnis (Näherung, Stützpunkte wie in Hamlib für den FT-991).</summary>
        public static double Swr(int raw) => Interp(SwrCal, raw);
        private static readonly (int raw, double v)[] SwrCal = { (0, 1.0), (26, 1.2), (52, 1.5), (89, 2.0), (126, 3.0), (173, 4.0), (236, 5.0), (255, 25.0) };

        /// <summary>«RM4nnn»: ALC von 0 bis 1.</summary>
        public static double Alc(int raw) => Math.Clamp(raw, 0, 255) / 255.0;

        /// <summary>«KP»: 00 = 300 Hz … 75 = 1050 Hz in 10-Hz-Schritten.</summary>
        public static int PitchFromKp(int kp) => 300 + 10 * Math.Clamp(kp, 0, 75);
        public static int KpFromPitch(int hz) => Math.Clamp((int)Math.Round((hz - 300) / 10.0), 0, 75);

        /// <summary>Eine Antwort «XX…» (ohne «;») in Befehl und Parameter.</summary>
        public static bool Split(string answer, out string cmd, out string arg)
        {
            cmd = arg = "";
            if (answer == null || answer.Length < 2) return false;
            cmd = answer.Substring(0, 2).ToUpperInvariant();
            arg = answer.Substring(2);
            return true;
        }

        public static bool TryInt(string s, out int v) => int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v);
        public static bool TryLong(string s, out long v) => long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v);

        // ================================================================ CW-Text

        /// <summary>Zeichen, die der Textspeicher des FT-991A sendet (dazu Leerzeichen).</summary>
        private const string MemoryChars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789/?.,-=+()':@!";

        /// <summary>
        /// Text für den Textspeicher des Funkgeräts (Befehl KM): Großbuchstaben, eine Zeile, nur Zeichen, die das Gerät kennt.
        /// Zusammengezogene Betriebszeichen des Programms: |AR| → «+», |BT| → «=», |KN| → «(»; die übrigen (|SK|…) als Buchstaben.
        /// «#» (Zählnummer), «}» (Ende) und «;» (CAT-Ende) fallen weg.
        /// </summary>
        public static string MemoryText(string text)
        {
            string t = (text ?? "").ToUpperInvariant().Replace('\r', ' ').Replace('\n', ' ').Replace('\t', ' ');
            t = t.Replace("|AR|", "+").Replace("|BT|", "=").Replace("|KN|", "(").Replace("|", "");
            var sb = new StringBuilder(t.Length);
            bool space = false;
            foreach (char c in t)
            {
                if (c == ' ') { if (!space && sb.Length > 0) sb.Append(' '); space = true; continue; }
                if (MemoryChars.IndexOf(c) < 0) continue;
                sb.Append(c);
                space = false;
            }
            return sb.ToString();
        }

        /// <summary>
        /// Teilt den Text in Stücke für den Textspeicher (höchstens <paramref name="max"/> Zeichen, möglichst an Leerzeichen).
        /// Das Leerzeichen an einer Trennstelle bleibt am Ende des Stücks, damit die Wortpause gesendet wird.
        /// </summary>
        public static List<string> Chunks(string text, int max = 49)
        {
            var list = new List<string>();
            string t = text ?? "";
            while (t.Length > 0)
            {
                if (t.Length <= max) { list.Add(t); break; }
                int cut = t.LastIndexOf(' ', max - 1);
                if (cut < max / 3) cut = max - 1;
                list.Add(t.Substring(0, cut + 1));
                t = t.Substring(cut + 1);
            }
            return list;
        }

        /// <summary>«KM5CQ DE DA6NEL};» – Text in Speicher 1…5 schreiben («}» beendet den Text).</summary>
        public static string KeyerMemory(int slot, string chunk) => "KM" + Math.Clamp(slot, 1, 5).ToString(CultureInfo.InvariantCulture) + chunk + "};";

        /// <summary>«KY6;» … «KYA;» – Textspeicher 1…5 abspielen (KY1…KY5 sind die über die Taste besprochenen Speicher).</summary>
        public static string PlayMemory(int slot) => "KY" + "6789A"[Math.Clamp(slot, 1, 5) - 1] + ";";

        /// <summary>
        /// Tastfolge eines Textes in Punktlängen: positive Zahl = Taste gedrückt, negative = Pause; je Zeichen das Ende in
        /// <paramref name="charEnds"/> (Index im Ergebnis, nach dem das Zeichen gesendet ist). |XX| werden ohne Zeichenpause gegeben.
        /// </summary>
        public static List<int> Elements(string text, List<(int index, string echo)>? charEnds = null)
        {
            var el = new List<int>();
            string t = (text ?? "").ToUpperInvariant();
            int i = 0;
            bool first = true;
            while (i < t.Length)
            {
                char c = t[i];
                if (c is ' ' or '\r' or '\n' or '\t')
                {
                    // Wortpause 7: nach dem Zeichen kommen schon 3, hier 4 dazu
                    if (el.Count > 0 && el[^1] < 0) el[^1] = -7; else el.Add(-7);
                    charEnds?.Add((el.Count - 1, " "));
                    i++; continue;
                }
                string symbols;
                string echo;
                if (c == '|')
                {
                    int end = t.IndexOf('|', i + 1);
                    if (end < 0) { i++; continue; }
                    string ps = t.Substring(i + 1, end - i - 1);
                    var sb = new StringBuilder();
                    foreach (char p in ps) if (Morse.MorseCode.Encode.TryGetValue(p, out var s)) sb.Append(s);
                    symbols = sb.ToString();
                    echo = ps;
                    i = end + 1;
                }
                else
                {
                    i++;
                    if (!Morse.MorseCode.Encode.TryGetValue(c, out var s)) continue;
                    symbols = s;
                    echo = c.ToString();
                }
                if (symbols.Length == 0) continue;
                if (!first && el.Count > 0 && el[^1] > 0) el.Add(-3);
                for (int k = 0; k < symbols.Length; k++)
                {
                    if (k > 0) el.Add(-1);
                    el.Add(symbols[k] == '-' ? 3 : 1);
                }
                el.Add(-3);
                charEnds?.Add((el.Count - 1, echo));
                first = false;
            }
            return el;
        }

        /// <summary>
        /// CW als Tonsignal (wie Fldigi in DATA-LSB/USB): Sinus mit <paramref name="toneHz"/>, Flanken als angehobener Kosinus
        /// über <paramref name="edgeMs"/>, Pegel 0…1. Vorne <paramref name="leadMs"/> Stille (Umschaltzeit des Senders),
        /// hinten <paramref name="tailMs"/>. In <paramref name="echoes"/> je Zeichen der Abtastwert, an dem es fertig ist.
        /// </summary>
        public static float[] ToneCw(string text, int wpm, double toneHz, double level, double edgeMs, int rate,
            double leadMs = 0, double tailMs = 0, List<(long sample, string echo)>? echoes = null)
        {
            var ends = new List<(int index, string echo)>();
            var el = Elements(text, ends);
            double dot = 1.2 / Math.Max(4, wpm) * rate;          // Abtastwerte je Punkt
            long lead = (long)Math.Round(leadMs / 1000.0 * rate);
            long tail = (long)Math.Round(tailMs / 1000.0 * rate);
            double units = 0;
            foreach (int e in el) units += Math.Abs(e);
            long total = lead + (long)Math.Round(units * dot) + tail;
            var buf = new float[Math.Max(0, total)];
            int edge = Math.Max(1, (int)Math.Round(Math.Clamp(edgeMs, 1, 20) / 1000.0 * rate));
            double amp = Math.Clamp(level, 0, 1);
            double w = 2 * Math.PI * toneHz / rate;
            double t = lead;
            int k = 0;
            for (int i = 0; i < el.Count; i++)
            {
                long start = (long)Math.Round(t);
                t += Math.Abs(el[i]) * dot;
                long end = (long)Math.Round(t);
                if (el[i] > 0)
                {
                    long len = end - start;
                    int ed = (int)Math.Min(edge, len / 2);
                    for (long n = 0; n < len && start + n < buf.Length; n++)
                    {
                        double g = 1;
                        if (n < ed) g = 0.5 - 0.5 * Math.Cos(Math.PI * n / ed);
                        else if (n >= len - ed) g = 0.5 - 0.5 * Math.Cos(Math.PI * (len - n) / ed);
                        // Phase am Gesamtzeitpunkt: durchgehend, keine Sprünge zwischen Elementen
                        buf[start + n] = (float)(amp * g * Math.Sin(w * (start + n)));
                    }
                }
                while (k < ends.Count && ends[k].index == i) { echoes?.Add((end, ends[k].echo)); k++; }
            }
            return buf;
        }

        /// <summary>Dauer eines Textes in Millisekunden bei <paramref name="wpm"/> (PARIS: Punkt = 1200 / WPM ms).</summary>
        public static double DurationMs(string text, int wpm)
        {
            double dot = 1200.0 / Math.Max(4, wpm);
            double sum = 0;
            foreach (int e in Elements(text)) sum += Math.Abs(e);
            return sum * dot;
        }

        // ================================================================ Filter, Leistung (0.9.7)

        /// <summary>Breiten zum Befehl SH (Index 00…17) in CW/RTTY/DATA beim FT-991A (wie Hamlib ft991_cw_widths).</summary>
        public static readonly int[] CwWidths = { 0, 50, 100, 150, 200, 250, 300, 350, 400, 450, 500, 800, 1200, 1400, 1700, 2000, 2400, 3000 };
        /// <summary>Breiten zum Befehl SH (Index 00…21) in SSB beim FT-991A.</summary>
        public static readonly int[] SsbWidths = { 0, 200, 400, 600, 850, 1100, 1350, 1500, 1650, 1800, 1950, 2100, 2200, 2300, 2400, 2500, 2600, 2700, 2800, 2900, 3000, 3200 };

        /// <summary>Kleinster Index, dessen Breite mindestens <paramref name="hz"/> ist (1…Ende).</summary>
        public static int WidthIndex(int hz, bool cw)
        {
            var t = cw ? CwWidths : SsbWidths;
            for (int i = 1; i < t.Length; i++) if (hz <= t[i]) return i;
            return t.Length - 1;
        }

        /// <summary>Breite zum Index; 0 = Grundeinstellung des Geräts (CW: 500 Hz schmal, 2400 Hz breit).</summary>
        public static int WidthHz(int index, bool cw, bool narrow)
        {
            var t = cw ? CwWidths : SsbWidths;
            if (index > 0 && index < t.Length) return t[index];
            return cw ? (narrow ? 500 : 2400) : (narrow ? 1800 : 3000);
        }

        /// <summary>Höchstleistung des FT-991A: 100 W auf Kurzwelle und 6 m, 50 W auf 2 m und 70 cm.</summary>
        public static int MaxPowerW(long hz) => hz >= 100_000_000 ? 50 : 100;

        /// <summary>«PC050;» – Leistung 5…100 W (auf 2 m/70 cm höchstens 50 W).</summary>
        // ---- weitere Filter (0.9.9): IF SHIFT, APF, AGC, Stärke NB/DNR, manueller Notch
        /// <summary>IF SHIFT: IS0 + Vorzeichen + 4 Stellen, −1000 … +1000 Hz in 20-Hz-Schritten.</summary>
        public static string SetIfShift(int hz)
        {
            hz = (int)Math.Round(Math.Clamp(hz, -1000, 1000) / 20.0) * 20;
            return "IS0" + (hz < 0 ? "-" : "+") + Math.Abs(hz).ToString("D4", CultureInfo.InvariantCulture) + ";";
        }
        /// <summary>APF an/aus: CO02 + 0001/0000.</summary>
        public static string SetApf(bool on) => on ? "CO020001;" : "CO020000;";
        /// <summary>APF-Mitte: CO03 + 0000–0050 (−250 … +250 Hz in 10-Hz-Schritten).</summary>
        public static string SetApfOffset(int hz) => "CO03" + ApfRaw(hz).ToString("D4", CultureInfo.InvariantCulture) + ";";
        public static int ApfRaw(int hz) => (int)Math.Round(Math.Clamp(hz, -250, 250) / 10.0) + 25;
        public static int ApfHz(int raw) => (Math.Clamp(raw, 0, 50) - 25) * 10;
        /// <summary>AGC: GT0 + 0 aus, 1 fast, 2 mid, 3 slow, 4 auto.</summary>
        public static string SetAgc(int mode) => "GT0" + Math.Clamp(mode, 0, 4).ToString(CultureInfo.InvariantCulture) + ";";
        /// <summary>Nächste AGC-Stufe beim Klick: FAST → MID → SLOW → AUTO → AUS → FAST (auto-fast/mid/slow zählen als AUTO).</summary>
        public static int NextAgc(int mode) => mode switch { 1 => 2, 2 => 3, 3 => 4, >= 4 => 0, _ => 1 };
        public static string AgcName(int mode) => mode switch { 0 => "AUS", 1 => "FAST", 2 => "MID", 3 => "SLOW", >= 4 => "AUTO", _ => "—" };
        /// <summary>Stärke Störaustaster: NL0 + 000–010.</summary>
        public static string SetNbLevel(int level) => "NL0" + Math.Clamp(level, 0, 10).ToString("D3", CultureInfo.InvariantCulture) + ";";
        /// <summary>Stärke Rauschminderung: RL0 + 01–15.</summary>
        public static string SetDnrLevel(int level) => "RL0" + Math.Clamp(level, 1, 15).ToString("D2", CultureInfo.InvariantCulture) + ";";
        /// <summary>Manueller Notch an/aus: BP00 + 001/000; Frequenz: BP01 + 001–320 (10-Hz-Schritte).</summary>
        public static string SetManualNotch(bool on) => on ? "BP00001;" : "BP00000;";
        public static string SetNotchHz(int hz) => "BP01" + ((int)Math.Round(Math.Clamp(hz, 10, 3200) / 10.0)).ToString("D3", CultureInfo.InvariantCulture) + ";";

        /// <summary>RF GAIN setzen: RG0 + 000–255.</summary>
        public static string SetRfGain(int value) => "RG0" + Math.Clamp(value, 0, 255).ToString("D3", CultureInfo.InvariantCulture) + ";";

        /// <summary>RF GAIN in Prozent (0–100) und zurück (0–255).</summary>
        public static int RfPercent(int raw) => raw < 0 ? -1 : (int)Math.Round(Math.Clamp(raw, 0, 255) * 100 / 255.0);
        public static int RfRaw(int percent) => (int)Math.Round(Math.Clamp(percent, 0, 100) * 255 / 100.0);

        public static string SetPower(int watt, long hz) => "PC" + Math.Clamp(watt, 5, MaxPowerW(hz)).ToString("D3", CultureInfo.InvariantCulture) + ";";
    }
}
