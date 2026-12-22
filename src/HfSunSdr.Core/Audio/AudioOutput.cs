// HF-Sun-SDR — decodificatore e keyer CW per SunSDR2 DX via TCI
// Copyright (C) 2026 IZ0JNY
// Anpassung für Yaesu FT-991A: CW als Ton über die Soundkarte (wie Fldigi), 2026
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Threading;
using PortAudioSharp;

namespace HfSunSdr.Audio
{
    /// <summary>
    /// Audiowiedergabe auf eine Soundkarte mit PortAudio, z. B. in den «USB Audio CODEC» des FT-991A. Der Strom läuft
    /// ständig (Stille, wenn nichts ansteht); Blöcke werden in eine Warteschlange gelegt. <see cref="Played"/> zählt die
    /// gespielten Abtastwerte, damit das Echo der gesendeten Zeichen zum Ton passt.
    /// </summary>
    public sealed class AudioOutput : IDisposable
    {
        private PortAudioSharp.Stream? _stream;
        private readonly int _channels;
        private readonly ConcurrentQueue<float[]> _queue = new();
        private float[]? _cur;
        private int _pos;
        private long _played;
        private volatile bool _clear;
        private float[] _tmp = new float[4096];

        public string DeviceName { get; }
        public int SampleRate { get; }
        /// <summary>Bisher gespielte Abtastwerte aus der Warteschlange (Stille zählt nicht).</summary>
        public long Played => Interlocked.Read(ref _played);
        /// <summary>Steht noch etwas zum Abspielen an?</summary>
        public bool Busy => _cur != null || !_queue.IsEmpty;

        public AudioOutput(string nameContains, int sampleRate = 48000)
        {
            AudioInput.Init();
            try
            {
                int dev = -1;
                string want = (nameContains ?? "").Trim();
                int n = PortAudio.DeviceCount;
                if (want.Length > 0)
                {
                    for (int i = 0; i < n && dev < 0; i++)
                    {
                        var d = PortAudio.GetDeviceInfo(i);
                        if (d.maxOutputChannels > 0 && string.Equals(d.name, want, StringComparison.OrdinalIgnoreCase)) dev = i;
                    }
                    for (int i = 0; i < n && dev < 0; i++)
                    {
                        var d = PortAudio.GetDeviceInfo(i);
                        if (d.maxOutputChannels > 0 && d.name.IndexOf(want, StringComparison.OrdinalIgnoreCase) >= 0) dev = i;
                    }
                    if (dev < 0) throw new InvalidOperationException(Lang.T($"Audio: nessuna uscita «{want}»", $"Audio: no output \"{want}\"", $"Audio: kein Ausgang „{want}“", $"Audio : pas de sortie « {want} »"));
                }
                else dev = PortAudio.DefaultOutputDevice;
                if (dev < 0) throw new InvalidOperationException(Lang.T("Audio: nessuna uscita", "Audio: no output device", "Audio: kein Ausgabegerät", "Audio : pas de périphérique de sortie"));
                var info = PortAudio.GetDeviceInfo(dev);
                DeviceName = info.name;
                SampleRate = sampleRate;
                _channels = Math.Clamp(info.maxOutputChannels, 1, 2);
                var p = new StreamParameters
                {
                    device = dev,
                    channelCount = _channels,
                    sampleFormat = SampleFormat.Float32,
                    suggestedLatency = info.defaultLowOutputLatency,
                    hostApiSpecificStreamInfo = IntPtr.Zero,
                };
                _stream = new PortAudioSharp.Stream(null, p, sampleRate, 512, StreamFlags.ClipOff, OnAudio, IntPtr.Zero);
                _stream.Start();
            }
            catch
            {
                try { _stream?.Dispose(); } catch { }
                _stream = null;
                AudioInput.Term();
                throw;
            }
        }

        /// <summary>Mono-Block (−1…1) hinten anhängen.</summary>
        public void Enqueue(float[] samples)
        {
            if (samples.Length > 0) _queue.Enqueue(samples);
        }

        /// <summary>Alles Anstehende verwerfen (der Ton bricht beim nächsten Block ab).</summary>
        public void Clear() => _clear = true;

        private StreamCallbackResult OnAudio(IntPtr input, IntPtr output, uint frameCount, ref StreamCallbackTimeInfo timeInfo, StreamCallbackFlags statusFlags, IntPtr userData)
        {
            int frames = (int)frameCount;
            int total = frames * _channels;
            if (_tmp.Length < total) _tmp = new float[total];
            if (_clear)
            {
                _clear = false;
                while (_queue.TryDequeue(out _)) { }
                _cur = null; _pos = 0;
            }
            int got = 0;
            for (int i = 0; i < frames; i++)
            {
                float v = 0;
                if (_cur == null && _queue.TryDequeue(out var next)) { _cur = next; _pos = 0; }
                if (_cur != null)
                {
                    v = _cur[_pos++];
                    got++;
                    if (_pos >= _cur.Length) _cur = null;
                }
                for (int c = 0; c < _channels; c++) _tmp[i * _channels + c] = v;
            }
            if (got > 0) Interlocked.Add(ref _played, got);
            Marshal.Copy(_tmp, 0, output, total);
            return StreamCallbackResult.Continue;
        }

        public void Dispose()
        {
            var s = _stream;
            _stream = null;
            if (s == null) return;
            try { s.Stop(); } catch { }
            try { s.Dispose(); } catch { }
            AudioInput.Term();
        }
    }
}
