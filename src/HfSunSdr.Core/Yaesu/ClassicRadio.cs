// HF-Sun-SDR — decodificatore e keyer CW per SunSDR2 DX via TCI
// Copyright (C) 2026 IZ0JNY
// Anpassung für Yaesu FT-991A (CAT direkt oder über rigctld, USB-Audio, CW), 2026
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO.Ports;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

namespace HfSunSdr.Yaesu
{
    /// <summary>Wie CW gesendet wird.</summary>
    public enum YaesuKeying
    {
        /// <summary>
        /// Über den Keyer des Funkgeräts per CAT: direkt Textspeicher (KM/KY), über rigctld der Hamlib-Befehl send_morse
        /// (der intern ebenfalls KM1/KY6 benutzt). Sauberes Timing, keine zweite Schnittstelle.
        /// </summary>
        Memory = 0,
        /// <summary>Tasten über DTR der zweiten virtuellen COM-Schnittstelle („Standard COM Port“), Menü 060 PC KEYING = DTR.</summary>
        Dtr = 1,
        /// <summary>Tasten über RTS der zweiten virtuellen COM-Schnittstelle, Menü 060 PC KEYING = RTS.</summary>
        Rts = 2,
        /// <summary>
        /// CW als Ton über die Soundkarte in DATA-LSB/USB (wie Fldigi): PTT per CAT, das Audio geht in den USB Audio CODEC.
        /// Menü 070 DATA IN SELECT = REAR, 071 DATA PTT SELECT = DAKY, 072 DATA PORT SELECT = USB.
        /// </summary>
        Audio = 3,
    }

    /// <summary>
    /// Gemeinsamer Teil für klassische Funkgeräte ohne Netzwerk-Audio (hier das FT-991A): Empfangsaudio von der
    /// USB-Soundkarte, daraus ein schmaler IQ-Strom für den Skimmer, CW-Warteschlange mit Echo, Tasten über DTR/RTS.
    /// Die Steuerung (CAT direkt oder rigctld) steckt in den abgeleiteten Klassen.
    /// </summary>
    public abstract class ClassicRadio : Rig.IRadio
    {
        protected readonly YaesuKeying Keying;
        private readonly string _keyPort;
        private readonly string _audioDevice;
        private readonly bool _cwDirectFreq;
        protected readonly CancellationTokenSource Cts = new();
        private SerialPort? _key;
        private Audio.AudioInput? _audio;
        /// <summary>Name des geöffneten Audio-Eingangs, leer wenn er sich nicht öffnen ließ (für „Einrichtung prüfen“).</summary>
        public string AudioDeviceName => _audio?.DeviceName ?? "";
        public bool AudioOpen => _audio != null;
        /// <summary>Letzte Fehlermeldung beim Öffnen des Audio-Eingangs.</summary>
        public string AudioError { get; private set; } = "";
        private Audio.AudioOutput? _out;
        private AudioToIq? _toIq;

        protected ClassicRadio(YaesuKeying keying, string keyPort, string audioDevice, bool cwDirectFreq)
        {
            Keying = keying;
            _keyPort = (keyPort ?? "").Trim();
            _audioDevice = audioDevice ?? "";
            _cwDirectFreq = cwDirectFreq;
        }

        public abstract string LinkName { get; }
        public abstract string Endpoint { get; }
        public abstract void Start();

        // ================================================================ Ereignisse

        public event Action<string>? Log;
        public event Action? StateChanged;
        public event Action<float[], int, int>? RxAudio;
        public event Action<float[], int, int, long>? IqData;
        public event Action<string>? CwMonitor;
        public event Action? CwQueueEmpty;
        /// <summary>Einzelheiten (Befehle, Antworten) nur für die Protokolldatei.</summary>
        public event Action<string>? Trace;

        protected void Write(string s) { try { Log?.Invoke(s); } catch { } }
        protected void TraceLine(string s) { try { Trace?.Invoke(s); } catch { } }
        protected void Changed() { try { StateChanged?.Invoke(); } catch { } }
        protected void Echo(string s) { try { CwMonitor?.Invoke(s); } catch { } }

