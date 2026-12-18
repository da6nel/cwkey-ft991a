// CWKey FT-991A Edition (DA6NEL) — weitere Empfangsfilter: IF SHIFT, APF, AGC, Stärke NB/DNR, manueller Notch (0.9.9)
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Threading.Tasks;

namespace HfSunSdr.Rig
{
    /// <summary>
    /// Zusätzliche Filter der Geräteleiste. Bisher nur das FT-991A über CAT (Befehle IS, CO, GT, NL, RL, BP);
    /// über rigctld bleiben diese Tasten ausgeblendet.
    /// </summary>
    public interface IRigFilters
    {
        /// <summary>IF SHIFT in Hz, −1000 … +1000 (<see cref="int.MinValue"/> = unbekannt).</summary>
        int IfShift { get; }
        /// <summary>Audio-Peak-Filter an.</summary>
        bool Apf { get; }
        /// <summary>Mitte des APF gegenüber dem CW-Ton in Hz, −250 … +250 (<see cref="int.MinValue"/> = unbekannt).</summary>
        int ApfOffset { get; }
        /// <summary>AGC: 0 aus, 1 fast, 2 mid, 3 slow, 4–6 auto (-1 = unbekannt).</summary>
        int Agc { get; }
        /// <summary>Stärke des Störaustasters 0–10 (-1 = unbekannt).</summary>
        int NbLevel { get; }
        /// <summary>Stärke der Rauschminderung 1–15 (-1 = unbekannt).</summary>
        int DnrLevel { get; }
        /// <summary>Manueller Notch an.</summary>
        bool ManualNotch { get; }
        /// <summary>Frequenz des manuellen Notch in Hz, 10–3200 (-1 = unbekannt).</summary>
        int NotchHz { get; }

        Task<bool> SetIfShiftAsync(int hz);
        Task<bool> SetApfAsync(bool on);
        Task<bool> SetApfOffsetAsync(int hz);
        Task<bool> SetAgcAsync(int mode);
        Task<bool> SetNbLevelAsync(int level);
        Task<bool> SetDnrLevelAsync(int level);
        Task<bool> SetManualNotchAsync(bool on);
        Task<bool> SetNotchHzAsync(int hz);
    }
}
