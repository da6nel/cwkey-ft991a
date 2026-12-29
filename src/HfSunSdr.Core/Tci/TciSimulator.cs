// HF-Sun-SDR — decodificatore e keyer CW per SunSDR2 DX via TCI
// Copyright (C) 2026 IZ0JNY
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using HfSunSdr.Morse;

namespace HfSunSdr.Tci
{
    /// <summary>
    /// Radio finta per le prove senza SunSDR: un piccolo server TCI che manda i comandi di inizializzazione
    /// come ExpertSDR3, l'audio di ricezione con il CW di prova e risponde alle macro CW (CW_MON,
    /// CW_MACROS_EMPTY). Riceve soltanto: non trasmette niente.
    /// </summary>
    public sealed class TciSimulator : IDisposable
    {
        private readonly HttpListener _http = new();
        private readonly CancellationTokenSource _cts = new();
        private readonly ConcurrentQueue<string> _received = new();

        public int Port { get; }
        public long Frequency { get; set; } = 7_025_000;
        public long FrequencyB { get; set; }
        public bool Split { get; set; }
        public string Modulation { get; set; } = "cw";
        public int SampleRate { get; set; } = 8000;
        /// <summary>Testo CW da ripetere nell'audio di ricezione.</summary>
        public string Text { get; set; } = "CQ CQ DE IK0ABC IK0ABC K";
        /// <summary>Ritardo PTT → CW impostato dal programma (CW_MACROS_DELAY), in ms.</summary>
        public int CwDelayMs { get; set; }
        /// <summary>Pause zwischen zwei Zeichen des Echos (CW_MON) in ms.</summary>
        public int CharDelayMs { get; set; } = 60;
        public double Wpm { get; set; } = 20;
        public double PitchHz { get; set; } = 620;
        public double SnrDb { get; set; } = 15;
        /// <summary>Stazioni del flusso IQ (scostamento dal centro in Hz, WPM, testo) per provare lo skimmer.</summary>
        public List<(double offsetHz, double wpm, string text)> IqStations { get; } = new()
        {
            (-14000, 18, "CQ CQ DE IK0ABC IK0ABC K"), (-6200, 26, "CQ TEST DL1XYZ DL1XYZ"), (-1500, 32, "TEST OH2BH OH2BH"),
            (2300, 14, "CQ DE I0JX I0JX K"), (8000, 22, "UA3AAA 5NN 001"), (8150, 28, "CQ DE EA4ZZ EA4ZZ K"), (15500, 38, "CQ TEST F5XX F5XX"),
            (9300, 27, "DL1XYZ DL1XYZ R TU 5NN"), (10400, 25, "IZ0ABC IZ0ABC TU 599 599"),
        };
        /// <summary>Comandi ricevuti dai client, nell'ordine.</summary>
        public IEnumerable<string> Received => _received;
        public event Action<string>? CommandReceived;

        // Ganzes QSO in Echtzeit (nur für Filmaufnahmen): Bandrauschen, eingereihte Durchgänge, Senden mit echter Morse-Taktung
        public bool Live { get; set; }
        public ConcurrentQueue<float[]> LiveQueue { get; } = new();
        public volatile bool LiveTx, LiveBusy;
        private Func<string, Task>? _liveText;
        /// <summary>Jeder Ton-Block mit der Uhrzeit (Stopwatch-Ticks) seines Anfangs.</summary>
        public Action<long, float[]>? LiveAudio;
        /// <summary>Jedes gesendete Element: Uhrzeit des Anfangs (Stopwatch-Ticks) und Dauer in ms.</summary>
        public Action<long, double>? LiveKey;

        public TciSimulator(int port = 40001)
        {
            Port = port;
            _http.Prefixes.Add($"http://127.0.0.1:{port}/");
            _http.Prefixes.Add($"http://localhost:{port}/");
        }

        public void Start()
        {
            _http.Start();
            _ = Task.Run(AcceptLoopAsync);
        }

