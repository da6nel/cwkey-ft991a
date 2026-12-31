// CWKey FT-991A Edition (DA6NEL) — Bilder des QSO-Assistenten im Ablauf: UiShot assist <ordner>
// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.IO;
using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using HfSunSdr;
using HfSunSdr.App;
using HfSunSdr.Logging;
using HfSunSdr.Settings;
using HfSunSdr.Tci;
using QsoAssist;

public static partial class Design
{
    public static void MakeAssist(string dir)
    {
        Directory.CreateDirectory(dir);
        Lang.German = UiLang == "de"; Lang.French = French; Lang.English = true;
        AppBuilder.Configure<App>().UseSkia().WithInterFont().UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false }).SetupWithoutStarting();
        const BindingFlags bf = BindingFlags.NonPublic | BindingFlags.Instance;
        const int port = 40791;
        using var sim = new TciSimulator(port) { Frequency = 3_540_000, Text = " ", Wpm = 22, PitchHz = 700, SnrDb = 16, CharDelayMs = 60 };
        sim.Start();
        var s = new AppSettings
        {
            TciPort = port, MyCall = "DA6NEL", Name = "DANIEL", MyQth = "BRAND-ERBISDORF", MyLocator = "JO60PU", IqRate = 48000, CheckUpdates = false, UiScale = 2, WaterfallHeight = 150,
            Language = UiLang, LicenseClass = "E", LogFile = WriteSampleLog(), DxAlertRbn = false, AwardRbn = false, AwardOn = false, DxAlertList = "", QrzLookupOn = false,
        };
        s.LocalizeMacroNames();
        var w = new MainWindow(s) { Width = 2800, Height = 1640 };
        w.Show();
        typeof(MainWindow).GetField("RigPreview", bf)!.SetValue(w, true);
        Run(6);
        T F<T>(string n) => (T)typeof(MainWindow).GetField(n, bf)!.GetValue(w)!;
        void M(string n, params object?[] a) => typeof(MainWindow).GetMethod(n, bf)!.Invoke(w, a);
        var call = F<TextBox>("_call"); var a = F<QsoAssistant>("_assist"); var heard = F<System.Text.StringBuilder>("_qsoText");
        var logField = typeof(MainWindow).GetField("_adif", bf)!;
        void Hear(string text) { heard.Append(text); M("AutoFillFromText"); Run(0.5); }
        void Report(string what) => Console.WriteLine($"  {what}: RST {a.RstSent.Text}/{a.RstRcvd.Text} · {a.OpName.Text} · {a.OpQth.Text} · {a.OpGrid.Text} · LOG leuchtet {F<Button>("_logQsoBtn").Effect != null}");
        try
        {
            // 1 Station steht im Log
            var mine = new AdifLog();
            mine.Add(new LoggedQso("DL1ABC", "80m", new DateTime(2026, 9, 3, 18, 0, 0, DateTimeKind.Utc), "PETER"));
            mine.Add(new LoggedQso("DL1ABC", "80m", new DateTime(2026, 10, 9, 18, 0, 0, DateTimeKind.Utc), "PETER", "DRESDEN", "JO61UB"));
            mine.Add(new LoggedQso("DL1ABC", "40m", new DateTime(2026, 11, 14, 18, 42, 0, DateTimeKind.Utc), "PETER", "DRESDEN"));
            mine.Add(new LoggedQso("SP9XYZ", "20m", new DateTime(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc), "JAN", "KRAKOW"));
            mine.Add(new LoggedQso("F5ABC", "30m", new DateTime(2026, 7, 2, 12, 0, 0, DateTimeKind.Utc), "LUC", "LYON"));
            logField.SetValue(w, mine);
            // 0 mehrere schon gearbeitete Stationen nacheinander: Der rote Balken muss jedes Mal stimmen
            foreach (string c in new[] { "SP9XYZ", "F5ABC", "SP9XYZ", "DL1ABC" })
            {
                call.Text = c; Run(1.8);
                var bar = (Border)typeof(QsoAssistant).GetField("_workedBar", bf)!.GetValue(a)!;
                var last = ((bar.Child as StackPanel)?.Children[^1] as Border)?.Child as Grid;
                string line = (last?.Children[0] as TextBlock)?.Text ?? "";
                string want = c switch { "SP9XYZ" => "20 m", "F5ABC" => "30 m", _ => "40 m" };
                string shown = ((TextBlock)typeof(QsoAssistant).GetField("_call", bf)!.GetValue(a)!).Text ?? "";
                Console.WriteLine($"  0 {c}: {shown} · {a.OpName.Text} · {line}");
                if (shown != c || !bar.IsVisible || !line.Contains(want)) throw new Exception($"Anzeige für {c} falsch");
            }
            call.Text = "DL1ABC"; Run(1.8);
            a.Suggest(QsoFacts.SuggestRst(-85, 20)); Run(0.4);
            Report("1 aus dem Log"); Save(w, dir, "assist-1-log");
            // 2 neue Station, Angaben aus dem Text
            call.Text = ""; Run(1); heard.Clear(); call.Text = "OE5CSP"; Run(1.8);
            a.Suggest(QsoFacts.SuggestRst(-85, 20));
            Hear("DA6NEL DE OE5CSP TNX FER CALL = UR RST 579 579 = NAME CHRIS CHRIS CHRIS = QTH BAD ISCHL BAD ISCHL = LOC JN67TR = HW? K ");
            Report("2 im QSO"); Save(w, dir, "assist-2-qso");
            // 3 Vorschlag angenommen, Makro-Ebene gewechselt, 73 gehört
            ((Button)typeof(QsoAssistant).GetField("_suggest", bf)!.GetValue(a)!).RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent)); Run(0.4);
            Report("3a Vorschlag angenommen");
            M("SetBank", 1); Run(1.5); Report("3b Ebene 2");
            M("SendMacro", 15); Run(1); Report("3c beim Senden"); Run(9);
            Hear("R TNX QSO 73 OE5CSP "); Run(1.5);
            Report("3d 73 gehört"); Save(w, dir, "assist-3-73");
            Console.WriteLine("  TX-Zeile: " + F<TextBlock>("_echo").Text);
            M("SendMacro", 1); Run(6); Console.WriteLine("  TX-Zeile: " + F<TextBlock>("_echo").Text);
            // 4 nächste Station: gewohnter Rapport, keine Erinnerung
            call.Text = ""; Run(1.5); heard.Clear(); call.Text = "PA7RA"; Run(1.8);
            Report("4 nächste Station"); Save(w, dir, "assist-4-neu");
            // von Hand geschrieben bleibt, auch wenn etwas anderes gehört wird
            a.OpName.Text = "RIEN"; Run(0.5); Hear("NAME PIET PIET "); Report("5 von Hand");
            // 6 Contest wie bisher
            s.ContestFile = Path.Combine(Path.GetTempPath(), $"cwkey-contest-{Guid.NewGuid():N}.adi"); s.MyDok = "S55";
            call.Text = ""; M("SetBank", 2); Run(1.5); heard.Clear(); call.Text = "OK2PVF"; Run(1.8);
            Hear("DA6NEL 5NN 117 TU "); Report("6 Contest"); Save(w, dir, "assist-5-contest");
            // 7 zurück: Fenster beim Loggen
            M("SetBank", 0); Run(1.5);
        }
        catch (Exception ex) { Console.WriteLine("FEHLER " + ex); Environment.Exit(3); }
        Environment.Exit(0);
    }
}