        // ================================================================ Zustand

        public string Status { get; protected set; } = Lang.T("CAT non collegato", "CAT not connected", "CAT nicht verbunden", "CAT non connecté");
        public bool Connected { get; protected set; }
        public bool Ready { get; protected set; }
        public string Device { get; protected set; } = "";
        public long FreqA { get; protected set; }
        public long FreqB { get; protected set; }
        public string Modulation { get; protected set; } = "";
        /// <summary>
        /// Das Gerät steht in DATA-LSB/USB und CW wird als Ton gesendet (<see cref="YaesuKeying.Audio"/>): nach außen gilt das als
        /// CW (Decoder, Pitch), die Anzeige hat aber keinen Pitch-Versatz.
        /// </summary>
        public bool DataMode { get; protected set; }
        /// <summary>Ton-CW: Wiedergabegerät (Teil des Namens), Pegel 0…1 und Flankenzeit in ms.</summary>
        public string AudioOutDevice { get; set; } = "USB Audio CODEC";
        public double ToneLevel { get; set; } = 0.5;
        public double EdgeMs { get; set; } = 5;
        /// <summary>Untere Seitenband-Lage (LSB, CW-L, DATA-L): höhere NF = tiefere HF.</summary>
        public bool LowerSideband { get; protected set; }
        public bool Trx { get; protected set; }
        public bool Split { get; protected set; }
        public bool Xit { get; protected set; }
        public bool IsCw => Modulation == "cw";
        public bool IsCwLower => IsCw && LowerSideband;
        public int CwMacrosSpeed { get; protected set; }
        public int CwMacrosDelay { get; protected set; } = -1;
        public int CwPitchHz { get; protected set; }
        public bool RxFilterKnown => false;
        public int RxFilterLo => 0;
        public int RxFilterHi => 0;
        public float RxDbm { get; protected set; } = float.NaN;
        /// <summary>IQ (aus dem Audio) gleich beim Start einschalten: Abtastrate, 0 = aus.</summary>
        public int IqWanted { get; set; }
        private volatile bool _iqOn;

        /// <summary>Beim ersten «bereit»: IQ einschalten, wenn gewünscht, und auf CW stellen (<see cref="AutoCw"/>).</summary>
        protected void OnReady()
        {
            if (IqWanted > 0) _iqOn = true;
            if (AutoCw > 0) _ = Task.Run(EnsureCwAsync);
        }

        /// <summary>Beim Verbinden und vor dem Senden auf CW stellen: 0 = nein, 1 = CW-U, 2 = CW-L.</summary>
        public int AutoCw { get; set; }

        /// <summary>Stellt das Gerät auf die gewünschte CW-Lage, wenn es nicht schon dort ist.</summary>
        protected async Task EnsureCwAsync()
        {
            if (AutoCw <= 0) return;
            bool lower = AutoCw == 2;
            bool tone = Keying == YaesuKeying.Audio;
            if (IsCw && LowerSideband == lower && DataMode == tone) return;
            string name = tone ? (lower ? "DATA-L" : "DATA-U") : (lower ? "CW-L" : "CW-U");
            try
            {
                if (await SetModulationAsync(tone ? (lower ? "digl" : "digu") : (lower ? "cwl" : "cwu")))
                {
                    Modulation = "cw";
                    LowerSideband = lower;
                    DataMode = tone;
                    Write(Lang.T($"Radio in {name}", $"Radio set to {name}", $"Funkgerät auf {name} gestellt", $"Transceiver mis en {name}"));
                    Changed();
                    await Task.Delay(300);
                }
            }
            catch (Exception ex) { TraceLine("! CW: " + ex.Message); }
        }

        // ================================================================ Befehle (abgeleitete Klassen)

