// Schermate per il manuale (italiano e inglese): UiShot manual <cartella> <it|en>
using System;
using System.IO;
using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Threading;
using HfSunSdr;
using HfSunSdr.App;
using HfSunSdr.Settings;
using HfSunSdr.Tci;

public static class Manual
{
    private const BindingFlags Bf = BindingFlags.NonPublic | BindingFlags.Instance;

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
        Run(0.4);
        w.CaptureRenderedFrame()?.Save(Path.Combine(dir, name + ".png"));
        Console.WriteLine("  " + name);
    }

    private static T F<T>(object o, string field) => (T)o.GetType().GetField(field, Bf)!.GetValue(o)!;

    private static string WriteScp()
    {
        string p = Path.Combine(Path.GetTempPath(), "sunkey-manual-MASTER.SCP");
        File.WriteAllLines(p, new[] { "IK0ABC", "OH2BH", "DL1XYZ", "EA4ZZ", "F5XX", "I0JX" });
        return p;
    }

    public static void Make(string dir, string lang)
    {
        Directory.CreateDirectory(dir);
        Lang.English = lang == "en";
        int port = 40778;
        using var sim = new TciSimulator(port) { Text = "CQ CQ DE IK0ABC IK0ABC K", Wpm = 24, PitchHz = 640, SnrDb = 16 };
        sim.Start();
        AppBuilder.Configure<App>().UseSkia().UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false }).SetupWithoutStarting();
        var cl = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 7398);
        cl.Start();
        _ = System.Threading.Tasks.Task.Run(async () =>
        {
            using var c = await cl.AcceptTcpClientAsync();
            var st = c.GetStream();
            await st.WriteAsync(System.Text.Encoding.ASCII.GetBytes("login: "));
            await st.ReadAsync(new byte[64]);
            foreach (var (f, call) in new[] { ("7024.7", "OH2BH"), ("7025.3", "K1ABC"), ("7025.5", "EA8XX"), ("7024.5", "DL1AA"), ("7035.0", "VK2ZZ"), ("7018.8", "DL1XYZ"), ("7027.3", "I0JX") })
                await st.WriteAsync(System.Text.Encoding.ASCII.GetBytes($"DX de IK0XYZ:   {f}  {call}   CQ   0930Z\r\n"));
            await System.Threading.Tasks.Task.Delay(120000);
        });
        var s = new AppSettings
        {
            TciPort = port, MyCall = "IZ0JNY", Name = "IVAN", IqRate = 48000, ClusterHost = "127.0.0.1", ClusterPort = 7398,
            ScpPath = WriteScp(), WinW = 900, WinH = 600, WaterfallHeight = 150, XitOn = true, XitHz = 20, CheckUpdates = false, UiScale = 1,
        };
        s.LocalizeMacroNames();
        var w = new MainWindow(s);
        w.Show();
        Run(14);
        Console.WriteLine($"  sim: A={sim.Frequency} B={sim.FrequencyB} split={sim.Split}");
        Save(w, dir, "decode");

        // doppio clic su un nominativo valido e su una parola qualunque
        var rx = F<SelectableTextBlock>(w, "_rx");
        string txt = rx.Inlines!.Text ?? "";
        foreach (var (word, name) in new[] { ("IK0ABC", "dclick-ok"), ("CQ", "dclick-no") })
        {
            int at = txt.LastIndexOf(word, StringComparison.Ordinal);
            if (at < 0) continue;
            rx.SelectionStart = at + 1; rx.SelectionEnd = at + 2;
            typeof(MainWindow).GetMethod("PickCall", Bf)!.Invoke(w, null);
            Save(w, dir, name);
        }
        // clic semplice su un nominativo arancione (del database): va nella casella
        F<TextBox>(w, "_call").Text = "";
        int o = txt.IndexOf("IK0ABC", StringComparison.Ordinal);
        if (o >= 0)
        {
            rx.SelectionStart = rx.SelectionEnd = o + 2;
            typeof(MainWindow).GetMethod("PickScpCall", Bf)!.Invoke(w, null);
            Console.WriteLine("  scp click -> " + F<TextBox>(w, "_call").Text);
            Save(w, dir, "scp-click");
        }

        // skimmer
        typeof(MainWindow).GetMethod("ShowTab", Bf)!.Invoke(w, new object[] { 1 });
        Run(24);
        Save(w, dir, "skimmer");
        var rows = (System.Collections.Generic.IEnumerable<SkimmerRow>)typeof(MainWindow).GetField("_rows", Bf)!.GetValue(w)!;
        SkimmerRow? pick = null;
        foreach (var r in rows) if (pick == null || (pick.Call == "" && r.Call != "")) pick = r;
        if (pick != null)
        {
            typeof(MainWindow).GetMethod("OpenFromSkimmer", Bf)!.Invoke(w, new object[] { pick });
            int before = System.Linq.Enumerable.Count(sim.Received);
            Run(6);
            Save(w, dir, "from-skimmer");
            Run(10);
            Console.WriteLine($"  skimmer in decodifica: on={F<Engine>(w, "_engine").SkimmerOn}, comandi spot dopo il passaggio: {System.Linq.Enumerable.Count(System.Linq.Enumerable.Skip(sim.Received, before), r => r.StartsWith("spot:", StringComparison.Ordinal))}");
        }

        // macro: primo banco e, con Maiusc, secondo banco
        typeof(MainWindow).GetMethod("ShowTab", Bf)!.Invoke(w, new object[] { 2 });
        Save(w, dir, "macro");
        typeof(MainWindow).GetMethod("SetShiftBank", Bf)!.Invoke(w, new object[] { true });
        Save(w, dir, "macro-shift");
        typeof(MainWindow).GetMethod("SetShiftBank", Bf)!.Invoke(w, new object[] { false });
        typeof(MainWindow).GetMethod("ShowTab", Bf)!.Invoke(w, new object[] { 0 });

        // aspetto del testo (⚙ › Aspetto del testo): caratteri grandi e colore ambra
        if (typeof(MainWindow).GetMethod("ApplyLook", Bf) is { } look)
        {
            s.DecodeFontSize = 26; s.MacroFontSize = 15; s.TextColor = 0xFFFFB000;
            look.Invoke(w, null);
            Save(w, dir, "look-big");
            s.DecodeFontSize = 15; s.MacroFontSize = 11; s.TextColor = 0xFFFFFFFF;
            look.Invoke(w, null);
        }

        // Einstellungen: jeder Bereich der Seitenleiste
        var panel = new SettingsPanel(s);
        var set = new Window { Width = 600, Height = 900, Content = panel };
        set.Show();
        int part = 1;
        foreach (var k in new[] { "radio", "op", "macro", "log", "dec", "view", "sk", "sys" })
        {
            panel.SelectPage(k);
            Save(set, dir, $"settings-{part++}");
        }
        set.Close();

        var cr = new CreditsWindow();
        cr.Show();
        Save(cr, dir, "credits");
        cr.Close();

        var q = new HfSunSdr.Logging.Qso
        {
            Call = "IK0ABC", FrequencyHz = 7_025_000, RstSent = "599", RstRcvd = "579", Name = "MARIO", StationCall = "IZ0JNY",
            StartUtc = DateTime.UtcNow.AddMinutes(-3), EndUtc = DateTime.UtcNow,
        };
        var qw = new QsoWindow(q);
        qw.Show();
        Save(qw, dir, "logqso");
        qw.Close();
        // prova di «>» e «<» nelle macro: la velocità cambia a pezzi e torna a quella di base
        typeof(MainWindow).GetMethod("SendText", Bf)!.Invoke(w, new object[] { "5NN >TU<" });
        Run(4);
        foreach (var r in sim.Received) if (r.StartsWith("cw_macros", StringComparison.Ordinal) || r.StartsWith("spot", StringComparison.Ordinal)) Console.WriteLine("  sim: " + r);
        Console.WriteLine("ok " + lang);
        Environment.Exit(0);
    }
}
