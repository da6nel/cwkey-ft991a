// HF-Sun-SDR — decodificatore e keyer CW per SunSDR2 DX via TCI
// Copyright (C) 2026 IZ0JNY
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using HfSunSdr.Dsp;
using HfSunSdr.Settings;
using HfSunSdr.Rig;
using HfSunSdr.Tci;

namespace HfSunSdr.App
{
    /// <summary>
    /// Collega il TCI alla catena di ricezione (decodificatore sul pitch e skimmer sul flusso IQ).
    /// L'audio arriva sul thread del WebSocket; l'interfaccia legge le code a ogni passo del suo timer.
    /// </summary>
    public sealed class Engine : IDisposable
    {
        public AppSettings Settings { get; }
        /// <summary>La radio: TCI (SunKey, SunKeyMB1) o API SmartSDR (SunKey_Flex).</summary>
        public IRadio? Tci { get; private set; }
        public CwReceiver Receiver { get; }
        public Skimmer? Skimmer { get; private set; }

        public readonly ConcurrentQueue<string> RxText = new();
        public readonly ConcurrentQueue<string> TxEcho = new();
        public readonly ConcurrentQueue<string> LogLines = new();
        public readonly ConcurrentQueue<(float[] row, double t)> Rows = new();
        /// <summary>Lettere di DeepCW con il loro istante, per la cascata.</summary>
        public readonly ConcurrentQueue<IReadOnlyList<DeepCwChar>> DeepChars = new();
        public DeepCwModel? Model { get; }
        /// <summary>Testo provvisorio di DeepCW (ultimi 2 s), sostituito a ogni passo.</summary>
        public volatile object? PendingBox;
        public (string text, IReadOnlyList<DeepCwChar> chars)? Pending
        {
            get => PendingBox as (string, IReadOnlyList<DeepCwChar>)?;
            set => PendingBox = value;
        }
        /// <summary>Database dei nominativi (SCP), se trovato.</summary>
        public volatile Morse.CallDatabase? Calls;

        /// <summary>Prefissi DXCC (cty.dat) per controllare i nominativi presi dal testo.</summary>
        public volatile Morse.CtyDat? Cty;

        public void LoadCty() => System.Threading.Tasks.Task.Run(() =>
        {
            try
            {
                var c = Morse.CtyDat.Load();
                Cty = c;
                LogLines.Enqueue(Lang.T($"{DateTime.Now:HH:mm:ss} cty.dat: {c.EntityCount} paesi, {c.Version} ({c.Source})", $"{DateTime.Now:HH:mm:ss} cty.dat: {c.EntityCount} entities, {c.Version} ({c.Source})", $"{DateTime.Now:HH:mm:ss} cty.dat: {c.EntityCount} Gebiete, {c.Version} ({c.Source})", $"{DateTime.Now:HH:mm:ss} cty.dat : {c.EntityCount} entités, {c.Version} ({c.Source})"));
            }
            catch (Exception ex) { LogLines.Enqueue(Lang.T($"{DateTime.Now:HH:mm:ss} cty.dat non letto: {ex.Message}", $"{DateTime.Now:HH:mm:ss} cty.dat not read: {ex.Message}", $"{DateTime.Now:HH:mm:ss} cty.dat nicht gelesen: {ex.Message}", $"{DateTime.Now:HH:mm:ss} cty.dat non lu : {ex.Message}")); }
        });