        public abstract Task<bool> SetFreqAAsync(long hz);
        public abstract Task<bool> SetFreqBAsync(long hz);
        public abstract Task<bool> SetSplitAsync(bool on);
        public abstract Task<bool> SetXitAsync(bool on, int hz);
        public abstract Task<bool> SetModulationAsync(string mode);
        public abstract Task<bool> SetTrxAsync(bool tx);
        public abstract Task<bool> SetCwMacrosSpeedAsync(int wpm);
        /// <summary>Text über den Keyer des Geräts senden (ein Stück, wartet nicht auf das Ende).</summary>
        protected abstract Task<bool> RadioSendCwAsync(string text, int wpm, CancellationToken ct);
        /// <summary>Keyer des Geräts anhalten.</summary>
        protected abstract void RadioStopCw();
        /// <summary>PTT für das Tasten über DTR/RTS.</summary>
        protected abstract void Ptt(bool on);

        private bool _delayNoted;
        public Task<bool> SetCwMacrosDelayAsync(int ms)
        {
            CwMacrosDelay = Math.Clamp(ms, 0, 1000);
            if (Keying == YaesuKeying.Memory && !_delayNoted)
            {
                _delayNoted = true;
                Write(Lang.T("FT-991A: il ritardo PTT → CW è quello del break-in della radio (menu 057)", "FT-991A: with the radio keyer the radio's break-in delay applies (menu 057), not the PTT delay set here", "FT-991A: beim Keyer des Geräts gilt dessen Break-In-Verzögerung (Menü 057), nicht der PTT-Wert hier", "FT-991A : avec le manipulateur du transceiver, c’est le délai de break-in du transceiver (menu 057) qui compte, pas le délai PTT réglé ici"));
            }
            return Task.FromResult(true);
        }

        // ================================================================ Audio und IQ

        protected void StartAudio()
        {
            StartAudioOut();
            if (_audio != null) return;
            try
            {
                var a = new Audio.AudioInput(_audioDevice, 48000);
                a.Samples += OnAudio;
                _audio = a;
                Write(Lang.T($"Audio da «{a.DeviceName}»", $"Audio from \"{a.DeviceName}\"", $"Audio von „{a.DeviceName}“", $"Audio de « {a.DeviceName} »"));
            }
            catch (Exception ex)
            {
                AudioError = ex.Message;
                Write($"Audio: {ex.Message} " + Lang.T("(scegli l'ingresso in ⚙ › Radio)", "(choose the input in ⚙ › Radio; on the FT-991A \"USB Audio CODEC\")", "(Eingang in ⚙ › Funkgerät wählen; beim FT-991A „USB Audio CODEC“)", "(choisir l’entrée sous ⚙ › Radio ; pour le FT-991A « USB Audio CODEC »)"));
            }
        }

        protected void StopAudio()
        {
            try { _audio?.Dispose(); } catch { }
            _audio = null;
            try { _out?.Dispose(); } catch { }
            _out = null;
        }

        private void StartAudioOut()
        {
            if (Keying != YaesuKeying.Audio || _out != null) return;
            try
            {
                _out = new Audio.AudioOutput(AudioOutDevice, 48000);
                Write(Lang.T($"CW come tono su «{_out.DeviceName}»", $"CW as tone to \"{_out.DeviceName}\"", $"CW als Ton an „{_out.DeviceName}“", $"CW par tonalité vers « {_out.DeviceName} »"));
            }
            catch (Exception ex)
            {
                Write($"Audio: {ex.Message} " + Lang.T("(scegli l'uscita in ⚙ › Radio)", "(choose the output in ⚙ › Radio)", "(Ausgang in ⚙ › Funkgerät wählen; beim FT-991A „USB Audio CODEC“)", "(choisir la sortie sous ⚙ › Radio)"));
            }
        }

        private void OnAudio(float[] x, int n, int rate)
        {
            try { RxAudio?.Invoke(x, n, rate); } catch { }
            if (!_iqOn) return;
            var conv = _toIq ??= new AudioToIq(rate);
            var iq = conv.Process(x, n, LowerSideband, out int pairs);
            if (pairs <= 0 || FreqA <= 0) return;
            try { IqData?.Invoke(iq, pairs, AudioToIq.OutRate, IqCenter(conv.ShiftHz)); } catch { }
        }

