// CWKey FT-991A Edition (DA6NEL) — Aufnahme (WAV oder MP3) ohne Funkgerät dekodieren.
// Idee und Erkennung des Dateityps nach CWK Aurora von IZ0JNY.
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using NLayer;

namespace HfSunSdr.Dsp
{
    /// <summary>
    /// Eine Aufnahme, mono mit 8 kHz: einlesen, Spektrum für die Übersicht, stärkstes Signal suchen und dekodieren.
    /// Benutzt eine eigene Empfangskette, der laufende Empfang bleibt unberührt.
    /// </summary>
    public sealed class Recording
    {
        /// <summary>Längere Dateien werden abgeschnitten (60 Minuten).</summary>
        public const int MaxSeconds = 3600;

        public float[] Samples { get; }
        public double Seconds => Samples.Length / (double)CwReceiver.Rate;
        public bool Truncated { get; }

        public Recording(float[] samples, bool truncated = false) { Samples = samples; Truncated = truncated; }

        /// <summary>Liest WAV oder MP3; der Inhalt entscheidet, nicht die Endung. Wirft <see cref="InvalidDataException"/>, wenn es keins von beiden ist.</summary>
        public static Recording Load(string path)
        {
            var head = new byte[4];
            int got;
            using (var f = File.OpenRead(path)) got = f.ReadAtLeast(head, 4, false);
            bool wav = got == 4 && head[0] == 'R' && head[1] == 'I' && head[2] == 'F' && head[3] == 'F';
            bool mp3 = got == 4 && !wav && ((head[0] == 'I' && head[1] == 'D' && head[2] == '3') || (head[0] == 0xFF && (head[1] & 0xE0) == 0xE0)
                || path.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase));
            var x = new List<float>();
            try { if (wav) ReadWav(path, x); else if (mp3) ReadMp3(path, x); }
            catch (Exception ex) when (ex is not (IOException or UnauthorizedAccessException) || ex is InvalidDataException or EndOfStreamException) { x.Clear(); }
            if (x.Count == 0) throw new InvalidDataException("no readable MP3 or WAV file");
            int max = MaxSeconds * CwReceiver.Rate;
            bool cut = x.Count > max;
            return new Recording(cut ? x.GetRange(0, max).ToArray() : x.ToArray(), cut);
        }

        private static void ReadWav(string path, List<float> res)
        {
            var (x, rate) = WavFile.ReadMono(path);
            if (rate == CwReceiver.Rate) { res.AddRange(x); return; }
            var rs = new StreamResampler(rate, CwReceiver.Rate);
            for (int i = 0; i < x.Length; i += rate)   // in Sekundenblöcken, damit auch lange Dateien gehen
            {
                int n = Math.Min(rate, x.Length - i);
                res.AddRange(rs.Process(x[i..(i + n)], n));
            }
        }

        private static void ReadMp3(string path, List<float> res)
        {
            using var m = new MpegFile(path);
            int ch = Math.Max(1, m.Channels);
            var rs = new StreamResampler(m.SampleRate, CwReceiver.Rate);
            var buf = new float[4096 * ch];
            var mono = new float[4096];
            int n;
            while ((n = m.ReadSamples(buf, 0, buf.Length) / ch) > 0 && res.Count <= MaxSeconds * CwReceiver.Rate)
            {
                for (int i = 0; i < n; i++)
                {
                    float s = 0;
                    for (int c = 0; c < ch; c++) s += buf[i * ch + c];
                    mono[i] = s / ch;
                }
                res.AddRange(rs.Process(mono, n));
            }
        }

        /// <summary>
        /// Übersicht als Bild: höchstens <paramref name="columns"/> Spalten, je Spalte die Spitzenwerte (dB) aller
        /// Spektrumszeilen dieses Zeitabschnitts, mit <see cref="Spectrum.Bins"/> Frequenzen von 0 bis 2000 Hz.
        /// </summary>
        public float[][] Overview(int columns, CancellationToken ct = default)
        {
            // Anzahl der Zeilen steht vorher fest: gleich in die Spalten einsortieren, das spart bei langen Aufnahmen Speicher
            int total = Samples.Length < Spectrum.W ? 0 : (Samples.Length - Spectrum.W) / Spectrum.Hop + 1;
            if (total == 0) return Array.Empty<float[]>();
            int cols = Math.Min(columns, total), row = 0;
            var res = new float[cols][];
            var sp = new Spectrum();
            sp.Row += r =>
            {
                int c = (int)Math.Min(cols - 1, (long)row++ * cols / total);
                if (res[c] is not { } m) { res[c] = (float[])r.Clone(); return; }
                for (int j = 0; j < m.Length; j++) if (r[j] > m[j]) m[j] = r[j];
            };
            for (int i = 0; i < Samples.Length; i += CwReceiver.Rate)
            {
                ct.ThrowIfCancellationRequested();
                int n = Math.Min(CwReceiver.Rate, Samples.Length - i);
                sp.Process(Samples[i..(i + n)], n);
            }
            return res;
        }

