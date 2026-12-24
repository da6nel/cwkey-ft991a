// CWKey FT-991A Edition (DA6NEL) — Messwerte beim Senden
// SPDX-License-Identifier: GPL-3.0-or-later

namespace HfSunSdr.Rig
{
    /// <summary>
    /// Ein Funkgerät, das beim Senden Leistung, SWR und ALC meldet. Werte sind NaN, solange nichts gemessen wurde
    /// (z. B. beim Empfang). ALC von 0 (nichts) bis 1 (voller Ausschlag).
    /// </summary>
    public interface ITxMeters
    {
        double TxPowerW { get; }
        double TxSwr { get; }
        double TxAlc { get; }
        /// <summary>Laufende Nummer der SWR-Messung; −1, wenn das Gerät keine zählt.</summary>
        long TxSwrReading => -1;
    }
}