        /// <summary>
        /// HF-Frequenz der Mitte des IQ-Stroms. NF <c>a</c> ↔ HF: oberes Seitenband <c>Basis + a</c>, unteres <c>Basis − a</c>; bei CW zeigt
        /// das Gerät (Menü 059 PITCH OFFSET) die Frequenz des Signals, das mit dem Pitch klingt, also Basis = Anzeige ∓ Pitch.
        /// </summary>
        public long IqCenter(double shift)
        {
            long basis = FreqA;
            if (IsCw && !DataMode && !_cwDirectFreq)
            {
                int pitch = CwPitchHz > 0 ? CwPitchHz : 600;
                basis += LowerSideband ? pitch : -pitch;
            }
            return basis + (long)Math.Round(LowerSideband ? -shift : shift);
        }

        private bool _iqNoted;
        /// <summary>Der „IQ-Strom“ wird aus dem NF-Audio gerechnet (16 kHz, so breit wie das Filter des Geräts).</summary>
        public Task StartIqAsync(int rate)
        {
            _iqOn = true;
            IqWanted = rate;
            if (!_iqNoted)
            {
                _iqNoted = true;
                Write(Lang.T("FT-991A: lo skimmer lavora sull'audio (larghezza del filtro, max 3 kHz)", "FT-991A: no IQ output – the skimmer works on the receive audio (as wide as the filter, max 3 kHz; tip: CW width 3000 Hz)", "FT-991A: kein IQ-Ausgang – der Skimmer arbeitet auf dem Empfangsaudio (so breit wie das Filter, max. 3 kHz; Tipp: CW-Bandbreite 3000 Hz)", "FT-991A : pas de sortie IQ – le skimmer travaille sur l’audio de réception (aussi large que le filtre, max 3 kHz ; conseil : largeur CW 3000 Hz)"));
            }
            return Task.CompletedTask;
        }

        public Task<bool> StopIqAsync()
        {
            _iqOn = false;
            IqWanted = 0;
            return Task.FromResult(true);
        }

        /// <summary>Das FT-991A hat kein Panorama für Spots.</summary>
        public Task<bool> SpotAsync(string call, long hz, uint argb = 0xFF22A447, string text = "") => Task.FromResult(false);
        public Task<bool> SpotDeleteAsync(string call) => Task.FromResult(false);

        // ================================================================ CW-Warteschlange

        private readonly ConcurrentQueue<(string text, int wpm)> _cwQueue = new();
        private readonly SemaphoreSlim _cwSignal = new(0);
        private Task? _cwWorker;
        private CancellationTokenSource _cwCancel = new();
        private bool _cwModeWarned;

        public Task<bool> SendCwAsync(string text)
        {
            if (!Ready || (text ?? "").Trim().Length == 0) return Task.FromResult(false);
            if (!IsCw && AutoCw == 0 && !_cwModeWarned) { _cwModeWarned = true; Write(Lang.T("La radio non è in CW", "The radio is not in CW mode", "Das Funkgerät steht nicht auf CW", "Le transceiver n’est pas en mode CW")); }
            int wpm = CwMacrosSpeed > 0 ? CwMacrosSpeed : 20;
            _cwQueue.Enqueue((text!, wpm));
            _cwSignal.Release();
            _cwWorker ??= Task.Run(CwWorkerAsync);
            return Task.FromResult(true);
        }

        public Task<bool> StopCwAsync()
        {
            while (_cwQueue.TryDequeue(out _)) { }
            var old = _cwCancel;
            _cwCancel = new CancellationTokenSource();
            try { old.Cancel(); } catch { }
            if (Keying == YaesuKeying.Memory) RadioStopCw();
            else if (Keying == YaesuKeying.Audio) { _out?.Clear(); Ptt(false); }
            else { KeyLine(false); Ptt(false); }
            return Task.FromResult(true);
        }

        private async Task CwWorkerAsync()
        {
            var ct = Cts.Token;
            while (!ct.IsCancellationRequested)
            {
                try { await _cwSignal.WaitAsync(ct); } catch { break; }
                if (!_cwQueue.TryDequeue(out var item)) continue;
                var cancel = _cwCancel.Token;
                try
                {
                    await EnsureCwAsync();
                    if (Keying == YaesuKeying.Memory) await RadioSendCwAsync(item.text, item.wpm, cancel);
                    else if (Keying == YaesuKeying.Audio) await SendToneAsync(item.text, item.wpm, cancel);
                    else SendKeyed(item.text, item.wpm, cancel);
                }
                catch (OperationCanceledException) { }
                catch (Exception ex) { Write("CW: " + ex.Message); }
                if (_cwQueue.IsEmpty) { try { CwQueueEmpty?.Invoke(); } catch { } }
            }
        }

