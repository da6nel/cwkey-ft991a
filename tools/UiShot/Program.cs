// Schermate della finestra con la radio simulata (Avalonia headless), per la documentazione e le verifiche.
using System;
using System.Diagnostics;
using Avalonia;
using Avalonia.Headless;
using Avalonia.Threading;
using HfSunSdr.App;
using HfSunSdr.Settings;
using HfSunSdr.Tci;

public static class Shot
{
    public static void Main(string[] args)
    {
        if (args.Length >= 3 && args[0] == "manual") { Manual.Make(args[1], args[2]); return; }
        if (args.Length >= 2 && args[0] == "design") { Design.Make(args[1]); return; }
        if (args.Length >= 2 && args[0] == "erklaer") { Design.MakeErklaer(args[1]); return; }
        if (args.Length >= 3 && args[0] == "film") { Design.MakeFilm(args[1], args[2]); return; }
        string outDir = args.Length > 0 ? args[0] : ".";
        int port = 40777;
        double snr = args.Length > 1 ? double.Parse(args[1], System.Globalization.CultureInfo.InvariantCulture) : 14;
        using var sim = new TciSimulator(port) { Text = "CQ CQ DE IK0ABC IK0ABC K", Wpm = 24, PitchHz = 640, SnrDb = snr };
        sim.Start();
        AppBuilder.Configure<App>().UseSkia().UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false }).SetupWithoutStarting();
        // un piccolo DX cluster finto con qualche spot vicino alla frequenza del simulatore
        var cl = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 7399);
        cl.Start();
        _ = System.Threading.Tasks.Task.Run(async () =>
        {
            using var c = await cl.AcceptTcpClientAsync();
            var st = c.GetStream();
            await st.WriteAsync(System.Text.Encoding.ASCII.GetBytes("login: "));
            await st.ReadAsync(new byte[64]);
            foreach (var (f, call) in new[] { ("7024.7", "OH2BH"), ("7025.3", "K1ABC"), ("7025.5", "EA8XX"), ("7024.6", "DL1AA"), ("7035.0", "VK2ZZ") })
                await st.WriteAsync(System.Text.Encoding.ASCII.GetBytes($"DX de IK0XYZ:   {f}  {call}   CQ   0930Z\r\n"));
            await System.Threading.Tasks.Task.Delay(60000);
        });
        var s = new AppSettings { TciPort = port, MyCall = "IZ0JNY", IqRate = 48000, ClusterHost = "127.0.0.1", ClusterPort = 7399 };
        // terzo e quarto argomento facoltativi: bianco della cascata (0…100) e zoom dell'interfaccia
        if (args.Length > 2) s.WaterfallWhite = double.Parse(args[2], System.Globalization.CultureInfo.InvariantCulture);
        if (args.Length > 3) s.UiScale = double.Parse(args[3], System.Globalization.CultureInfo.InvariantCulture);
        var w = new MainWindow(s);
        w.Show();
        void Run(double seconds)
        {
            using var cts = new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(seconds));
            var t = new DispatcherTimer(TimeSpan.FromMilliseconds(30), DispatcherPriority.Render, (_, _) => AvaloniaHeadlessPlatform.ForceRenderTimerTick());
            t.Start();
            Dispatcher.UIThread.MainLoop(cts.Token);
            t.Stop();
            Dispatcher.UIThread.RunJobs();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        }
        Run(12);
        Console.WriteLine("ricevuti dal simulatore: " + string.Join(" | ", sim.Received));
        w.CaptureRenderedFrame()?.Save(System.IO.Path.Combine(outDir, "decodifica.png"));
        // doppio clic su una parola del testo: nominativo valido → casella, altrimenti avviso
        {
            var bfx = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var rx = (Avalonia.Controls.SelectableTextBlock)typeof(MainWindow).GetField("_rx", bfx)!.GetValue(w)!;
            var callBox = (Avalonia.Controls.TextBox)typeof(MainWindow).GetField("_call", bfx)!.GetValue(w)!;
            var status = (Avalonia.Controls.TextBlock)typeof(MainWindow).GetField("_status", bfx)!.GetValue(w)!;
            string txt = rx.Inlines!.Text ?? "";
            foreach (var word in new[] { "IK0ABC", "CQ" })
            {
                int at = txt.LastIndexOf(word, StringComparison.Ordinal);
                if (at < 0) { Console.WriteLine($"«{word}» non nel testo: {txt}"); continue; }
                rx.SelectionStart = at + 1; rx.SelectionEnd = at + 2;
                typeof(MainWindow).GetMethod("PickCall", bfx)!.Invoke(w, null);
                Run(0.3);
                Console.WriteLine($"doppio clic su «{word}»: casella «{callBox.Text}», stato «{status.Text}»");
                w.CaptureRenderedFrame()?.Save(System.IO.Path.Combine(outDir, $"dclic-{word}.png"));
            }
        }
        // skimmer
        var skimBtn = FindButton(w, "Skimmer");
        skimBtn?.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Avalonia.Controls.Button.ClickEvent));
        Run(22);
        w.CaptureRenderedFrame()?.Save(System.IO.Path.Combine(outDir, "skimmer.png"));
        // doppio clic su un segnale dello skimmer (il primo con un nominativo): si passa alla decodifica
        var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var rows = (System.Collections.Generic.IEnumerable<SkimmerRow>)typeof(MainWindow).GetField("_rows", bf)!.GetValue(w)!;
        SkimmerRow? pick = null;
        foreach (var r in rows) if (pick == null || (pick.Call == "" && r.Call != "")) pick = r;
        if (pick != null)
        {
            Console.WriteLine($"doppio clic su {pick.Freq} {pick.Call}: «{pick.FullText}»");
            typeof(MainWindow).GetMethod("OpenFromSkimmer", bf)!.Invoke(w, new object[] { pick });
            Run(6);
            w.CaptureRenderedFrame()?.Save(System.IO.Path.Combine(outDir, "da-skimmer.png"));
            Console.WriteLine("ricevuti dal simulatore: " + string.Join(" | ", sim.Received));
        }
        typeof(MainWindow).GetMethod("SetShiftBank", bf)!.Invoke(w, new object[] { true });
        FindButton(w, "Macro")?.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Avalonia.Controls.Button.ClickEvent));
        Run(1);
        w.CaptureRenderedFrame()?.Save(System.IO.Path.Combine(outDir, "macro.png"));
        Console.WriteLine("ok");
        Environment.Exit(0);
    }

    private static Avalonia.Controls.Primitives.ToggleButton? FindButton(Avalonia.Visual root, string text)
    {
        foreach (var v in Avalonia.VisualTree.VisualExtensions.GetVisualDescendants(root))
            if (v is Avalonia.Controls.Primitives.ToggleButton b && string.Equals(b.Content as string, text, StringComparison.OrdinalIgnoreCase)) return b;
        return null;
    }
}
