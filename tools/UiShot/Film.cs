// CWKey FT-991A Edition (DA6NEL) — Bewegtbilder für das Erklärvideo: UiShot film <ordner> <szene>
// Das echte Programm mit simuliertem Funkgerät. Je Szene ein Film (30 Bilder/s) und eine Liste der Ereignisse
// (*.ev) mit der Lage der Bedienelemente (*.tsv), nach denen Zeiger und Ausschnitte gesetzt werden.
// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using HfSunSdr;
using HfSunSdr.App;
using HfSunSdr.Settings;
using HfSunSdr.Tci;

public static partial class Design
{
    /// <summary>Nimmt ein Fenster in Echtzeit auf: jedes Bild so oft, wie es zu sehen war (30/s).</summary>
    private sealed class Rec : IDisposable
    {
        private readonly Window _w; private readonly string _dir, _name;
        private Process? _ff; private readonly BlockingCollection<(byte[] px, int n)> _q = new(24);
        private Task? _writer; private readonly Stopwatch _sw = new(); private int _out, _shots; private readonly StreamWriter _ev;
        private int _pw, _ph;
        public Rec(Window w, string dir, string name) { _w = w; _dir = dir; _name = name; _ev = new StreamWriter(Path.Combine(dir, name + ".ev")) { AutoFlush = true }; }

        /// <summary>Uhrzeit des ersten Bildes (Stopwatch-Ticks).</summary>
        public long Origin => Stopwatch.GetTimestamp() - _sw.ElapsedTicks;
        public void Mark(string what)
        {
            _ev.WriteLine($"{_out}\t{what}");
            Map(_w, Path.Combine(_dir, $"{_name}-{what}.tsv"));
        }

        private byte[]? Grab()
        {
            for (int k = 0; k < 4; k++)
            {
                if (_w is MainWindow a) { ShowAsFt991(a); Dispatcher.UIThread.RunJobs(DispatcherPriority.Render); ShowAsFt991(a); }
                using var f = _w.CaptureRenderedFrame();
                if (f == null) return null;
                if (_w is MainWindow b && !ShownAsFt991(b)) continue;
                using var l = f.Lock();
                int pw = l.Size.Width & ~1, ph = l.Size.Height & ~1;
                if (_pw == 0) { _pw = pw; _ph = ph; Start(l.Format.ToString().StartsWith("Rgba", StringComparison.OrdinalIgnoreCase) ? "rgba" : "bgra"); }
                if (pw != _pw || ph != _ph) return null;
                var px = new byte[pw * ph * 4];
                for (int y = 0; y < ph; y++) Marshal.Copy(l.Address + y * l.RowBytes, px, y * pw * 4, pw * 4);
                return px;
            }
            return null;
        }

        private void Start(string fmt)
        {
            _ff = Process.Start(new ProcessStartInfo("ffmpeg", $"-v error -y -f rawvideo -pix_fmt {fmt} -s {_pw}x{_ph} -r 30 -i - -c:v libx264 -preset ultrafast -crf 12 -pix_fmt yuv420p \"{Path.Combine(_dir, _name + ".mp4")}\"") { RedirectStandardInput = true, UseShellExecute = false })!;
            _writer = Task.Run(() => { foreach (var (px, n) in _q.GetConsumingEnumerable()) for (int i = 0; i < n; i++) _ff.StandardInput.BaseStream.Write(px); });
            _sw.Start();
        }

        /// <summary>Aufnehmen, bis die Zeit um ist oder die Bedingung stimmt.</summary>
        public bool For(double seconds, Func<bool>? until = null, Action? each = null)
        {
            var sw = Stopwatch.StartNew();
            byte[]? last = null;
            while (sw.Elapsed.TotalSeconds < seconds)
            {
                Pump(0.012);
                each?.Invoke();
                last = Grab() ?? last;
                _shots++;
                int due = (int)(_sw.Elapsed.TotalSeconds * 30);
                if (last != null && due > _out) { _q.Add((last, due - _out)); _out = due; }
                if (until?.Invoke() == true) return true;
            }
            return false;
        }

