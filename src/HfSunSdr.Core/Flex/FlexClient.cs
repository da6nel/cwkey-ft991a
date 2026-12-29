// HF-Sun-SDR — decodificatore e keyer CW per SunSDR2 DX via TCI
// Copyright (C) 2026 IZ0JNY
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace HfSunSdr.Flex
{
    /// <summary>Un FlexRadio trovato in rete dal pacchetto di discovery.</summary>
    public sealed record FlexRadioInfo(string Model, string Nickname, string Serial, string Version, string Ip, int Port, string Status)
    {
        /// <summary>Legge il testo «chiave=valore» del pacchetto di discovery; null se manca l'indirizzo.</summary>
        public static FlexRadioInfo? Parse(string text)
        {
            var kv = FlexClient.KeyValues(text);
            string G(string k) => kv.TryGetValue(k, out var v) ? v : "";
            if (G("ip").Length == 0) return null;
            int port = int.TryParse(G("port"), NumberStyles.Integer, CultureInfo.InvariantCulture, out int p) && p > 0 ? p : 4992;
            return new FlexRadioInfo(G("model"), G("nickname"), G("serial"), G("version"), G("ip"), port, G("status"));
        }
        public override string ToString() => $"{(Model.Length > 0 ? Model : "FlexRadio")}{(Nickname.Length > 0 ? " «" + Nickname + "»" : "")} {Ip}";
    }

    /// <summary>
    /// Collegamento a un FlexRadio serie 6000 o 8000 (FLEX-6400/6500/6600/6700, FLEX-8400/8600, Aurora) con l'API
    /// di SmartSDR v3/v4: comandi in testo su TCP 4992 («C1|slice tune 0 14.025000»), stati «S…|» e risposte «R…|».
    /// L'audio per il decodificatore è un flusso DAX (stream create type=dax_rx) e lo skimmer usa un flusso DAX IQ
    /// del panorama della slice: arrivano in pacchetti VITA-49 sulla porta UDP registrata con «client udpport».
    /// Il keyer è il CWX della radio. Il programma è un client senza interfaccia che si lega (client bind) alla
    /// postazione di SmartSDR o Maestro già aperta: frequenza e modo sono quelli della slice scelta.
    /// </summary>
    public sealed class FlexClient : Rig.IRadio
    {
        private readonly string _host;
        private readonly int _port;
        private readonly int _sliceChoice;
        private readonly int _daxChannel;
        private readonly CancellationTokenSource _cts = new();
        private readonly SemaphoreSlim _sendLock = new(1, 1);
        private readonly ConcurrentDictionary<int, TaskCompletionSource<(int code, string body)>> _pending = new();
        private TcpClient? _tcp;
        private Stream? _stream;
        private UdpClient? _udp;
        private int _seq;
        private Task? _loop;
        private string _lastError = "";

        /// <param name="host">Indirizzo della radio; vuoto o «auto» = la prima trovata in rete (discovery UDP 4992).</param>
        /// <param name="sliceChoice">0 = la slice di trasmissione (o quella attiva), 1…8 = slice A…H.</param>
        /// <param name="daxChannel">Canale DAX per l'audio (1…8) e per l'IQ dello skimmer (1…4).</param>
        public FlexClient(string host, int port, int sliceChoice = 0, int daxChannel = 1)
        {
            _host = (host ?? "").Trim();
            if (_host.Equals("auto", StringComparison.OrdinalIgnoreCase)) _host = "";
            _port = port <= 0 ? 4992 : port;
            _sliceChoice = Math.Clamp(sliceChoice, 0, 8);
            _daxChannel = Math.Clamp(daxChannel, 1, 8);
        }

        public string LinkName => "SmartSDR";
        public string Endpoint => _radioIp.Length > 0 ? $"{_radioIp}:{_port}" : (_host.Length > 0 ? $"{_host}:{_port}" : "auto");

        // ================================================================ eventi

        public event Action<string>? Log;
        public event Action? StateChanged;
        public event Action<float[], int, int>? RxAudio;
        public event Action<float[], int, int, long>? IqData;
        public event Action<string>? CwMonitor;
        public event Action? CwQueueEmpty;
        /// <summary>Righe di dettaglio (comandi, risposte, pacchetti) solo per il file di registro.</summary>
        public event Action<string>? Trace;
        private void TraceLine(string s) { try { Trace?.Invoke(s); } catch { } }

        // ================================================================ stato

        private string _radioIp = "";
        public string Status { get; private set; } = Lang.T("SmartSDR non collegato", "SmartSDR not connected", "SmartSDR nicht verbunden", "SmartSDR non connecté");
        public bool Connected { get; private set; }
        public bool Ready { get; private set; }
        public string Device { get; private set; } = "";
        public string Version { get; private set; } = "";
        /// <summary>Handle di questo client (dalla riga «H…» della radio).</summary>
        public uint Handle { get; private set; }

        /// <summary>Indice della slice che il programma segue (-1 = nessuna).</summary>
        public int SliceIndex { get; private set; } = -1;
        public string SliceLetter => S?.Letter ?? "";
        public long FreqA => S?.Hz ?? 0;
        public long FreqB => S is { } s ? (s.XitOn ? s.Hz + s.XitHz : s.Hz) : 0;
        public string Modulation => (S?.Mode ?? "").ToLowerInvariant();
        public bool Trx { get; private set; }
        /// <summary>Lo split di SunKey su un Flex è l'XIT della slice: la trasmissione resta sulla stessa slice.</summary>
        public bool Split => S?.XitOn ?? false;
        public bool Xit => S?.XitOn ?? false;
        public bool IsCw => Modulation == "cw";
        /// <summary>CW sotto i 10 MHz in banda laterale inferiore, se in SmartSDR è acceso «CWL».</summary>
        public bool IsCwLower => IsCw && _cwlEnabled && FreqA > 0 && FreqA < 10_000_000;
        public int CwMacrosSpeed { get; private set; }
        public int CwMacrosDelay { get; private set; } = -1;
        public int CwPitchHz { get; private set; }
        public int CwKeyerSpeed { get; private set; }
        public bool RxFilterKnown => S != null;
        public int RxFilterLo => S?.FilterLo ?? 0;
        public int RxFilterHi => S?.FilterHi ?? 0;
        public float RxDbm => float.NaN;
        /// <summary>Centro del panorama della slice (centro del flusso IQ).</summary>
        public long PanCenterHz => S != null && _pans.TryGetValue(S.Pan, out var c) ? c : 0;
        public int IqRate { get; private set; }

        private bool _cwlEnabled;

        private sealed class Slice
        {
            public int Index;
            public string Letter = "";
            public long Hz;
            public string Mode = "";
            public int FilterLo, FilterHi;
            public bool Tx, Active, InUse = true;
            public uint Owner;
            public bool XitOn;
            public int XitHz;
            public int Dax;
            public string Pan = "";
        }
        private readonly ConcurrentDictionary<int, Slice> _slices = new();
        private readonly ConcurrentDictionary<string, long> _pans = new(StringComparer.OrdinalIgnoreCase);
        /// <summary>Postazioni con interfaccia (SmartSDR, Maestro): handle e client_id per «client bind».</summary>
        private readonly ConcurrentDictionary<uint, (string id, string program, string station)> _guis = new();
        private Slice? S => SliceIndex >= 0 && _slices.TryGetValue(SliceIndex, out var s) && s.InUse ? s : null;
        private string _boundId = "";

        // ================================================================ collegamento

        public void Start() => _loop ??= Task.Run(LoopAsync);

        private async Task LoopAsync()
        {
            var ct = _cts.Token;
            while (!ct.IsCancellationRequested)
            {
                try
                {
                    string ip = _host;
                    if (ip.Length == 0)
                    {
                        Status = Lang.T("SmartSDR: cerco il FlexRadio in rete", "SmartSDR: looking for the FlexRadio on the network", "SmartSDR: suche das FlexRadio im Netzwerk", "SmartSDR : recherche du FlexRadio sur le réseau");
                        Changed();
                        var found = await DiscoverAsync(TimeSpan.FromSeconds(4), ct);
                        if (found.Count == 0) throw new IOException(Lang.T("nessun FlexRadio trovato in rete (scrivi l'indirizzo nelle impostazioni)", "no FlexRadio found on the network (enter its address in the settings)", "kein FlexRadio im Netzwerk gefunden (Adresse in den Einstellungen eintragen)", "aucun FlexRadio trouvé sur le réseau (saisir son adresse dans les réglages)"));
                        var r = found[0];
                        ip = r.Ip;
                        if (Device.Length == 0) Device = r.Model;
                        Write(Lang.T($"Trovato {r} (SmartSDR {r.Version})", $"Found {r} (SmartSDR {r.Version})", $"Gefunden: {r} (SmartSDR {r.Version})", $"{r} trouvé (SmartSDR {r.Version})"));
                    }
                    _radioIp = ip;
                    Status = Lang.T($"SmartSDR {Endpoint}: collegamento in corso", $"SmartSDR {Endpoint}: connecting", $"SmartSDR {Endpoint}: verbinde", $"SmartSDR {Endpoint} : connexion en cours");
                    Changed();
                    await RunSessionAsync(ip, ct);
                    if (!ct.IsCancellationRequested) Write(Lang.T($"SmartSDR {Endpoint}: la radio ha chiuso il collegamento", $"SmartSDR {Endpoint}: the radio closed the connection", $"SmartSDR {Endpoint}: das Gerät hat die Verbindung geschlossen", $"SmartSDR {Endpoint} : le transceiver a fermé la liaison"));
                }
                catch (Exception ex) when (!ct.IsCancellationRequested)
                {
                    string msg = ex.InnerException?.Message ?? ex.Message;
                    Status = Lang.T($"SmartSDR {Endpoint} non raggiungibile: {msg}", $"SmartSDR {Endpoint} not reachable: {msg}", $"SmartSDR {Endpoint} nicht erreichbar: {msg}", $"SmartSDR {Endpoint} injoignable : {msg}");
                    if (msg != _lastError) { _lastError = msg; Write(Status); }
                }
                catch { }
                Cleanup();
                try { await Task.Delay(3000, ct); } catch { break; }
            }
        }

        private void Cleanup()
        {
            Connected = false; Ready = false; Trx = false;
            foreach (var p in _pending.Values) p.TrySetResult((-1, ""));
            _pending.Clear();
            try { _tcp?.Dispose(); } catch { }
            try { _udp?.Dispose(); } catch { }
            _tcp = null; _stream = null; _udp = null;
            _slices.Clear(); _pans.Clear(); _guis.Clear(); _spots.Clear();
            _daxStream = 0; _iqStream = 0; _boundId = ""; SliceIndex = -1;
            ResetCwx();
            Changed();
        }

        private async Task RunSessionAsync(string ip, CancellationToken ct)
        {
            var tcp = new TcpClient { NoDelay = true };
            using (var t = CancellationTokenSource.CreateLinkedTokenSource(ct))
            {
                t.CancelAfter(5000);
                await tcp.ConnectAsync(ip, _port, t.Token);
            }
            _tcp = tcp;
            _stream = tcp.GetStream();
            Connected = true;
            _lastError = "";
            Write(Lang.T($"SmartSDR collegato a {Endpoint}", $"SmartSDR connected to {Endpoint}", $"SmartSDR verbunden mit {Endpoint}", $"SmartSDR connecté à {Endpoint}"));
            Changed();

            // UDP per i flussi DAX: una porta libera scelta dal sistema (la 4991 la usano SmartSDR e DAX sullo stesso PC)
            _udp = new UdpClient(new IPEndPoint(IPAddress.Any, 0));
            TraceLine($"TCP {tcp.Client.LocalEndPoint} -> {tcp.Client.RemoteEndPoint}, UDP locale {_udp.Client.LocalEndPoint}");
            _udp.Client.ReceiveBufferSize = 1 << 20;
            _ = Task.Run(() => UdpLoopAsync(_udp, ct));
            _ = Task.Run(() => KeepaliveAsync(_udp, ip, ct));

            using var reader = new StreamReader(_stream, Encoding.ASCII, false, 8192, leaveOpen: true);
            var session = Task.Run(() => SetupAsync(ct));
            while (!ct.IsCancellationRequested)
            {
                string? line = await reader.ReadLineAsync(ct);
                if (line == null) break;
                try { OnLine(line); }
                catch (Exception ex) { Write(Lang.T("SmartSDR riga non interpretata: ", "SmartSDR line not understood: ", "SmartSDR-Zeile nicht verstanden: ", "Ligne SmartSDR non comprise : ") + ex.Message); }
            }
        }

        /// <summary>Sequenza d'avvio: nome del programma, porta UDP, iscrizioni, legame alla postazione, slice, audio.</summary>
        private async Task SetupAsync(CancellationToken ct)
        {
            // la radio manda prima «V…» e «H…»: si aspetta l'handle
            for (int i = 0; i < 50 && Handle == 0 && !ct.IsCancellationRequested; i++) await Task.Delay(100, ct);
            await CommandAsync("client program " + Brand.Name);
            int udpPort = ((IPEndPoint)_udp!.Client.LocalEndPoint!).Port;
            var r = await CommandAsync($"client udpport {udpPort}");
            if (r.code != 0) Write(Lang.T($"SmartSDR: porta UDP {udpPort} non registrata (codice {r.code:X8})", $"SmartSDR: UDP port {udpPort} not registered (code {r.code:X8})", $"SmartSDR: UDP-Port {udpPort} nicht registriert (Code {r.code:X8})", $"SmartSDR : port UDP {udpPort} non enregistré (code {r.code:X8})"));
            foreach (var sub in new[] { "client all", "radio all", "slice all", "tx all", "cwx all", "pan all", "spot all", "daxiq all", "dax all" })
                await CommandAsync("sub " + sub);
            // legame alla postazione di SmartSDR o Maestro: CWX e DAX sono quelli di quella postazione
            for (int i = 0; i < 30 && _guis.IsEmpty && !ct.IsCancellationRequested; i++) await Task.Delay(100, ct);
            // la postazione con interfaccia: SmartSDR o Maestro, non i programmi CAT e DAX
            var guiList = _guis.Values.Where(g => g.id.Length > 0).ToList();
            foreach (var g in guiList) TraceLine($"postazione: {g.program} {g.station} {g.id}");
            bool Has(string prg, string w) => prg.Contains(w, StringComparison.OrdinalIgnoreCase);
            var order = guiList.Where(g => Has(g.program, "SmartSDR") && !Has(g.program, "CAT") && !Has(g.program, "DAX"))
                .Concat(guiList.Where(g => Has(g.program, "Maestro")))
                .Concat(guiList.Where(g => !Has(g.program, "CAT") && !Has(g.program, "DAX"))).ToList();
            var pick = order.Count > 0 ? order[0] : default;
            if (pick is { id.Length: > 0 } gui)
            {
                var b = await CommandAsync("client bind client_id=" + gui.id);
                if (b.code == 0) { _boundId = gui.id; Write(Lang.T($"SmartSDR: legato a {gui.program} {gui.station}", $"SmartSDR: bound to {gui.program} {gui.station}", $"SmartSDR: gebunden an {gui.program} {gui.station}", $"SmartSDR : associé à {gui.program} {gui.station}").Trim()); }
                else Write(Lang.T($"SmartSDR: legame a {gui.program} rifiutato (codice {b.code:X8} {b.body})", $"SmartSDR: bind to {gui.program} refused (code {b.code:X8} {b.body})", $"SmartSDR: Bindung an {gui.program} abgelehnt (Code {b.code:X8} {b.body})", $"SmartSDR : association à {gui.program} refusée (code {b.code:X8} {b.body})"));
            }
            else Write(Lang.T($"SmartSDR: nessuna postazione aperta (SmartSDR o Maestro): {Brand.Name} segue comunque le slice", $"SmartSDR: no station open (SmartSDR or Maestro): {Brand.Name} follows the slices anyway", $"SmartSDR: keine Station offen (SmartSDR oder Maestro): {Brand.Name} folgt den Slices trotzdem", $"SmartSDR : aucune station ouverte (SmartSDR ou Maestro) : {Brand.Name} suit quand même les slices"));
            await CommandAsync("slice list");
            for (int i = 0; i < 30 && PickSlice() < 0 && !ct.IsCancellationRequested; i++) await Task.Delay(100, ct);
            ChooseSlice();
            Ready = true;
            Status = Lang.T($"SmartSDR {Endpoint} · {(Device.Length > 0 ? Device : "FlexRadio")} pronta", $"SmartSDR {Endpoint} · {(Device.Length > 0 ? Device : "FlexRadio")} ready", $"SmartSDR {Endpoint} · {(Device.Length > 0 ? Device : "FlexRadio")} bereit", $"SmartSDR {Endpoint} · {(Device.Length > 0 ? Device : "FlexRadio")} prêt");
            Write(Lang.T($"SmartSDR pronto: {Device} {Version}", $"SmartSDR ready: {Device} {Version}", $"SmartSDR bereit: {Device} {Version}", $"SmartSDR prêt : {Device} {Version}").Trim());
            Changed();
            await StartAudioAsync();
            if (IqWanted > 0) await StartIqAsync(IqWanted);
            // nel primo minuto, ogni 10 s: quanti pacchetti sono arrivati sulla porta UDP
            for (int i = 0; i < 6 && !ct.IsCancellationRequested; i++)
            {
                await Task.Delay(10_000, ct);
                TraceLine($"UDP {UdpPort}: audio {Interlocked.Read(ref _audioPackets)}, IQ {Interlocked.Read(ref _iqPackets)}, altri {Interlocked.Read(ref _otherPackets)}");
            }
        }

        // ================================================================ righe ricevute

        /// <summary>Interpreta una riga della radio (pubblico per i test).</summary>
        public void OnLine(string line)
        {
            if (line.Length == 0) return;
            switch (line[0])
            {
                case 'V': Version = line[1..].Trim(); break;
                case 'H':
                    if (uint.TryParse(line[1..].Trim(), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint h)) Handle = h;
                    break;
                case 'R':
                    {
                        var p = line[1..].Split('|', 3);
                        if (p.Length >= 2 && int.TryParse(p[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int seq)
                            && _pending.TryRemove(seq, out var tcs))
                        {
                            int code = int.TryParse(p[1], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int c) ? c : -1;
                            TraceLine("<- " + line);
                            tcs.TrySetResult((code, p.Length > 2 ? p[2] : ""));
                        }
                        break;
                    }
                case 'S':
                    {
                        if (line.Contains("|slice ") || line.Contains("|stream ") || line.Contains("|display pan") || line.Contains("|client ") || line.Contains("|dax") || line.Contains("|interlock")) TraceLine("<- " + line);
                        int bar = line.IndexOf('|');
                        if (bar > 0) OnStatus(line[(bar + 1)..]);
                        break;
                    }
                case 'M':
                    {
                        int bar = line.IndexOf('|');
                        if (bar > 0) Write("SmartSDR: " + line[(bar + 1)..].Replace('\u007f', ' '));
                        break;
                    }
            }
        }

        /// <summary>Chiavi e valori di un testo «chiave=valore chiave=valore».</summary>
        public static Dictionary<string, string> KeyValues(string text)
        {
            var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var tok in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                int eq = tok.IndexOf('=');
                if (eq > 0) d[tok[..eq]] = tok[(eq + 1)..].Replace('\u007f', ' ');
            }
            return d;
        }

        private void OnStatus(string s)
        {
            // oggetto = le parole prima del primo «chiave=valore»
            var words = s.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            int k = 0;
            while (k < words.Length && !words[k].Contains('=')) k++;
            var obj = words.Take(k).ToArray();
            var kv = KeyValues(string.Join(' ', words.Skip(k)));
            if (obj.Length == 0) return;
            bool changed = false;
            switch (obj[0].ToLowerInvariant())
            {
                case "slice": if (obj.Length >= 2 && TryInt(obj[1], out int si)) changed = OnSlice(si, kv); break;
                case "interlock":
                    if (obj.Length == 1 && kv.TryGetValue("state", out var st))
                    {
                        bool tx = st is "TRANSMITTING" or "PTT_REQUESTED" or "UNKEY_REQUESTED";
                        if (tx != Trx) { Trx = tx; changed = true; }
                    }
                    break;
                case "transmit":
                    if (kv.TryGetValue("pitch", out var pi) && TryInt(pi, out int pitch) && pitch > 0) { CwPitchHz = pitch; changed = true; }
                    if (kv.TryGetValue("speed", out var sp) && TryInt(sp, out int ks)) CwKeyerSpeed = ks;
                    if (kv.TryGetValue("cwl_enabled", out var cwl)) _cwlEnabled = cwl == "1";
                    break;
                case "cwx": OnCwx(kv); break;
                case "radio":
                    if (kv.TryGetValue("model", out var model) && model.Length > 0) Device = model;
                    break;
                case "client":
                    if (obj.Length >= 2 && TryHex(obj[1], out uint ch))
                    {
                        if (obj.Length >= 3 && obj[2] == "disconnected") _guis.TryRemove(ch, out _);
                        else if (kv.TryGetValue("client_id", out var id) && id.Length > 0 && ch != Handle)
                            _guis[ch] = (id, kv.TryGetValue("program", out var prg) ? prg : "", kv.TryGetValue("station", out var sta) ? sta : "");
                    }
                    break;
                case "display":
                    if (obj.Length >= 3 && obj[1] == "pan" && kv.TryGetValue("center", out var c) && TryMhz(c, out long ce)) { _pans[obj[2]] = ce; changed = true; }
                    break;
                case "spot":
                    if (obj.Length >= 3 && obj[2] == "removed" && TryInt(obj[1], out int sx))
                        foreach (var e in _spots.Where(e => e.Value == sx).ToList()) _spots.TryRemove(e.Key, out _);
                    break;
            }
            if (changed) Changed();
        }

        private bool OnSlice(int index, Dictionary<string, string> kv)
        {
            var s = _slices.GetOrAdd(index, i => new Slice { Index = i });
            if (kv.TryGetValue("in_use", out var iu)) s.InUse = iu == "1";
            if (kv.TryGetValue("index_letter", out var l)) s.Letter = l;
            if (kv.TryGetValue("RF_frequency", out var f) && TryMhz(f, out long hz)) s.Hz = hz;
            if (kv.TryGetValue("mode", out var m)) s.Mode = m;
            if (kv.TryGetValue("filter_lo", out var lo) && TryInt(lo, out int flo)) s.FilterLo = flo;
            if (kv.TryGetValue("filter_hi", out var hi) && TryInt(hi, out int fhi)) s.FilterHi = fhi;
            if (kv.TryGetValue("tx", out var tx)) s.Tx = tx == "1";
            if (kv.TryGetValue("active", out var a)) s.Active = a == "1";
            if (kv.TryGetValue("client_handle", out var o) && TryHex(o, out uint own)) s.Owner = own;
            if (kv.TryGetValue("xit_on", out var xo)) s.XitOn = xo == "1";
            if (kv.TryGetValue("xit_freq", out var xf) && TryInt(xf, out int xhz)) s.XitHz = xhz;
            if (kv.TryGetValue("dax", out var dx) && TryInt(dx, out int dax)) s.Dax = dax;
            if (kv.TryGetValue("pan", out var pan)) s.Pan = pan;
            // la slice seguita è stata chiusa, o con la scelta automatica la trasmissione è passata a un'altra slice
            if (Ready && (S == null || (_sliceChoice == 0 && kv.ContainsKey("tx") && PickSlice() != SliceIndex))) ChooseSlice();
            return true;
        }

        /// <summary>La slice da seguire: quella scelta (A…H) o, in automatico, la slice TX della postazione legata.</summary>
        private int PickSlice()
        {
            var all = _slices.Values.Where(s => s.InUse).ToList();
            if (all.Count == 0) return -1;
            uint gui = _guis.FirstOrDefault(g => g.Value.id == _boundId).Key;
            var mine = gui != 0 && all.Any(s => s.Owner == gui) ? all.Where(s => s.Owner == gui).ToList() : all;
            if (_sliceChoice > 0)
            {
                string letter = ((char)('A' + _sliceChoice - 1)).ToString();
                var byLetter = mine.FirstOrDefault(s => s.Letter == letter) ?? all.FirstOrDefault(s => s.Letter == letter);
                if (byLetter != null) return byLetter.Index;
                var byIndex = all.FirstOrDefault(s => s.Index == _sliceChoice - 1);
                return byIndex?.Index ?? -1;
            }
            return (mine.FirstOrDefault(s => s.Tx) ?? mine.FirstOrDefault(s => s.Active) ?? mine.OrderBy(s => s.Index).First()).Index;
        }

        private void ChooseSlice()
        {
            int pick = PickSlice();
            if (pick == SliceIndex) return;
            SliceIndex = pick;
            if (S is { } s) Write(Lang.T($"SmartSDR: seguo la slice {(s.Letter.Length > 0 ? s.Letter : s.Index.ToString(CultureInfo.InvariantCulture))} ({s.Hz / 1e6:0.000000} MHz {s.Mode})", $"SmartSDR: following slice {(s.Letter.Length > 0 ? s.Letter : s.Index.ToString(CultureInfo.InvariantCulture))} ({s.Hz / 1e6:0.000000} MHz {s.Mode})", $"SmartSDR: folge Slice {(s.Letter.Length > 0 ? s.Letter : s.Index.ToString(CultureInfo.InvariantCulture))} ({s.Hz / 1e6:0.000000} MHz {s.Mode})", $"SmartSDR : suit la slice {(s.Letter.Length > 0 ? s.Letter : s.Index.ToString(CultureInfo.InvariantCulture))} ({s.Hz / 1e6:0.000000} MHz {s.Mode})"));
            if (Ready) _ = Task.Run(async () => { await StartAudioAsync(); if (IqWanted > 0) await StartIqAsync(IqWanted); });
            Changed();
        }

        // ================================================================ comandi

        /// <summary>Manda un comando e aspetta la risposta (codice 0 = riuscito; -1 = nessuna risposta).</summary>
        public async Task<(int code, string body)> CommandAsync(string command, int timeoutMs = 3000)
        {
            var st = _stream;
            if (st == null) return (-1, "");
            int seq = Interlocked.Increment(ref _seq);
            TraceLine($"-> C{seq}|{command}");
            var tcs = new TaskCompletionSource<(int, string)>(TaskCreationOptions.RunContinuationsAsynchronously);
            _pending[seq] = tcs;
            await _sendLock.WaitAsync();
            try
            {
                byte[] b = Encoding.Latin1.GetBytes($"C{seq}|{command}\n");
                await st.WriteAsync(b, _cts.Token);
            }
            catch { _pending.TryRemove(seq, out _); return (-1, ""); }
            finally { _sendLock.Release(); }
            var done = await Task.WhenAny(tcs.Task, Task.Delay(timeoutMs));
            if (done != tcs.Task) { _pending.TryRemove(seq, out _); return (-1, ""); }
            return await tcs.Task;
        }

        private async Task<bool> Ok(string command) => (await CommandAsync(command)).code == 0;

        private string? SliceArg => S is { } s ? s.Index.ToString(CultureInfo.InvariantCulture) : null;

        public Task<bool> SetFreqAAsync(long hz)
        {
            if (S is not { } s || hz <= 0) return Task.FromResult(false);
            s.Hz = hz;
            return Ok($"slice tune {SliceArg} {Mhz(hz)}");
        }

        /// <summary>
        /// Frequenza di trasmissione in split: su un Flex è l'XIT della stessa slice (VFO B = VFO A + XIT),
        /// così la trasmissione segue la slice senza aprirne un'altra. Limite ±99 999 Hz.
        /// </summary>
        public Task<bool> SetFreqBAsync(long hz)
        {
            if (S is not { } s || s.Hz <= 0) return Task.FromResult(false);
            long off = hz - s.Hz;
            if (Math.Abs(off) > 99_999) { Write(Lang.T("SmartSDR: split oltre ±99,999 kHz non possibile con l'XIT", "SmartSDR: split beyond ±99.999 kHz not possible with XIT", "SmartSDR: Split über ±99,999 kHz mit XIT nicht möglich", "SmartSDR : split au-delà de ±99,999 kHz impossible avec XIT")); return Task.FromResult(false); }
            s.XitHz = (int)off;
            return Ok($"slice set {SliceArg} xit_freq={s.XitHz.ToString(CultureInfo.InvariantCulture)}");
        }

        public Task<bool> SetSplitAsync(bool on)
        {
            if (S is not { } s) return Task.FromResult(false);
            s.XitOn = on;
            return Ok($"slice set {SliceArg} xit_on={(on ? 1 : 0)}");
        }

        public async Task<bool> SetXitAsync(bool on, int hz)
        {
            if (S is not { } s) return false;
            s.XitHz = Math.Clamp(hz, -99_999, 99_999); s.XitOn = on;
            return await Ok($"slice set {SliceArg} xit_freq={s.XitHz.ToString(CultureInfo.InvariantCulture)} xit_on={(on ? 1 : 0)}");
        }

        public Task<bool> SetModulationAsync(string mode)
        {
            if (S == null || string.IsNullOrWhiteSpace(mode)) return Task.FromResult(false);
            string m = mode.Trim().ToUpperInvariant() switch { "CWU" or "CWL" or "CWR" => "CW", "DIGU" or "DIGL" => mode.Trim().ToUpperInvariant(), var x => x };
            return Ok($"slice set {SliceArg} mode={m}");
        }

        public Task<bool> SetTrxAsync(bool tx) => Ok($"xmit {(tx ? 1 : 0)}");

        /// <summary>Velocità del CWX (5…100 WPM).</summary>
        public Task<bool> SetCwMacrosSpeedAsync(int wpm)
        {
            wpm = Math.Clamp(wpm, 5, 100);
            CwMacrosSpeed = wpm;
            return Ok($"cwx wpm {wpm.ToString(CultureInfo.InvariantCulture)}");
        }

        private bool _delayNoted;
        /// <summary>
        /// Il ritardo PTT → CW di un Flex è il «TX delay» delle impostazioni di SmartSDR (vale per tutta la radio e per
        /// l'amplificatore): il programma non lo cambia, lo ricorda soltanto.
        /// </summary>
        public Task<bool> SetCwMacrosDelayAsync(int ms)
        {
            CwMacrosDelay = Math.Clamp(ms, 0, 1000);
            if (!_delayNoted) { _delayNoted = true; Write(Lang.T("SmartSDR: il ritardo PTT → CW si regola in SmartSDR (Settings › Radio Setup › TX › TX Delay)", "SmartSDR: the PTT → CW delay is set in SmartSDR (Settings › Radio Setup › TX › TX Delay)", "SmartSDR: die Verzögerung PTT → CW wird in SmartSDR eingestellt (Settings › Radio Setup › TX › TX Delay)", "SmartSDR : le délai PTT → CW se règle dans SmartSDR (Settings › Radio Setup › TX › TX Delay)")); }
            return Task.FromResult(true);
        }

        // ---------------------------------------------------------------- CWX

        private readonly object _cwxLock = new();
        private readonly SortedDictionary<int, char> _cwxChars = new();
        private int _cwxSent = -1, _cwxEnd = -1, _cwxBlock;

        private void ResetCwx() { lock (_cwxLock) { _cwxChars.Clear(); _cwxEnd = -1; _cwxSent = -1; } }

        /// <summary>
        /// Testo per «cwx send»: maiuscolo, una riga; gli spazi diventano DEL (0x7F) e le virgolette RS (0x1E) come fa
        /// FlexLib. Delle abbreviazioni unite del TCI il CWX ha AR («+») e BT («=»); le altre («|SK|», «|KN|») partono come lettere.
        /// </summary>
        public static string CwxText(string text)
        {
            string t = (text ?? "").ToUpperInvariant().Replace('\r', ' ').Replace('\n', ' ').Replace('\t', ' ');
            t = t.Replace("|AR|", "+").Replace("|BT|", "=").Replace("|", "");
            return t;
        }

        public async Task<bool> SendCwAsync(string text)
        {
            string t = CwxText(text);
            if (t.Trim().Length == 0) return false;
            int block = Interlocked.Increment(ref _cwxBlock);
            string wire = t.Replace(' ', '\u007f').Replace('"', '\u001e');
            var r = await CommandAsync($"cwx send \"{wire}\" {block.ToString(CultureInfo.InvariantCulture)}");
            if (r.code != 0) { Write(Lang.T($"SmartSDR: CWX rifiutato (codice {r.code:X8})", $"SmartSDR: CWX refused (code {r.code:X8})", $"SmartSDR: CWX abgelehnt (Code {r.code:X8})", $"SmartSDR : CWX refusé (code {r.code:X8})")); return false; }
            // risposta: «indice del primo carattere,blocco»
            var p = r.body.Split(',');
            if (p.Length >= 1 && TryInt(p[0], out int first) && first >= 0)
                lock (_cwxLock)
                {
                    for (int i = 0; i < t.Length; i++) _cwxChars[first + i] = t[i];
                    _cwxEnd = Math.Max(_cwxEnd, first + t.Length - 1);
                }
            // lo stato «cwx sent=» può arrivare prima della risposta: si recupera qui
            FlushSent();
            return true;
        }

        private void OnCwx(Dictionary<string, string> kv)
        {
            if (kv.TryGetValue("wpm", out var w) && TryInt(w, out int wpm) && wpm > 0) CwMacrosSpeed = wpm;
            if (!kv.TryGetValue("sent", out var sv) || !TryInt(sv, out int sent)) return;
            lock (_cwxLock) _cwxSent = Math.Max(_cwxSent, sent);
            FlushSent();
        }

        /// <summary>Eco dei caratteri già trasmessi (fino a «sent») e fine coda quando è partito l'ultimo.</summary>
        private void FlushSent()
        {
            var echo = new StringBuilder();
            bool empty = false;
            lock (_cwxLock)
            {
                int sent = _cwxSent;
                foreach (var key in _cwxChars.Keys.Where(x => x <= sent).ToList())
                {
                    echo.Append(_cwxChars[key]);
                    _cwxChars.Remove(key);
                }
                if (_cwxEnd >= 0 && sent >= _cwxEnd) { _cwxEnd = -1; empty = true; }
            }
            foreach (char c in echo.ToString())
            {
                string ch = c switch { '+' => "AR", '=' => "BT", _ => c.ToString() };
                try { CwMonitor?.Invoke(ch); } catch { }
            }
            if (empty) { try { CwQueueEmpty?.Invoke(); } catch { } }
        }

        public Task<bool> StopCwAsync() { ResetCwx(); return Ok("cwx clear"); }

        // ---------------------------------------------------------------- spot

        private readonly ConcurrentDictionary<string, int> _spots = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>Spot sul panorama di SmartSDR (spot add), per 10 minuti.</summary>
        public async Task<bool> SpotAsync(string call, long hz, uint argb = 0xFF22A447, string text = "")
        {
            string c = (call ?? "").Trim().ToUpperInvariant().Replace(' ', '\u007f');
            if (c.Length == 0 || hz <= 0) return false;
            if (_spots.ContainsKey(call!.Trim())) await SpotDeleteAsync(call);
            string cmd = $"spot add callsign={c} rx_freq={Mhz(hz)} tx_freq={Mhz(hz)} source={Brand.Name} trigger_action=tune lifetime_seconds=600 color=#{argb:X8}";
            if (!string.IsNullOrWhiteSpace(text)) cmd += " comment=" + text.Trim().Replace(' ', '\u007f');
            var r = await CommandAsync(cmd);
            if (r.code == 0 && TryInt(r.body.Trim(), out int idx)) _spots[call.Trim()] = idx;
            return r.code == 0;
        }

        public Task<bool> SpotDeleteAsync(string call)
        {
            if (!_spots.TryRemove((call ?? "").Trim(), out int idx)) return Task.FromResult(false);
            return Ok($"spot remove {idx.ToString(CultureInfo.InvariantCulture)}");
        }

        // ---------------------------------------------------------------- audio DAX e IQ

        private uint _daxStream, _iqStream;
        private int _daxStreamChannel;
        private float[] _mono = Array.Empty<float>(), _iqBuf = Array.Empty<float>();
        /// <summary>Frequenza di campionamento chiesta per l'IQ dello skimmer (0 = spento).</summary>
        public int IqWanted { get; set; }

        /// <summary>Audio della slice: canale DAX della slice (o quello delle impostazioni) e flusso dax_rx.</summary>
        private async Task StartAudioAsync()
        {
            if (S is not { } s) return;
            int ch = s.Dax > 0 ? s.Dax : _daxChannel;
            if (s.Dax != ch && await Ok($"slice set {SliceArg} dax={ch.ToString(CultureInfo.InvariantCulture)}")) s.Dax = ch;
            if (_daxStream != 0 && _daxStreamChannel == ch) return;
            if (_daxStream != 0) await Ok($"stream remove 0x{_daxStream:X8}");
            var r = await CommandAsync($"stream create type=dax_rx dax_channel={ch.ToString(CultureInfo.InvariantCulture)}");
            if (r.code == 0 && TryHex(r.body.Trim(), out uint id))
            {
                _daxStream = id; _daxStreamChannel = ch;
                Write(Lang.T($"SmartSDR: audio DAX {ch} della slice {SliceLetter} avviato (flusso 0x{id:X8})", $"SmartSDR: DAX {ch} audio of slice {SliceLetter} started (stream 0x{id:X8})", $"SmartSDR: DAX-{ch}-Audio der Slice {SliceLetter} gestartet (Stream 0x{id:X8})", $"SmartSDR : audio DAX {ch} de la slice {SliceLetter} démarré (flux 0x{id:X8})"));
            }
            else Write(Lang.T($"SmartSDR: flusso audio DAX {ch} non creato (codice {r.code:X8} {r.body})", $"SmartSDR: DAX {ch} audio stream not created (code {r.code:X8} {r.body})", $"SmartSDR: DAX-{ch}-Audiostream nicht angelegt (Code {r.code:X8} {r.body})", $"SmartSDR : flux audio DAX {ch} non créé (code {r.code:X8} {r.body})"));
        }

        /// <summary>Flusso DAX IQ del panorama della slice, per lo skimmer: 48, 96 o 192 kHz.</summary>
        public async Task StartIqAsync(int rate)
        {
            IqWanted = rate;
            if (S is not { } s) { Write(Lang.T("SmartSDR: skimmer in attesa, nessuna slice", "SmartSDR: skimmer waiting, no slice", "SmartSDR: Skimmer wartet, keine Slice", "SmartSDR : skimmer en attente, pas de slice")); return; }
            if (s.Pan.Length == 0) { Write(Lang.T($"SmartSDR: la slice {SliceLetter} non dice su quale panorama sta: niente DAX IQ", $"SmartSDR: slice {SliceLetter} does not report its panadapter: no DAX IQ", $"SmartSDR: Slice {SliceLetter} meldet ihr Panorama nicht: kein DAX IQ", $"SmartSDR : la slice {SliceLetter} n’indique pas son panadapter : pas de DAX IQ")); return; }
            int ch = Math.Clamp(_daxChannel, 1, 4);
            var pr = await CommandAsync($"display pan set {s.Pan} daxiq_channel={ch.ToString(CultureInfo.InvariantCulture)}");
            if (pr.code != 0) Write(Lang.T($"SmartSDR: panorama {s.Pan} su DAX IQ {ch} rifiutato (codice {pr.code:X8} {pr.body})", $"SmartSDR: panadapter {s.Pan} on DAX IQ {ch} refused (code {pr.code:X8} {pr.body})", $"SmartSDR: Panorama {s.Pan} auf DAX IQ {ch} abgelehnt (Code {pr.code:X8} {pr.body})", $"SmartSDR : panadapter {s.Pan} sur DAX IQ {ch} refusé (code {pr.code:X8} {pr.body})"));
            if (_iqStream == 0)
            {
                var r = await CommandAsync($"stream create type=dax_iq daxiq_channel={ch.ToString(CultureInfo.InvariantCulture)}");
                if (r.code != 0 || !TryHex(r.body.Trim(), out uint id))
                {
                    Write(Lang.T($"SmartSDR: flusso DAX IQ {ch} non creato (codice {r.code:X8} {r.body})", $"SmartSDR: DAX IQ {ch} stream not created (code {r.code:X8} {r.body})", $"SmartSDR: DAX-IQ-{ch}-Stream nicht angelegt (Code {r.code:X8} {r.body})", $"SmartSDR : flux DAX IQ {ch} non créé (code {r.code:X8} {r.body})"));
                    return;
                }
                _iqStream = id;
            }
            var rr = await CommandAsync($"stream set 0x{_iqStream:X8} daxiq_rate={rate.ToString(CultureInfo.InvariantCulture)}");
            if (rr.code != 0) Write(Lang.T($"SmartSDR: velocità DAX IQ {rate} rifiutata (codice {rr.code:X8} {rr.body})", $"SmartSDR: DAX IQ rate {rate} refused (code {rr.code:X8} {rr.body})", $"SmartSDR: DAX-IQ-Rate {rate} abgelehnt (Code {rr.code:X8} {rr.body})", $"SmartSDR : débit DAX IQ {rate} refusé (code {rr.code:X8} {rr.body})"));
            Write(Lang.T($"SmartSDR: DAX IQ {ch} avviato (flusso 0x{_iqStream:X8}, panorama {s.Pan}, {rate / 1000} kHz)", $"SmartSDR: DAX IQ {ch} started (stream 0x{_iqStream:X8}, panadapter {s.Pan}, {rate / 1000} kHz)", $"SmartSDR: DAX IQ {ch} gestartet (Stream 0x{_iqStream:X8}, Panorama {s.Pan}, {rate / 1000} kHz)", $"SmartSDR : DAX IQ {ch} démarré (flux 0x{_iqStream:X8}, panadapter {s.Pan}, {rate / 1000} kHz)"));
            // controllo: dopo 4 s deve essere arrivato qualcosa sulla porta UDP
            long iqBefore = Interlocked.Read(ref _iqPackets);
            _ = Task.Run(async () =>
            {
                await Task.Delay(4000);
                if (IqWanted == 0 || Interlocked.Read(ref _iqPackets) > iqBefore) return;
                Write(Lang.T($"SmartSDR: nessun pacchetto IQ in 4 s (UDP {UdpPort}: audio {Interlocked.Read(ref _audioPackets)}, altri {Interlocked.Read(ref _otherPackets)}). Se anche l'audio è 0: firewall di Windows o antivirus su CWKey (rete privata e pubblica)",
                             $"SmartSDR: no IQ packet in 4 s (UDP {UdpPort}: audio {Interlocked.Read(ref _audioPackets)}, other {Interlocked.Read(ref _otherPackets)}). If audio is 0 too: Windows firewall for CWKey (private and public networks)", $"SmartSDR: kein IQ-Paket in 4 s (UDP {UdpPort}: Audio {Interlocked.Read(ref _audioPackets)}, andere {Interlocked.Read(ref _otherPackets)}). Wenn auch Audio 0 ist: Windows-Firewall für CWKey (private und öffentliche Netzwerke)", $"SmartSDR : pas de paquet IQ en 4 s (UDP {UdpPort} : audio {Interlocked.Read(ref _audioPackets)}, autres {Interlocked.Read(ref _otherPackets)}). Si l’audio est aussi à 0 : pare-feu Windows pour CWKey (réseaux privés et publics)"));
            });
        }

        private long _iqPackets, _audioPackets, _otherPackets;
        private readonly HashSet<ulong> _seenClasses = new();
        private bool _centerNoted;
        /// <summary>Porta UDP locale su cui arrivano i flussi DAX.</summary>
        public int UdpPort => _udp?.Client.LocalEndPoint is IPEndPoint ep ? ep.Port : 0;

        public async Task<bool> StopIqAsync()
        {
            IqWanted = 0;
            if (_iqStream == 0) return true;
            uint id = _iqStream; _iqStream = 0;
            return await Ok($"stream remove 0x{id:X8}");
        }

        /// <summary>
        /// La radio manda i flussi VITA-49 dalla sua porta UDP 4993. Un byte mandato ogni 5 s dalla nostra porta a
        /// radio:4993 tiene aperto il ritorno nei firewall «con stato» (Windows Defender, ufw): senza, l'audio e l'IQ
        /// arrivano come traffico non richiesto e vengono scartati, mentre il TCP dei comandi funziona.
        /// </summary>
        private static async Task KeepaliveAsync(UdpClient udp, string radioIp, CancellationToken ct)
        {
            if (!IPAddress.TryParse(radioIp, out var addr))
            {
                try { addr = (await Dns.GetHostAddressesAsync(radioIp, ct)).FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork); }
                catch { return; }
                if (addr == null) return;
            }
            var ep = new IPEndPoint(addr, 4993);
            var ping = new byte[1];
            while (!ct.IsCancellationRequested)
            {
                try { await udp.SendAsync(ping, ep, ct); } catch (ObjectDisposedException) { break; } catch { }
                try { await Task.Delay(5000, ct); } catch { break; }
            }
        }

        private async Task UdpLoopAsync(UdpClient udp, CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                UdpReceiveResult r;
                try { r = await udp.ReceiveAsync(ct); }
                catch { break; }
                try { OnPacket(r.Buffer); } catch { }
            }
        }

        /// <summary>Un pacchetto VITA-49 arrivato sulla porta UDP (pubblico per i test).</summary>
        public void OnPacket(byte[] d)
        {
            if (!Vita49.TryParse(d, out var p)) { TraceLine($"UDP: pacchetto non VITA-49 di {d.Length} byte"); return; }
            if (_seenClasses.Add(((ulong)p.ClassCode << 32) | p.StreamId))
                TraceLine($"UDP: primo pacchetto classe 0x{p.ClassCode:X4} flusso 0x{p.StreamId:X8} ({d.Length} byte)");
            var payload = d.AsSpan(p.PayloadOffset, p.PayloadLength);
            if (p.ClassCode is Vita49.DaxAudio or Vita49.DaxAudioReduced)
            {
                // sulla nostra porta UDP arrivano solo i flussi creati da noi: non si scarta per identificativo
                Interlocked.Increment(ref _audioPackets);
                int n = Vita49.DaxToMono(payload, p.ClassCode, ref _mono);
                if (n > 0) { try { RxAudio?.Invoke(_mono, n, 24000); } catch { } }
                return;
            }
            int rate = Vita49.IqRate(p.ClassCode);
            if (rate == 0) { Interlocked.Increment(ref _otherPackets); return; }
            if (rate > 0)
            {
                Interlocked.Increment(ref _iqPackets);
                if (IqWanted == 0 || IqData == null) return;
                int pairs = Vita49.IqToFloats(payload, ref _iqBuf);
                IqRate = rate;
                long center = PanCenterHz;
                if (center <= 0)
                {
                    // centro del panorama non ancora noto: si usa la frequenza della slice
                    center = FreqA;
                    if (!_centerNoted) { _centerNoted = true; Write(Lang.T("SmartSDR: centro del panorama non noto, uso la frequenza della slice", "SmartSDR: panadapter centre unknown, using the slice frequency", "SmartSDR: Panorama-Mitte unbekannt, nehme die Frequenz der Slice", "SmartSDR : centre du panadapter inconnu, fréquence de la slice utilisée")); }
                }
                if (pairs > 0 && center > 0) { try { IqData?.Invoke(_iqBuf, pairs, rate, center); } catch { } }
            }
        }

        // ================================================================ discovery

        /// <summary>Ascolta i pacchetti di discovery dei FlexRadio sulla porta UDP 4992.</summary>
        public static async Task<List<FlexRadioInfo>> DiscoverAsync(TimeSpan wait, CancellationToken ct = default)
        {
            var list = new List<FlexRadioInfo>();
            using var udp = new UdpClient();
            udp.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
            udp.Client.Bind(new IPEndPoint(IPAddress.Any, 4992));
            using var t = CancellationTokenSource.CreateLinkedTokenSource(ct);
            t.CancelAfter(wait);
            try
            {
                while (!t.IsCancellationRequested)
                {
                    var r = await udp.ReceiveAsync(t.Token);
                    var info = FlexRadioInfo.Parse(Vita49.DiscoveryText(r.Buffer));
                    if (info != null && !list.Exists(x => x.Ip == info.Ip)) { list.Add(info); break; }
                }
            }
            catch (OperationCanceledException) { }
            return list;
        }

        // ================================================================ utilità

        private static string Mhz(long hz) => (hz / 1e6).ToString("0.000000", CultureInfo.InvariantCulture);
        private static bool TryMhz(string s, out long hz)
        {
            hz = 0;
            if (!double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out double mhz)) return false;
            hz = (long)Math.Round(mhz * 1e6);
            return true;
        }
        private static bool TryInt(string s, out int v)
        {
            if (int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v)) return true;
            if (double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out double d)) { v = (int)Math.Round(d); return true; }
            return false;
        }
        private static bool TryHex(string s, out uint v)
        {
            s = s.Trim();
            if (s.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) s = s[2..];
            return uint.TryParse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out v);
        }

        private void Write(string s) { try { Log?.Invoke(s); } catch { } }
        private void Changed() { try { StateChanged?.Invoke(); } catch { } }

        public void Dispose()
        {
            _cts.Cancel();
            try { _tcp?.Dispose(); } catch { }
            try { _udp?.Dispose(); } catch { }
        }
    }
}