        public void LoadCalls()
        {
            string path = Settings.ScpPath;
            System.Threading.Tasks.Task.Run(() =>
            {
                try
                {
                    var db = Morse.CallDatabase.Find(path);
                    if (db == null && string.IsNullOrWhiteSpace(path)) db = DownloadScp();
                    Calls = db;
                    LogLines.Enqueue(db != null
                        ? Lang.T($"{DateTime.Now:HH:mm:ss} Database nominativi: {db.Count} da {System.IO.Path.GetFileName(db.Path)}", $"{DateTime.Now:HH:mm:ss} Callsign database: {db.Count} from {System.IO.Path.GetFileName(db.Path)}", $"{DateTime.Now:HH:mm:ss} Rufzeichen-Datenbank: {db.Count} aus {System.IO.Path.GetFileName(db.Path)}", $"{DateTime.Now:HH:mm:ss} Base d’indicatifs : {db.Count} depuis {System.IO.Path.GetFileName(db.Path)}")
                        : Lang.T($"{DateTime.Now:HH:mm:ss} Nessun database nominativi (SCP.DB o MASTER.SCP)", $"{DateTime.Now:HH:mm:ss} No callsign database (SCP.DB or MASTER.SCP)", $"{DateTime.Now:HH:mm:ss} Keine Rufzeichen-Datenbank (SCP.DB oder MASTER.SCP)", $"{DateTime.Now:HH:mm:ss} Pas de base d’indicatifs (SCP.DB ou MASTER.SCP)"));
                }
                catch (Exception ex) { LogLines.Enqueue(Lang.T($"{DateTime.Now:HH:mm:ss} Database nominativi non letto: {ex.Message}", $"{DateTime.Now:HH:mm:ss} Callsign database not read: {ex.Message}", $"{DateTime.Now:HH:mm:ss} Rufzeichen-Datenbank nicht gelesen: {ex.Message}", $"{DateTime.Now:HH:mm:ss} Base d’indicatifs non lue : {ex.Message}")); }
            });
        }
        /// <summary>
        /// Nessun database nominativi: si scarica MASTER.SCP da supercheckpartial.com (gratuito, aggiornato ogni
        /// settimana) in Documenti/SunKey, dove SunKey lo trova anche le volte successive.
        /// </summary>
        private Morse.CallDatabase? DownloadScp()
        {
            try
            {
                string dir = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), HfSunSdr.Brand.DocsFolder);
                System.IO.Directory.CreateDirectory(dir);
                string file = System.IO.Path.Combine(dir, "MASTER.SCP");
                using var http = new System.Net.Http.HttpClient { Timeout = TimeSpan.FromSeconds(30) };
                http.DefaultRequestHeaders.UserAgent.ParseAdd(HfSunSdr.Brand.Name + "/" + (typeof(Engine).Assembly.GetName().Version?.ToString(3) ?? "0"));
                byte[] data = http.GetByteArrayAsync("https://www.supercheckpartial.com/MASTER.SCP").GetAwaiter().GetResult();
                if (data.Length < 10000) return null;
                System.IO.File.WriteAllBytes(file + ".tmp", data);
                System.IO.File.Move(file + ".tmp", file, true);
                LogLines.Enqueue(Lang.T($"{DateTime.Now:HH:mm:ss} Scaricato MASTER.SCP in {dir}", $"{DateTime.Now:HH:mm:ss} Downloaded MASTER.SCP to {dir}", $"{DateTime.Now:HH:mm:ss} MASTER.SCP heruntergeladen nach {dir}", $"{DateTime.Now:HH:mm:ss} MASTER.SCP téléchargé dans {dir}"));
                return Morse.CallDatabase.Load(file);
            }
            catch (Exception ex)
            {
                LogLines.Enqueue(Lang.T($"{DateTime.Now:HH:mm:ss} MASTER.SCP non scaricato: {ex.Message}", $"{DateTime.Now:HH:mm:ss} MASTER.SCP not downloaded: {ex.Message}", $"{DateTime.Now:HH:mm:ss} MASTER.SCP nicht heruntergeladen: {ex.Message}", $"{DateTime.Now:HH:mm:ss} MASTER.SCP non téléchargé : {ex.Message}"));
                return null;
            }
        }

        private static void SetBrand(AppSettings s)
        {
            HfSunSdr.Brand.Flex = s.IsFlex;
            HfSunSdr.Brand.Yaesu = s.IsYaesu;
            HfSunSdr.Brand.Rigctld = s.IsYaesu && s.YaesuLink == 1;
            HfSunSdr.Brand.AudioOnly = s.AudioOnly;
        }

        public string? ModelError { get; }
        /// <summary>Il testo viene da DeepCW (modello caricato e acceso).</summary>
        public bool DeepActive => Receiver.Deep != null && Receiver.UseDeep;

        /// <summary>
        /// Rufzeichen eines Skimmer-Signals: mit dem neuen Motor aus den DeepCW-Wahrscheinlichkeiten nachgelesen
        /// (CWK 1.4, CallReader), sonst wie bisher aus dem Text.
        /// </summary>
        public string? CallOf(SkimmerChannel c, string text)
        {
            if (HfSunSdr.Brand.NewEngine && c.DeepStream is { } d) return Morse.CallReader.Read(d, Calls)?.Call;
            return Morse.Callsign.Find(text, Calls);
        }

        /// <summary>DeepCW-Spalte, ab der das Rufzeichen im Dekodierfenster gelesen wird (rückt beim Leeren vor).</summary>
        public int MainFromFrame;

        /// <summary>Rufzeichen im Dekodierfenster: mit dem neuen Motor nachgelesen, sonst aus dem letzten Text.</summary>
        public string? MainCall(string recentText)
        {
            if (HfSunSdr.Brand.NewEngine && DeepActive) return Morse.CallReader.Read(Receiver.Deep!, Calls, MainFromFrame)?.Call;
            return Morse.Callsign.Find(recentText, Calls);
        }
        public bool SkimmerOn { get; private set; }
        /// <summary>Rapporti 599 decodificati dallo skimmer: frequenza e nominativo del canale.</summary>
        public readonly ConcurrentQueue<(long hz, string call)> Reports = new();
        /// <summary>Ultima riga dello spettro dello skimmer (dB, da -Fs/2 a +Fs/2).</summary>
        public volatile float[]? LastSkimmerRow;
        public Spots.SpotServer? SpotServer { get; private set; }
        public Spots.ClusterClient? Cluster { get; private set; }

        /// <summary>Collegamento al DX cluster (server cluster di Log4OM o un altro), se acceso.</summary>
        public void StartCluster()
        {
            Cluster?.Dispose();
            Cluster = null;
            if (!Settings.ClusterOn || string.IsNullOrWhiteSpace(Settings.ClusterHost)) return;
            var c = new Spots.ClusterClient(Settings.ClusterHost.Trim(), Settings.ClusterPort, Settings.MyCall);
            c.Start();
            Cluster = c;
        }

        /// <summary>Reverse Beacon Network für Aktionen (CW-Skimmer weltweit, Login mit eigenem Rufzeichen).</summary>
        public Spots.ClusterClient? Rbn { get; private set; }

        public void StartRbn(bool on)
        {
            if (on && Rbn != null) return;
            Rbn?.Dispose();
            Rbn = null;
            if (!on || string.IsNullOrWhiteSpace(Settings.MyCall)) return;
            var c = new Spots.ClusterClient("telnet.reversebeacon.net", 7000, Settings.MyCall) { MaxAge = TimeSpan.FromMinutes(15) };
            c.Start();
            Rbn = c;
        }

        public void StartSpotServer()
        {
            SpotServer?.Dispose();
            SpotServer = null;
            if (!Settings.SpotServerOn) return;
            try
            {
                var srv = new Spots.SpotServer(Settings.SpotServerPort, Settings.MyCall);
                srv.Start();
                SpotServer = srv;
                LogLines.Enqueue(Lang.T($"{DateTime.Now:HH:mm:ss} Spot per i programmi di log su telnet://localhost:{Settings.SpotServerPort}", $"{DateTime.Now:HH:mm:ss} Spots for logging programs on telnet://localhost:{Settings.SpotServerPort}", $"{DateTime.Now:HH:mm:ss} Spots für Logprogramme auf telnet://localhost:{Settings.SpotServerPort}", $"{DateTime.Now:HH:mm:ss} Spots pour les logiciels de carnet sur telnet://localhost:{Settings.SpotServerPort}"));
            }
            catch (Exception ex) { LogLines.Enqueue(Lang.T($"{DateTime.Now:HH:mm:ss} Server degli spot non avviato: {ex.Message}", $"{DateTime.Now:HH:mm:ss} Spot server not started: {ex.Message}", $"{DateTime.Now:HH:mm:ss} Spot-Server nicht gestartet: {ex.Message}", $"{DateTime.Now:HH:mm:ss} Serveur de spots non démarré : {ex.Message}")); }
        }
        public volatile bool TxQueueEmpty = true;

        public Engine(AppSettings s)
        {
            Settings = s;
            SetBrand(s);
            try { Model = DeepCwModel.TryLoad(); if (Model == null) ModelError = Lang.T("modello DeepCW non trovato", "DeepCW model not found", "DeepCW-Modell nicht gefunden", "Modèle DeepCW introuvable"); }
            catch (Exception ex) { ModelError = ex.Message; }
            // neuer Motor: QRN-Bereinigung vor DeepCW (Dekodierfenster und Skimmer)
            DeepCwStream.DefaultBlanker = HfSunSdr.Brand.NewEngine;
            Receiver = new CwReceiver(s.PitchHz, s.FilterHz, Model) { AutoTrack = s.AutoTrack, UseDeep = s.UseDeep };
            Receiver.Decoder.ThresholdFactor = s.Threshold;
            Receiver.Decoder.FixedWpm = s.FixedRxWpm;
            Receiver.Decoder.Text += t => { if (!DeepActive) RxText.Enqueue(t); };
            if (Receiver.Deep is { } deep)
            {
                deep.Text += t => { if (DeepActive) RxText.Enqueue(t); };
                deep.CharsDecoded += l => DeepChars.Enqueue(l);
                deep.PendingChanged += (t, l) => { if (DeepActive) Pending = (t, l); };
            }
            Receiver.SpectrumRow += (r, t) => { if (Rows.Count < 128) Rows.Enqueue(((float[])r.Clone(), t)); };
            if (ModelError != null) LogLines.Enqueue(Lang.T($"{DateTime.Now:HH:mm:ss} DeepCW non disponibile ({ModelError}): uso il decodificatore classico", $"{DateTime.Now:HH:mm:ss} DeepCW not available ({ModelError}): using the classic decoder", $"{DateTime.Now:HH:mm:ss} DeepCW nicht verfügbar ({ModelError}): klassischer Decoder", $"{DateTime.Now:HH:mm:ss} DeepCW non disponible ({ModelError}) : décodeur classique utilisé"));
        }

        /// <summary>
        /// Registro del collegamento con la radio in Documenti › CWKey › cwkey-log.txt (si riparte da capo oltre 1 MB):
        /// è il file da mandare quando qualcosa non va.
        /// </summary>
        public static string LogFolder => System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), HfSunSdr.Brand.DocsFolder);
        public static string LogPath => System.IO.Path.Combine(LogFolder, HfSunSdr.Brand.Name.ToLowerInvariant() + "-log.txt");

        public static void LogToFile(string line)
        {
            try
            {
                string dir = LogFolder;
                System.IO.Directory.CreateDirectory(dir);
                string f = LogPath;
                lock (LogLock)
                {
                    if (System.IO.File.Exists(f) && new System.IO.FileInfo(f).Length > 1_000_000) System.IO.File.Delete(f);
                    System.IO.File.AppendAllText(f, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {line}{Environment.NewLine}");
                }
            }
            catch { }
        }
        private static readonly object LogLock = new();

        /// <summary>Chiude il collegamento con la radio senza chiudere il programma (tasto Scollega).</summary>
        public void Disconnect()
        {
            var t = Tci;
            Tci = null;
            Skimmer = null;
            t?.Dispose();
            LogLines.Enqueue(Lang.T($"{DateTime.Now:HH:mm:ss} Radio scollegata", $"{DateTime.Now:HH:mm:ss} Radio disconnected", $"{DateTime.Now:HH:mm:ss} Funkgerät getrennt", $"{DateTime.Now:HH:mm:ss} Transceiver déconnecté"));
        }

        public void Connect()
        {
            Tci?.Dispose();
            SetBrand(Settings);
            IRadio t;
            if (Settings.IsYaesu)
            {
                var keying = (HfSunSdr.Yaesu.YaesuKeying)Math.Clamp(Settings.YaesuKeying, 0, 3);
                HfSunSdr.Yaesu.ClassicRadio y = Settings.YaesuLink == 2
                    ? new HfSunSdr.Yaesu.AudioOnlyClient(Settings.YaesuAudio, Settings.N1mmUdp, Settings.N1mmPort, Settings.YaesuCwDirectFreq)
                    : Settings.YaesuLink == 1
                    ? new HfSunSdr.Yaesu.RigctldClient(Settings.RigctldHost, Settings.RigctldPort, keying, Settings.YaesuKeyPort, Settings.YaesuAudio, Settings.YaesuCwDirectFreq)
                    : new HfSunSdr.Yaesu.Ft991Client(Settings.YaesuCatPort, Settings.YaesuBaud, keying, Settings.YaesuKeyPort, Settings.YaesuAudio, Settings.YaesuMemory, Settings.YaesuCwDirectFreq);
                y.IqWanted = SkimmerOn ? Settings.IqRate : 0;
                y.AutoCw = Settings.AudioOnly ? 0 : Math.Clamp(Settings.YaesuAutoCw, 0, 2);
                y.AudioOutDevice = Settings.YaesuAudioOut ?? "";
                y.ToneLevel = Math.Clamp(Settings.YaesuToneLevel, 1, 100) / 100.0;
                y.EdgeMs = Math.Clamp(Settings.YaesuEdgeMs, 1, 20);
                y.Trace += LogToFile;
                t = y;
            }
            else if (Settings.IsFlex)
                t = new HfSunSdr.Flex.FlexClient(Settings.FlexHost, Settings.FlexPort, Settings.FlexSlice, Settings.DaxChannel) { IqWanted = SkimmerOn ? Settings.IqRate : 0 };
            else
                t = new TciClient(Settings.TciHost, Settings.TciPort, Settings.Receiver) { AudioWanted = true, IqWanted = SkimmerOn ? Settings.IqRate : 0 };
            t.Log += l => { LogLines.Enqueue($"{DateTime.Now:HH:mm:ss} {l}"); LogToFile(l); };
            if (t is HfSunSdr.Flex.FlexClient fc) fc.Trace += LogToFile;
            t.RxAudio += (x, n, r) => Receiver.Process(x, n, r);
            t.IqData += OnIq;
            t.CwMonitor += c => TxEcho.Enqueue(c);
            t.CwQueueEmpty += () => TxQueueEmpty = true;
            Tci = t;
            t.Start();
        }

        private void OnIq(float[] iq, int pairs, int rate, long center)
        {
            if (!SkimmerOn) return;
            var sk = Skimmer;
            if (sk == null || sk.SampleRate != rate)
            {
                sk = new Skimmer(rate) { CenterHz = center, DetectDb = Settings.SkimmerDetectDb, Mirror = Settings.SkimmerMirror, DeepModel = Settings.UseDeep ? Model : null, MaxDeepChannels = Settings.SkimmerDeepChannels };
                sk.SpectrumRow += r => LastSkimmerRow = (float[])r.Clone();
                sk.Report599 += (ch, _) => Reports.Enqueue((ch.FrequencyHz, CallOf(ch, ch.Text) ?? ""));
                Skimmer = sk;
            }
            if (sk.CenterHz != center) { sk.Clear(); sk.SetCenter(center); }
            sk.Process(iq, pairs);
        }

        /// <summary>
        /// Pitch CW della radio. Il TCI non ha un comando per il pitch: si usa il filtro di ricezione
        /// (RX_FILTER_BAND) se è espresso in Hz audio, altrimenti il centro del filtro visto nell'audio.
        /// </summary>
        public double? RadioPitch(out string source)
        {
            source = "";
            var t = Tci;
            if (t != null && t.Ready && t.IsCw && t.CwPitchHz is >= 200 and <= 1500)
            {
                // SmartSDR dice il pitch CW (transmit pitch=)
                source = Lang.T($"pitch CW di {t.LinkName}", $"{t.LinkName} CW pitch", $"CW-Pitch von {t.LinkName}", $"pitch CW de {t.LinkName}");
                return t.CwPitchHz;
            }
            if (t != null && t.Ready && t.RxFilterKnown && t.IsCw && t is TciClient)
            {
                int lo = t.RxFilterLo, hi = t.RxFilterHi;
                if ((lo > 0 && hi > 0) || (lo < 0 && hi < 0))
                {
                    double c = Math.Abs((lo + hi) / 2.0);
                    if (c >= 200 && c <= 1500) { source = Lang.T($"filtro di {HfSunSdr.Brand.RadioApp}", $"{HfSunSdr.Brand.RadioApp} filter", $"Filter von {HfSunSdr.Brand.RadioApp}", $"filtre de {HfSunSdr.Brand.RadioApp}"); return Math.Round(c); }
                }
            }
            double p = Receiver.Passband.CenterHz;
            if (!double.IsNaN(p) && p >= 200 && p <= 1500) { source = Lang.T("centro del filtro nell'audio", "filter centre in the audio", "Filtermitte im Audio", "centre du filtre dans l’audio"); return p; }
            return null;
        }

        public async void SetSkimmer(bool on)
        {
            SkimmerOn = on;
            if (Tci == null) return;
            if (on) await Tci.StartIqAsync(Settings.IqRate);
            else { await Tci.StopIqAsync(); Skimmer = null; }
        }

#if MB1
        /// <summary>SunKeyMB1: porta CAT Kenwood aperta (null se spenta o non aperta).</summary>
        public CatSerial? Cat { get; private set; }
        public string CatError { get; private set; } = "";

        /// <summary>Apre (o riapre con le nuove impostazioni) la porta CAT Kenwood.</summary>
        public void StartCat()
        {
            Cat?.Dispose();
            Cat = null;
            CatError = "";
            if (!Settings.CatEnabled) return;
            try
            {
                var c = new CatSerial(new Cat.TciCatRig(() => Tci), Settings.CatPort, Settings.CatBaud, Settings.CatId, Settings.CatAutoSend);
                c.Log += l => LogLines.Enqueue($"{DateTime.Now:HH:mm:ss} {l}");
                Cat = c;
                LogLines.Enqueue(Lang.T($"{DateTime.Now:HH:mm:ss} CAT Kenwood su {c.PortName} a {c.Baud} baud", $"{DateTime.Now:HH:mm:ss} Kenwood CAT on {c.PortName} at {c.Baud} baud", $"{DateTime.Now:HH:mm:ss} Kenwood-CAT an {c.PortName} mit {c.Baud} Baud", $"{DateTime.Now:HH:mm:ss} CAT Kenwood sur {c.PortName} à {c.Baud} bauds"));
            }
            catch (Exception ex)
            {
                CatError = ex.Message;
                LogLines.Enqueue(Lang.T($"{DateTime.Now:HH:mm:ss} CAT: non riesco ad aprire {Settings.CatPort} ({ex.Message})", $"{DateTime.Now:HH:mm:ss} CAT: cannot open {Settings.CatPort} ({ex.Message})", $"{DateTime.Now:HH:mm:ss} CAT: {Settings.CatPort} lässt sich nicht öffnen ({ex.Message})", $"{DateTime.Now:HH:mm:ss} CAT : impossible d’ouvrir {Settings.CatPort} ({ex.Message})"));
            }
        }
#endif

        public void Dispose()
        {
            Tci?.Dispose(); SpotServer?.Dispose(); Cluster?.Dispose();
#if MB1
            Cat?.Dispose();
#endif
        }
    }
}
