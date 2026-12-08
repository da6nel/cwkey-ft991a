// HF-Sun-SDR — decodificatore e keyer CW per SunSDR2 DX via TCI
// Copyright (C) 2026 IZ0JNY
// Anpassung für Yaesu FT-991A, 2026
// SPDX-License-Identifier: GPL-3.0-or-later

using System;

namespace HfSunSdr.Yaesu
{
    /// <summary>
    /// Macht aus dem NF-Audio eines klassischen Funkgeräts (reell, 48 kHz) einen komplexen IQ-Strom mit 16 kHz, damit der
    /// Skimmer auch ohne IQ-Ausgang arbeiten kann – dann eben nur über die Breite des NF-Filters (beim FT-991A bis 3 kHz).
    /// Ablauf: Tiefpass und Dezimierung 48 → 16 kHz, Mischung um −<see cref="ShiftHz"/>, komplexer Tiefpass ±<see cref="PassHz"/>
    /// (unterdrückt das Spiegelbild der reellen NF). NF-Frequenz <c>a</c> landet bei <c>a − ShiftHz</c> im IQ-Strom.
    /// </summary>
    public sealed class AudioToIq
    {
        public const int OutRate = 16000;
        public double ShiftHz { get; }
        public double PassHz { get; }

        private readonly int _inRate;
        private readonly int _decim;
        private readonly float[] _aaTaps;
        private readonly float[] _aaHist;
        private int _aaPos, _phaseIn;
        private readonly float[] _lpTaps;
        private readonly float[] _hi, _hq;
        private int _lpPos;
        private double _c = 1, _s;
        private readonly double _wc, _ws;
        private int _renorm;
        private float[] _out = new float[2048];

        public AudioToIq(int inRate = 48000, double shiftHz = 1500, double passHz = 1450)
        {
            _inRate = inRate;
            _decim = Math.Max(1, (int)Math.Round(inRate / (double)OutRate));
            ShiftHz = shiftHz;
            PassHz = passHz;
            // Anti-Aliasing vor der Dezimierung: Durchlass bis ~3,5 kHz reicht (NF-Filter des Geräts ≤ 3 kHz)
            _aaTaps = Lowpass(63, 3800.0 / inRate);
            _aaHist = new float[_aaTaps.Length];
            // komplexer Tiefpass bei 16 kHz: ±1450 Hz, Sperrbereich ab ~1650 Hz
            _lpTaps = Lowpass(255, (passHz + 100) / OutRate, blackman: true);
            _hi = new float[_lpTaps.Length];
            _hq = new float[_lpTaps.Length];
            double w = -2 * Math.PI * shiftHz / OutRate;
            _wc = Math.Cos(w); _ws = Math.Sin(w);
        }

        private static float[] Lowpass(int n, double fc, bool blackman = false)
        {
            var t = new float[n];
            double sum = 0;
            for (int i = 0; i < n; i++)
            {
                double k = i - (n - 1) / 2.0;
                double sinc = k == 0 ? 2 * fc : Math.Sin(2 * Math.PI * fc * k) / (Math.PI * k);
                double x = 2 * Math.PI * i / (n - 1);
                double win = blackman ? 0.42 - 0.5 * Math.Cos(x) + 0.08 * Math.Cos(2 * x) : 0.54 - 0.46 * Math.Cos(x);
                t[i] = (float)(sinc * win);
                sum += t[i];
            }
            for (int i = 0; i < n; i++) t[i] = (float)(t[i] / sum);
            return t;
        }

        /// <summary>
        /// NF-Block hinein; zurück das IQ-Feld (I,Q abwechselnd) und die Anzahl der Paare. <paramref name="mirror"/> spiegelt
        /// das Spektrum (für LSB/CW-L, wo höhere NF eine tiefere HF bedeutet). Das Feld wird beim nächsten Aufruf wiederverwendet.
        /// </summary>
        public float[] Process(float[] audio, int count, bool mirror, out int pairs)
        {
            int maxOut = count / _decim + 2;
            if (_out.Length < maxOut * 2) _out = new float[maxOut * 2];
            pairs = 0;
            int nAa = _aaTaps.Length, nLp = _lpTaps.Length;
            for (int i = 0; i < count; i++)
            {
                _aaHist[_aaPos] = audio[i];
                _aaPos = (_aaPos + 1) % nAa;
                if (++_phaseIn < _decim) continue;
                _phaseIn = 0;
                // Tiefpass + Dezimierung (nur jeder _decim-te Wert wird gerechnet)
                double y = 0;
                int p = _aaPos;
                for (int k = 0; k < nAa; k++) { y += _aaTaps[k] * _aaHist[p]; if (++p == nAa) p = 0; }
                // Mischung
                double re = y * _c, im = y * _s;
                double c2 = _c * _wc - _s * _ws;
                _s = _c * _ws + _s * _wc;
                _c = c2;
                if (++_renorm >= 4096) { _renorm = 0; double m = 1 / Math.Sqrt(_c * _c + _s * _s); _c *= m; _s *= m; }
                _hi[_lpPos] = (float)re;
                _hq[_lpPos] = (float)im;
                _lpPos = (_lpPos + 1) % nLp;
                double oi = 0, oq = 0;
                int q = _lpPos;
                for (int k = 0; k < nLp; k++) { oi += _lpTaps[k] * _hi[q]; oq += _lpTaps[k] * _hq[q]; if (++q == nLp) q = 0; }
                // ×2: die reelle NF hat nur die halbe Leistung im positiven Spektrum
                _out[2 * pairs] = (float)(2 * oi);
                _out[2 * pairs + 1] = (float)(mirror ? -2 * oq : 2 * oq);
                pairs++;
            }
            return _out;
        }
    }
}
