// HF-Sun-SDR — decodificatore e keyer CW per SunSDR2 DX via TCI
// Copyright (C) 2026 IZ0JNY
// Anpassung für Yaesu FT-991A über Hamlib rigctld, 2026
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace HfSunSdr.Yaesu
{
    /// <summary>
    /// Steuerung über Hamlib <c>rigctld</c> (TCP, Standard 127.0.0.1:4532), z. B. gestartet mit
    /// <c>rigctld -m 1035 -r COM5 -s 38400</c> (1035 = FT-991/FT-991A). So können WSJT-X, Log4OM usw. das Gerät gleichzeitig
    /// nutzen. Befehle im „erweiterten“ Format (<c>+\get_freq</c>), Antwort endet mit «RPRT n». CW über <c>send_morse</c>
    /// (Hamlib schreibt dafür Textspeicher 1 mit KM1 und spielt ihn mit KY6) oder DTR/RTS.
    /// </summary>
    public sealed class RigctldClient : ClassicRadio, Rig.IRigControls
    {
        private readonly string _host;
        private readonly int _port;
        private readonly SemaphoreSlim _lock = new(1, 1);
        private TcpClient? _tcp;
        private StreamReader? _rd;
        private StreamWriter? _wr;
        private Task? _loop;
        private string _lastError = "";
        private bool _passbandZero;

        public RigctldClient(string host, int port = 4532, YaesuKeying keying = YaesuKeying.Memory, string keyPort = "",
            string audioDevice = "USB Audio CODEC", bool cwDirectFreq = false)
            : base(keying, keyPort, audioDevice, cwDirectFreq)
        {
            _host = string.IsNullOrWhiteSpace(host) ? "127.0.0.1" : host.Trim();
            _port = port <= 0 ? 4532 : port;
        }

        // ---- Geräteleiste über Hamlib (set_func/set_level, Passband von set_mode, vfo_op TUNE)
        public int FilterHz { get; private set; }
        public bool NoiseBlanker { get; private set; }
        public bool NoiseReduction { get; private set; }
        public bool AutoNotch { get; private set; }
        public bool Attenuator { get; private set; }
        public int Preamp { get; private set; }
        public int PowerW { get; private set; } = -1;
        public int MaxPowerW => YaesuCat.MaxPowerW(FreqA);
        public int RfGain { get; private set; } = -1;
        public bool Tuning { get; private set; }
        public double LastTuneSwr { get; private set; } = double.NaN;

        public override string LinkName => "rigctld";
        public override string Endpoint => $"{_host}:{_port}";
        public override void Start() => _loop ??= Task.Run(LoopAsync);

        private async Task LoopAsync()
        {
            var ct = Cts.Token;
            while (!ct.IsCancellationRequested)
            {
                try
                {
                    Status = Lang.T($"collego rigctld {Endpoint}…", $"connecting to rigctld {Endpoint}…", $"verbinde mit rigctld {Endpoint}…", $"connexion à rigctld {Endpoint}…");
                    Changed();
                    var tcp = new TcpClient { NoDelay = true };
                    using (var cto = CancellationTokenSource.CreateLinkedTokenSource(ct))
                    {
                        cto.CancelAfter(4000);
                        await tcp.ConnectAsync(_host, _port, cto.Token);
                    }
                    _tcp = tcp;
                    var ns = tcp.GetStream();
                    _rd = new StreamReader(ns, Encoding.ASCII);
                    _wr = new StreamWriter(ns, new UTF8Encoding(false)) { AutoFlush = true, NewLine = "\n" };
                    Connected = true;
                    _lastError = "";
                    Write(Lang.T($"rigctld collegato ({Endpoint})", $"rigctld connected ({Endpoint})", $"rigctld verbunden ({Endpoint})", $"rigctld connecté ({Endpoint})"));
                    var info = await CmdAsync("get_info");
                    string dev = info.ok ? First(info.lines) : "";
                    Device = dev.Length > 0 && !dev.All(char.IsDigit) ? dev : "FT-991A (rigctld)";
                    OpenKeyPort();
                    StartAudio();
                    await PollAsync(ct);
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested) { break; }
                catch (Exception ex)
                {
                    string msg = ex is OperationCanceledException ? Lang.T("nessuna risposta", "no answer", "keine Antwort", "pas de réponse") : ex.Message;
                    if (msg != _lastError)
                    {
                        _lastError = msg;
                        Write(Lang.T($"rigctld {Endpoint}: {msg}", $"rigctld {Endpoint}: {msg} – is rigctld running? (e.g. rigctld -m 1035 -r COM5 -s 38400)", $"rigctld {Endpoint}: {msg} – läuft rigctld? (z. B. rigctld -m 1035 -r COM5 -s 38400)", $"rigctld {Endpoint} : {msg} – rigctld est-il lancé ? (p. ex. rigctld -m 1035 -r COM5 -s 38400)"));
                    }
                    Status = $"rigctld {Endpoint}: {msg}";
                }
                Close();
                bool was = Ready || Connected;
                Ready = Connected = false;
                if (was) Changed();
                try { await Task.Delay(3000, ct); } catch { break; }
            }
        }

        private void Close()
        {
            StopAudio();
            CloseKeyPort();
            try { _tcp?.Close(); } catch { }
            _tcp = null; _rd = null; _wr = null;
        }

        /// <summary>
        /// Ein Befehl im erweiterten Format; zurück die Wertzeilen (ohne Echo und «RPRT») und ob «RPRT 0» kam.
        /// Zeitüberschreitung (2 s) wirft, damit die Verbindung neu aufgebaut wird.
        /// </summary>
        public async Task<(bool ok, List<string> lines)> CmdAsync(string cmd)
        {
            var wr = _wr; var rd = _rd;
            var lines = new List<string>();
            if (wr == null || rd == null) return (false, lines);
            await _lock.WaitAsync();
            try
            {
                await wr.WriteLineAsync("+\\" + cmd);
                TraceLine("> " + cmd);
                using var cto = new CancellationTokenSource(2000);
                bool first = true;
                string name = cmd.Split(' ')[0];
                while (true)
                {
                    string? l = await rd.ReadLineAsync(cto.Token);
                    if (l == null) throw new IOException(Lang.T("rigctld ha chiuso", "rigctld closed the connection", "rigctld hat die Verbindung geschlossen", "rigctld a fermé la liaison"));
                    TraceLine("< " + l);
                    if (l.StartsWith("RPRT", StringComparison.Ordinal))
                    {
                        bool ok = YaesuCat.TryInt(l.Substring(4).Trim(), out int code) && code == 0;
                        return (ok, lines);
                    }
                    // erste Zeile ist das Echo des Befehls («get_freq:», «get_level: STRENGTH»)
                    if (first && l.StartsWith(name + ":", StringComparison.Ordinal)) { first = false; continue; }
                    first = false;
                    if (l.Length > 0) lines.Add(l);
                }
            }
            finally { _lock.Release(); }
        }

        /// <summary>Wert einer Zeile «Name: Wert» (oder die ganze Zeile).</summary>
        public static string Value(string line)
        {
            int i = line.IndexOf(':');
            return (i >= 0 ? line.Substring(i + 1) : line).Trim();
        }

        private static string First(List<string> lines) => lines.Count > 0 ? Value(lines[0]) : "";
        private static string Field(List<string> lines, string name)
        {
            foreach (var l in lines) if (l.StartsWith(name + ":", StringComparison.OrdinalIgnoreCase)) return Value(l);
            return First(lines);
        }

        private static bool TryNum(string s, out double v) => double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v);

        /// <summary>Hamlib-Betriebsart in die Namen des Programms; <paramref name="lower"/> = unteres Seitenband.</summary>
        public static string ModeName(string hamlib, out bool lower)
        {
            string m = (hamlib ?? "").Trim().ToUpperInvariant();
            lower = m is "LSB" or "CWR" or "PKTLSB" or "RTTY";
            return m switch
            {
                "CW" or "CWR" => "cw",
                "USB" => "usb",
                "LSB" => "lsb",
                "AM" or "AMN" or "SAM" => "am",
                "FM" or "C4FM" or "PKTFM" => "fm",
                "FMN" => "nfm",
                "PKTUSB" or "RTTYR" => "digu",
                "PKTLSB" or "RTTY" => "digl",
                _ => m.ToLowerInvariant(),
            };
        }

        public static string? HamlibMode(string mode, bool cwLower) => (mode ?? "").Trim().ToLowerInvariant() switch
        {
            "cw" => cwLower ? "CWR" : "CW",
            "cwu" => "CW",
            "cwl" or "cwr" => "CWR",
            "usb" => "USB",
            "lsb" => "LSB",
            "am" or "sam" or "dsb" => "AM",
            "fm" or "wfm" => "FM",
            "nfm" => "FMN",
            "digu" or "data" => "PKTUSB",
            "digl" => "PKTLSB",
            _ => null,
        };

        private async Task PollAsync(CancellationToken ct)
        {
            int tick = 0;
            while (!ct.IsCancellationRequested)
            {
                tick++;
                bool changed = false;
                var f = await CmdAsync("get_freq");
                if (f.ok && TryNum(Field(f.lines, "Frequency"), out double hz) && (long)hz != FreqA) { FreqA = (long)hz; changed = true; }
                var m = await CmdAsync("get_mode");
                if (m.ok)
                {
                    string raw = Field(m.lines, "Mode").Trim().ToUpperInvariant();
                    string name = ModeName(raw, out bool lower);
                    bool data = Keying == YaesuKeying.Audio && raw is "PKTLSB" or "PKTUSB";
                    if (data) name = "cw";
                    if (name != Modulation || lower != LowerSideband || data != DataMode) { Modulation = name; LowerSideband = lower; DataMode = data; changed = true; }
                    if (TryNum(Field(m.lines, "Passband"), out double pb) && (int)pb != FilterHz) { FilterHz = (int)pb; changed = true; }
                }
                var p = await CmdAsync("get_ptt");
                if (p.ok) { bool tx = Field(p.lines, "PTT") is not ("0" or ""); if (tx != Trx) { Trx = tx; changed = true; } }
                if (tick % 2 == 0)
                {
                    var s = await CmdAsync("get_level STRENGTH");
                    if (s.ok && TryNum(First(s.lines), out double db)) RxDbm = (float)(-73 + db);
                }
                if (tick % 5 == 1)
                {
                    var sp = await CmdAsync("get_split_vfo");
                    if (sp.ok) { bool on = Field(sp.lines, "Split") == "1"; if (on != Split) { Split = on; changed = true; } }
                    if (Split)
                    {
                        var sf = await CmdAsync("get_split_freq");
                        if (sf.ok && TryNum(Field(sf.lines, "TX Frequency"), out double tf)) FreqB = (long)tf;
                    }
                    var ks = await CmdAsync("get_level KEYSPD");
                    if (ks.ok && TryNum(First(ks.lines), out double w) && (int)w != CwMacrosSpeed) { CwMacrosSpeed = (int)w; changed = true; }
                    var cp = await CmdAsync("get_level CWPITCH");
                    if (cp.ok && TryNum(First(cp.lines), out double ph) && (int)ph != CwPitchHz) { CwPitchHz = (int)ph; changed = true; }
                }
                if (tick % 5 == 3 && !Trx)
                {
                    // Geräteleiste: Störunterdrückung, ATT, Vorverstärker, Leistung (Hamlib: RFPOWER 0…1 der Höchstleistung)
                    async Task<bool?> GetFunc(string f) { var r = await CmdAsync("get_func " + f); return r.ok ? First(r.lines) == "1" : null; }
                    async Task<double?> GetLevel(string l) { var r = await CmdAsync("get_level " + l); return r.ok && TryNum(First(r.lines), out double v) ? v : null; }
                    if (await GetFunc("NB") is bool nb && nb != NoiseBlanker) { NoiseBlanker = nb; changed = true; }
                    if (await GetFunc("NR") is bool nr && nr != NoiseReduction) { NoiseReduction = nr; changed = true; }
                    if (await GetFunc("ANF") is bool anf && anf != AutoNotch) { AutoNotch = anf; changed = true; }
                    if (await GetLevel("ATT") is double att && (att > 0) != Attenuator) { Attenuator = att > 0; changed = true; }
                    if (await GetLevel("PREAMP") is double pre) { int pa = pre <= 0 ? 0 : pre <= 10 ? 1 : 2; if (pa != Preamp) { Preamp = pa; changed = true; } }
                    if (await GetLevel("RF") is double rg) { int v = (int)Math.Round(Math.Clamp(rg, 0, 1) * 255); if (v != RfGain) { RfGain = v; changed = true; } }
                    if (await GetLevel("RFPOWER") is double rf) { int w = (int)Math.Round(rf * MaxPowerW); if (w != PowerW) { PowerW = w; changed = true; } }
                }
                if (Tuning && (DateTime.UtcNow - _tuneStart).TotalSeconds > 2 && !Trx) { Tuning = false; changed = true; Write(Lang.T("Accordatore: fatto", "Tuner: done", "Tuner: fertig", "Coupleur : terminé")); }
                if (!f.ok && !Ready) throw new IOException(Lang.T("rigctld non legge la frequenza", "rigctld returns no frequency – is the radio connected to rigctld?", "rigctld liefert keine Frequenz – hängt das Funkgerät an rigctld?", "rigctld ne donne pas de fréquence – le transceiver est-il relié à rigctld ?"));
                if (!Ready && FreqA > 0 && Modulation.Length > 0)
                {
                    Ready = true; changed = true;
                    Write(Lang.T($"{Device} pronta: {FreqA / 1000.0:0.000} kHz {Modulation.ToUpperInvariant()}", $"{Device} ready: {FreqA / 1000.0:0.000} kHz {Modulation.ToUpperInvariant()}", $"{Device} bereit: {FreqA / 1000.0:0.000} kHz {Modulation.ToUpperInvariant()}", $"{Device} prêt : {FreqA / 1000.0:0.000} kHz {Modulation.ToUpperInvariant()}"));
                    OnReady();
                }
                if (Ready) Status = $"{Device} · {FreqA / 1000.0:0.00} kHz {Modulation.ToUpperInvariant()}{(Trx ? " TX" : "")}";
                if (changed) Changed();
                await Task.Delay(250, ct);
            }
        }

        // ================================================================ Befehle

        private async Task<bool> Ok(string cmd)
        {
            try { return (await CmdAsync(cmd)).ok; }
            catch (Exception ex) { TraceLine("! " + ex.Message); return false; }
        }

        private static string I(long v) => v.ToString(CultureInfo.InvariantCulture);

        // ================================================================ Geräteleiste

        private DateTime _tuneStart;

        public async Task<bool> SetFilterAsync(int hz)
        {
            FilterHz = hz; Changed();
            string? mode = HamlibMode(Modulation, IsCwLower);
            if (DataMode) mode = LowerSideband ? "PKTLSB" : "PKTUSB";
            return mode != null && await Ok($"set_mode {mode} {I(hz)}");
        }

        public Task<bool> SetNoiseBlankerAsync(bool on) { NoiseBlanker = on; Changed(); return Ok("set_func NB " + (on ? "1" : "0")); }
        public Task<bool> SetNoiseReductionAsync(bool on) { NoiseReduction = on; Changed(); return Ok("set_func NR " + (on ? "1" : "0")); }
        public Task<bool> SetAutoNotchAsync(bool on) { AutoNotch = on; Changed(); return Ok("set_func ANF " + (on ? "1" : "0")); }
        public Task<bool> SetAttenuatorAsync(bool on) { Attenuator = on; Changed(); return Ok("set_level ATT " + (on ? "12" : "0")); }

        public Task<bool> SetPreampAsync(int level)
        {
            Preamp = Math.Clamp(level, 0, 2); Changed();
            return Ok("set_level PREAMP " + (Preamp == 0 ? "0" : Preamp == 1 ? "10" : "20"));
        }

        public Task<bool> SetPowerAsync(int watt)
        {
            PowerW = Math.Clamp(watt, 5, MaxPowerW); Changed();
            return Ok("set_level RFPOWER " + (PowerW / (double)MaxPowerW).ToString("0.00", CultureInfo.InvariantCulture));
        }

        public Task<bool> SetRfGainAsync(int value)
        {
            RfGain = Math.Clamp(value, 0, 255); Changed();
            return Ok("set_level RF " + (RfGain / 255.0).ToString("0.00", CultureInfo.InvariantCulture));
        }

        public async Task<bool> StartTuneAsync()
        {
            if (Trx || Tuning) return false;
            Tuning = true; _tuneStart = DateTime.UtcNow; LastTuneSwr = double.NaN; Changed();
            Write(Lang.T("Accordatore: accordo…", "Tuner: tuning…", "Tuner: stimmt ab …", "Coupleur : accord en cours…"));
            await Ok("set_func TUNER 1");
            return await Ok("vfo_op TUNE");
        }

        public override Task<bool> SetFreqAAsync(long hz)
        {
            if (hz < YaesuCat.MinHz || hz > YaesuCat.MaxHz) return Task.FromResult(false);
            FreqA = hz; Changed();
            return Ok("set_freq " + I(hz));
        }

        public override Task<bool> SetFreqBAsync(long hz)
        {
            if (hz < YaesuCat.MinHz || hz > YaesuCat.MaxHz) return Task.FromResult(false);
            FreqB = hz;
            return Ok("set_split_freq " + I(hz));
        }

        public override Task<bool> SetSplitAsync(bool on)
        {
            Split = on;
            return Ok(on ? "set_split_vfo 1 VFOB" : "set_split_vfo 0 VFOA");
        }

        public override async Task<bool> SetXitAsync(bool on, int hz)
        {
            Xit = on;
            if (!on) return await Ok("set_func XIT 0");
            await Ok("set_xit " + I(Math.Clamp(hz, -9999, 9999)));
            return await Ok("set_func XIT 1");
        }

        public override async Task<bool> SetModulationAsync(string mode)
        {
            string? m = HamlibMode(mode, IsCwLower);
            if (m == null) return false;
            // -1 = Filter nicht ändern (Hamlib 4); ältere Versionen kennen nur 0 = Standardfilter
            if (!_passbandZero && await Ok($"set_mode {m} -1")) return true;
            _passbandZero = true;
            return await Ok($"set_mode {m} 0");
        }

        public override Task<bool> SetTrxAsync(bool tx) => Ok(tx ? "set_ptt 1" : "set_ptt 0");
        protected override void Ptt(bool on) => _ = Ok(on ? "set_ptt 1" : "set_ptt 0");

        public override Task<bool> SetCwMacrosSpeedAsync(int wpm)
        {
            wpm = Math.Clamp(wpm, 4, 60);
            CwMacrosSpeed = wpm;
            return Ok("set_level KEYSPD " + I(wpm));
        }

        /// <summary>send_morse in Stücken zu höchstens 49 Zeichen; das Echo läuft nach dem Tempo mit.</summary>
        protected override async Task<bool> RadioSendCwAsync(string text, int wpm, CancellationToken ct)
        {
            string t = YaesuCat.MemoryText(text);
            if (t.Length == 0) return false;
            foreach (string chunk in YaesuCat.Chunks(t))
            {
                ct.ThrowIfCancellationRequested();
                if (!await Ok("send_morse " + chunk.TrimEnd()))
                {
                    Write(Lang.T("rigctld: send_morse rifiutato", "rigctld: send_morse refused (menu 017 CW MEMORY 1 set to TEXT? Hamlib version?)", "rigctld: send_morse abgelehnt (Menü 017 CW MEMORY 1 auf TEXT? Hamlib-Version?)", "rigctld : send_morse refusé (menu 017 CW MEMORY 1 sur TEXT ? version de Hamlib ?)"));
                    return false;
                }
                await EchoTimedAsync(chunk, wpm, 120, ct);
            }
            return true;
        }

        protected override void RadioStopCw() => _ = Ok("stop_morse");

        public override void Dispose()
        {
            try { Cts.Cancel(); } catch { }
            try { _loop?.Wait(1500); } catch { }
            base.Dispose();
            Close();
        }
    }
}