        private async Task AcceptLoopAsync()
        {
            while (!_cts.IsCancellationRequested)
            {
                HttpListenerContext ctx;
                try { ctx = await _http.GetContextAsync(); } catch { break; }
                if (!ctx.Request.IsWebSocketRequest) { ctx.Response.StatusCode = 400; ctx.Response.Close(); continue; }
                _ = Task.Run(async () =>
                {
                    try
                    {
                        var wsc = await ctx.AcceptWebSocketAsync(null);
                        await ServeAsync(wsc.WebSocket);
                    }
                    catch { }
                });
            }
        }

        private async Task ServeAsync(WebSocket ws)
        {
            var ct = _cts.Token;
            var sendLock = new SemaphoreSlim(1, 1);
            async Task Send(string s)
            {
                await sendLock.WaitAsync(ct);
                try { await ws.SendAsync(Encoding.ASCII.GetBytes(s), WebSocketMessageType.Text, true, ct); }
                finally { sendLock.Release(); }
            }
            async Task SendBin(byte[] b)
            {
                await sendLock.WaitAsync(ct);
                try { await ws.SendAsync(b, WebSocketMessageType.Binary, true, ct); }
                finally { sendLock.Release(); }
            }

            if (Live) _liveText = Send;
            string F(long v) => v.ToString(CultureInfo.InvariantCulture);
            await Send("protocol:ExpertSDR3,2.1;");
            await Send("device:SunSDR2DX;");
            await Send("receive_only:false;");
            await Send("trx_count:2;");
            await Send("modulations_list:AM,SAM,DSB,LSB,USB,CW,NFM,DIGL,DIGU,WFM,DRM;");
            await Send($"dds:0,{F(Frequency)};");
            await Send($"vfo:0,0,{F(Frequency)};");
            await Send($"modulation:0,{Modulation};");
            await Send("cw_macros_speed:22;");
            await Send("rx_filter_band:0,-250,250;");
            await Send("ready;");

            bool audio = false, iq = false;
            int iqRate = 48000;
            var iqCts = new CancellationTokenSource();
            int rate = SampleRate;
            var audioCts = new CancellationTokenSource();
            var txQueue = new ConcurrentQueue<string>();

            var buf = new byte[65536];
            try
            {
                while (ws.State == WebSocketState.Open && !ct.IsCancellationRequested)
                {
                    var r = await ws.ReceiveAsync(buf, ct);
                    if (r.MessageType == WebSocketMessageType.Close) break;
                    if (r.MessageType != WebSocketMessageType.Text) continue;
                    foreach (var raw in Encoding.ASCII.GetString(buf, 0, r.Count).Split(';'))
                    {
                        string cmd = raw.Trim();
                        if (cmd.Length == 0) continue;
                        _received.Enqueue(cmd);
                        try { CommandReceived?.Invoke(cmd); } catch { }
                        int colon = cmd.IndexOf(':');
                        string name = (colon < 0 ? cmd : cmd[..colon]).ToLowerInvariant();
                        string arg = colon < 0 ? "" : cmd[(colon + 1)..];
                        switch (name)
                        {
                            case "audio_samplerate":
                                if (int.TryParse(arg, out int sr) && sr is 8000 or 12000 or 24000 or 48000) rate = sr;
                                await Send($"audio_samplerate:{F(rate)};");
                                break;
                            case "audio_start":
                                if (!audio)
                                {
                                    audio = true;
                                    _ = Task.Run(() => AudioLoopAsync(SendBin, () => rate, audioCts.Token));
                                }
                                break;
                            case "iq_samplerate":
                                if (int.TryParse(arg, out int iqr) && iqr is 48000 or 96000 or 192000) iqRate = iqr;
                                await Send($"iq_samplerate:{F(iqRate)};");
                                break;
                            case "iq_start":
                                if (!iq) { iq = true; int r2 = iqRate; _ = Task.Run(() => IqLoopAsync(SendBin, r2, iqCts.Token)); }
                                break;
                            case "iq_stop":
                                iq = false; iqCts.Cancel(); iqCts = new CancellationTokenSource();
                                break;
                            case "audio_stop":
                                audio = false; audioCts.Cancel(); audioCts = new CancellationTokenSource();
                                break;
                            case "vfo":
                                var v = arg.Split(',');
                                if (v.Length >= 3 && long.TryParse(v[2], out long f))
                                {
                                    if (v[1] == "1") { FrequencyB = f; await Send($"vfo:0,1,{F(f)};"); }
                                    else { Frequency = f; await Send($"vfo:0,0,{F(f)};"); }
                                }
                                break;
                            case "cw_macros_speed":
                                await Send($"cw_macros_speed:{arg};");
                                break;
                            case "split_enable":
                                Split = arg.EndsWith("true", StringComparison.OrdinalIgnoreCase);
                                await Send($"split_enable:{arg};");
                                break;
                            case "xit_enable":
                            case "xit_offset":
                                await Send($"{name}:{arg};");
                                break;
                            case "cw_macros_delay":
                                if (int.TryParse(arg, out int dl)) CwDelayMs = dl;
                                await Send($"cw_macros_delay:{arg};");
                                break;
                            case "cw_macros":
                                int comma = arg.IndexOf(',');
                                string text = comma < 0 ? arg : arg[(comma + 1)..];
                                _ = Task.Run(async () =>
                                {
                                    await Send("trx:0,true;");
                                    await Task.Delay(CwDelayMs, ct);
                                    if (Live) { await LiveSend(Send, text, ct); return; }
                                    int sent = 0;
                                    foreach (char c in text)
                                    {
                                        if (c == '|' || c == '<' || c == '>') continue;
                                        await Send($"cw_mon:{c};");
                                        // Messwerte beim Senden wie ExpertSDR3 (TX_SENSORS), etwa alle 200 ms
                                        if (sent++ % 3 == 0) await Send("tx_sensors:0,-20.0,48.0,50.0,1.4;");
                                        await Task.Delay(CharDelayMs, ct);
                                    }
                                    await Send("cw_macros_empty:0;");
                                    await Task.Delay(200, ct);
                                    await Send("trx:0,false;");
                                });
                                break;
                            case "cw_macros_stop":
                                await Send("trx:0,false;");
                                break;
                        }
                    }
                }
            }
            catch { }
            audioCts.Cancel();
            iqCts.Cancel();
        }

