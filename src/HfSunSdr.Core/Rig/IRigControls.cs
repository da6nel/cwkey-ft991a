// CWKey FT-991A Edition (DA6NEL) — Bedienung am Gerät: Filter, Störunterdrückung, Leistung, Tuner
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Threading.Tasks;

namespace HfSunSdr.Rig
{
    /// <summary>
    /// Was die Geräteleiste unter den Kopffeldern bedient. Nur Funkgeräte, die das anbieten (FT-991A über CAT oder rigctld),
    /// zeigen die Leiste. Werte, die (noch) nicht bekannt sind: 0 bzw. -1.
    /// </summary>
    public interface IRigControls
    {
        /// <summary>Breite des Empfangsfilters in Hz (0 = unbekannt bzw. Grundeinstellung des Geräts).</summary>
        int FilterHz { get; }
        bool NoiseBlanker { get; }
        /// <summary>Digitale Rauschminderung (DNR).</summary>
        bool NoiseReduction { get; }
        /// <summary>Automatisches Notch (DNF).</summary>
        bool AutoNotch { get; }
        bool Attenuator { get; }
        /// <summary>0 = IPO, 1 = AMP1, 2 = AMP2.</summary>
        int Preamp { get; }
        /// <summary>Eingestellte Sendeleistung in W (-1 = unbekannt).</summary>
        int PowerW { get; }
        /// <summary>Höchste Leistung des Geräts auf der aktuellen Frequenz (FT-991A: 100 W KW/6 m, 50 W 2 m/70 cm).</summary>
        int MaxPowerW { get; }
        /// <summary>RF GAIN, Eingangsverstärkung des Empfängers: 0–255 (-1 = unbekannt). In CWKey als 0–100 % gezeigt.</summary>
        int RfGain { get; }
        /// <summary>Der Antennentuner stimmt gerade ab.</summary>
        bool Tuning { get; }
        /// <summary>SWR am Ende der letzten Abstimmung (NaN = unbekannt).</summary>
        double LastTuneSwr { get; }

        Task<bool> SetFilterAsync(int hz);
        Task<bool> SetNoiseBlankerAsync(bool on);
        Task<bool> SetNoiseReductionAsync(bool on);
        Task<bool> SetAutoNotchAsync(bool on);
        Task<bool> SetAttenuatorAsync(bool on);
        Task<bool> SetPreampAsync(int level);
        Task<bool> SetPowerAsync(int watt);
        /// <summary>RF GAIN setzen (0–255).</summary>
        Task<bool> SetRfGainAsync(int value);
        /// <summary>Tuner einschalten und eine Abstimmung starten.</summary>
        Task<bool> StartTuneAsync();
    }
}
