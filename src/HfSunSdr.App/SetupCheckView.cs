// CWKey FT-991A Edition (DA6NEL) — „Einrichtung prüfen“ und „Senden prüfen“: Ampel je Prüfpunkt mit Erklärung und Lösung
// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace HfSunSdr.App
{
    /// <summary>Ampel eines Prüfpunkts.</summary>
    public enum Light { Wait, Ok, Warn, Bad, Skip }

    /// <summary>Ein Prüfpunkt: Titel, was gefunden wurde, und – wenn nicht grün – was zu tun ist.</summary>
    public sealed class CheckItem
    {
        public string Key = "";
        public string Title = "";
        public Light State = Light.Wait;
        public string Detail = "";
        public string Fix = "";
        /// <summary>Pegel in dBFS für die Pegelanzeige (nur beim Empfangspegel), sonst NaN.</summary>
        public double LevelDb = double.NaN;
    }

    /// <summary>
    /// Die Seite „Einrichtung prüfen“. Sie zeigt nur an; die Prüfungen selbst laufen im Hauptfenster
    /// (MainWindow.SetupCheck.cs), das die Punkte über <see cref="Show"/> nach und nach füllt.
    /// </summary>
    public sealed class SetupCheckView : UserControl
    {
        public event Action? CloseRequested;
        public event Action? RecheckRequested;
        public event Action? ProbeRequested;

        private static readonly Color WarnC = Color.FromRgb(0xF2, 0xC1, 0x4E);
        private static readonly IBrush Muted = Ui.B(Ui.Muted), Line = Ui.B(Ui.Line);

        private readonly StackPanel _setupRows = new() { Spacing = 6 };
        private readonly StackPanel _probeRows = new() { Spacing = 6 };
        private readonly Border _summary = new() { CornerRadius = new CornerRadius(8), Padding = new Thickness(12, 9), BorderThickness = new Thickness(1) };
        private readonly TextBlock _summaryText = new() { FontSize = 13, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap };
        private readonly TextBlock _probeInfo = new() { FontSize = 12, Foreground = Muted, TextWrapping = TextWrapping.Wrap };
        private readonly TextBlock _probeNote = new() { FontSize = 11, Foreground = Muted, TextWrapping = TextWrapping.Wrap, IsVisible = false };
        public readonly Button RecheckButton, ProbeButton;

        public SetupCheckView()
        {
            FontSize = 12;
            var title = new TextBlock { Text = Lang.T("Verifica configurazione", "Check setup", "Einrichtung prüfen", "Vérifier l’installation"), FontSize = 17, FontWeight = FontWeight.SemiBold, Foreground = Brushes.White };
            var sub = new TextBlock
            {
                Text = Lang.T("Driver, collegamento, menu della radio e audio – la radio non viene modificata.",
                              "Driver, connection, radio menus and audio – nothing on the radio is changed.",
                              "Treiber, Verbindung, Menüs am Funkgerät und Ton – am Gerät wird dabei nichts verstellt.", "Pilote, liaison, menus du transceiver et audio – rien n’est modifié sur le transceiver."),
                FontSize = 11, Foreground = Muted, TextWrapping = TextWrapping.Wrap,
            };
            var headText = new StackPanel { Spacing = 1 };
            headText.Children.Add(title); headText.Children.Add(sub);
            var close = new Button { Content = Ui.Icon("x", 16, Muted), Background = Brushes.Transparent, BorderThickness = new Thickness(0), Padding = new Thickness(6), VerticalAlignment = VerticalAlignment.Top };
            close.Click += (_, _) => CloseRequested?.Invoke();
            var head = new DockPanel { Margin = new Thickness(16, 12, 10, 10) };
            DockPanel.SetDock(close, Dock.Right);
            head.Children.Add(close); head.Children.Add(headText);

            _summary.Child = _summaryText;

            RecheckButton = new Button { Content = Lang.T("↻ Verifica di nuovo", "↻ Check again", "↻ Erneut prüfen", "↻ Vérifier de nouveau"), Padding = new Thickness(12, 4) };
            RecheckButton.Click += (_, _) => RecheckRequested?.Invoke();
            ProbeButton = new Button
            {
                Content = Lang.T("Invia prova (5 W)", "Send test (5 W)", "Probe senden (5 W)", "Essai d’émission (5 W)"),
                Padding = new Thickness(14, 5), Background = Ui.B(Ui.Accent), Foreground = Ui.B(Ui.OnAccent), FontWeight = FontWeight.SemiBold,
            };
            ProbeButton.Click += (_, _) => ProbeRequested?.Invoke();

            var body = new StackPanel { Margin = new Thickness(16, 12, 16, 18), Spacing = 8 };
            body.Children.Add(_summary);
            body.Children.Add(Section(Lang.T("Configurazione", "Setup", "Einrichtung", "Installation")));
            body.Children.Add(_setupRows);
            body.Children.Add(new Border { Child = RecheckButton, Margin = new Thickness(0, 2, 0, 6), HorizontalAlignment = HorizontalAlignment.Left });
            body.Children.Add(Section(Lang.T("Verifica trasmissione", "Check sending", "Senden prüfen", "Vérifier l’émission")));
            body.Children.Add(_probeInfo);
            body.Children.Add(new Border { Child = ProbeButton, Margin = new Thickness(0, 2, 0, 2), HorizontalAlignment = HorizontalAlignment.Left });
            body.Children.Add(_probeRows);
            body.Children.Add(_probeNote);

            var scroll = new ScrollViewer { Content = body, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled };
            var root = new DockPanel();
            var headBox = new Border { Child = head, BorderBrush = Line, BorderThickness = new Thickness(0, 0, 0, 1) };
            DockPanel.SetDock(headBox, Dock.Top);
            root.Children.Add(headBox);
            root.Children.Add(scroll);
            Content = new Border { Background = Ui.B(Ui.Panel), BorderBrush = Line, BorderThickness = new Thickness(1, 0, 0, 0), Child = root };
            Width = 600;
        }

        private static TextBlock Section(string t) => new()
        {
            Text = t.ToUpperInvariant(), FontSize = 11, LetterSpacing = 1.5, Foreground = Muted, Margin = new Thickness(2, 8, 0, 0), FontFamily = Ui.DaMono,
        };

        /// <summary>Text über dem Knopf „Probe senden“ (Frequenz, Text, Hinweis Antenne).</summary>
        public void SetProbeInfo(string text) => _probeInfo.Text = text;

        /// <summary>Kleiner Hinweis unter dem Ergebnis der Probe (z. B. „Leistung wieder auf 100 W“).</summary>
        public void SetProbeNote(string text) { _probeNote.Text = text; _probeNote.IsVisible = text.Length > 0; }

        /// <summary>Punkte der Einrichtung und der Probe anzeigen; die Zusammenfassung oben ergibt sich daraus.</summary>
        public void Show(IReadOnlyList<CheckItem> setup, IReadOnlyList<CheckItem> probe)
        {
            Fill(_setupRows, setup);
            Fill(_probeRows, probe);
            int bad = 0, warn = 0, wait = 0;
            foreach (var it in setup) { if (it.State == Light.Bad) bad++; else if (it.State == Light.Warn) warn++; else if (it.State == Light.Wait) wait++; }
            foreach (var it in probe) { if (it.State == Light.Bad) bad++; else if (it.State == Light.Warn) warn++; else if (it.State == Light.Wait) wait++; }
            Color c;
            if (wait > 0) { c = Ui.Muted; _summaryText.Text = "● " + Lang.T("Verifica in corso …", "Checking …", "Wird geprüft …", "Vérification …"); }
            else if (bad > 0)
            {
                c = Ui.Bad;
                _summaryText.Text = "✕  " + Lang.T($"{bad} punto/i da correggere", $"{bad} item(s) to fix", bad == 1 ? "1 Punkt muss noch eingestellt werden" : $"{bad} Punkte müssen noch eingestellt werden", $"{bad} point(s) à régler")
                                    + (warn > 0 ? Lang.T($", {warn} avviso/i", $", {warn} hint(s)", warn == 1 ? ", 1 Hinweis" : $", {warn} Hinweise", $", {warn} remarque(s)") : "");
            }
            else if (warn > 0) { c = WarnC; _summaryText.Text = "●  " + Lang.T($"Pronto, con {warn} avviso/i", $"Ready, with {warn} hint(s)", warn == 1 ? "Bereit, 1 Hinweis beachten" : $"Bereit, {warn} Hinweise beachten", $"Prêt, avec {warn} remarque(s)"); }
            else { c = Ui.Good; _summaryText.Text = "✓  " + Lang.T("Tutto pronto", "All set", "Alles bereit – CWKey ist richtig eingerichtet", "Tout est en ordre"); }
            _summaryText.Foreground = new SolidColorBrush(c);
            _summary.Background = new SolidColorBrush(Color.FromArgb(0x1E, c.R, c.G, c.B));
            _summary.BorderBrush = new SolidColorBrush(Color.FromArgb(0x70, c.R, c.G, c.B));
        }

        private static void Fill(StackPanel host, IReadOnlyList<CheckItem> items)
        {
            host.Children.Clear();
            foreach (var it in items) host.Children.Add(Row(it));
        }

        private static Color ColorOf(Light l) => l switch
        {
            Light.Ok => Ui.Good,
            Light.Warn => WarnC,
            Light.Bad => Ui.Bad,
            _ => Ui.Muted,
        };

        private static Control Row(CheckItem it)
        {
            var c = ColorOf(it.State);
            var lamp = new Border
            {
                Width = 14, Height = 14, CornerRadius = new CornerRadius(7), Margin = new Thickness(0, 2, 10, 0), VerticalAlignment = VerticalAlignment.Top,
                Background = it.State is Light.Wait or Light.Skip ? Brushes.Transparent : new SolidColorBrush(c),
                BorderBrush = new SolidColorBrush(c), BorderThickness = new Thickness(it.State is Light.Wait or Light.Skip ? 1.5 : 0),
                BoxShadow = it.State is Light.Ok or Light.Warn or Light.Bad ? new BoxShadows(new BoxShadow { Blur = 8, Color = Color.FromArgb(0x90, c.R, c.G, c.B) }) : default,
            };
            var text = new StackPanel { Spacing = 2 };
            var titleRow = new DockPanel();
            string mark = it.State switch { Light.Ok => "OK", Light.Warn => Lang.T("AVVISO", "HINT", "HINWEIS", "REMARQUE"), Light.Bad => Lang.T("CORREGGERE", "FIX", "EINSTELLEN", "À RÉGLER"), Light.Skip => "—", _ => "…" };
            var tag = new TextBlock { Text = mark, FontSize = 10, FontFamily = Ui.DaMono, Foreground = new SolidColorBrush(c), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) };
            DockPanel.SetDock(tag, Dock.Right);
            titleRow.Children.Add(tag);
            titleRow.Children.Add(new TextBlock { Text = it.Title, FontSize = 13, FontWeight = FontWeight.SemiBold, Foreground = it.State == Light.Skip ? Muted : Brushes.White, TextWrapping = TextWrapping.Wrap });
            text.Children.Add(titleRow);
            if (it.Detail.Length > 0) text.Children.Add(new TextBlock { Text = it.Detail, FontSize = 12, Foreground = Ui.B(Ui.Text), TextWrapping = TextWrapping.Wrap });
            if (!double.IsNaN(it.LevelDb)) text.Children.Add(LevelBar(it.LevelDb));
            if (it.Fix.Length > 0 && it.State is Light.Warn or Light.Bad)
                text.Children.Add(new TextBlock { Text = "→ " + it.Fix, FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb((byte)((c.R + 255) / 2), (byte)((c.G + 255) / 2), (byte)((c.B + 255) / 2))), TextWrapping = TextWrapping.Wrap });
            var dock = new DockPanel();
            DockPanel.SetDock(lamp, Dock.Left);
            dock.Children.Add(lamp);
            dock.Children.Add(text);
            return new Border
            {
                Child = dock, Padding = new Thickness(12, 9), CornerRadius = new CornerRadius(7), BorderThickness = new Thickness(1),
                Background = Ui.B(Ui.Card),
                BorderBrush = it.State is Light.Warn or Light.Bad ? new SolidColorBrush(Color.FromArgb(0x80, c.R, c.G, c.B)) : Ui.B(Ui.Line),
            };
        }

        /// <summary>Pegelbalken −80 … 0 dBFS mit grünem Gutbereich −55 … −12 dBFS.</summary>
        private static Control LevelBar(double db)
        {
            const double lo = -80, hi = 0, w = 300;
            double X(double v) => Math.Clamp((v - lo) / (hi - lo), 0, 1) * w;
            var cv = new Canvas { Width = w, Height = 22, Margin = new Thickness(0, 3, 0, 0), HorizontalAlignment = HorizontalAlignment.Left };
            void Rect(double x0, double x1, double y, double h, IBrush b) { var r = new Border { Width = Math.Max(0, x1 - x0), Height = h, Background = b, CornerRadius = new CornerRadius(2) }; Canvas.SetLeft(r, x0); Canvas.SetTop(r, y); cv.Children.Add(r); }
            Rect(0, w, 2, 8, Ui.B(Ui.Field));
            Rect(X(-55), X(-12), 2, 8, new SolidColorBrush(Color.FromArgb(0x40, Ui.Good.R, Ui.Good.G, Ui.Good.B)));
            var c = db < -55 || db > -12 ? WarnC : Ui.Good;
            Rect(0, X(db), 3, 6, new SolidColorBrush(c));
            foreach (var (v, t) in new[] { (-80.0, "−80"), (-55.0, "−55"), (-12.0, "−12 dBFS") })
            {
                var tb = new TextBlock { Text = t, FontSize = 9, Foreground = Muted, FontFamily = Ui.DaMono };
                Canvas.SetLeft(tb, Math.Min(X(v), w - 50)); Canvas.SetTop(tb, 11);
                cv.Children.Add(tb);
            }
            return cv;
        }
    }
}