        private static double MaxAbs(float[] x, int a, int n)
        {
            double m = 0;
            for (int i = a; i < a + n && i < x.Length; i++) m = Math.Max(m, Math.Abs(x[i]));
            return m;
        }

        private async Task LiveSend(Func<string, Task> send, string text, CancellationToken ct)
        {
            LiveTx = true;
            long hz = System.Diagnostics.Stopwatch.Frequency, t0 = System.Diagnostics.Stopwatch.GetTimestamp() + hz * 80 / 1000;
            double dot = 1200.0 / Wpm, at = 0, nextMeter = 0;
            bool ps = false;
            async Task Until(double ms)
            {
                double left = ms - (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / hz;
                if (left > 1) await Task.Delay((int)left, ct);
            }
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c is '|' or '<' or '>') { if (ps) at += 2 * dot; ps = !ps; continue; }
                await Until(at);
                await send($"cw_mon:{c};");
                if (at >= nextMeter) { await send(string.Create(CultureInfo.InvariantCulture, $"tx_sensors:0,-20.0,48.0,{49 + i % 3}.0,1.1;")); nextMeter = at + 200; }
                if (c == ' ') { at += 4 * dot; continue; }
                string sym = MorseCode.ToSymbols(c.ToString());
                foreach (char e in sym)
                {
                    if (e is not ('.' or '-')) continue;
                    double d = e == '.' ? dot : 3 * dot;
                    LiveKey?.Invoke(t0 + (long)(at * hz / 1000), d);
                    at += d + dot;
                }
                if (!ps) at += 2 * dot;
            }
            await Until(at);
            await send("cw_macros_empty:0;");
            await Task.Delay(200, ct);
            await send("trx:0,false;");
            LiveTx = false;
        }

