// HF-Sun-SDR — decodificatore e keyer CW per SunSDR2 DX via TCI
// Copyright (C) 2026 IZ0JNY
// Anpassung für Yaesu FT-991A (CAT direkt über die USB-COM-Schnittstelle), 2026
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Diagnostics;
using System.Globalization;
using System.IO.Ports;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace HfSunSdr.Yaesu
{
    /// <summary>
    /// Yaesu FT-991A (und FT-991) direkt am USB-Kabel: CAT auf der „Enhanced COM Port“-Schnittstelle (z. B. COM5, Menü 031
    /// CAT RATE, hier Standard 38400 Baud, 8N2 wie in Hamlib), Abfrage alle 200 ms. CW über den Textspeicher (KM/KY) oder DTR/RTS.
    /// Die COM-Schnittstelle gehört dann dem Programm allein; zum Teilen mit anderen Programmen <see cref="RigctldClient"/> nehmen.
    /// </summary>
    public sealed class Ft991Client : ClassicRadio, Rig.ITxMeters, Rig.IRigControls, Rig.IRigFilters
    {
        private readonly string _catPort;
        private readonly int _baud;
        private readonly int _memorySlot;
        private readonly object _writeLock = new();
        private SerialPort? _sp;
        private Task? _loop;
        private DateTime _lastAnswer = DateTime.MinValue;
        private string _lastError = "";
        private char _modeCode = '3';
        private bool _breakIn;

        /// <param name="catPort">COM-Schnittstelle für CAT (beim FT-991A die „Enhanced COM Port“), z. B. COM5.</param>
        /// <param name="baud">Menü 031 CAT RATE (4800, 9600, 19200 oder 38400).</param>
        /// <param name="memorySlot">Textspeicher 1…5, den das Programm überschreibt (Menü 017…021 auf TEXT).</param>
        public Ft991Client(string catPort, int baud = 38400, YaesuKeying keying = YaesuKeying.Memory, string keyPort = "",
            string audioDevice = "USB Audio CODEC", int memorySlot = 5, bool cwDirectFreq = false)
            : base(keying, keyPort, audioDevice, cwDirectFreq)
        {
            _catPort = (catPort ?? "").Trim();
            _baud = baud <= 0 ? 38400 : baud;
            _memorySlot = Math.Clamp(memorySlot, 1, 5);
        }

        // ---- Geräteleiste (0.9.7): Filter, Störunterdrückung, Leistung, Tuner
        private int _shIndex = -1;
        private bool _narrow;
        public int FilterHz => _shIndex < 0 ? 0 : YaesuCat.WidthHz(_shIndex, IsCw || DataMode, _narrow);
        public bool NoiseBlanker { get; private set; }
        public bool NoiseReduction { get; private set; }
        public bool AutoNotch { get; private set; }
        public bool Attenuator { get; private set; }
        public int Preamp { get; private set; }
        public int PowerW { get; private set; } = -1;
        public int MaxPowerW => YaesuCat.MaxPowerW(FreqA);
        public int RfGain { get; private set; } = -1;
        public int IfShift { get; private set; } = int.MinValue;
        public bool Apf { get; private set; }
        public int ApfOffset { get; private set; } = int.MinValue;
        public int Agc { get; private set; } = -1;
        public int NbLevel { get; private set; } = -1;
        public int DnrLevel { get; private set; } = -1;
        public bool ManualNotch { get; private set; }
        public int NotchHz { get; private set; } = -1;
        public bool Tuning { get; private set; }
        public double LastTuneSwr { get; private set; } = double.NaN;
        private DateTime _tuneStart, _tuneTxSeen;
        private bool _tuneTx;

        public double TxPowerW { get; private set; } = double.NaN;
        public double TxSwr { get; private set; } = double.NaN;
        public double TxAlc { get; private set; } = double.NaN;
        public long TxSwrReading { get; private set; }
        private int _poRaw;

        /// <summary>Gelesene Menüwerte (EX): Menünummer → Wert als Text, z. B. 21 → "0". Für „Einrichtung prüfen“.</summary>
        public System.Collections.Concurrent.ConcurrentDictionary<int, string> Menus { get; } = new();
        /// <summary>Rohe Antwort auf «ID;», z. B. „0670“ beim FT-991A.</summary>
        public string RawId { get; private set; } = "";

        /// <summary>Menüs nur lesen (EX nnn;), nichts verstellen. Die Antworten landen in <see cref="Menus"/>.</summary>
        public bool RequestMenus(params int[] numbers)
        {
            var sb = new StringBuilder();
            foreach (int n in numbers) { Menus.TryRemove(n, out _); sb.Append("EX").Append(n.ToString("000")).Append(';'); }
            return Send(sb.ToString());
        }

        public override string LinkName => "CAT";
        public override string Endpoint => $"{_catPort} {_baud}";

        public override void Start() => _loop ??= Task.Run(LoopAsync);

        private async Task LoopAsync()
        {
            var ct = Cts.Token;
            while (!ct.IsCancellationRequested)
            {
                try
                {
                    Open();
                    await PollAsync(ct);
                }
                catch (OperationCanceledException) { break; }
                catch (Exception ex)
                {
                    if (ex.Message != _lastError) { _lastError = ex.Message; Write($"CAT: {ex.Message}"); }
                    Status = $"CAT {_catPort}: {ex.Message}";
                }
                Close();
                bool was = Ready || Connected;
                Ready = Connected = false;
                if (was) Changed();
                try { await Task.Delay(3000, ct); } catch { break; }
            }
        }

        private void Open()
        {
            if (_catPort.Length == 0) throw new InvalidOperationException(Lang.T("porta COM del CAT non impostata (⚙ › Radio)", "CAT COM port not set (⚙ › Radio)", "CAT-Schnittstelle nicht eingestellt (⚙ › Funkgerät)", "Port COM CAT non choisi (⚙ › Radio)"));
            Status = Lang.T($"apro {_catPort}…", $"opening {_catPort}…", $"öffne {_catPort}…", $"ouverture de {_catPort}…");
            Changed();
            // 8 Datenbits, keine Parität, 2 Stoppbits (Hamlib); RTS an, weil Menü 033 CAT RTS = ENABLE die Antworten sonst zurückhält
            var sp = new SerialPort(_catPort, _baud, Parity.None, 8, StopBits.Two)
            {
                Handshake = Handshake.None,
                RtsEnable = true,
                DtrEnable = false,
                ReadTimeout = 200,
                WriteTimeout = 1000,
                Encoding = Encoding.ASCII,
            };
            sp.Open();
            _sp = sp;
            Connected = true;
            _lastError = "";
            Write(Lang.T($"CAT aperto su {_catPort} a {_baud} baud", $"CAT open on {_catPort} at {_baud} baud", $"CAT offen auf {_catPort} mit {_baud} Baud", $"CAT ouvert sur {_catPort} à {_baud} bauds"));
            OpenKeyPort();
            StartAudio();
        }

        private void Close()
        {
            StopAudio();
            CloseKeyPort();
            try { _sp?.Close(); } catch { }
            _sp = null;
        }

        /// <summary>Befehl(e) schicken, z. B. «FA;MD0;». false, wenn die Schnittstelle zu ist.</summary>
        public bool Send(string cmd)
        {
            if (Link is { } link) { TraceLine("> " + cmd); return link(cmd); }
            var sp = _sp;
            if (sp == null || !sp.IsOpen) return false;
            try
            {
                lock (_writeLock) sp.Write(cmd);
                TraceLine("> " + cmd);
                return true;
            }
            catch (Exception ex) { TraceLine("! " + ex.Message); return false; }
        }

        /// <summary>Ersatz für die Schnittstelle in den Tests (simuliertes Funkgerät).</summary>
        internal Func<string, bool>? Link;

        private readonly StringBuilder _rx = new();

        private async Task PollAsync(CancellationToken ct)
        {
            var sp = _sp!;
            _lastAnswer = DateTime.UtcNow;
            Send("ID;");
            int tick = 0;
            var buf = new byte[256];
            var sw = Stopwatch.StartNew();
            long nextPoll = 0;
            while (!ct.IsCancellationRequested)
            {
                int n = 0;
                if (sp.BytesToRead > 0)
                {
                    try { n = sp.Read(buf, 0, Math.Min(buf.Length, sp.BytesToRead)); }
                    catch (TimeoutException) { }
                }
                for (int i = 0; i < n; i++)
                {
                    char c = (char)buf[i];
                    if (c == ';') { string a = _rx.ToString(); _rx.Clear(); if (a.Length > 0) OnAnswer(a); }
                    else if (c >= ' ' && _rx.Length < 200) _rx.Append(c);
                }
                if (sw.ElapsedMilliseconds >= nextPoll)
                {
                    nextPoll = sw.ElapsedMilliseconds + 200;
                    tick++;
                    // schnell: Frequenz, Betriebsart, Senden; langsamer: der Rest
                    string q = "FA;MD0;TX;";
                    if (tick % 2 == 0 && !Trx) q += "SM0;";
                    // beim Senden: ALC, Leistung und SWR für die Anzeige im Hauptfenster
                    if (Trx) q += "RM4;RM5;RM6;";
                    if (tick % 5 == 0) q += "FB;FT;KS;KP;BI;XT;";
                    // Geräteleiste: Filter, NB, DNR, Notch, ATT, Vorverstärker, Leistung (jede Sekunde, versetzt)
                    if (tick % 5 == 2 && !Trx) q += "SH0;NA0;NB0;NR0;BC0;RA0;PA0;PC;RG0;IS0;CO02;CO03;GT0;NL0;RL0;BP00;BP01;";
                    if (Tuning) { q += "AC;"; TuneWatch(); }
                    if (!Ready && tick % 10 == 0) q += "ID;";
                    if (!Send(q)) throw new InvalidOperationException(Lang.T("porta chiusa", "port closed", "Schnittstelle geschlossen", "port fermé"));
                    if ((DateTime.UtcNow - _lastAnswer).TotalSeconds > 3)
                    {
                        if (Ready) { Ready = false; Changed(); }
                        if (Status.Contains(Lang.T("nessuna risposta", "no answer", "keine Antwort", "pas de réponse")) == false)
                            Write(Lang.T("CAT: la radio non risponde", $"CAT: no answer on {_catPort} – radio on? menu 031 CAT RATE = {_baud}? right port (Enhanced COM Port)?", $"CAT: keine Antwort auf {_catPort} – Gerät an? Menü 031 CAT RATE = {_baud}? Richtige Schnittstelle (Enhanced COM Port)?", $"CAT : pas de réponse sur {_catPort} – transceiver allumé ? menu 031 CAT RATE = {_baud} ? bon port (Enhanced COM Port) ?"));
                        Status = Lang.T($"CAT {_catPort}: nessuna risposta", $"CAT {_catPort}: no answer", $"CAT {_catPort}: keine Antwort", $"CAT {_catPort} : pas de réponse");
                        _lastAnswer = DateTime.UtcNow;
                    }
                }
                if (n == 0) await Task.Delay(15, ct);
            }
        }

        /// <summary>Eine Antwort ohne «;» auswerten (öffentlich für die Tests).</summary>
        public void OnAnswer(string a)
        {
            TraceLine("< " + a);
            if (a.StartsWith("?", StringComparison.Ordinal) || !YaesuCat.Split(a, out string cmd, out string arg)) return;
            _lastAnswer = DateTime.UtcNow;
            bool changed = false;
            switch (cmd)
            {
                case "EX":
                    // «EX» + 3 Stellen Menü + Wert (z. B. EX0210 = Menü 021, Wert 0)
                    if (arg.Length >= 4 && YaesuCat.TryInt(arg.Substring(0, 3), out int exn)) Menus[exn] = arg.Substring(3);
                    break;
                case "ID":
                    {
                        RawId = arg.Trim();
                        string dev = YaesuCat.ModelName(arg.Trim());
                        if (dev != Device) { Device = dev; changed = true; Write(Lang.T($"Radio: {dev}", $"Radio: {dev}", $"Funkgerät: {dev}", $"Transceiver : {dev}")); }
                        break;
                    }
                case "FA":
                    if (YaesuCat.TryLong(arg, out long fa) && fa != FreqA) { FreqA = fa; changed = true; }
                    break;
                case "FB":
                    if (YaesuCat.TryLong(arg, out long fb) && fb != FreqB) { FreqB = fb; changed = true; }
                    break;
                case "MD":
                    if (arg.Length >= 2)
                    {
                        char code = char.ToUpperInvariant(arg[1]);
                        string m = YaesuCat.ModeName(code);
                        // Ton-CW: DATA-L/DATA-U gelten als CW (Decoder, Pitch), ohne Pitch-Versatz der Anzeige
                        bool data = Keying == YaesuKeying.Audio && code is '8' or 'C';
                        if (data) m = "cw";
                        if (code != _modeCode || m != Modulation || data != DataMode)
                        {
                            _modeCode = code; Modulation = m; LowerSideband = YaesuCat.IsLowerSideband(code); DataMode = data; changed = true;
                        }
                    }
                    break;
                case "TX":
                    if (arg.Length >= 1)
                    {
                        bool tx = arg[0] != '0';
                        NoteTx(tx);
                        if (tx != Trx) { Trx = tx; changed = true; }
                        if (tx && Tuning) { _tuneTx = true; _tuneTxSeen = DateTime.UtcNow; }
                        if (!tx && Tuning && _tuneTx) EndTune();
                        if (!tx) { TxPowerW = TxSwr = TxAlc = double.NaN; _poRaw = 0; }
                    }
                    break;
                case "FT":
                    if (arg.Length >= 1) { bool sp = arg[0] is '1' or '3'; if (sp != Split) { Split = sp; changed = true; } }
                    break;
                case "KS":
                    if (YaesuCat.TryInt(arg, out int ks) && ks != CwMacrosSpeed) { CwMacrosSpeed = ks; changed = true; }
                    break;
                case "KP":
                    if (YaesuCat.TryInt(arg, out int kp)) { int p = YaesuCat.PitchFromKp(kp); if (p != CwPitchHz) { CwPitchHz = p; changed = true; } }
                    break;
                case "BI":
                    if (arg.Length >= 1) _breakIn = arg[0] == '1';
                    break;
                case "XT":
                    if (arg.Length >= 1) { bool x = arg[0] == '1'; if (x != Xit) { Xit = x; changed = true; } }
                    break;
                case "RM":
                    // «RM» + Messgerät (4 ALC, 5 PO, 6 SWR) + Rohwert 000…255
                    if (Trx && arg.Length >= 4 && YaesuCat.TryInt(arg.Substring(1, 3), out int rm))
                    {
                        if (arg[0] == '4') TxAlc = YaesuCat.Alc(rm);
                        else if (arg[0] == '5') { TxPowerW = YaesuCat.PowerW(rm); _poRaw = rm; }
                        else if (arg[0] == '6')
                        {
                            if (Tuning) LastTuneSwr = YaesuCat.Swr(rm);
                            // ohne Leistung (Pause zwischen zwei Zeichen) ist der SWR-Wert unbrauchbar, das Gerät meldet dann auch 255
                            if (_poRaw > 0) { TxSwr = YaesuCat.Swr(rm); TxSwrReading++; }
                        }
                    }
                    break;
                case "SH":
                    if (arg.Length >= 3 && YaesuCat.TryInt(arg.Substring(1, 2), out int sh) && sh != _shIndex) { _shIndex = sh; changed = true; }
                    break;
                case "NA":
                    if (arg.Length >= 2) { bool na = arg[1] == '1'; if (na != _narrow) { _narrow = na; changed = true; } }
                    break;
                case "NB":
                    if (arg.Length >= 2) { bool v = arg[1] == '1'; if (v != NoiseBlanker) { NoiseBlanker = v; changed = true; } }
                    break;
                case "NR":
                    if (arg.Length >= 2) { bool v = arg[1] == '1'; if (v != NoiseReduction) { NoiseReduction = v; changed = true; } }
                    break;
                case "BC":
                    if (arg.Length >= 2) { bool v = arg[1] == '1'; if (v != AutoNotch) { AutoNotch = v; changed = true; } }
                    break;
                case "RA":
                    if (arg.Length >= 2) { bool v = arg[1] != '0'; if (v != Attenuator) { Attenuator = v; changed = true; } }
                    break;
                case "PA":
                    if (arg.Length >= 2 && arg[1] >= '0' && arg[1] <= '2') { int v = arg[1] - '0'; if (v != Preamp) { Preamp = v; changed = true; } }
                    break;
                case "IS":
                    // IS0+0120: P1 fest 0, Vorzeichen, 4 Stellen Hz
                    if (arg.Length >= 6 && (arg[1] == '+' || arg[1] == '-') && YaesuCat.TryInt(arg.Substring(2, 4), out int ish))
                    { int v = arg[1] == '-' ? -ish : ish; if (v != IfShift) { IfShift = v; changed = true; } }
                    break;
                case "CO":
                    // CO0 P2 PPPP: P2 2 = APF an/aus, 3 = APF-Mitte (0000–0050)
                    if (arg.Length >= 6 && YaesuCat.TryInt(arg.Substring(2, 4), out int co))
                    {
                        if (arg[1] == '2') { bool v = co == 1; if (v != Apf) { Apf = v; changed = true; } }
                        else if (arg[1] == '3') { int v = YaesuCat.ApfHz(co); if (v != ApfOffset) { ApfOffset = v; changed = true; } }
                    }
                    break;
                case "GT":
                    if (arg.Length >= 2 && YaesuCat.TryInt(arg.Substring(1, 1), out int gt) && gt != Agc) { Agc = gt; changed = true; }
                    break;
                case "NL":
                    if (arg.Length >= 4 && YaesuCat.TryInt(arg.Substring(1, 3), out int nl) && nl != NbLevel) { NbLevel = nl; changed = true; }
                    break;
                case "RL":
                    if (arg.Length >= 3 && YaesuCat.TryInt(arg.Substring(1, 2), out int rl) && rl != DnrLevel) { DnrLevel = rl; changed = true; }
                    break;
                case "BP":
                    // BP0 P2 PPP: P2 0 = an/aus, 1 = Frequenz in 10-Hz-Schritten
                    if (arg.Length >= 5 && YaesuCat.TryInt(arg.Substring(2, 3), out int bp))
                    {
                        if (arg[1] == '0') { bool v = bp == 1; if (v != ManualNotch) { ManualNotch = v; changed = true; } }
                        else if (arg[1] == '1') { int v = bp * 10; if (v != NotchHz) { NotchHz = v; changed = true; } }
                    }
                    break;
                case "RG":
                    // RG0nnn: P1 fest 0, dann 000–255
                    if (arg.Length >= 4 && YaesuCat.TryInt(arg.Substring(1), out int rg) && rg != RfGain) { RfGain = Math.Clamp(rg, 0, 255); changed = true; }
                    break;
                case "PC":
                    if (YaesuCat.TryInt(arg, out int pc) && pc != PowerW) { PowerW = pc; changed = true; }
                    break;
                case "AC":
                    // AC000 aus, AC001 an, AC002 stimmt ab (je nach Firmware)
                    if (Tuning && arg.Length >= 3 && arg[2] != '2' && (DateTime.UtcNow - _tuneStart).TotalSeconds > 2 && !Trx) EndTune();
                    break;
                case "SM":
                    if (arg.Length >= 4 && YaesuCat.TryInt(arg.Substring(1), out int sm)) RxDbm = YaesuCat.SMeterDbm(sm);
                    break;
            }
            if (!Ready && FreqA > 0 && Modulation.Length > 0)
            {
                Ready = true;
                changed = true;
                if (Device.Length == 0) Device = "Yaesu";
                Write(Lang.T($"{Device} pronta: {FreqA / 1000.0:0.000} kHz {Modulation.ToUpperInvariant()}", $"{Device} ready: {FreqA / 1000.0:0.000} kHz {Modulation.ToUpperInvariant()}", $"{Device} bereit: {FreqA / 1000.0:0.000} kHz {Modulation.ToUpperInvariant()}", $"{Device} prêt : {FreqA / 1000.0:0.000} kHz {Modulation.ToUpperInvariant()}"));
                OnReady();
            }
            if (Ready) Status = $"{Device} {_catPort} · {FreqA / 1000.0:0.00} kHz {Modulation.ToUpperInvariant()}{(Trx ? " TX" : "")}";
            if (changed) Changed();
        }

        // ================================================================ Befehle

        private Task<bool> Do(string cmd) => Task.FromResult(Send(cmd));

        public override Task<bool> SetFreqAAsync(long hz)
        {
            if (hz < YaesuCat.MinHz || hz > YaesuCat.MaxHz) return Task.FromResult(false);
            FreqA = hz;
            Changed();
            return Do(YaesuCat.SetFreq('A', hz));
        }

        public override Task<bool> SetFreqBAsync(long hz)
        {
            if (hz < YaesuCat.MinHz || hz > YaesuCat.MaxHz) return Task.FromResult(false);
            FreqB = hz;
            return Do(YaesuCat.SetFreq('B', hz));
        }

        /// <summary>Split: Senden auf VFO-B (FT3) oder VFO-A (FT2).</summary>
        public override Task<bool> SetSplitAsync(bool on)
        {
            Split = on;
            return Do(on ? "FT3;" : "FT2;");
        }

        /// <summary>XIT = TX-Clarifier: Ablage setzen (RC, RU/RD) und XT ein/aus. Der RX-Clarifier bleibt aus.</summary>
        public override Task<bool> SetXitAsync(bool on, int hz)
        {
            Xit = on;
            if (!on) return Do("XT0;");
            hz = Math.Clamp(hz, -9999, 9999);
            string off = hz >= 0 ? "RU" + hz.ToString("D4", CultureInfo.InvariantCulture) : "RD" + (-hz).ToString("D4", CultureInfo.InvariantCulture);
            return Do("RC;" + off + ";RT0;XT1;");
        }

        public override Task<bool> SetModulationAsync(string mode)
        {
            char? c = YaesuCat.ModeCode(mode, IsCwLower);
            return c == null ? Task.FromResult(false) : Do("MD0" + c.Value + ";");
        }

        public override Task<bool> SetTrxAsync(bool tx) => Do(tx ? "TX1;" : "TX0;");
        protected override void Ptt(bool on) => Send(on ? "TX1;" : "TX0;");

        public override Task<bool> SetCwMacrosSpeedAsync(int wpm)
        {
            wpm = Math.Clamp(wpm, 4, 60);
            CwMacrosSpeed = wpm;
            return Do("KS" + wpm.ToString("D3", CultureInfo.InvariantCulture) + ";");
        }

        // ================================================================ Geräteleiste

        public Task<bool> SetFilterAsync(int hz)
        {
            bool cw = IsCw || DataMode;
            int idx = YaesuCat.WidthIndex(hz, cw);
            bool narrow = cw ? YaesuCat.CwWidths[idx] <= 500 : YaesuCat.SsbWidths[idx] <= 1800;
            _shIndex = idx; _narrow = narrow;
            Changed();
            // NARROW zuerst, sonst setzt das Gerät die Breite zurück (Hamlib newcat)
            return Do((narrow ? "NA01;" : "NA00;") + "SH0" + idx.ToString("D2", CultureInfo.InvariantCulture) + ";");
        }

        public Task<bool> SetNoiseBlankerAsync(bool on) { NoiseBlanker = on; Changed(); return Do(on ? "NB01;" : "NB00;"); }
        public Task<bool> SetNoiseReductionAsync(bool on) { NoiseReduction = on; Changed(); return Do(on ? "NR01;" : "NR00;"); }
        public Task<bool> SetAutoNotchAsync(bool on) { AutoNotch = on; Changed(); return Do(on ? "BC01;" : "BC00;"); }
        public Task<bool> SetAttenuatorAsync(bool on) { Attenuator = on; Changed(); return Do(on ? "RA01;" : "RA00;"); }

        public Task<bool> SetPreampAsync(int level)
        {
            level = Math.Clamp(level, 0, 2);
            Preamp = level; Changed();
            return Do("PA0" + level.ToString(CultureInfo.InvariantCulture) + ";");
        }

        public Task<bool> SetPowerAsync(int watt)
        {
            PowerW = Math.Clamp(watt, 5, MaxPowerW);
            Changed();
            return Do(YaesuCat.SetPower(watt, FreqA));
        }

        public Task<bool> SetIfShiftAsync(int hz) { IfShift = (int)Math.Round(Math.Clamp(hz, -1000, 1000) / 20.0) * 20; Changed(); return Do(YaesuCat.SetIfShift(IfShift)); }
        public Task<bool> SetApfAsync(bool on) { Apf = on; Changed(); return Do(YaesuCat.SetApf(on)); }
        public Task<bool> SetApfOffsetAsync(int hz) { ApfOffset = YaesuCat.ApfHz(YaesuCat.ApfRaw(hz)); Changed(); return Do(YaesuCat.SetApfOffset(ApfOffset)); }
        public Task<bool> SetAgcAsync(int mode) { Agc = Math.Clamp(mode, 0, 4); Changed(); return Do(YaesuCat.SetAgc(Agc)); }
        public Task<bool> SetNbLevelAsync(int level) { NbLevel = Math.Clamp(level, 0, 10); Changed(); return Do(YaesuCat.SetNbLevel(NbLevel)); }
        public Task<bool> SetDnrLevelAsync(int level) { DnrLevel = Math.Clamp(level, 1, 15); Changed(); return Do(YaesuCat.SetDnrLevel(DnrLevel)); }
        public Task<bool> SetManualNotchAsync(bool on) { ManualNotch = on; Changed(); return Do(YaesuCat.SetManualNotch(on)); }
        public Task<bool> SetNotchHzAsync(int hz) { NotchHz = (int)Math.Round(Math.Clamp(hz, 10, 3200) / 10.0) * 10; Changed(); return Do(YaesuCat.SetNotchHz(NotchHz)); }

        public Task<bool> SetRfGainAsync(int value)
        {
            RfGain = Math.Clamp(value, 0, 255);
            Changed();
            return Do(YaesuCat.SetRfGain(RfGain));
        }

        /// <summary>Tuner einschalten (AC001) und abstimmen (AC002). Ende: Senden fällt ab oder AC meldet „fertig“, spätestens nach 20 s.</summary>
        public Task<bool> StartTuneAsync()
        {
            if (Trx || Tuning) return Task.FromResult(false);
            Tuning = true; _tuneTx = false; LastTuneSwr = double.NaN; _tuneStart = DateTime.UtcNow;
            Changed();
            Write(Lang.T("Accordatore: accordo…", "Tuner: tuning…", "Tuner: stimmt ab …", "Coupleur : accord en cours…"));
            return Do("AC001;AC002;");
        }

        private void TuneWatch()
        {
            if (Tuning && (DateTime.UtcNow - _tuneStart).TotalSeconds > 20) EndTune();
        }

        private void EndTune()
        {
            if (!Tuning) return;
            Tuning = false;
            Write(double.IsNaN(LastTuneSwr)
                ? Lang.T("Accordatore: fatto", "Tuner: done", "Tuner: fertig", "Coupleur : terminé")
                : Lang.T($"Accordatore: fatto, SWR {LastTuneSwr:0.0}", $"Tuner: done, SWR {LastTuneSwr:0.0}", $"Tuner: fertig, SWR {LastTuneSwr:0.0}", $"Coupleur : terminé, SWR {LastTuneSwr:0.0}"));
            Changed();
        }

        // Senden laut Funkgerät (Antworten auf «TX;»), in Stopwatch-Ticks; 0 = noch nichts gehört
        private long _txOnAt, _txOffSince;
        private long _keyerUsed;

        private void NoteTx(bool tx)
        {
            long now = Stopwatch.GetTimestamp();
            if (tx) { Volatile.Write(ref _txOnAt, now); Volatile.Write(ref _txOffSince, 0); }
            else if (Volatile.Read(ref _txOffSince) == 0) Volatile.Write(ref _txOffSince, now);
        }

        /// <summary>
        /// Wartet, bis das Gerät den vorigen Text fertig gesendet hat. Bei FULL-BK-IN fällt der Sender auch in den Pausen ab, deshalb
        /// muss er etwas länger als eine Wortpause aus sein (mindestens 300 ms). Nach 5 s geht es trotzdem weiter (Menü 057 erlaubt bis 3 s Verzögerung).
        /// </summary>
        private async Task WaitKeyerIdleAsync(int wpm, CancellationToken ct)
        {
            double quiet = Math.Max(300, 7.5 * 1200.0 / Math.Max(4, wpm));
            var sw = Stopwatch.StartNew();
            // nur zählen, was ab jetzt dicht abgefragt wird: die normale Abfrage (200 ms) kann kurze Zeichen übersehen
            Volatile.Write(ref _txOffSince, 0);
            while (sw.ElapsedMilliseconds < 5000)
            {
                Send("TX;");
                await Task.Delay(40, ct);
                long off = Volatile.Read(ref _txOffSince);
                if (off != 0 && Stopwatch.GetElapsedTime(off).TotalMilliseconds >= quiet) return;
            }
        }

        /// <summary>Text in den Speicher schreiben und abspielen; true, sobald das Gerät innerhalb einer Sekunde sendet.</summary>
        private async Task<bool> PlayConfirmedAsync(string cmd, CancellationToken ct)
        {
            long start = Stopwatch.GetTimestamp();
            Send(cmd);
            while (Stopwatch.GetElapsedTime(start).TotalMilliseconds < 1000)
            {
                Send("TX;");
                await Task.Delay(40, ct);
                if (Volatile.Read(ref _txOnAt) > start) return true;
            }
            return false;
        }

        /// <summary>
        /// Text in Stücken zu höchstens 49 Zeichen in den Textspeicher schreiben, abspielen und das Echo mitlaufen lassen.
        /// Solange das Gerät noch sendet, nimmt es keinen neuen Text an: Jedes weitere Stück wartet deshalb auf das Ende
        /// des vorigen und wird einmal wiederholt, wenn das Gerät danach nicht sendet.
        /// </summary>
        protected override async Task<bool> RadioSendCwAsync(string text, int wpm, CancellationToken ct)
        {
            string t = YaesuCat.MemoryText(text);
            if (t.Length == 0) return false;
            if (!_breakIn) { Send("BI1;"); _breakIn = true; }
            var chunks = YaesuCat.Chunks(t);
            try
            {
                for (int i = 0; i < chunks.Count; i++)
                {
                    ct.ThrowIfCancellationRequested();
                    // das Leerzeichen an der Trennstelle nicht mitsenden: die Wortpause entsteht schon beim Warten
                    string part = i < chunks.Count - 1 ? chunks[i].TrimEnd() : chunks[i];
                    string cmd = YaesuCat.KeyerMemory(_memorySlot, part) + YaesuCat.PlayMemory(_memorySlot);
                    // auch wenn gerade erst ein anderes Makro lief
                    bool follows = i > 0 || (_keyerUsed != 0 && Stopwatch.GetElapsedTime(_keyerUsed).TotalSeconds < 5);
                    if (!follows) Send(cmd);
                    else
                    {
                        await WaitKeyerIdleAsync(wpm, ct);
                        if (!await PlayConfirmedAsync(cmd, ct) && !await PlayConfirmedAsync(cmd, ct))
                        {
                            Write(Lang.T("CW: la radio non ha accettato il resto del testo", "CW: the radio did not accept the rest of the text", "CW: Das Funkgerät hat den Rest des Textes nicht angenommen", "CW : le transceiver n’a pas accepté la suite du texte"));
                            return false;
                        }
                    }
                    await EchoTimedAsync(part, wpm, 80, ct);
                    if (part.Length < chunks[i].Length) Echo(" ");
                }
            }
            finally { _keyerUsed = Stopwatch.GetTimestamp(); }
            return true;
        }

        /// <summary>
        /// Ein laufender Textspeicher lässt sich per CAT nicht sauber abbrechen: Break-In kurz aus, damit der Sender abfällt.
        /// </summary>
        protected override void RadioStopCw()
        {
            bool bi = _breakIn;
            Send("BI0;");
            if (bi) _ = Task.Run(async () => { await Task.Delay(150); Send("BI1;"); });
        }

        public override void Dispose()
        {
            try { Cts.Cancel(); } catch { }
            try { _loop?.Wait(1500); } catch { }
            base.Dispose();
            Close();
        }
    }
}