        /// <summary>
        /// Frequenz des stärksten getasteten Signals (200 bis 1500 Hz): Unterschied zwischen lauten und leisen Momenten je
        /// Frequenz. Ein Dauerton oder gleichmäßiges Rauschen hat kaum Unterschied und zählt deshalb nicht.
        /// </summary>
        public double StrongestHz()
        {
            var o = Overview(4000);
            if (o.Length == 0) return 700;
            int lo = (int)Math.Ceiling(200 / Spectrum.BinHz), hi = (int)(1500 / Spectrum.BinHz);
            double best = double.MinValue; int at = (int)(700 / Spectrum.BinHz);
            var v = new float[o.Length];
            for (int k = lo; k <= hi; k++)
            {
                for (int i = 0; i < o.Length; i++) v[i] = o[i][k];
                Array.Sort(v);
                double loud = v[(int)(0.9 * (v.Length - 1))], quiet = v[(int)(0.1 * (v.Length - 1))];
                // Lautstärke zählt mit, damit nicht ein Nebenprodukt des Signals gewinnt
                double score = (loud - quiet) + loud;
                if (score > best) { best = score; at = k; }
            }
            return at * Spectrum.BinHz;
        }

        /// <summary>
        /// Dekodiert ein Signal der Aufnahme. Nach einer Pause von mehr als 5 Sekunden beginnt eine neue Zeile mit der Zeit
        /// in der Aufnahme. <paramref name="onText"/> bekommt den Text, wie er entsteht, <paramref name="progress"/> 0 bis 1.
        /// </summary>
        public string Decode(DeepCwModel? model, double hz, Action<string>? onText = null, Action<double>? progress = null, CancellationToken ct = default)
        {
            var rx = new CwReceiver(hz, 100, model) { AutoTrack = true };
            var sb = new StringBuilder();
            double last = double.NegativeInfinity;
            void Add(string t)
            {
                if (t.Length == 0) return;
                if (!string.IsNullOrWhiteSpace(t))
                {
                    double now = rx.Seconds;
                    if (now - last > 5)
                    {
                        // DeepCW schreibt etwa 2 s später, als es zu hören war
                        double at = Math.Max(0, Math.Min(now, Seconds) - (model != null ? 2 : 0));
                        string head = (sb.Length > 0 ? "\n" : "") + Stamp(at) + "  ";
                        t = t.TrimStart();
                        sb.Append(head); onText?.Invoke(head);
                    }
                    last = now;
                }
                else if (sb.Length == 0) return;
                sb.Append(t); onText?.Invoke(t);
            }
            if (rx.Deep is { } d) d.Text += Add; else rx.Decoder.Text += Add;
            const int block = CwReceiver.Rate / 10;
            for (int i = 0; i < Samples.Length; i += block)
            {
                ct.ThrowIfCancellationRequested();
                int n = Math.Min(block, Samples.Length - i);
                rx.Process(Samples[i..(i + n)], n, CwReceiver.Rate);
                if (i / block % 10 == 0) progress?.Invoke((double)i / Samples.Length);
            }
            // zwei Sekunden Stille: das letzte Zeichen wird abgeschlossen
            var quiet = new float[block];
            for (int i = 0; i < 20; i++) rx.Process(quiet, block, CwReceiver.Rate);
            rx.Deep?.Flush();
            progress?.Invoke(1);
            return sb.ToString();
        }

        /// <summary>Zeit in der Aufnahme: 0:07, 12:45</summary>
        public static string Stamp(double seconds) => string.Format(CultureInfo.InvariantCulture, "{0}:{1:00}", (int)seconds / 60, (int)seconds % 60);
    }
}