        private async Task IqLoopAsync(Func<byte[], Task> send, int rate, CancellationToken ct)
        {
            var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, _cts.Token).Token;
            // 20 s di segnale ripetuti
            var iq = new float[rate * 20 * 2];
            int seed = 1;
            foreach (var (off, wpm, text) in IqStations)
                new MorseSynth { SampleRate = rate, Wpm = wpm, Amplitude = 0.05, Seed = seed++, Jitter = 0.04 }
                    .AddToIq(iq, text + " " + text + " " + text, off, 300 * seed);
            MorseSynth.AddNoise(iq, rate, 0.05, SnrDb);
            int block = rate / 50, pos = 0;
            uint count = 0;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            long sent = 0;
            while (!linked.IsCancellationRequested)
            {
                if (pos + block > iq.Length / 2) pos = 0;
                try { await send(TciClient.BuildIqBlock(0, rate, iq.AsSpan(2 * pos, 2 * block), count++)); } catch { break; }
                pos += block;
                sent += block;
                long ahead = sent * 1000 / rate - sw.ElapsedMilliseconds;
                if (ahead > 0) { try { await Task.Delay((int)ahead, linked); } catch { break; } }
            }
        }

        private async Task AudioLoopAsync(Func<byte[], Task> send, Func<int> rate, CancellationToken ct)
        {
            var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, _cts.Token).Token;
            float[]? cur = null; int at = 0, tick = 0; double meter = -100; var rnd = new Random(7);
            int seed = 1;
            long f0 = Frequency, fNow = Frequency;
            // il tono si sposta quando il client cambia il VFO (in CWU: VFO più alto = tono più basso), come in radio
            float[] MakeSeed(int r, int sd) => new MorseSynth { SampleRate = r, PitchHz = PitchHz - (Frequency - f0), Wpm = Wpm, SnrDb = SnrDb, Jitter = 0.05, Seed = sd, LeadInMs = 300, TailMs = 1500 }.Generate(Text);
            float[] Make(int r) => MakeSeed(r, seed++);
            int r0 = rate();
            float[] sig = Make(r0);
            int pos = 0;
            uint count = 0;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            long sent = 0;
            while (!linked.IsCancellationRequested)
            {
                int r = rate();
                if (r != r0) { r0 = r; sig = Make(r); pos = 0; sent = 0; sw.Restart(); }
                if (Frequency != fNow) { fNow = Frequency; var keep = 0; sig = MakeSeed(r, seed - 1); pos = Math.Min(keep, sig.Length - 1); }
                int block = r / 50;   // 20 ms
                var b = new float[block];
                if (Live)
                {
                    for (int i = 0; i < block; i++)
                    {
                        if (cur == null || at >= cur.Length) { LiveBusy = LiveQueue.TryDequeue(out cur); at = 0; if (!LiveBusy) cur = null; }
                        double g = Math.Sqrt(-2 * Math.Log(1 - rnd.NextDouble())) * Math.Cos(2 * Math.PI * rnd.NextDouble());
                        double qsb = 0.80 + 0.20 * Math.Sin(2 * Math.PI * (sent + i) / r / 7.3);
                        b[i] = LiveTx ? (float)(0.0008 * g) : (float)(0.125 * g + (cur == null ? 0 : cur[at++] * qsb));
                    }
                    // S-Meter: schneller Anstieg, langsamer Abfall, dazu das Grundrauschen
                    double now = cur != null && at >= block && MaxAbs(cur, at - block, block) > 0.1 ? -66 + 20 * Math.Log10(0.80 + 0.20 * Math.Sin(2 * Math.PI * sent / r / 7.3)) : -100;
                    meter = now > meter ? now : meter + (now - meter) * 0.045;
                    if (++tick % 5 == 0 && !LiveTx && _liveText != null)
                        try { await _liveText(string.Create(CultureInfo.InvariantCulture, $"rx_sensors:0,{meter + 3 * (rnd.NextDouble() - 0.5):0.0};")); } catch { }
                    try { LiveAudio?.Invoke(System.Diagnostics.Stopwatch.GetTimestamp(), b); } catch { }
                }
                else for (int i = 0; i < block; i++)
                {
                    b[i] = sig[pos++];
                    if (pos >= sig.Length) { sig = Make(r); pos = 0; }
                }
                try { await send(TciClient.BuildAudioBlock(0, r, b, 1, count++)); } catch { break; }
                sent += block;
                long ahead = sent * 1000 / r - sw.ElapsedMilliseconds;
                if (ahead > 0) { try { await Task.Delay((int)ahead, linked); } catch { break; } }
            }
        }

        public void Dispose()
        {
            _cts.Cancel();
            try { _http.Stop(); _http.Close(); } catch { }
        }
    }
}
