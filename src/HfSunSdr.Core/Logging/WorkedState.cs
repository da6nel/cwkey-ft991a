// CWKey FT-991A Edition (DA6NEL) — Farbe eines Rufzeichens: neu, auf einem anderen Band gearbeitet, auf diesem Band gearbeitet
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Collections.Generic;

namespace HfSunSdr.Logging
{
    public enum WorkedState { New = 0, OtherBand = 1, ThisBand = 2 }

    public static class WorkedInfo
    {
        /// <summary>
        /// Stand eines Rufzeichens laut eigenem Log (auch mit /P, /M …). <paramref name="bands"/> sind die gearbeiteten
        /// Bänder ohne Doppelte, das jüngste zuerst. Ist das eigene Band unbekannt, zählt jedes QSO als „anderes Band“.
        /// </summary>
        public static WorkedState Of(AdifLog log, string call, string? band, out List<string> bands)
        {
            bands = new List<string>();
            var state = WorkedState.New;
            foreach (var q in log.Worked(call))
            {
                if (state == WorkedState.New) state = WorkedState.OtherBand;
                string b = (q.Band ?? "").ToLowerInvariant();
                if (b.Length == 0) continue;
                if (!bands.Contains(b)) bands.Add(b);
                if (!string.IsNullOrEmpty(band) && string.Equals(b, band, StringComparison.OrdinalIgnoreCase)) state = WorkedState.ThisBand;
            }
            return state;
        }
    }
}