        public void Dispose()
        {
            _q.CompleteAdding(); _writer?.Wait(); _ff?.StandardInput.Close(); _ff?.WaitForExit(); _ev.Dispose();
            Console.WriteLine($"  {_name}: {_pw}x{_ph}, {_out / 30.0:0.0} s, {_shots / Math.Max(0.1, _sw.Elapsed.TotalSeconds):0.0} Bilder/s");
        }
    }

    private static void Pump(double seconds)
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(seconds));
        Dispatcher.UIThread.MainLoop(cts.Token);
    }

    private static void Map(Window w, string file)
    {
        using var f = new StreamWriter(file);
        foreach (var c in w.GetVisualDescendants().OfType<Control>())
        {
            if (!c.IsEffectivelyVisible || c.Bounds.Width < 2 || c is not (Button or TextBox or ComboBox or Slider or TextBlock or SMeter or FreqDisplay or HWaterfall or Border or QsoAssistant or NumericUpDown)) continue;
            if (c.TranslatePoint(default, w) is not { } p || c.TranslatePoint(new Point(c.Bounds.Width, c.Bounds.Height), w) is not { } q) continue;
            string text = c switch
            {
                TextBlock t => t.Text ?? "",
                TextBox t => t.Text ?? "",
                Border b => b.Name ?? "",
                ContentControl k => string.Join(" ", k.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text)),
                _ => "",
            };
            f.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{c.GetType().Name}\t{text.ReplaceLineEndings(" ")}\t{p.X:0}\t{p.Y:0}\t{q.X:0}\t{q.Y:0}"));
        }
    }

    /// <summary>Ein Nebenfenster doppelt so groß zeichnen.</summary>
    private static void Twice(Window w)
    {
        if (w.Content is not Control c) return;
        double bw = w.Bounds.Width, bh = w.Bounds.Height;
        w.Content = null;
        w.Content = new LayoutTransformControl { Child = c, LayoutTransform = new ScaleTransform(2, 2) };
        w.SizeToContent = SizeToContent.Manual;
        w.MaxWidth = w.MaxHeight = double.PositiveInfinity;
        w.Width = bw * 2; w.Height = bh * 2;
        Run(0.6);
    }

    private static void Still(Window w, string dir, string name) { Save(w, dir, name); Map(w, Path.Combine(dir, name + ".tsv")); }

    public static void MakeFilm(string dir, string scene)
    {
        Directory.CreateDirectory(dir);
        Lang.German = UiLang == "de"; Lang.French = French; Lang.English = true;
        AppBuilder.Configure<App>().UseSkia().WithInterFont().UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false }).SetupWithoutStarting();
        const int port = 40785;
        const string cqDl = "CQ CQ CQ DE DL1ABC DL1ABC DL1ABC PSE K";
        using var sim = new TciSimulator(port) { Frequency = scene == "echt" ? 3_543_000 : 3_540_000, Text = cqDl, Wpm = 22, PitchHz = 700, SnrDb = 20, CharDelayMs = 330 };
        sim.Live = scene == "echt";
        sim.IqStations.Clear();
        sim.IqStations.AddRange(new (double, double, string)[]
        {
            (-1300, 22, "CQ CQ DE DL1ABC DL1ABC K"), (-850, 24, "CQ CQ DE OE5CSP OE5CSP PSE K"), (400, 28, "OK1DOY DE PA7RA PA7RA UR RST 599 599 PA7RA K"),
            (850, 20, "CQ DE SM6CVX SM6CVX K"), (1300, 26, "IU2QBW DE DL4LE R TNX FER QSO 73"),
        });
        sim.Start();
        string scp = Path.Combine(Path.GetTempPath(), "cwkey-film.scp");
        File.WriteAllText(scp, "DL1ABC\nPA7RA\nOE5CSP\nSM6CVX\nDL4LE\nIU2QBW\nOK1DOY\nOK2PVF\n");
        var s = new AppSettings
        {
            TciPort = port, MyCall = "DA6NEL", Name = "DANIEL", MyLocator = "JO60PU", IqRate = scene == "skimmer" ? 16000 : 48000, CheckUpdates = false, UiScale = 2,
            WaterfallHeight = 150, Language = UiLang, LicenseClass = "E", ScpPath = scp, LogFile = WriteSampleLog(),
            DxAlertRbn = false, AwardRbn = false, DxAlertList = "", AwardOn = scene != "echt", MeterLook = (int)MeterLook.Zeiger, TxWpm = 24,
        };
        if (scene == "echt") File.WriteAllText(s.LogFile, File.ReadAllText(s.LogFile).Replace(DateTime.UtcNow.ToString("yyyyMMdd"), DateTime.UtcNow.AddDays(-1).ToString("yyyyMMdd")));
        s.LocalizeMacroNames();
        var w = new MainWindow(s) { Width = 2800, Height = 1640 };
        w.Show();
        typeof(MainWindow).GetField("RigPreview", Priv)!.SetValue(w, true);
        var engine = Field<Engine>(w, "_engine");
        var call = Field<TextBox>(w, "_call");
        var assist = Field<QsoAssistant>(w, "_assist");
        // Statuszeile und LINK schon beim Schreiben wie mit dem FT-991A zeigen, sonst blitzt das simulierte Gerät auf
        foreach (var name in new[] { "_status", "_fLink" })
            Field<TextBlock>(w, name).PropertyChanged += (_, e) => { if (e.Property == TextBlock.TextProperty) ShowAsFt991(w); };
        string Rx() => Field<System.Text.StringBuilder>(w, "_rxText").ToString();
        void Say(string text) { sim.Text = text; sim.Frequency += 1; }
        bool Sending() => engine.Tci?.Trx == true;
        // Text Zeichen für Zeichen, wie ihn der Decoder liefert
        Action Typing(string text, double cps)
        {
            var t0 = Stopwatch.StartNew(); int at = 0;
            return () => { while (at < text.Length && at < t0.Elapsed.TotalSeconds * cps) engine.RxText.Enqueue(text[at++].ToString()); };
        }
        try
        {
            switch (scene)
            {
                case "qso":
                {
                    Say(" "); Run(9);
                    using var r = new Rec(w, dir, scene);
                    r.For(0.5); r.Mark("start"); Say(cqDl);
                    r.For(40, () => Rx().Contains("PSE")); r.For(1.5);
                    r.Mark("chip"); r.For(0.8);
                    call.Text = "DL1ABC"; Say(" ");
                    r.For(3); r.Mark("f5"); r.For(0.5);
                    Call(w, "SendMacro", 4);
                    r.For(2); r.Mark("tx1"); r.For(40, () => !Sending()); r.For(0.8);
                    r.Mark("antwort");
                    Say("DA6NEL DE DL1ABC R TNX FER CALL UR RST 579 579 NAME PETER QTH DRESDEN HW? DA6NEL DE DL1ABC K");
                    r.For(75, () => (assist.OpQth.Text ?? "").Length > 5 && Rx().Contains("DL1ABC K")); r.For(2);
                    r.Mark("f6"); Say(" "); r.For(0.6);
                    Call(w, "SendMacro", 5);
                    r.For(3); r.Mark("tx2"); r.For(45, () => !Sending()); r.For(1);
                    r.Mark("log"); r.For(0.5);
                    Call(w, "LogQso");
                    r.For(0.8);
                    var dlg = w.OwnedWindows.FirstOrDefault();
                    if (dlg != null) { Twice(dlg); Still(dlg, dir, "log-fenster"); r.For(1); dlg.Close(true); }
                    r.For(0.6); r.Mark("geloggt"); r.For(4);
                    var lw = new LogbookWindow(s, s.LogFile, () => { }, _ => { });
                    lw.Show(); Run(0.8); Twice(lw); Still(lw, dir, "logbuch"); lw.Close();
                    break;
                }
                case "echt":   // ein ganzes QSO in Echtzeit, der Ton wird mit aufgezeichnet
                {
                    sim.Wpm = 22;
                    var log = new System.Collections.Generic.List<(long t, float[] b)>(); var keys = new System.Collections.Generic.List<(long t, double d)>();
                    sim.LiveAudio = (t, b) => { lock (log) log.Add((t, b)); };
                    sim.LiveKey = (t, d) => { lock (keys) keys.Add((t, d)); };
                    int seed = 11;
                    void Peer(string text)
                    {
                        sim.LiveBusy = true;
                        sim.LiveQueue.Enqueue(new HfSunSdr.Morse.MorseSynth { SampleRate = 8000, Wpm = 21, PitchHz = 650, Jitter = 0.05, Seed = seed++, LeadInMs = 100, TailMs = 100 }.Generate(text));
                    }
                    s.TxWpm = 22; Field<NumericUpDown>(w, "_txWpm").Value = 22;
                    Run(1); Field<TextBlock>(w, "_fltText").Text = "500";
                    Run(9);
                    var r = new Rec(w, dir, scene);
                    r.For(2.5); long origin = r.Origin; r.Mark("start"); r.For(2.5);
                    void Tx(string mark, int macro) { r.Mark(mark); Call(w, "SendMacro", macro); r.For(3, () => sim.LiveTx); r.For(60, () => !sim.LiveTx && !Sending()); r.Mark(mark + "-ende"); }
                    void Rxd(string mark, string text) { r.Mark(mark); Peer(text); r.For(80, () => !sim.LiveBusy); r.Mark(mark + "-ende"); }
                    Tx("f1", 0); r.For(1.6);
                    Rxd("anruf", "DA6NEL DE DL1ABC DL1ABC K"); r.For(3.4);
                    r.Mark("chip"); call.Text = "DL1ABC"; r.For(4.5);
                    Tx("f6", 5); r.For(1.2);
                    Rxd("rapport", "DA6NEL DE DL1ABC R TNX DR DANIEL = UR RST 579 579 = NAME PETER PETER = QTH DRESDEN DRESDEN = HW? DA6NEL DE DL1ABC K"); r.For(5);
                    r.Mark("ebene"); Call(w, "SetBank", 1); r.For(3);
                    Tx("f8", 15); r.For(1.2);
                    Rxd("schluss", "R TNX FER QSO 73 DA6NEL DE DL1ABC |SK| E E"); r.For(4);
                    r.Mark("log"); Call(w, "LogQso"); r.For(0.8);
                    var dlg = w.OwnedWindows.FirstOrDefault();
                    if (dlg != null) { Twice(dlg); Still(dlg, dir, "echt-logfenster"); r.For(1); dlg.Close(true); }
                    r.For(0.5); r.Mark("geloggt"); r.For(8); r.Mark("ende");
                    r.Dispose();
                    File.WriteAllText(Path.Combine(dir, "echt.rx.txt"), Rx());
                    var lw = new LogbookWindow(s, s.LogFile, () => { }, _ => { });
                    lw.Show(); Run(0.8); Twice(lw); Still(lw, dir, "echt-logbuch"); lw.Close();
                    double Sec(long t) => (t - origin) / (double)Stopwatch.Frequency;
                    lock (log)
                    {
                        var ci = CultureInfo.InvariantCulture;
                        HfSunSdr.Dsp.WavFile.WriteMono16(Path.Combine(dir, "echt-rx.wav"), log.SelectMany(x => x.b).Select(v => v * 0.6f).ToArray(), 8000);
                        File.WriteAllLines(Path.Combine(dir, "echt-rx.zeit"), log.Select((x, i) => string.Create(ci, $"{i}\t{Sec(x.t):0.0000}")));
                        File.WriteAllLines(Path.Combine(dir, "echt-tx.zeit"), keys.Select(k => string.Create(ci, $"{Sec(k.t):0.0000}\t{k.d:0.00}")));
                    }
                    break;
                }
                case "geraet":
                {
                    Run(8);
                    using var r = new Rec(w, dir, scene);
                    r.For(1.5); r.Mark("start"); r.For(1);
                    var flt = Field<Button>(w, "_fltBtn");
                    flt.Flyout!.ShowAt(flt); r.For(0.4); r.Mark("filter"); r.For(1.6);
                    flt.Flyout.Hide(); Field<TextBlock>(w, "_fltText").Text = "500"; r.For(2);
                    r.Mark("tempo"); Field<NumericUpDown>(w, "_txWpm").Value = 20; r.For(0.6); Field<NumericUpDown>(w, "_txWpm").Value = 18; r.For(3);
                    sim.PitchHz += 14_030_000 - 3_540_000;
                    _ = engine.Tci!.SetFreqAAsync(14_030_000);
                    r.For(1); r.Mark("gesperrt"); r.For(6);
                    break;
                }
                case "cq":
                {
                    Say(" "); s.CqPauseS = 5; s.CqStopOnAnswer = true; sim.CharDelayMs = 230; Run(6);
                    using var r = new Rec(w, dir, scene);
                    r.For(1); r.Mark("start"); r.For(0.8);
                    Call(w, "StartCq");
                    r.For(2); r.Mark("sendet");
                    var cq = Field<HfSunSdr.Morse.CqRepeat>(w, "_cq");
                    r.For(40, () => cq.Current == HfSunSdr.Morse.CqRepeat.Phase.Waiting); r.Mark("pause");
                    r.For(1.2); Say("DA6NEL DE PA7RA PA7RA K"); r.Mark("anruf");
                    r.For(40, () => !cq.Active); r.Mark("antwort"); r.For(5);
                    break;
                }
                case "farben":
                {
                    Say(" "); Run(7);
                    using var r = new Rec(w, dir, scene);
                    r.For(0.6); r.Mark("start");
                    r.For(5, null, Typing("CQ CQ DE DL1ABC DL1ABC K\n", 9)); r.Mark("neu");
                    r.For(5, null, Typing("CQ CQ DE PA7RA PA7RA K\n", 9)); r.Mark("anderes");
                    r.For(6, null, Typing("CQ CQ DE OE5CSP OE5CSP K\n", 9)); r.Mark("dieses");
                    call.Text = "OE5CSP"; r.For(4); r.Mark("assistent"); r.For(1);
                    break;
                }
                case "dx":
                {
                    s.DxAlertList = "3Y0K  Bouvet\nVP8*  Falkland\nZS6BKW\nDL0ABC  Clubstation";
                    Run(8);
                    Call(w, "DxSpot", "ZS6BKW", 14021000L, DateTime.UtcNow.AddMinutes(-6), "CW 7 dB 24 WPM CQ", "RBN"); Call(w, "DxTick");
                    using (var r = new Rec(w, dir, scene))
                    {
                        r.For(1); r.Mark("start"); r.For(2);
                        Call(w, "DxSpot", "3Y0K", 3505000L, DateTime.UtcNow, "CW 12 dB 22 WPM CQ", "RBN"); Call(w, "DxTick");
                        r.For(0.5); r.Mark("alarm"); r.For(4.5); r.Mark("klick"); r.For(0.3);
                        Call(w, "AwardGo", "3Y0K", 3505000L);
                        r.For(1); r.Mark("frequenz"); r.For(4);
                    }
                    Call(w, "OpenDxWindow"); Run(0.8);
                    var dw = Field<Window>(w, "_dxWin"); foreach (var cb in Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(dw).OfType<CheckBox>()) cb.IsChecked = true; Twice(dw); Still(dw, dir, "dx-fenster");
                    Still(w, dir, "dx-dunkel");
                    break;
                }
                case "wwa":
                {
                    s.AwardPreview = true; Run(8);
                    var now = DateTime.UtcNow;
                    using (var r = new Rec(w, dir, scene))
                    {
                        r.For(1); r.Mark("start"); r.For(1.5);
                        Call(w, "AwardSpot", "GB2WWA", 14032100L, now.AddMinutes(-3), "CW 9 dB 26 WPM CQ", "RBN");
                        Call(w, "AwardSpot", "II9WWA", 7012000L, now.AddMinutes(-7), "CW 14 dB 28 WPM CQ", "RBN");
                        Call(w, "AwardSpot", "DA0WWA", 3528500L, DateTime.UtcNow, "CW 18 dB 24 WPM CQ", "RBN"); Call(w, "AwardTick");
                        r.For(0.5); r.Mark("alarm"); r.For(4.5); r.Mark("klick"); r.For(0.3);
                        Call(w, "AwardGo", "DA0WWA", 3528500L);
                        r.For(1); r.Mark("frequenz"); r.For(4);
                    }
                    Call(w, "OpenAwardWindow"); Run(0.8);
                    var aw = Field<Window>(w, "_awardWin"); Twice(aw); Still(aw, dir, "wwa-fenster");
                    break;
                }
                case "anzeige":
                {
                    Run(8);
                    using (var r = new Rec(w, dir, scene))
                    {
                        r.For(1); r.Mark("start");
                        Call(w, "ToggleSettings");
                        var sp = (SettingsPanel)Field<Border>(w, "_settingsHost").Child!;
                        sp.SelectPage("view"); r.For(1.2); r.Mark("offen");
                        var co = Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(sp).OfType<ComboBox>().Where(c => c.ItemCount == 4).ToList();
                        r.For(1); co[1].SelectedIndex = 3; r.For(0.2); r.Mark("flach"); r.For(3.3);
                        co[0].SelectedIndex = 1; r.For(0.2); r.Mark("bernstein"); r.For(2);
                        co[0].SelectedIndex = 2; r.For(0.2); r.Mark("vfd"); r.For(2);
                        co[1].SelectedIndex = 1; r.For(2);
                    }
                    Call(w, "ToggleSettings"); Run(0.5);
                    s.FreqLook = 0; s.MeterLook = (int)MeterLook.Flach; Call(w, "ApplyView");
                    typeof(MainWindow).GetField("FullPreview", Priv)!.SetValue(w, true); Call(w, "UpdateFullButtons");
                    w.Width = 3200; w.Height = 1800; Run(9); Still(w, dir, "vollbild");
                    break;
                }
                case "aufnahme":
                {
                    string wav = Path.Combine(Path.GetTempPath(), "rx-20261226-1405-3540.00kHz.wav");
                    var a1 = new HfSunSdr.Morse.MorseSynth { Wpm = 22, PitchHz = 700, SnrDb = 18, Seed = 3 }.Generate("CQ CQ DE DL1ABC DL1ABC K");
                    var a2 = new HfSunSdr.Morse.MorseSynth { Wpm = 18, PitchHz = 1040, Amplitude = 0.15, Seed = 5 }.Generate("DL1ABC DE PA7RA PA7RA KN");
                    var a3 = new HfSunSdr.Morse.MorseSynth { Wpm = 22, PitchHz = 700, SnrDb = 18, Seed = 9 }.Generate("PA7RA DE DL1ABC R");
                    var mix = new float[a1.Length + a2.Length + 60000];
                    for (int i = 0; i < a1.Length; i++) mix[i] += a1[i];
                    for (int i = 0; i < a2.Length; i++) mix[i + a1.Length / 2] += a2[i];
                    for (int i = 0; i < a3.Length && i + a1.Length + 60000 < mix.Length; i++) mix[i + a1.Length + 60000] += a3[i];
                    HfSunSdr.Dsp.WavFile.WriteMono16(wav, mix, 8000);
                    Run(2);
                    var rw = new RecordingWindow(engine, "DA6NEL"); rw.Show(); Run(0.5); Twice(rw);
                    using var r = new Rec(rw, dir, scene);
                    r.For(0.8); r.Mark("start");
                    var job = rw.OpenAsync(wav);
                    r.For(90, () => job.IsCompleted); r.For(0.5); r.Mark("fertig"); r.For(3);
                    break;
                }
                case "skimmer":
                {
                    Call(w, "ShowTab", 1); Run(6);
                    var strip = typeof(MainWindow).GetField("_strip", Priv)!.GetValue(w)!;
                    strip.GetType().GetField("_viewCenter", Priv)!.SetValue(strip, 3_540_000.0);
                    strip.GetType().GetField("_spanHz", Priv)!.SetValue(strip, 16000 * 0.96);
                    var info = Field<TextBlock>(w, "_skimInfo");
                    info.PropertyChanged += (_, e) => { if (e.Property == TextBlock.TextProperty && info.Text?.Contains("48 kHz") == true) info.Text = info.Text.Replace("48 kHz", "16 kHz"); };
                    info.Text = info.Text?.Replace("48 kHz", "16 kHz");
                    using var r = new Rec(w, dir, scene);
                    r.For(30); r.Mark("liste"); r.For(1);
                    var row = ((System.Collections.IEnumerable)typeof(MainWindow).GetField("_rows", Priv)!.GetValue(w)!).Cast<SkimmerRow>().FirstOrDefault(x => x.Call != "");
                    if (row != null) { Console.WriteLine("  Doppelklick " + row.Call + " " + row.Freq); r.Mark("doppelklick"); r.For(0.3); Call(w, "OpenFromSkimmer", row); r.For(6); r.Mark("ende"); }
                    break;
                }
                case "contest":
                {
                    Say(" "); Run(3);
                    _ = engine.Tci!.SetFreqAAsync(28_040_000); sim.PitchHz += 28_040_000 - 3_540_000; Run(1.5);
                    s.ContestFile = Path.Combine(Path.GetTempPath(), $"cwkey-contest-{Guid.NewGuid():N}.adi");
                    s.MyDok = "S55"; s.ContestNr = 41; s.ContestBand = "10M";
                    Call(w, "SetBank", 2); Run(3);
                    using var r = new Rec(w, dir, scene);
                    r.For(0.5); r.Mark("start");
                    r.For(2.2, null, Typing("TEST DA6NEL DE OK2PVF OK2PVF\n", 14)); call.Text = "OK2PVF";
                    r.For(2.2, null, Typing("DA6NEL 5NN 117 TU\n", 12)); r.Mark("voll"); r.For(1);
                    Call(w, "LogQso"); r.For(0.5); r.Mark("geloggt"); r.For(3);
                    r.For(3, null, Typing("DA6NEL DE OK2PVF OK2PVF\n", 12)); call.Text = "OK2PVF"; r.For(1); r.Mark("dupe"); r.For(3);
                    break;
                }
                case "pruefen":
                {
                    foreach (bool good in new[] { false, true })
                    {
                        var v = new SetupCheckView();
                        var vw = new Window { Width = 600, Height = 700, Content = v };
                        vw.Show();
                        CheckItem It(string t, Light l, string d, string f = "", double db = double.NaN) => new() { Title = t, State = l, Detail = d, Fix = f, LevelDb = db };
                        v.Show(new System.Collections.Generic.List<CheckItem>
                        {
                            It("Treiber (Silicon Labs CP2105)", Light.Ok, "Gefunden: Enhanced COM Port = COM5, Standard COM Port = COM6"),
                            It("Verbindung zum FT-991A", Light.Ok, "Gerät antwortet: FT-991A (ID 0670), 38400 Baud, 3.540,000 kHz CW"),
                            good ? It("Menü 021 CW MEMORY 5", Light.Ok, "TEXT – CWKey kann den Sendetext in Speicher 5 schreiben")
                                 : It("Menü 021 CW MEMORY 5", Light.Bad, "MESSAGE – so wird nicht gesendet", "Am FT-991A: MENU › 021 CW MEMORY 5 › TEXT, dann „Erneut prüfen“."),
                            It("Audio-Eingang", Light.Ok, "„Mikrofon (USB Audio CODEC)“ ist vorhanden und gewählt"),
                            good ? It("Empfangspegel (3 s gemessen)", Light.Ok, "−38 dBFS Rauschen, Spitzen −21 dBFS – gut", "", -38)
                                 : It("Empfangspegel (3 s gemessen)", Light.Warn, "−71 dBFS – sehr leise, der Decoder hört kaum etwas", "Windows › Sound › Aufnahme › „Mikrofon (USB Audio CODEC)“ › Eigenschaften › Pegel höher.", -71),
                        }, new System.Collections.Generic.List<CheckItem>());
                        Run(0.5); Twice(vw); Still(vw, dir, good ? "pruefen-ok" : "pruefen-fehler"); vw.Close();
                    }
                    break;
                }
            }
        }
        catch (Exception ex) { Console.WriteLine("FEHLER " + scene + ": " + ex); Environment.Exit(3); }
        Console.WriteLine("ok " + scene);
        Environment.Exit(0);
    }
}
