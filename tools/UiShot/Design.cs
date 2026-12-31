using HfSunSdr.Logging;
using System.Collections.Generic;
// Bildschirmfotos für die Gestaltung (FT-991A-Fassung): UiShot design <ordner>
// Hauptfenster mit simulierter Radio, Einstellungen (jeder Bereich), Infoleiste in drei Zuständen.
using System;
using System.Linq;
using System.IO;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Threading;
using HfSunSdr;
using HfSunSdr.App;
using QsoAssist;
using HfSunSdr.Settings;
using HfSunSdr.Tci;

public static partial class Design
{
    /// <summary>UISHOT_LANG=en oder fr: dieselben Bilder mit englischer bzw. französischer Oberfläche.</summary>
    private static readonly string UiLang = Environment.GetEnvironmentVariable("UISHOT_LANG") is "en" or "fr" ? Environment.GetEnvironmentVariable("UISHOT_LANG")! : "de";
    private static readonly bool English = UiLang == "en";
    private static readonly bool French = UiLang == "fr";
    private static void Run(double seconds)
    {
        using var cts = new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(seconds));
        var t = new DispatcherTimer(TimeSpan.FromMilliseconds(30), DispatcherPriority.Render, (_, _) => AvaloniaHeadlessPlatform.ForceRenderTimerTick());
        t.Start();
        Dispatcher.UIThread.MainLoop(cts.Token);
        t.Stop();
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
    }

    private static void Save(Window w, string dir, string name)
    {
        Run(0.5);
        for (int attempt = 1; ; attempt++)
        {
            if (w is MainWindow mw) ShowAsFt991(mw);
            // Bild festhalten, bis es geschrieben ist: sonst räumt der Garbage Collector die Pixel mitten im PNG-Schreiben ab (Absturz in Skia)
            using var frame = w.CaptureRenderedFrame();
            // hat das Programm die Anzeige inzwischen neu geschrieben, noch einmal
            if (w is MainWindow m2 && !ShownAsFt991(m2))
            {
                if (attempt < 20) continue;
                throw new InvalidOperationException(name + ": Im Bild steht noch das simulierte Gerät");
            }
            frame?.Save(Path.Combine(dir, name + ".png"));
            GC.KeepAlive(frame);
            break;
        }
        Console.WriteLine("  " + name);
    }

    private const System.Reflection.BindingFlags Priv = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
    private static T Field<T>(MainWindow w, string name) => (T)typeof(MainWindow).GetField(name, Priv)!.GetValue(w)!;

    /// <summary>Fester dekodierter Text für ein Fenster: Was der Decoder nebenbei aus dem simulierten Signal liest, kommt nicht ins Bild.</summary>
    private static MainWindow? _fixedWindow;
    private static string _fixedText = "";
    private static void FixText(MainWindow w, string text) { _fixedWindow = w; _fixedText = text; }

    /// <summary>Die Bilder entstehen mit einem simulierten TCI-Gerät. Statuszeile und LINK zeigen sie wie mit dem FT-991A am USB-Kabel.</summary>
    private static void ShowAsFt991(MainWindow w)
    {
        var status = Field<TextBlock>(w, "_status");
        if (status.Text?.Contains("SunSDR") == true)
            status.Text = System.Text.RegularExpressions.Regex.Replace(status.Text, @"SunSDR2DX · TCI \S+", "FT-991A · CAT COM5 38400");
        var link = Field<TextBlock>(w, "_fLink");
        if (link.Text == "TCI") link.Text = "CAT";
        if (w != _fixedWindow) return;
        var rx = Field<System.Text.StringBuilder>(w, "_rxText");
        if (rx.ToString() != _fixedText)
        {
            rx.Clear(); rx.Append(_fixedText);
            typeof(MainWindow).GetMethod("RenderRx", Priv)!.Invoke(w, null);
        }
        Field<Avalonia.Controls.Documents.Run>(w, "_rxPending").Text = "";
        typeof(MainWindow).GetMethod("UpdateChips", Priv)!.Invoke(w, null);
    }

    private static bool ShownAsFt991(MainWindow w) =>
        Field<TextBlock>(w, "_status").Text?.Contains("SunSDR") != true && Field<TextBlock>(w, "_fLink").Text != "TCI"
        && (w != _fixedWindow || (Field<System.Text.StringBuilder>(w, "_rxText").ToString() == _fixedText
            && string.IsNullOrEmpty(Field<Avalonia.Controls.Documents.Run>(w, "_rxPending").Text)));

    /// <summary>Wartet, bis das simulierte Gerät ausgesendet hat (es kennt keinen Abbruch), und leert die TX-Zeile.</summary>
    private static void ClearEcho(MainWindow w)
    {
        var echo = Field<System.Text.StringBuilder>(w, "_echoText");
        for (int last = -1, k = 0; k < 30 && last != echo.Length; k++) { last = echo.Length; Run(1); }
        echo.Clear();
        Field<TextBlock>(w, "_echo").Text = "";
        Field<Control>(w, "_echoClear").IsVisible = false;
    }

    private static AppSettings Yaesu() => new()
    {
        Radio = "ft991", YaesuLink = 0, YaesuCatPort = "COM5", YaesuBaud = 38400, YaesuKeying = 3, YaesuAutoCw = 2,
        MyCall = "DA6NEL", Name = "DANIEL", QrzOn = true, HrdLogOn = true, HrdLogCall = "DA6NEL",
        CheckUpdates = false, UiScale = 1, Language = UiLang,
    };

    public static void Make(string dir)
    {
        Directory.CreateDirectory(dir);
        Lang.German = UiLang == "de"; Lang.French = French; Lang.English = true;
        AppBuilder.Configure<App>().UseSkia().WithInterFont().UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false }).SetupWithoutStarting();

        // Einstellungen: jeder Bereich für sich
        var ss = Yaesu();
        ss.LocalizeMacroNames();
        var panel = new SettingsPanel(ss);
        var pw = new Window { Width = 600, Height = 980, Content = panel };
        pw.Show();
        foreach (var k in new[] { "radio", "op", "macro", "contest", "log", "dec", "view", "sk", "sys", "info" })
        {
            panel.SelectPage(k);
            Save(pw, dir, "settings-" + k);
        }
        pw.Close();

        // 0.9.11: Einrichtung prüfen – alles gut und mit Fehlern (Beispielwerte)
        foreach (bool good in new[] { true, false })
        {
            var v = new SetupCheckView();
            var vw = new Window { Width = 600, Height = good ? 1180 : 1120, Content = v };
            vw.Show();
            CheckItem It(string t, Light l, string d, string f = "", double db = double.NaN) => new() { Title = t, State = l, Detail = d, Fix = f, LevelDb = db };
            var setup = new List<CheckItem>
            {
                It((French ? "Pilote (Silicon Labs CP2105)" : English ? "Driver (Silicon Labs CP2105)" : "Treiber (Silicon Labs CP2105)"), Light.Ok, (French ? "Trouvé : Enhanced = COM5, Standard = COM6" : English ? "Found: Enhanced = COM5, Standard = COM6" : "Gefunden: Enhanced COM Port = COM5, Standard COM Port = COM6")),
                It((French ? "Port COM CAT" : English ? "CAT port" : "CAT-Schnittstelle"), Light.Ok, (French ? "COM5 est le Enhanced COM Port – correct" : English ? "COM5 is the Enhanced COM Port – correct" : "COM5 ist der Enhanced COM Port – richtig")),
                It((French ? "Liaison avec le FT-991A" : English ? "Connection to the FT-991A" : "Verbindung zum FT-991A"), Light.Ok, (French ? "Le transceiver répond : FT-991A (ID 0670), COM5 38400, 3.540,000 kHz CW" : English ? "Radio answers: FT-991A (ID 0670), COM5 38400, 3.540,000 kHz CW" : "Gerät antwortet: FT-991A (ID 0670), 38400 Baud, 3.540,000 kHz CW")),
                good ? It((French ? "Menu 021 CW MEMORY 5" : English ? "Menu 021 CW MEMORY 5" : "Menü 021 CW MEMORY 5"), Light.Ok, (French ? "TEXT – CWKey peut écrire le texte dans la mémoire 5" : English ? "TEXT – CWKey can write the text into memory 5" : "TEXT – CWKey kann den Sendetext in Speicher 5 schreiben"))
                     : It((French ? "Menu 021 CW MEMORY 5" : English ? "Menu 021 CW MEMORY 5" : "Menü 021 CW MEMORY 5"), Light.Bad, (French ? "MESSAGE (valeur 1) – ainsi, rien n’est émis" : English ? "MESSAGE (value 1) – nothing gets sent like this" : "MESSAGE – so wird nicht gesendet"), (French ? "Sur le transceiver : MENU › 021 › TEXT, puis « Vérifier de nouveau »." : English ? "On the radio: MENU › 021 › TEXT, then \"Check again\"." : "Am FT-991A: MENU › 021 CW MEMORY 5 › TEXT, dann „Erneut prüfen“.")),
                It((French ? "Menu 059 CW FREQ DISPLAY" : English ? "Menu 059 CW FREQ DISPLAY" : "Menü 059 CW FREQ DISPLAY"), Light.Ok, (French ? "PITCH OFFSET – correspond à CWKey" : English ? "PITCH OFFSET – matches CWKey" : "PITCH OFFSET – passt zur Einstellung in CWKey")),
                good ? It((French ? "Menu 060 PC KEYING" : English ? "Menu 060 PC KEYING" : "Menü 060 PC KEYING"), Light.Ok, (French ? "OFF – correct" : English ? "OFF – correct" : "OFF – richtig für „Keyer des Geräts“"))
                     : It((French ? "Menu 060 PC KEYING" : English ? "Menu 060 PC KEYING" : "Menü 060 PC KEYING"), Light.Warn, (French ? "DTR – nécessaire seulement pour la manipulation DTR/RTS ; une ligne ouverte peut manipuler par erreur" : English ? "DTR – only needed for DTR/RTS keying; an open line can key by mistake" : "DTR – nur nötig bei DTR-Tastung; mit „Keyer des Geräts“ kann eine offene DTR-Leitung ungewollt tasten"), (French ? "Sur le transceiver : MENU › 060 PC KEYING › OFF." : English ? "On the radio: MENU › 060 PC KEYING › OFF." : "Am FT-991A: MENU › 060 PC KEYING › OFF.")),
                It((French ? "Entrée audio" : English ? "Audio input" : "Audio-Eingang"), Light.Ok, (French ? "Ouvert : « Microphone (USB Audio CODEC) »" : English ? "Open: \"Microphone (USB Audio CODEC)\"" : "„Mikrofon (USB Audio CODEC)“ ist vorhanden und gewählt")),
                good ? It((French ? "Niveau de réception (3 s)" : English ? "Receive level (3 s)" : "Empfangspegel (3 s gemessen)"), Light.Ok, (French ? "−38 dBFS, crêtes −21 dBFS – bon" : English ? "−38 dBFS, peaks −21 dBFS – good" : "−38 dBFS Rauschen, Spitzen −21 dBFS – gut"), "", -38)
                     : It((French ? "Niveau de réception (3 s)" : English ? "Receive level (3 s)" : "Empfangspegel (3 s gemessen)"), Light.Warn, (French ? "−71 dBFS – très faible, le décodeur entend peu de chose" : English ? "−71 dBFS – very quiet, the decoder hears little" : "−71 dBFS – sehr leise, der Decoder hört kaum etwas"), (French ? "Windows › Son › Enregistrement › « USB Audio CODEC » › Propriétés › Niveaux : augmenter ; sur le transceiver, RF GAIN plus haut et ATT coupé." : English ? "Windows › Sound › Recording › \"USB Audio CODEC\" › Properties › Levels higher; on the radio RF GAIN up and ATT off." : "Windows › Sound › Aufnahme › „Mikrofon (USB Audio CODEC)“ › Eigenschaften › Pegel höher (Richtwert Mitte); am Gerät RF GAIN auf und ATT aus."), -71),
            };
            var probe = good ? new List<CheckItem>
            {
                It((French ? "Envoyé" : English ? "Sent" : "Gesendet"), Light.Ok, (French ? "« VVV DE DA6NEL » avec 5 W sur 3.540,000 kHz" : English ? "\"VVV DE DA6NEL\" at 5 W on 3.540,000 kHz" : "„VVV DE DA6NEL“ mit 5 W auf 3.540,000 kHz")),
                It((French ? "Puissance de sortie" : English ? "Output power" : "Ausgangsleistung"), Light.Ok, (French ? "4,9 W mesurés" : English ? "4,9 W measured" : "4,9 W gemessen")),
                It("SWR", Light.Ok, (French ? "1,3 – l’antenne convient" : English ? "1,3 – antenna is fine" : "1,3 – Antenne passt")),
                It("ALC", Light.Ok, (French ? "calme – pas de saturation" : English ? "quiet – no overdrive" : "ruhig – kein Übersteuern")),
                It((French ? "Lu par le décodeur" : English ? "Read by the decoder" : "Mitgelesen"), Light.Ok, (French ? "Le décodeur a lu « VVV DE DA6NEL » dans l’écoute locale" : English ? "The decoder read \"VVV DE DA6NEL\" in the sidetone" : "Der Decoder hat „VVV DE DA6NEL“ im Mithörton erkannt")),
            } : new List<CheckItem>
            {
                It((French ? "Essai" : English ? "Test" : "Probe senden"), Light.Skip, (French ? "possible quand les points rouges sont réglés" : English ? "possible once the red items are fixed" : "Erst möglich, wenn Menü 021 auf TEXT steht")),
            };
            v.SetProbeInfo((French ? "Envoie « VVV DE DA6NEL » avec 5 W sur la fréquence actuelle (3.540,000 kHz). Auparavant : antenne ou charge fictive branchée, et écouter si la fréquence est libre. La surveillance de licence s’applique comme toujours." : English ? "Sends \"VVV DE DA6NEL\" at 5 W on the current frequency (3.540,000 kHz). First: antenna or dummy load connected, and listen whether the frequency is free. The licence guard applies as always." : "Sendet „VVV DE DA6NEL“ mit 5 W auf der eingestellten Frequenz (3.540,000 kHz). Vorher: Antenne oder Kunstantenne angeschlossen und kurz hören, ob die Frequenz frei ist. Der Lizenzwächter gilt wie immer."));
            if (good) v.SetProbeNote((French ? "Puissance remise à 100 W. Le résultat figure aussi dans le journal (cwkey-log.txt)." : English ? "Power set back to 100 W. The result is also in the log (cwkey-log.txt)." : "Leistung wieder auf 100 W gestellt. Das Ergebnis steht auch im Protokoll (cwkey-log.txt)."));
            else v.ProbeButton.IsEnabled = false;
            v.Show(setup, probe);
            Save(vw, dir, good ? "pruefen-ok" : "pruefen-fehler");
            vw.Close();
        }

        // Einrichtungsanleitung: empfohlene Einstellung „Keyer des Geräts“
        var sk2 = Yaesu();
        sk2.YaesuKeying = 0; sk2.YaesuAutoCw = 1;
        sk2.LocalizeMacroNames();
        var pk = new SettingsPanel(sk2);
        var pkw = new Window { Width = 600, Height = 980, Content = pk };
        pkw.Show();
        pk.SelectPage("radio");
        Save(pkw, dir, "settings-radio-keyer");
        pkw.Close();

        // 0.9.8: Verbindungsart „Nur Audio“ (neben N1MM)
        var sa = Yaesu();
        sa.YaesuLink = 2; sa.N1mmUdp = true;
        sa.LocalizeMacroNames();
        var pa = new SettingsPanel(sa);
        var paw = new Window { Width = 600, Height = 980, Content = pa };
        paw.Show();
        pa.SelectPage("radio");
        Save(paw, dir, "settings-radio-nuraudio");
        paw.Close();

        // Infoleiste: alles gut, Fehler, nur Datei
        var bar = new LogInfoBar();
        var bw = new Window { Width = 1100, Height = 70, Content = new Border { Background = Ui.B(Ui.Bg), Padding = new Thickness(8), Child = bar } };
        bw.Show();
        bar.Start("OK2IT", "80 m · CW · 18:52 UTC");
        _ = bar.RunAsync("QRZ.com", () => Task.FromResult((true, French ? "envoyé" : English ? "uploaded" : "hochgeladen")));
        _ = bar.RunAsync("HRDLog", () => Task.FromResult((true, French ? "envoyé" : English ? "uploaded" : "hochgeladen")));
        bar.Finish();
        Save(bw, dir, "infobar-ok");
        bar.Start("VK2BJ", "80 m · CW · 19:05 UTC");
        _ = bar.RunAsync("Log4OM", () => Task.FromResult((true, "gesendet (UDP 2237)")));
        _ = bar.RunAsync("QRZ.com", () => Task.FromResult((false, "Duplikat")));
        _ = bar.RunAsync("HRDLog", () => Task.FromResult((false, "Upload-Code abgelehnt – in ⚙ prüfen")));
        bar.Finish();
        Save(bw, dir, "infobar-error");
        bw.Close();

        // Hauptfenster mit simulierter Radio, dann mit offener Seitenleiste
        int port = 40779;
        // 80 m (3,540 MHz, CW-Bereich): eine Frequenz, die auch mit Klasse E erlaubt ist
        using var sim = new TciSimulator(port) { Frequency = 3_540_000, Text = "DA6NEL DE DL1ABC DL1ABC R UR RST 579 579 NAME PETER K", Wpm = 24, PitchHz = 700, SnrDb = 16, CharDelayMs = 140 };
        sim.Start();
        var s = new AppSettings { TciPort = port, MyCall = "DA6NEL", Name = "DANIEL", MyLocator = "JO60PU", IqRate = 48000, CheckUpdates = false, UiScale = 1, WinW = 1400, WinH = 820, WaterfallHeight = 150, Language = UiLang };
        s.LocalizeMacroNames();
        // 0.9.7: Zeugnisklasse E (Lizenzzeile im Band-Feld) und ein kleines Logbuch für Logbuch- und Prüfen-Fenster
        s.LicenseClass = "E";
        s.LogFile = WriteSampleLog();
        var w = new MainWindow(s);
        w.Show();
        // Geräteleiste mit Beispielwerten (im Testlauf ist kein FT-991A angeschlossen)
        typeof(MainWindow).GetField("RigPreview", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.SetValue(w, true);
        Run(12);
        Save(w, dir, "main-empfang");
        // Rufzeichen übernehmen: QSO-Assistent füllt sich (ohne QRZ-Zugang: Land und Entfernung aus cty.dat)
        var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        // ein QSO-Anfang im dekodierten Text (der Decoder braucht headless zu lange): Rufzeichen, Rapport, Name
        var engine = (Engine)typeof(MainWindow).GetField("_engine", bf)!.GetValue(w)!;
        engine.RxText.Enqueue("CQ CQ DE DA6NEL DA6NEL K\nDA6NEL DE DL1ABC DL1ABC K\nOK2PVF DE DL1ABC\nR TNX FER CALL UR RST 579 579 NAME PETER QTH DRESDEN HW? DA6NEL DE DL1ABC K\n");
        const string qsoText = "CQ CQ DE DA6NEL DA6NEL K\nDA6NEL DE DL1ABC DL1ABC K\nOK2PVF DE DL1ABC\nR TNX FER CALL UR RST 579 579 NAME PETER QTH DRESDEN HW? DA6NEL DE DL1ABC K\n";
        FixText(w, qsoText);
        Run(1.5);
        // gelbe Leiste nach der Antwort ausblenden (die 20 s laufen im Testlauf nicht ab)
        typeof(MainWindow).GetField("_cqBarUntil", bf)!.SetValue(w, DateTime.MinValue);
        typeof(MainWindow).GetMethod("HideCqBar", bf)!.Invoke(w, null);
        ((TextBox)typeof(MainWindow).GetField("_call", bf)!.GetValue(w)!).Text = "DL1ABC";
        // volle Liste „Letzte QSOs“ (zweispaltig, 10 Einträge): der untere Rand der Karten bleibt sichtbar
        var recent = (System.Collections.IList)typeof(MainWindow).GetField("_recent", bf)!.GetValue(w)!;
        var calls = new[] { "IN3GYO", "DF2IC", "G3PDH", "DF4DJ", "DJ1PQ", "OK1RR", "SP9KDA", "DL1ABC", "PA7RA", "IZ0JNY" };
        for (int i = 0; i < calls.Length; i++)
            recent.Add((DateTime.UtcNow.Date.AddHours(19).AddMinutes(-i * 17), calls[i], i < 5 ? "80 m" : "10 m", i == 0 ? "QRZ ✓ HRD ✓" : "", true));
        typeof(MainWindow).GetMethod("ShowRecent", bf)!.Invoke(w, null);
        Run(2);
        // 0.9.11: Aktion WWA – Alarmleiste und Stationsfenster (Beispielspots)
        try
        {
            s.AwardPreview = true; s.AwardRbn = false;
            var spot = typeof(MainWindow).GetMethod("AwardSpot", bf)!;
            var now = DateTime.UtcNow;
            spot.Invoke(w, new object[] { "DA0WWA", 3528500L, now.AddSeconds(-20), "CW 18 dB 24 WPM CQ", "RBN" });
            spot.Invoke(w, new object[] { "GB2WWA", 14032100L, now.AddMinutes(-4), "CW 9 dB 26 WPM CQ", "RBN" });
            spot.Invoke(w, new object[] { "SN3WWA", 3541000L, now.AddMinutes(-2), "", "Cluster" });
            spot.Invoke(w, new object[] { "II9WWA", 7012000L, now.AddMinutes(-7), "CW 14 dB 28 WPM CQ", "RBN" });
            typeof(MainWindow).GetMethod("AwardTick", bf)!.Invoke(w, null);
            Run(0.5);
            Save(w, dir, "wwa-leiste");
            typeof(MainWindow).GetMethod("OpenAwardWindow", bf)!.Invoke(w, null);
            Run(0.8);
            var aw = (Window)typeof(MainWindow).GetField("_awardWin", bf)!.GetValue(w)!;
            Save(aw, dir, "wwa-fenster");
            ((AwardWindow)aw).ShowSettings();
            Run(0.6);
            Save(aw, dir, "wwa-einstellungen");
            aw.Close();
            s.AwardPreview = false;
        }
        catch (Exception ex) { Console.WriteLine("  wwa: " + ex); }
        // Titelbild für Handbuch und Einrichtungsanleitung: frisches Fenster (CW-Spur im Wasserfall), Bernstein-LCD + Zeiger,
        // doppelte Auflösung über Zoom 200 %
        try
        {
            s.AwardPreview = false; s.UiScale = 2; s.FreqLook = (int)FreqLook.BernsteinLcd; s.MeterLook = (int)MeterLook.Zeiger;
            var w3 = new MainWindow(s) { Width = 2800, Height = 1640 };
            w3.Show();
            typeof(MainWindow).GetField("RigPreview", bf)!.SetValue(w3, true);
            var eng3 = (Engine)typeof(MainWindow).GetField("_engine", bf)!.GetValue(w3)!;
            eng3.RxText.Enqueue("CQ CQ DE DA6NEL DA6NEL K\nDA6NEL DE DL1ABC DL1ABC K\nR TNX FER CALL UR RST 579 579 NAME PETER QTH DRESDEN HW? DA6NEL DE DL1ABC K\n");
            Run(9);
            ((TextBox)typeof(MainWindow).GetField("_call", bf)!.GetValue(w3)!).Text = "DL1ABC";
            Run(1.5);
            Save(w3, dir, "titelbild");
            Run(2.5);
            Save(w3, dir, "titelbild-2");
            Field<SMeter>(w3, "_sMeter").Look = MeterLook.Flach;
            Run(1.5);
            Save(w3, dir, "titelbild-flach");
            w3.Close();
            s.UiScale = 0; s.FreqLook = 0; s.MeterLook = 0;
            Run(0.5);
        }
        catch (Exception ex) { Console.WriteLine("  titelbild: " + ex); }
        // WWA-Ablauf in sechs Bildern (eigenes, frisches Fenster)
        try
        {
            s.AwardPreview = true; s.AwardRbn = false; s.Call = "";
            var w2 = new MainWindow(s) { Width = 1400, Height = 820 };
            w2.Show();
            typeof(MainWindow).GetField("RigPreview", bf)!.SetValue(w2, true);
            Run(10);
            var spot = typeof(MainWindow).GetMethod("AwardSpot", bf)!;
            var tick = typeof(MainWindow).GetMethod("AwardTick", bf)!;
            var adif = (AdifLog)typeof(MainWindow).GetField("_adif", bf)!.GetValue(w2)!;
            var eng2 = (Engine)typeof(MainWindow).GetField("_engine", bf)!.GetValue(w2)!;
            var now = DateTime.UtcNow;
            // 1: RBN meldet DA0WWA auf 80 m – neu, Leiste leuchtet
            spot.Invoke(w2, new object[] { "DA0WWA", 3528500L, now.AddSeconds(-15), "CW 18 dB 24 WPM CQ", "RBN" });
            spot.Invoke(w2, new object[] { "GB2WWA", 14032100L, now.AddMinutes(-3), "CW 9 dB 26 WPM CQ", "RBN" });
            tick.Invoke(w2, null); Run(0.5);
            Save(w2, dir, "wwa-1-neu");
            // 2: Klick auf die Leiste: Frequenz und Rufzeichen übernommen
            typeof(MainWindow).GetMethod("AwardGo", bf)!.Invoke(w2, new object[] { "DA0WWA", 3528500L });
            Run(2.5);
            tick.Invoke(w2, null); Run(0.3);
            Save(w2, dir, "wwa-2-klick");
            // 3: selbst gehört: SN3WWA ruft CQ im Decoder
            eng2.RxText.Enqueue("CQ CQ WWA DE SN3WWA SN3WWA WWA K\n");
            Run(2.5);
            tick.Invoke(w2, null); Run(0.3);
            Save(w2, dir, "wwa-3-gehoert");
            // 4: DA0WWA und SN3WWA heute auf 80 m geloggt, II1WWA auf 15 m neu gemeldet
            adif.Add(new LoggedQso("DA0WWA", "80m", now.AddMinutes(-1), ""));
            adif.Add(new LoggedQso("SN3WWA", "80m", now, ""));
            spot.Invoke(w2, new object[] { "II1WWA", 21025000L, now, "CW 21 dB 27 WPM CQ", "RBN" });
            tick.Invoke(w2, null); Run(0.5);
            Save(w2, dir, "wwa-4-naechste");
            // 5: Fenster „Liste ›“
            typeof(MainWindow).GetMethod("OpenAwardWindow", bf)!.Invoke(w2, null);
            Run(0.8);
            var aw2 = (Window)typeof(MainWindow).GetField("_awardWin", bf)!.GetValue(w2)!;
            Save(aw2, dir, "wwa-5-liste");
            aw2.Close();
            Run(0.3);
            // 6: alles Gemeldete heute schon gearbeitet
            adif.Add(new LoggedQso("II1WWA", "15m", now, ""));
            tick.Invoke(w2, null); Run(0.5);
            Save(w2, dir, "wwa-6-alles-gearbeitet");
            w2.Close();
            s.AwardPreview = false;
        }
        catch (Exception ex) { Console.WriteLine("  wwa-ablauf: " + ex); }
        // 0.9.12: DX-Alarm, Farben für gearbeitete Stationen, Vollbild-Knöpfe, Aufnahme öffnen
        try
        {
            s.AwardPreview = false; s.Call = ""; s.DxAlertRbn = false;
            // kleine SCP-Datei, damit das Beispielrufzeichen als bekannt gilt
            string scp5 = Path.Combine(Path.GetTempPath(), "cwkey-design.scp"), oldScp = s.ScpPath;
            File.WriteAllText(scp5, "DL1ABC\nPA7RA\nOE5CSP\n");
            s.ScpPath = scp5;
            s.DxAlertList = "3Y0K  Bouvet\nVP8*  Falkland\nZS6BKW\nDL0ABC  Clubstation";
            var w5 = new MainWindow(s) { Width = 1920, Height = 1040 };
            w5.Show();
            typeof(MainWindow).GetField("RigPreview", bf)!.SetValue(w5, true);
            Run(9);
            var eng5 = (Engine)typeof(MainWindow).GetField("_engine", bf)!.GetValue(w5)!;
            eng5.RxText.Enqueue("CQ CQ DE OE5CSP OE5CSP K\nOE5CSP DE PA7RA PA7RA K\nCQ CQ DE DL1ABC DL1ABC K\n");
            var dx = typeof(MainWindow).GetMethod("DxSpot", bf)!;
            var dxTick = typeof(MainWindow).GetMethod("DxTick", bf)!;
            var now5 = DateTime.UtcNow;
            dx.Invoke(w5, new object[] { "ZS6BKW", 14021000L, now5.AddMinutes(-6), "CW 7 dB 24 WPM CQ", "RBN" });
            dx.Invoke(w5, new object[] { "3Y0K", 3505000L, now5.AddSeconds(-20), "CW 12 dB 22 WPM CQ", "RBN" });
            typeof(MainWindow).GetField("FullPreview", bf)!.SetValue(w5, true);
            typeof(MainWindow).GetMethod("UpdateFullButtons", bf)!.Invoke(w5, null);
            Run(2.5);
            dxTick.Invoke(w5, null); Run(0.5);
            Save(w5, dir, "neu-vollbild");
            typeof(MainWindow).GetMethod("OpenDxWindow", bf)!.Invoke(w5, null);
            Run(0.8);
            var dw = (Window)typeof(MainWindow).GetField("_dxWin", bf)!.GetValue(w5)!;
            Save(dw, dir, "neu-dx-fenster");
            Save(w5, dir, "neu-dx-dunkel");
            dw.Close(); Run(0.5);
            var dim5 = (Border)typeof(MainWindow).GetField("_dim", bf)!.GetValue(w5)!;
            Console.WriteLine($"  dunkel nach DX-Alarm: {dim5.IsVisible} (soll False)");
            var cr5 = new CreditsWindow(); cr5.Show(); Run(0.5); Save(cr5, dir, "neu-info"); cr5.Close();
            // leere Wunschliste: Beispiel deutlich als Beispiel
            string? list5 = s.DxAlertList; s.DxAlertList = "";
            var empty5 = new DxWindow(s); empty5.Show(); Run(0.6);
            Save(empty5, dir, "neu-dx-leer"); empty5.Close(); s.DxAlertList = list5;
            // WWA-Liste und Aufnahme: dunkel, Auswahl schließt die Liste und macht wieder hell
            typeof(MainWindow).GetMethod("OpenAwardWindow", bf)!.Invoke(w5, null); Run(0.5);
            Console.Write($"  WWA-Liste dunkel: {dim5.IsVisible} (soll True)");
            var aw5 = (AwardWindow)typeof(MainWindow).GetField("_awardWin", bf)!.GetValue(w5)!;
            ((Action<AwardRow>)typeof(AwardWindow).GetField("RowChosen", bf)!.GetValue(aw5)!)(new AwardRow { Call = "DA0WWA", Hz = 3528500 }); Run(0.5);
            Console.WriteLine($", nach Auswahl: {dim5.IsVisible} (soll False), Fenster zu: {typeof(MainWindow).GetField("_awardWin", bf)!.GetValue(w5) == null} (soll True)");
            typeof(MainWindow).GetMethod("OpenRecording", bf)!.Invoke(w5, null); Run(0.5);
            Console.Write($"  Aufnahme dunkel: {dim5.IsVisible} (soll True)");
            ((Window)typeof(MainWindow).GetField("_recWin", bf)!.GetValue(w5)!).Close(); Run(0.5);
            Console.WriteLine($", danach: {dim5.IsVisible} (soll False)");
            w5.Width = 1536; w5.Height = 864;
            Run(1.5);
            Save(w5, dir, "neu-vollbild-1536");
            typeof(MainWindow).GetField("FullPreview", bf)!.SetValue(w5, false);
            w5.Width = 1366; w5.Height = 768;
            Run(1.5);
            Save(w5, dir, "neu-fenster-1366");
            w5.Width = 1120;
            Run(1.5);
            Save(w5, dir, "neu-fenster-1120");
            w5.Width = 1400; w5.Height = 820;
            Run(1); dxTick.Invoke(w5, null); Run(0.5);
            Save(w5, dir, "neu-fenster");
            // Update-Leiste und der Knopf danach
            typeof(MainWindow).GetField("_updateInfo", bf)!.SetValue(w5, new HfSunSdr.Update.UpdateInfo(new Version(0, 9, 15), "v0.9.15-ft991a", "https://github.com", "https://github.com", "CWKey-Setup.exe"));
            typeof(MainWindow).GetMethod("ShowUpdateBar", bf)!.Invoke(w5, new object[] { true });
            Run(1); Save(w5, dir, "neu-update");
            typeof(MainWindow).GetMethod("ShowUpdateBar", bf)!.Invoke(w5, new object[] { false });
            Run(1); Save(w5, dir, "neu-update-spaeter");
            // ⚙ › Anzeige: Auswahl sofort sichtbar, ohne Speichern zurück
            typeof(MainWindow).GetMethod("ToggleSettings", bf)!.Invoke(w5, null);
            var sp5 = (SettingsPanel)((Border)typeof(MainWindow).GetField("_settingsHost", bf)!.GetValue(w5)!).Child!;
            sp5.SelectPage("view"); Run(0.5);
            var combos5 = Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(sp5).OfType<ComboBox>().Where(c => c.ItemCount == 4).ToList();
            combos5[0].SelectedIndex = 1; combos5[1].SelectedIndex = 3;
            Run(1.5); Save(w5, dir, "neu-anzeige-sofort");
            Console.WriteLine($"  sofort: {s.FreqLook}/{s.MeterLook} (soll 1/3)");
            typeof(MainWindow).GetMethod("ToggleSettings", bf)!.Invoke(w5, null);
            Run(1); Console.WriteLine($"  verworfen: {s.FreqLook}/{s.MeterLook} (soll 0/0), Instrument {((SMeter)typeof(MainWindow).GetField("_sMeter", bf)!.GetValue(w5)!).Look}");
            // Logbuch offen: Hauptfenster dunkel
            typeof(MainWindow).GetMethod("OpenLogbook", bf, Type.EmptyTypes)!.Invoke(w5, null);
            Run(1); Save(w5, dir, "neu-logbuch-dunkel");
            ((Window)typeof(MainWindow).GetField("_logbook", bf)!.GetValue(w5)!).Close();
            Run(1); Console.WriteLine($"  dunkel nach Schließen: {((Border)typeof(MainWindow).GetField("_dim", bf)!.GetValue(w5)!).IsVisible} (soll False)");
            var eng = eng5;
            string wav = Path.Combine(Path.GetTempPath(), "rx-20261226-1405-3540.00kHz.wav");
            var a1 = new HfSunSdr.Morse.MorseSynth { Wpm = 22, PitchHz = 700, SnrDb = 18, Seed = 3 }.Generate("CQ CQ DE DL1ABC DL1ABC K");
            var a2 = new HfSunSdr.Morse.MorseSynth { Wpm = 18, PitchHz = 1040, Amplitude = 0.15, Seed = 5 }.Generate("DL1ABC DE PA7RA PA7RA KN");
            var mix = new float[a1.Length + a2.Length + 60000];
            for (int i = 0; i < a1.Length; i++) mix[i] += a1[i];
            for (int i = 0; i < a2.Length; i++) mix[i + a1.Length / 2] += a2[i];
            var a3 = new HfSunSdr.Morse.MorseSynth { Wpm = 22, PitchHz = 700, SnrDb = 18, Seed = 9 }.Generate("PA7RA DE DL1ABC R");
            for (int i = 0; i < a3.Length && i + a1.Length + 60000 < mix.Length; i++) mix[i + a1.Length + 60000] += a3[i];
            HfSunSdr.Dsp.WavFile.WriteMono16(wav, mix, 8000);
            var rw = new RecordingWindow(eng, "DA6NEL");
            rw.Show();
            var job = rw.OpenAsync(wav);
            for (int i = 0; i < 90 && !job.IsCompleted; i++) Run(1);
            Save(rw, dir, "neu-aufnahme");
            rw.Close(); w5.Close();
            s.DxAlertList = ""; s.ScpPath = oldScp;
        }
        catch (Exception ex) { Console.WriteLine("  neu 0.9.12: " + ex); }
        // 0.9.11: „Schon gearbeitet“ als roter Balken
        try
        {
            var asst = (QsoAssistant)typeof(MainWindow).GetField("_assist", bf)!.GetValue(w)!;
            asst.SetCall("DM3A", "DL · EU", false, new[] { "80 m", "80 m", "40 m" }, "80 m", "Fed. Rep. of Germany", new DateTime(2026, 11, 14, 18, 42, 0, DateTimeKind.Utc), "40 m");
            asst.Fill(FieldSource.Log, "DIETER", "LEIPZIG", "JO61EI"); asst.SetWay("85 km · 311°");
            Run(0.6);
            Save(w, dir, "gearbeitet");
            asst.SetCall("DL1ABC", "DL · EU", false, Array.Empty<string>(), "80 m", "Fed. Rep. of Germany"); asst.SetWay("≈ 231 km · 275°");
            // Angaben aus dem Beispieltext wie beim Empfang
            ((System.Text.StringBuilder)typeof(MainWindow).GetField("_qsoText", bf)!.GetValue(w)!).Clear().Append("DA6NEL DE DL1ABC R TNX FER CALL UR RST 579 579 NAME PETER PETER QTH DRESDEN HW? ");
            typeof(MainWindow).GetMethod("AutoFillFromText", bf)!.Invoke(w, null);
        }
        catch (Exception ex) { Console.WriteLine("  gearbeitet: " + ex.Message); }
        // 0.9.8: Buchstaben mit Punkt/Strich unter dem Wasserfall (der Decoder ist headless zu langsam, also vorgeben)
        InjectLetters(w, "CQ CQ DE DL1ABC DL1ABC K");
        Run(0.3);
        Save(w, dir, "main");
        // Nachtthema: Kopfbereich beim Senden (S-Meter zeigt Leistung, SWR, ALC) und Popup „Letzte QSOs“
        typeof(MainWindow).GetField("MeterTxPreview", bf)!.SetValue(w, true);
        w.Width = 1920;
        Run(1);
        Save(w, dir, "main-meter-senden");
        typeof(MainWindow).GetField("MeterTxPreview", bf)!.SetValue(w, false);
        // Entwurf: drei Looks des S-Meters, Empfang und Senden
        try
        {
            var meter = (SMeter)typeof(MainWindow).GetField("_sMeter", bf)!.GetValue(w)!;
            foreach (var look in new[] { MeterLook.Standard, MeterLook.Zeiger, MeterLook.Lcd, MeterLook.Flach })
            {
                meter.Look = look;
                foreach (var tx in new[] { false, true })
                {
                    typeof(MainWindow).GetField("MeterTxPreview", bf)!.SetValue(w, tx);
                    meter.InvalidateVisual();
                    Run(1.2);
                    Save(w, dir, $"meter-{look.ToString().ToLowerInvariant()}-{(tx ? "tx" : "rx")}");
                }
            }
            meter.Look = MeterLook.Standard;
            typeof(MainWindow).GetField("MeterTxPreview", bf)!.SetValue(w, false);
            var apply = typeof(MainWindow).GetMethod("ApplyFreqLook", bf)!;
            var fd = (FreqDisplay)typeof(MainWindow).GetField("_freqBig", bf)!.GetValue(w)!;
            fd.TuneStep = 1000;
            foreach (var fl in new[] { FreqLook.NachtGlas, FreqLook.BernsteinLcd, FreqLook.BernsteinVfd, FreqLook.HellLcd })
            {
                apply.Invoke(w, new object[] { fl });
                meter.Look = fl == FreqLook.BernsteinLcd ? MeterLook.Zeiger : fl == FreqLook.BernsteinVfd ? MeterLook.Lcd : MeterLook.Standard;
                meter.InvalidateVisual();
                Run(1.2);
                Save(w, dir, $"freq-{fl.ToString().ToLowerInvariant()}");
            }
            // Display in allen Zuständen und Stilen
            var lp = typeof(MainWindow).GetField("LcdPreview", bf)!;
            foreach (var md in new[] { LcdMode.Offline, LcdMode.Connecting, LcdMode.Rx, LcdMode.Tx })
                foreach (var fl in new[] { FreqLook.NachtGlas, FreqLook.BernsteinLcd, FreqLook.BernsteinVfd, FreqLook.HellLcd })
                {
                    fd.TuneStep = 100;
                    lp.SetValue(w, (LcdMode?)md); apply.Invoke(w, new object[] { fl });
                    Run(0.6);
                    Save(w, dir, $"lcd-{md}-{fl}".ToLowerInvariant());
                }
            lp.SetValue(w, null);
            // Vorschlag A beim Senden: Bernstein-LCD + Zeiger
            apply.Invoke(w, new object[] { FreqLook.BernsteinLcd });
            meter.Look = MeterLook.Zeiger;
            typeof(MainWindow).GetField("MeterTxPreview", bf)!.SetValue(w, true); lp.SetValue(w, (LcdMode?)LcdMode.Tx);
            Run(1.2);
            Save(w, dir, "freq-bernsteinlcd-tx");
            typeof(MainWindow).GetField("MeterTxPreview", bf)!.SetValue(w, false); lp.SetValue(w, null);
            apply.Invoke(w, new object[] { FreqLook.NachtGlas });
            meter.Look = MeterLook.Standard; fd.TuneStep = 100;
        }
        catch (Exception ex) { Console.WriteLine("  meter: " + ex.Message); }
        w.Width = 1400;
        Run(0.5);
        var assist = typeof(MainWindow).GetField("_assist", bf)!.GetValue(w)!;
        var recentLink = (Button)assist.GetType().GetField("_recentLink", bf)!.GetValue(assist)!;
        recentLink.Flyout!.ShowAt(recentLink);
        Run(1);
        Save(w, dir, "letzte-qsos-popup");
        recentLink.Flyout!.Hide();
        // 0.9.7: Geräteleiste in der Kopfzeile (Full HD) und in eigener Zeile (schmaler)
        typeof(MainWindow).GetField("RigPreview", bf)!.SetValue(w, true);
        typeof(MainWindow).GetMethod("UpdateRigBar", bf)!.Invoke(w, null);
        w.Width = 1920; w.Height = 1040;
        Run(1);
        Save(w, dir, "v097-1920");
        // 0.9.8: RF-GAIN-Regler aufgeklappt
        try
        {
            var rfBtn = (Button)typeof(MainWindow).GetField("_rfBtn", bf)!.GetValue(w)!;
            rfBtn.Flyout!.ShowAt(rfBtn);
            Run(1);
            Save(w, dir, "rf-gain");
            rfBtn.Flyout.Hide();
            Run(0.5);
        }
        catch (Exception ex) { Console.WriteLine("  rf-gain: " + ex.Message); }
        // wie bei DA6NEL: 1920 × 1080 mit 130 % Zoom (Strg + Mausrad)
        try
        {
            var st = (AppSettings)typeof(MainWindow).GetField("_s", bf)!.GetValue(w)!;
            st.UiScale = 1.3;
            typeof(MainWindow).GetMethod("ApplyZoom", bf)!.Invoke(w, null);
            w.Width = 1920; w.Height = 1040;
            Run(1);
            typeof(MainWindow).GetMethod("FitWidth", bf)!.Invoke(w, null);
            Run(1);
            Save(w, dir, "echt-1920-zoom130");
            try
            {
                var sb = (Button)typeof(MainWindow).GetField("_shiftBtn", bf)!.GetValue(w)!;
                sb.Flyout!.ShowAt(sb); Run(1);
                Save(w, dir, "filter-shift");
                sb.Flyout.Hide(); Run(0.5);
            }
            catch (Exception ex) { Console.WriteLine("  filter-shift: " + ex.Message); }
            // 0.9.10: Knopfreihe oben rechts muss immer ganz zu sehen sein (Statuszeile wie am FT-991A)
            try
            {
                var stat = (TextBlock)typeof(MainWindow).GetField("_status", bf)!.GetValue(w)!;
                stat.Text = "FT-991A · CAT COM5 38400 · CW";
                foreach (var (sc, wd, name) in new[] { (1.3, 1920, "kopf-1920-130"), (1.5, 1920, "kopf-1920-150"), (1.3, 1300, "kopf-1300-130"), (1.0, 1920, "kopf-1920-100") })
                {
                    st.UiScale = sc;
                    typeof(MainWindow).GetMethod("ApplyZoom", bf)!.Invoke(w, null);
                    w.Width = wd; w.Height = 1040;
                    Run(1);
                    typeof(MainWindow).GetMethod("FitWidth", bf)!.Invoke(w, null);
                    Run(1);
                    Save(w, dir, name);
                }
                typeof(MainWindow).GetMethod("ToggleSettings", bf)!.Invoke(w, null);
                Run(1);
                Save(w, dir, "einstellungen-offen-1920-130");
                typeof(MainWindow).GetMethod("ToggleSettings", bf)!.Invoke(w, null);
                Run(0.5);
            }
            catch (Exception ex) { Console.WriteLine("  kopf: " + ex.Message); }
            st.UiScale = 1;
            typeof(MainWindow).GetMethod("ApplyZoom", bf)!.Invoke(w, null);
        }
        catch (Exception ex) { Console.WriteLine("  zoom130: " + ex.Message); }
        w.Width = 1400; w.Height = 820;
        Run(1);
        Save(w, dir, "v097-1400");
        typeof(MainWindow).GetField("RigPreview", bf)!.SetValue(w, false);
        typeof(MainWindow).GetMethod("UpdateRigBar", bf)!.Invoke(w, null);
        // Senden: Makro F6 (Rapport), Bild mitten im Text
        s.Call = "DL1ABC";   // sonst steht im Makro das Rufzeichen aus den anderen Fenstern (gemeinsame Einstellungen)
        typeof(MainWindow).GetMethod("SendMacro", bf)!.Invoke(w, new object[] { 5 });
        Run(3.5);
        Save(w, dir, "main-senden");
        typeof(MainWindow).GetMethod("StopTx", bf)!.Invoke(w, null);
        ClearEcho(w);
        // Einstellungen wie mit dem FT-991A (nur für das Bild, die Verbindung bleibt)
        var (radio, catPort) = (s.Radio, s.YaesuCatPort);
        s.Radio = "ft991"; s.YaesuCatPort = "COM5";
        typeof(MainWindow).GetMethod("ToggleSettings", bf)!.Invoke(w, null);
        Save(w, dir, "main-settings");
        typeof(MainWindow).GetMethod("ToggleSettings", bf)!.Invoke(w, null);
        s.Radio = radio; s.YaesuCatPort = catPort;
        // Makro-Schnellbearbeitung: Stift in F5 (Antwort), Fenster über der Taste
        ((TextBox)typeof(MainWindow).GetField("_call", bf)!.GetValue(w)!).Text = "DL1ABC";
        Run(0.5);
        typeof(MainWindow).GetMethod("OpenMacroEditor", bf)!.Invoke(w, new object[] { 4 });
        Run(1);
        Save(w, dir, "main-makro-stift");
        typeof(MainWindow).GetMethod("CloseMacroEditor", bf)!.Invoke(w, null);
        Run(0.5);
        // CQ-Automatik auf F1: senden, Pause mit Balken, Antwort
        s.CqStopOnAnswer = false; s.CqPauseS = 8;
        typeof(MainWindow).GetMethod("StartCq", bf)!.Invoke(w, null);
        Run(2);
        Save(w, dir, "main-cq-senden");
        for (int k = 0; k < 40 && ((HfSunSdr.Morse.CqRepeat)typeof(MainWindow).GetField("_cq", bf)!.GetValue(w)!).Current != HfSunSdr.Morse.CqRepeat.Phase.Waiting; k++) Run(0.5);
        Run(3);
        Save(w, dir, "main-cq");
        var cq = (HfSunSdr.Morse.CqRepeat)typeof(MainWindow).GetField("_cq", bf)!.GetValue(w)!;
        cq.StopOnAnswer = true;
        engine.RxText.Enqueue("DA6NEL DE PA7RA PA7RA K\n");
        FixText(w, qsoText + "DA6NEL DE PA7RA PA7RA K\n");
        Run(1.5);
        Save(w, dir, "main-cq-antwort");
        typeof(MainWindow).GetMethod("StopTx", bf)!.Invoke(w, null);
        ClearEcho(w);
        typeof(MainWindow).GetMethod("ToggleSettings", bf)!.Invoke(w, null);
        // Ebene 3 · Contest: lila Leiste, Austausch aus dem Text, ein QSO geloggt
        // der DARC 10m-Contest läuft auf 10 m: auf 28,040 MHz (CW, auch mit Klasse E erlaubt)
        sim.Text = "DA6NEL DE DL1ABC 5NN 088 R01 R01";   // gilt ab dem Frequenzwechsel
        _ = engine.Tci!.SetFreqAAsync(28_040_000);
        sim.PitchHz += 28_040_000 - 3_540_000;   // das simulierte Signal bleibt auf dem Pitch
        Run(1.5);
        s.ContestFile = Path.Combine(Path.GetTempPath(), $"cwkey-contest-{Guid.NewGuid():N}.adi");
        s.MyDok = "S55"; s.ContestNr = 41; s.ContestBand = "10M";
        typeof(MainWindow).GetMethod("ToggleSettings", bf)!.Invoke(w, null);
        typeof(MainWindow).GetMethod("SetBank", bf)!.Invoke(w, new object[] { 2 });
        ((TextBox)typeof(MainWindow).GetField("_call", bf)!.GetValue(w)!).Text = "OK2PVF";
        engine.RxText.Enqueue("TEST DA6NEL DE OK2PVF OK2PVF\nDA6NEL 5NN 117 TU\n");
        Run(2);
        typeof(MainWindow).GetMethod("LogQso", bf)!.Invoke(w, null);
        Run(0.5);
        ((TextBox)typeof(MainWindow).GetField("_call", bf)!.GetValue(w)!).Text = "DL1ABC";
        engine.RxText.Enqueue("DA6NEL DE DL1ABC 5NN 088 R01 R01\n");
        FixText(w, "TEST DA6NEL DE OK2PVF OK2PVF\nDA6NEL 5NN 117 TU\nDA6NEL DE DL1ABC 5NN 088 R01 R01\n");
        Run(2);
        Save(w, dir, "main-contest");
        // F10: verwerfen, Nummer bleibt; dann F9 für DL1ABC
        typeof(MainWindow).GetMethod("ContestDiscard", bf)!.Invoke(w, null);
        Run(0.5);
        ((TextBox)typeof(MainWindow).GetField("_call", bf)!.GetValue(w)!).Text = "DL1ABC";
        engine.RxText.Enqueue("DA6NEL DE DL1ABC 5NN 088 R01 R01\n");
        Run(1.5);
        typeof(MainWindow).GetMethod("ContestLogNext", bf)!.Invoke(w, null);
        Run(1);
        Save(w, dir, "main-contest-f9");
        // 0.9.10-test2: eigene Sendung in eigener Zeile (Bernstein, „›“), ✕ vor der TX-Zeile, F9/F10 im Makro-Stil
        try
        {
            // das simulierte Signal passend zum Text: neu erzeugt wird es bei geänderter Frequenz
            sim.Text = "OK2XYZ OK2XYZ OK2XYZ"; sim.Frequency += 1;
            Run(11);
            var rxb = (System.Text.StringBuilder)typeof(MainWindow).GetField("_rxText", bf)!.GetValue(w)!;
            rxb.Clear();
            const string contestText = "\u0001CQ TEST DA6NEL CQ TEST DA6NEL\u0002\nDL1ABC DL1ABC\n\u0001DL1ABC 5NN 028\u0002\nR 5NN 014 TU\n\u0001TU DA6NEL TEST\u0002\nOK2XYZ\n";
            rxb.Append(contestText);
            FixText(w, contestText);
            typeof(MainWindow).GetMethod("RenderRx", bf)!.Invoke(w, null);
            var ech = (System.Text.StringBuilder)typeof(MainWindow).GetField("_echoText", bf)!.GetValue(w)!;
            ech.Clear(); ech.Append("CQ TEST DA6NEL CQ TEST DA6NEL DL1ABC 5NN 028 TU DA6NEL TEST");
            ((TextBlock)typeof(MainWindow).GetField("_echo", bf)!.GetValue(w)!).Text = "TX › " + ech;
            ((Control)typeof(MainWindow).GetField("_echoClear", bf)!.GetValue(w)!).IsVisible = true;
            ((TextBox)typeof(MainWindow).GetField("_call", bf)!.GetValue(w)!).Text = "OK2XYZ";
            Run(1.5);
            Save(w, dir, "contest-eigene-zeilen");
            var nb = (Control)typeof(MainWindow).GetField("_rxNew", bf)!.GetValue(w)!;
            nb.IsVisible = true; Run(0.5);
            Save(w, dir, "dekodiert-neuer-text");
            nb.IsVisible = false;
        }
        catch (Exception ex) { Console.WriteLine("  eigene: " + ex.Message); }
        var clog = HfSunSdr.Logging.ContestLog.Load(s.ContestFile);
        s.ContestFrom = DateTime.UtcNow.AddMinutes(-1).ToString("yyyy-MM-dd HH:mm");
        var cw = new ContestLogWindow(s, clog);
        cw.Show();
        Save(cw, dir, "contest-log");
        typeof(ContestLogWindow).GetField("_editing", bf)!.SetValue(cw, clog.Qsos[^1]);
        typeof(ContestLogWindow).GetMethod("Fill", bf)!.Invoke(cw, null);
        Save(cw, dir, "contest-log-edit");
        cw.Close();
        typeof(MainWindow).GetMethod("ToggleSettings", bf)!.Invoke(w, null);

        // schmales Fenster: Band, Uhr und Assistent treten zurück
        w.Width = 900; w.Height = 600;
        typeof(MainWindow).GetMethod("ToggleSettings", bf)!.Invoke(w, null);
        Save(w, dir, "main-schmal");
        typeof(MainWindow).GetMethod("ToggleSettings", bf)!.Invoke(w, null);

        // 0.9.7: Logbuch-Fenster und „Export prüfen“
        var lw = new LogbookWindow(s, s.LogFile, () => { }, _ => { });
        lw.Show();
        Save(lw, dir, "logbuch");
        var book = HfSunSdr.Logging.LogBook.Load(s.LogFile);
        var ew = new ExportCheckWindow(s, book.Entries, s.LogFile, lw);
        ew.Show();
        Save(ew, dir, "export-pruefen");
        ew.Close(); lw.Close();
        // Einstellungen offen: Hauptbereich abgedunkelt (volle Breite)
        w.Width = 1400; w.Height = 820;
        typeof(MainWindow).GetMethod("ToggleSettings", bf)!.Invoke(w, null);
        Save(w, dir, "main-settings-097");
    }

    /// <summary>Buchstaben gleichmäßig über die sichtbaren Sekunden des Wasserfalls verteilen.</summary>
    private static void InjectLetters(MainWindow w, string text)
    {
        var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var wf = (HWaterfall)typeof(MainWindow).GetField("_wf", bf)!.GetValue(w)!;
        var times = (double[])typeof(HWaterfall).GetField("_times", bf)!.GetValue(wf)!;
        int head = (int)typeof(HWaterfall).GetField("_head", bf)!.GetValue(wf)!;
        double now = times[(head - 1 + times.Length) % times.Length];
        double span = wf.Seconds * 0.92;
        var list = new System.Collections.Generic.List<HfSunSdr.Dsp.DeepCwChar>();
        for (int i = 0; i < text.Length; i++)
            if (text[i] != ' ') list.Add(new HfSunSdr.Dsp.DeepCwChar(text[i].ToString(), now - span + span * (i + 0.5) / text.Length));
        wf.ClearChars();
        wf.AddChars(list);
        wf.InvalidateVisual();
    }

    /// <summary>Kleines ADIF-Logbuch auf 80 m und 10 m, eins davon mit Fehlern (für „Export prüfen“).</summary>
    private static string WriteSampleLog()
    {
        string p = Path.Combine(Path.GetTempPath(), $"cwkey-design-{Guid.NewGuid():N}.adi");
        var day = DateTime.UtcNow.Date;
        var rows = new (string call, int h, int m, string band, string f, string rs, string rr, string name, string qth)[]
        {
            ("OE5CSP", 18, 5, "80m", "3.540", "599", "589", "CHRIS", "SALZBURG"),
            ("OK1DOY", 16, 50, "80m", "3.552", "579", "599", "JIRI", ""),
            ("IU2QBW", 16, 59, "80m", "3.538", "599", "599", "MARCO", "MILANO"),
            ("DL4LE", 16, 29, "80m", "3.545", "599", "579", "UWE", "LEIPZIG"),
            ("DF4BV", 16, 7, "80m", "3.549", "599", "", "", ""),
            ("SM6CVX", 15, 9, "10m", "28.040", "599", "599", "LARS", ""),
            ("DL1AB?", 14, 40, "80m", "3.541", "599", "559", "", ""),
            ("PA7RA", 13, 20, "10m", "28.036", "599", "599", "RIEN", ""),
        };
        var sb = new System.Text.StringBuilder("CWKey design sample\n<EOH>\n");
        string F(string k, string v) => v.Length == 0 ? "" : $"<{k}:{v.Length}>{v} ";
        foreach (var r in rows)
            sb.Append(F("CALL", r.call)).Append(F("QSO_DATE", day.ToString("yyyyMMdd"))).Append(F("TIME_ON", $"{r.h:00}{r.m:00}00"))
              .Append(F("BAND", r.band)).Append(F("FREQ", r.f)).Append(F("MODE", "CW")).Append(F("RST_SENT", r.rs)).Append(F("RST_RCVD", r.rr))
              .Append(F("NAME", r.name)).Append(F("QTH", r.qth)).Append("<EOR>\n");
        File.WriteAllText(p, sb.ToString());
        return p;
    }
}