        /// <summary>
        /// Echo der Zeichen eines Stücks nach dem Tempo (das Gerät meldet nicht, welches Zeichen dran ist) und Warten bis zum Ende.
        /// <paramref name="leadMs"/>: Anlaufzeit bis zum ersten Element.
        /// </summary>
        protected async Task EchoTimedAsync(string chunk, int wpm, double leadMs, CancellationToken ct)
        {
            var ends = new List<(int index, string echo)>();
            var el = YaesuCat.Elements(chunk, ends);
            double dot = 1200.0 / Math.Max(4, wpm);
            var sw = Stopwatch.StartNew();
            double tEl = 0;
            int e = 0;
            foreach (var (index, echo) in ends)
            {
                for (; e <= index; e++) tEl += Math.Abs(el[e]) * dot;
                double wait = leadMs + tEl - sw.Elapsed.TotalMilliseconds;
                if (wait > 0) await Task.Delay(TimeSpan.FromMilliseconds(wait), ct);
                Echo(echo);
            }
        }

        // ================================================================ CW als Ton (DATA-Betrieb)

        /// <summary>
        /// Text als Tonsignal über die Soundkarte: PTT per CAT, dann Ton mit weichen Flanken; das Echo folgt der tatsächlich
        /// gespielten Position. Tonhöhe = CW-Pitch, damit die Aussendung auf der Frequenz der Gegenstation liegt
        /// (in DATA-LSB: HF = Anzeige − Ton).
        /// </summary>
        private async Task SendToneAsync(string text, int wpm, CancellationToken ct)
        {
            var o = _out;
            if (o == null) { Write(Lang.T("CW: nessuna uscita audio", "CW: no audio output open", "CW: kein Audio-Ausgang offen", "CW : aucune sortie audio ouverte")); return; }
            double tone = CwPitchHz > 0 ? CwPitchHz : 700;
            var echoes = new List<(long sample, string echo)>();
            double lead = Math.Max(60, CwMacrosDelay);
            var pcm = YaesuCat.ToneCw(text, wpm, tone, ToneLevel, EdgeMs, o.SampleRate, lead, 40, echoes);
            if (pcm.Length == 0) return;
            long start = o.Played;
            Ptt(true);
            o.Enqueue(pcm);
            try
            {
                int k = 0;
                while (true)
                {
                    ct.ThrowIfCancellationRequested();
                    long pos = o.Played - start;
                    while (k < echoes.Count && echoes[k].sample <= pos) { Echo(echoes[k].echo); k++; }
                    if (pos >= pcm.Length || (!o.Busy && pos > 0)) break;
                    await Task.Delay(5, ct);
                }
                while (k < echoes.Count) { Echo(echoes[k].echo); k++; }
            }
            finally
            {
                if (_cwQueue.IsEmpty || ct.IsCancellationRequested) Ptt(false);
            }
        }

        // ================================================================ Tasten über DTR/RTS

