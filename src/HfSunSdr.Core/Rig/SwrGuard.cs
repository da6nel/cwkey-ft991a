// CWKey FT-991A Edition (DA6NEL) — SWR-Abschaltung beim Senden
// SPDX-License-Identifier: GPL-3.0-or-later

namespace HfSunSdr.Rig
{
    /// <summary>
    /// Löst aus, wenn zwei verschiedene Messungen hintereinander über der Grenze liegen. Die Anzeige läuft schneller als die
    /// Abfrage des Geräts: Ohne die Nummer der Messung würde ein einzelner Ausreißer doppelt zählen.
    /// </summary>
    public sealed class SwrGuard
    {
        private int _over;
        private long _last = -1;

        /// <summary>Vor jeder neuen Sendung.</summary>
        public void Reset() => _over = 0;

        /// <param name="reading">Laufende Nummer der Messung; negativ, wenn das Gerät keine zählt (dann gilt jeder Aufruf).</param>
        public bool Trips(double swr, double limit, long reading)
        {
            if (double.IsNaN(swr) || (reading >= 0 && reading == _last)) return false;
            _last = reading;
            _over = swr > limit ? _over + 1 : 0;
            if (_over < 2) return false;
            _over = 0;
            return true;
        }
    }
}
