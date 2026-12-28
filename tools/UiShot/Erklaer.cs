// CWKey FT-991A Edition (DA6NEL) — Aufnahmen für die Erklärbilder: UiShot erklaer <ordner>
// Hauptfenster, Skimmer und Contest in doppelter Auflösung; dazu je Bild eine Liste der Bedienelemente
// mit ihrer Lage (*.tsv), nach der tools/manual/erklaerbilder.py die Nummern setzt.
// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.VisualTree;
using HfSunSdr;
using HfSunSdr.App;
using HfSunSdr.Settings;
using HfSunSdr.Tci;

public static partial class Design
{
    private static object? Call(MainWindow w, string method, params object[] args) => typeof(MainWindow).GetMethod(method, Priv)!.Invoke(w, args);

    private static void SaveWithMap(MainWindow w, string dir, string name)
    {
        Save(w, dir, name);
        using var f = new StreamWriter(Path.Combine(dir, name + ".tsv"));
        foreach (var c in w.GetVisualDescendants().OfType<Control>())
        {
            if (!c.IsEffectivelyVisible || c.Bounds.Width < 2 || c is not (Button or TextBox or ComboBox or Slider or TextBlock or SMeter or FreqDisplay or HWaterfall)) continue;
            if (c.TranslatePoint(default, w) is not { } p || c.TranslatePoint(new Point(c.Bounds.Width, c.Bounds.Height), w) is not { } q) continue;
            string text = c switch
            {
                TextBlock t => t.Text ?? "",
                TextBox t => t.Text ?? "",
                ContentControl k => string.Join(" ", k.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text)),
                _ => "",
            };
            f.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{c.GetType().Name}\t{text.ReplaceLineEndings(" ")}\t{p.X:0}\t{p.Y:0}\t{q.X:0}\t{q.Y:0}"));
        }
    }

    public static void MakeErklaer(string dir)
    {
        Directory.CreateDirectory(dir);
        Lang.German = UiLang == "de"; Lang.French = French; Lang.English = true;
        AppBuilder.Configure<App>().UseSkia().WithInterFont().UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false }).SetupWithoutStarting();
        const int port = 40781;
        using var sim = new TciSimulator(port) { Frequency = 3_540_000, Text = "DA6NEL DE DL1ABC DL1ABC R UR RST 579 579 NAME PETER K", Wpm = 24, PitchHz = 700, SnrDb = 16, CharDelayMs = 140 };
        sim.IqStations.Clear();
        sim.IqStations.AddRange(new (double, double, string)[]
        {
            (-1300, 22, "CQ CQ DE DL1ABC DL1ABC K"), (-850, 24, "CQ CQ DE OE5CSP OE5CSP PSE K"), (400, 28, "OK1DOY DE PA7RA PA7RA UR RST 599 599 PA7RA K"),
            (850, 20, "CQ DE SM6CVX SM6CVX K"), (1300, 26, "IU2QBW DE DL4LE R TNX FER QSO 73"),
        });
        sim.Start();
        string scp = Path.Combine(Path.GetTempPath(), "cwkey-erklaer.scp");
        File.WriteAllText(scp, "DL1ABC\nPA7RA\nOE5CSP\nSM6CVX\nDL4LE\nIU2QBW\nOK1DOY\nOK2PVF\n");
        var s = new AppSettings
        {
            TciPort = port, MyCall = "DA6NEL", Name = "DANIEL", MyLocator = "JO60PU", IqRate = 16000, CheckUpdates = false, UiScale = 2,
            WaterfallHeight = 150, Language = UiLang, LicenseClass = "E", ScpPath = scp, LogFile = WriteSampleLog(),
            DxAlertRbn = false, AwardRbn = false, DxAlertList = "3Y0K  Bouvet",
        };
        s.LocalizeMacroNames();
        var w = new MainWindow(s) { Width = 3120, Height = 1840 };
        w.Show();
        typeof(MainWindow).GetField("RigPreview", Priv)!.SetValue(w, true);
        var engine = Field<Engine>(w, "_engine");
        Run(9);

        // 1: Hauptfenster
        const string qso = "CQ CQ DE PA7RA PA7RA K\nPA7RA DE OE5CSP OE5CSP K\nCQ CQ DE DA6NEL DA6NEL K\nDA6NEL DE DL1ABC DL1ABC K\nR TNX FER CALL UR RST 579 579 NAME PETER QTH DRESDEN HW? DA6NEL DE DL1ABC K\n";
        engine.RxText.Enqueue(qso);
        FixText(w, qso);
        Run(1.5);
        Field<TextBox>(w, "_call").Text = "DL1ABC";
        Call(w, "DxSpot", "3Y0K", 3505000L, DateTime.UtcNow.AddSeconds(-20), "CW 12 dB 22 WPM CQ", "RBN");
        Call(w, "DxTick");
        Run(1.5);
        InjectLetters(w, "CQ CQ DE DL1ABC DL1ABC K");
        SaveWithMap(w, dir, "erklaer-1");

        // 2: Skimmer
        s.DxAlertList = "";
        Call(w, "DxTick");
        Field<TextBox>(w, "_call").Text = "";
        Call(w, "ShowTab", 1);
        Run(40);
        // Das simulierte Gerät liefert 48 kHz, das FT-991A 16 kHz: Spektrum und Infozeile zeigen den Ausschnitt des FT-991A
        var strip = typeof(MainWindow).GetField("_strip", Priv)!.GetValue(w)!;
        strip.GetType().GetField("_viewCenter", Priv)!.SetValue(strip, 3_540_000.0);
        strip.GetType().GetField("_spanHz", Priv)!.SetValue(strip, 16000 * 0.96);
        Run(1);
        var info = Field<TextBlock>(w, "_skimInfo");
        info.PropertyChanged += (_, e) => { if (e.Property == TextBlock.TextProperty && info.Text?.Contains("48 kHz") == true) info.Text = info.Text.Replace("48 kHz", "16 kHz"); };
        info.Text = info.Text?.Replace("48 kHz", "16 kHz");
        SaveWithMap(w, dir, "erklaer-2");

        // 3: Contest auf 10 m
        Call(w, "ShowTab", 0);
        sim.Text = "DA6NEL DE DL1ABC 5NN 088 R01 R01";
        _ = engine.Tci!.SetFreqAAsync(28_040_000);
        sim.PitchHz += 28_040_000 - 3_540_000;   // das simulierte Signal bleibt auf dem Pitch
        Run(1.5);
        s.ContestFile = Path.Combine(Path.GetTempPath(), $"cwkey-contest-{Guid.NewGuid():N}.adi");
        s.MyDok = "S55"; s.ContestNr = 41; s.ContestBand = "10M";
        Call(w, "SetBank", 2);
        Field<TextBox>(w, "_call").Text = "OK2PVF";
        engine.RxText.Enqueue("TEST DA6NEL DE OK2PVF OK2PVF\nDA6NEL 5NN 117 TU\n");
        Run(2);
        Call(w, "LogQso");
        Run(0.5);
        Field<TextBox>(w, "_call").Text = "DL1ABC";
        engine.RxText.Enqueue("DA6NEL DE DL1ABC 5NN 088 R01 R01\n");
        FixText(w, "TEST DA6NEL DE OK2PVF OK2PVF\nDA6NEL 5NN 117 TU\nDA6NEL DE DL1ABC 5NN 088 R01 R01\n");
        Run(8);
        InjectLetters(w, "DE DL1ABC 5NN 088 R01");
        SaveWithMap(w, dir, "erklaer-3");
        Console.WriteLine("ok");
        Environment.Exit(0);
    }
}
