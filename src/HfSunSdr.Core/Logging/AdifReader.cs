// CWKey FT-991A Edition (DA6NEL) — ADIF-Datei lesen: schon gearbeitet? letzte QSOs
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace HfSunSdr.Logging
{
    /// <summary>Ein QSO aus der ADIF-Datei, nur das, was der QSO-Assistent braucht.</summary>
    public sealed record LoggedQso(string Call, string Band, DateTime Utc, string Name, string Qth = "", string Grid = "");

    /// <summary>
    /// Liest eine ADIF-Datei (Felder «&lt;NAME:Länge&gt;Wert», Länge in Byte, Records bis &lt;EOR&gt;). Dient für
    /// „Schon gearbeitet“ und die Liste der letzten QSOs; neue QSOs kommen mit <see cref="Add"/> dazu.
    /// </summary>
    public sealed class AdifLog
    {
        private readonly List<LoggedQso> _all = new();
        private readonly Dictionary<string, List<LoggedQso>> _byCall = new(StringComparer.OrdinalIgnoreCase);
        private readonly object _lock = new();

        public int Count { get { lock (_lock) return _all.Count; } }

        public static AdifLog Load(string path)
        {
            var log = new AdifLog();
            try { if (File.Exists(path)) foreach (var q in Parse(File.ReadAllBytes(path))) log.Add(q); }
            catch { }
            return log;
        }

        public void Add(LoggedQso q)
        {
            if (string.IsNullOrWhiteSpace(q.Call)) return;
            lock (_lock)
            {
                _all.Add(q);
                string key = Base(q.Call);
                if (!_byCall.TryGetValue(key, out var l)) _byCall[key] = l = new List<LoggedQso>();
                l.Add(q);
            }
        }

        /// <summary>Alle QSOs (Kopie), z. B. für die Wertung einer Aktion.</summary>
        public List<LoggedQso> All() { lock (_lock) return _all.ToList(); }

        /// <summary>Alle QSOs mit diesem Rufzeichen (auch mit /P, /M …), neueste zuerst.</summary>
        public List<LoggedQso> Worked(string call)
        {
            lock (_lock)
                return _byCall.TryGetValue(Base(call), out var l) ? l.OrderByDescending(q => q.Utc).ToList() : new List<LoggedQso>();
        }

        /// <summary>
        /// Was aus früheren QSOs über die Station bekannt ist, jeweils die neueste Angabe. Der Name gilt auch für /P und /M;
        /// QTH und Locator nur bei genau diesem Rufzeichen, denn unterwegs sind sie andere.
        /// </summary>
        public (string Name, string Qth, string Grid) Known(string call)
        {
            string c = (call ?? "").Trim();
            var all = Worked(c);
            var same = all.Where(q => string.Equals(q.Call, c, StringComparison.OrdinalIgnoreCase)).ToList();
            static string First(IEnumerable<string> v) => v.FirstOrDefault(x => x.Length > 0) ?? "";
            return (First(all.Select(q => q.Name)), First(same.Select(q => q.Qth)), First(same.Select(q => q.Grid)));
        }

        /// <summary>Die letzten <paramref name="n"/> QSOs, neueste zuerst.</summary>
        public List<LoggedQso> Recent(int n)
        {
            lock (_lock) return _all.OrderByDescending(q => q.Utc).Take(n).ToList();
        }

        /// <summary>Rufzeichen ohne Zusätze: DL1ABC/P → DL1ABC, OE/DL1ABC → DL1ABC.</summary>
        public static string Base(string call)
        {
            string best = "";
            foreach (var p in (call ?? "").Trim().ToUpperInvariant().Split('/', StringSplitOptions.RemoveEmptyEntries))
                if (p.Length > best.Length) best = p;
            return best;
        }

        /// <summary>Records aus dem Inhalt einer ADIF-Datei (öffentlich für die Tests).</summary>
        public static IEnumerable<LoggedQso> Parse(byte[] data)
        {
            foreach (var f in Records(data))
                if (f.TryGetValue("CALL", out var call) && call.Length > 0) yield return Make(f);
        }

        /// <summary>Alle Records als Feld → Wert (Feldnamen in Großbuchstaben).</summary>
        public static IEnumerable<Dictionary<string, string>> Records(byte[] data)
        {
            var f = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            int i = 0;
            bool header = Array.IndexOf(data, (byte)'<') > 0;   // Text vor dem ersten Feld = Kopf bis <EOH>
            while (i < data.Length)
            {
                int lt = Array.IndexOf(data, (byte)'<', i);
                if (lt < 0) break;
                int gt = Array.IndexOf(data, (byte)'>', lt + 1);
                if (gt < 0) break;
                string tag = Encoding.ASCII.GetString(data, lt + 1, gt - lt - 1);
                string[] parts = tag.Split(':');
                string name = parts[0].Trim().ToUpperInvariant();
                i = gt + 1;
                if (name == "EOH") { header = false; f.Clear(); continue; }
                if (name == "EOR")
                {
                    if (!header && f.Count > 0) yield return f;
                    f = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    continue;
                }
                if (parts.Length < 2 || !int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int len) || len < 0) continue;
                len = Math.Min(len, data.Length - i);
                f[name] = Encoding.UTF8.GetString(data, i, len).Trim();
                i += len;
            }
        }

        private static LoggedQso Make(Dictionary<string, string> f)
        {
            string call = f["CALL"].ToUpperInvariant();
            string band = f.TryGetValue("BAND", out var b) ? b.ToLowerInvariant() : "";
            if (band.Length == 0 && f.TryGetValue("FREQ", out var fr) && double.TryParse(fr, NumberStyles.Float, CultureInfo.InvariantCulture, out double mhz))
                band = Adif.Band((long)Math.Round(mhz * 1e6));
            DateTime utc = DateTime.MinValue;
            if (f.TryGetValue("QSO_DATE", out var d))
            {
                string t = f.TryGetValue("TIME_ON", out var tt) ? tt.PadRight(6, '0')[..6] : "000000";
                DateTime.TryParseExact(d + t, "yyyyMMddHHmmss", CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out utc);
            }
            return new LoggedQso(call, band, utc, f.GetValueOrDefault("NAME", ""), f.GetValueOrDefault("QTH", ""), f.GetValueOrDefault("GRIDSQUARE", "").ToUpperInvariant());
        }
    }
}