        protected void OpenKeyPort()
        {
            if (Keying is YaesuKeying.Memory or YaesuKeying.Audio || _key != null) return;
            if (_keyPort.Length == 0) { Write(Lang.T("CW: porta COM per DTR/RTS non impostata", "CW: no COM port set for DTR/RTS keying", "CW: keine COM-Schnittstelle für DTR/RTS eingestellt", "CW : aucun port COM choisi pour la manipulation DTR/RTS")); return; }
            try
            {
                var k = new SerialPort(_keyPort, 9600, Parity.None, 8, StopBits.One) { Handshake = Handshake.None, DtrEnable = false, RtsEnable = false };
                k.Open();
                k.DtrEnable = false; k.RtsEnable = false;
                _key = k;
                Write(Lang.T($"CW con {(Keying == YaesuKeying.Dtr ? "DTR" : "RTS")} su {_keyPort}", $"CW via {(Keying == YaesuKeying.Dtr ? "DTR" : "RTS")} on {_keyPort}", $"CW über {(Keying == YaesuKeying.Dtr ? "DTR" : "RTS")} an {_keyPort}", $"CW par {(Keying == YaesuKeying.Dtr ? "DTR" : "RTS")} sur {_keyPort}"));
            }
            catch (Exception ex) { Write(Lang.T($"CW: non apro {_keyPort} ({ex.Message})", $"CW: cannot open {_keyPort} ({ex.Message})", $"CW: {_keyPort} lässt sich nicht öffnen ({ex.Message})", $"CW : impossible d’ouvrir {_keyPort} ({ex.Message})")); }
        }

        protected void CloseKeyPort()
        {
            try { KeyLine(false); } catch { }
            try { _key?.Close(); } catch { }
            _key = null;
        }

        [DllImport("winmm.dll")] private static extern uint timeBeginPeriod(uint ms);
        [DllImport("winmm.dll")] private static extern uint timeEndPeriod(uint ms);

        private void KeyLine(bool down)
        {
            var k = _key;
            if (k == null || !k.IsOpen) return;
            try { if (Keying == YaesuKeying.Dtr) k.DtrEnable = down; else k.RtsEnable = down; } catch { }
        }

        /// <summary>Wartet bis <paramref name="untilMs"/> (Stoppuhr): grob mit Sleep, die letzten 2 ms aktiv.</summary>
        private static void WaitUntil(Stopwatch sw, double untilMs, CancellationToken ct)
        {
            while (true)
            {
                ct.ThrowIfCancellationRequested();
                double left = untilMs - sw.Elapsed.TotalMilliseconds;
                if (left <= 0) return;
                if (left > 3) Thread.Sleep((int)(left - 2));
                else Thread.SpinWait(50);
            }
        }

        /// <summary>
        /// Software-Taster über DTR/RTS (Menü 060 PC KEYING): PTT ein, Wartezeit, Elemente mit eigener Zeitmessung, PTT aus.
        /// Ein Abbruch lässt die Taste sofort los.
        /// </summary>
        private void SendKeyed(string text, int wpm, CancellationToken ct)
        {
            if (_key == null) { Write(Lang.T("CW: nessuna porta DTR/RTS", "CW: no DTR/RTS port open", "CW: keine DTR/RTS-Schnittstelle offen", "CW : aucun port DTR/RTS ouvert")); return; }
            var ends = new List<(int index, string echo)>();
            var el = YaesuCat.Elements(text, ends);
            if (el.Count == 0) return;
            bool win = RuntimeInformation.IsOSPlatform(OSPlatform.Windows);
            if (win) { try { timeBeginPeriod(1); } catch { win = false; } }
            var oldPrio = Thread.CurrentThread.Priority;
            try
            {
                Thread.CurrentThread.Priority = ThreadPriority.Highest;
                double dot = 1200.0 / Math.Max(4, wpm);
                Ptt(true);
                var sw = Stopwatch.StartNew();
                double t = Math.Max(20, CwMacrosDelay);
                WaitUntil(sw, t, ct);
                int next = 0;
                for (int i = 0; i < el.Count; i++)
                {
                    int d = el[i];
                    KeyLine(d > 0);
                    t += Math.Abs(d) * dot;
                    WaitUntil(sw, t, ct);
                    if (d > 0) KeyLine(false);
                    while (next < ends.Count && ends[next].index == i) { Echo(ends[next].echo); next++; }
                }
            }
            finally
            {
                KeyLine(false);
                if (_cwQueue.IsEmpty) Ptt(false);
                Thread.CurrentThread.Priority = oldPrio;
                if (win) { try { timeEndPeriod(1); } catch { } }
            }
        }

        public virtual void Dispose()
        {
            try { Cts.Cancel(); } catch { }
            try { _cwCancel.Cancel(); } catch { }
            StopAudio();
            CloseKeyPort();
        }
    }
}
