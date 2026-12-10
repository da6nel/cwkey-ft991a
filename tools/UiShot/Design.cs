// Bildschirmfotos für die Gestaltung (FT-991A-Fassung): UiShot design <ordner>
// Hauptfenster mit simulierter Radio, Einstellungen (jeder Bereich), Infoleiste in drei Zuständen.
using System;
using System.IO;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Threading;
using HfSunSdr;
using HfSunSdr.App;
using HfSunSdr.Settings;
using HfSunSdr.Tci;

public static class Design
{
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
        w.CaptureRenderedFrame()?.Save(Path.Combine(dir, name + ".png"));
        Console.WriteLine("  " + name);
    }

    private static AppSettings Yaesu() => new()
    {
        Radio = "ft991", YaesuLink = 0, YaesuCatPort = "COM5", YaesuBaud = 38400, YaesuKeying = 3, YaesuAutoCw = 2,
        MyCall = "DA6NEL", Name = "DANIEL", QrzOn = true, ClubLogOn = true, ClubLogEmail = "da6nel@example.org", ClubLogCall = "DA6NEL",
        CheckUpdates = false, UiScale = 1, Language = "de",
    };

    public static void Make(string dir)
    {
        Directory.CreateDirectory(dir);
        Lang.German = true; Lang.English = true;
        AppBuilder.Configure<App>().UseSkia().WithInterFont().UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false }).SetupWithoutStarting();

        // Einstellungen: jeder Bereich für sich
        var ss = Yaesu();
        ss.LocalizeMacroNames();
        var panel = new SettingsPanel(ss);
        var pw = new Window { Width = 600, Height = 980, Content = panel };
        pw.Show();
        foreach (var k in new[] { "radio", "op", "macro", "log", "dec", "view", "sk", "sys" })
        {
            panel.SelectPage(k);
            Save(pw, dir, "settings-" + k);
        }
        pw.Close();

        // Infoleiste: alles gut, Fehler, nur Datei
        var bar = new LogInfoBar();
        var bw = new Window { Width = 1100, Height = 70, Content = new Border { Background = Theme.B(Theme.Bg), Padding = new Thickness(8), Child = bar } };
        bw.Show();
        bar.Start("OK2IT", "80 m · CW · 18:52 UTC");
        _ = bar.RunAsync("QRZ.com", () => Task.FromResult((true, "hochgeladen")));
        _ = bar.RunAsync("Club Log", () => Task.FromResult((true, "hochgeladen")));
        bar.Finish();
        Save(bw, dir, "infobar-ok");
        bar.Start("VK2BJ", "80 m · CW · 19:05 UTC");
        _ = bar.RunAsync("Log4OM", () => Task.FromResult((true, "gesendet (UDP 2237)")));
        _ = bar.RunAsync("QRZ.com", () => Task.FromResult((false, "Duplikat")));
        _ = bar.RunAsync("Club Log", () => Task.FromResult((false, "Anmeldung abgelehnt – Zugangsdaten in ⚙ prüfen")));
        bar.Finish();
        Save(bw, dir, "infobar-error");
        bw.Close();

        // Hauptfenster mit simulierter Radio, dann mit offener Seitenleiste
        int port = 40779;
        using var sim = new TciSimulator(port) { Text = "CQ CQ DE OK2IT OK2IT K", Wpm = 22, PitchHz = 700, SnrDb = 16 };
        sim.Start();
        var s = new AppSettings { TciPort = port, MyCall = "DA6NEL", Name = "DANIEL", IqRate = 48000, CheckUpdates = false, UiScale = 1, WinW = 1400, WinH = 820, WaterfallHeight = 150, Language = "de" };
        s.LocalizeMacroNames();
        var w = new MainWindow(s);
        w.Show();
        Run(10);
        Save(w, dir, "main");
        typeof(MainWindow).GetMethod("ToggleSettings", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.Invoke(w, null);
        Save(w, dir, "main-settings");
    }
}
