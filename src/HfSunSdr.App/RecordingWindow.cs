// CWKey FT-991A Edition (DA6NEL) — Fenster „Aufnahme öffnen“: WAV oder MP3 ohne Funkgerät dekodieren.
// Der laufende Empfang bleibt unberührt. Übersicht der ganzen Aufnahme; ein Klick auf eine Spur dekodiert dieses Signal.
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using HfSunSdr.Dsp;
using HfSunSdr.Morse;

namespace HfSunSdr.App
{
    /// <summary>Spektrogramm der ganzen Aufnahme mit Marke für das dekodierte Signal.</summary>
    public sealed class RecordingView : Control
    {
        private const double LoHz = 200, HiHz = 1500;
        private WriteableBitmap? _bmp;
        public double SignalHz { get; set; }
        public double Progress { get; set; }
        public double Seconds { get; set; }
        public event Action<double>? Picked;

        public RecordingView() { ClipToBounds = true; Cursor = new Cursor(StandardCursorType.Cross); }

        public void SetData(float[][] cols)
        {
            _bmp = null;
            if (cols.Length > 0)
            {
                int lo = (int)(LoHz / Spectrum.BinHz), hi = (int)(HiHz / Spectrum.BinHz), h = hi - lo;
                var all = new List<float>(cols.Length * h);
                foreach (var c in cols) for (int k = lo; k < hi; k++) all.Add(c[k]);
                all.Sort();
                float floor = all[all.Count / 2], top = all[^1], range = Math.Clamp(top - floor - 4, 15, 70);
                var bmp = new WriteableBitmap(new PixelSize(cols.Length, h), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Premul);
                using (var fb = bmp.Lock())
                {
                    var line = new int[cols.Length];
                    for (int y = 0; y < h; y++)
                    {
                        for (int x = 0; x < cols.Length; x++) line[x] = HWaterfall.PaletteColor((cols[x][hi - 1 - y] - floor - 4) / range);
                        Marshal.Copy(line, 0, fb.Address + y * fb.RowBytes, line.Length);
                    }
                }
                _bmp = bmp;
            }
            InvalidateVisual();
        }

        private double Y(double hz) => (HiHz - hz) / (HiHz - LoHz) * Bounds.Height;

        public override void Render(DrawingContext ctx)
        {
            double w = Bounds.Width, h = Bounds.Height;
            ctx.FillRectangle(new SolidColorBrush(Color.FromRgb(5, 9, 32)), new Rect(0, 0, w, h));
            if (_bmp == null) return;
            using (ctx.PushRenderOptions(new RenderOptions { BitmapInterpolationMode = BitmapInterpolationMode.MediumQuality }))
                ctx.DrawImage(_bmp, new Rect(_bmp.Size), new Rect(0, 0, w, h));
            var tf = new Typeface(Ui.DaMono);
            var mut = new SolidColorBrush(Color.FromArgb(170, 255, 255, 255));
            FormattedText T(string s, IBrush b) => new(s, System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight, tf, 9, b);
            foreach (int f in new[] { 400, 600, 800, 1000, 1200, 1400 }) { var t = T(f.ToString(System.Globalization.CultureInfo.InvariantCulture), mut); ctx.DrawText(t, new Point(3, Y(f) - t.Height / 2)); }
            // Zeitmarken: höchstens acht, in runden Schritten
            if (Seconds > 0)
            {
                double[] steps = { 1, 2, 5, 10, 15, 30, 60, 120, 300, 600 };
                double st = steps.FirstOrDefault(x => Seconds / x <= 8, 600);
                for (double t = st; t < Seconds; t += st)
                {
                    double x = t / Seconds * w;
                    ctx.DrawLine(new Pen(new SolidColorBrush(Color.FromArgb(40, 255, 255, 255)), 1), new Point(x, 0), new Point(x, h));
                    ctx.DrawText(T(Recording.Stamp(t), mut), new Point(x + 3, h - 12));
                }
            }
            if (SignalHz > 0)
            {
                double y = Y(SignalHz);
                var pen = new Pen(Ui.B(Ui.Accent), 2);
                ctx.DrawLine(pen, new Point(26, y), new Point(46, y)); ctx.DrawLine(pen, new Point(w - 24, y), new Point(w, y));
                ctx.FillRectangle(new SolidColorBrush(Color.FromArgb(36, 120, 170, 255)), new Rect(0, y - 6, w, 12));
            }
            if (Progress is > 0 and < 1) ctx.DrawLine(new Pen(Brushes.White, 1), new Point(Progress * w, 0), new Point(Progress * w, h));
        }

        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            base.OnPointerPressed(e);
            if (_bmp == null) return;
            Picked?.Invoke(Math.Clamp(HiHz - e.GetPosition(this).Y / Bounds.Height * (HiHz - LoHz), LoHz, HiHz));
        }
    }

    public sealed class RecordingWindow : Window
    {
        private readonly Engine _engine;
        private readonly string _myCall;
        private readonly RecordingView _view = new() { Height = 170 };
        private readonly TextBox _text = new() { IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, FontFamily = Ui.DaMono, FontSize = 14 };
        private readonly TextBlock _name = new() { FontSize = 15, FontWeight = FontWeight.SemiBold, Foreground = Brushes.White, TextTrimming = TextTrimming.CharacterEllipsis };
        private readonly TextBlock _info = new() { FontSize = 11, Foreground = Ui.B(Ui.Muted), TextTrimming = TextTrimming.CharacterEllipsis };
        private readonly TextBlock _calls = new() { FontSize = 12, FontFamily = Ui.DaMono, Foreground = Ui.B(Ui.Good), TextWrapping = TextWrapping.Wrap };
        private readonly ProgressBar _bar = new() { Minimum = 0, Maximum = 1, Height = 4, MinHeight = 4, Foreground = Ui.B(Ui.Accent) };
        private readonly Button _copy, _save, _stop;
        private Recording? _rec;
        private string _file = "";
        private CancellationTokenSource? _cts;

        public RecordingWindow(Engine engine, string myCall)
        {
            _engine = engine; _myCall = myCall;
            Title = Lang.T("Apri registrazione – CWKey", "Open recording – CWKey", "Aufnahme öffnen – CWKey", "Ouvrir un enregistrement – CWKey");
            Width = 820; Height = 580; MinWidth = 560; MinHeight = 420;
            Background = Ui.B(Ui.Panel); FontSize = 12;
            _name.Text = Lang.T("Nessun file aperto", "No file open", "Noch keine Aufnahme geöffnet", "Aucun fichier ouvert");
            _info.Text = Lang.T("WAV o MP3, anche senza radio. La ricezione in corso continua.", "WAV or MP3, also without a radio. Live reception carries on.", "WAV oder MP3, auch ohne Funkgerät. Der laufende Empfang geht im Hauptfenster weiter.", "WAV ou MP3, même sans transceiver. La réception en cours continue.");
            Button B(string t) => new() { Content = t, Padding = new Thickness(12, 9, 12, 4), FontSize = 12, Classes = { "led" }, VerticalAlignment = VerticalAlignment.Center };
            var open = B(Lang.T("Scegli file …", "Choose file …", "Datei wählen …", "Choisir un fichier …"));
            open.Click += async (_, _) => await PickAsync();
            _stop = B(Lang.T("Interrompi", "Cancel", "Abbrechen", "Interrompre")); _stop.IsVisible = false;
            _stop.Click += (_, _) => _cts?.Cancel();
            _copy = B(Lang.T("Copia testo", "Copy text", "Text kopieren", "Copier le texte")); _copy.IsEnabled = false;
            _copy.Click += async (_, _) => { try { if (Clipboard is { } c) await c.SetTextAsync(_text.Text ?? ""); } catch { } };
            _save = B(Lang.T("Salva testo …", "Save text …", "Text speichern …", "Enregistrer le texte …")); _save.IsEnabled = false;
            _save.Click += async (_, _) => await SaveAsync();
            _view.Picked += hz => { if (_rec != null) _ = DecodeAsync(hz); };
            ToolTip.SetTip(_view, Lang.T("Clic su una traccia: decodifica quel segnale", "Click a trace: decodes that signal", "Klick auf eine Spur: dieses Signal dekodieren", "Clic sur une trace : décoder ce signal"));

            var headText = new StackPanel { Spacing = 2, VerticalAlignment = VerticalAlignment.Center };
            headText.Children.Add(_name); headText.Children.Add(_info);
            var head = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
            DockPanel.SetDock(open, Dock.Right); DockPanel.SetDock(_stop, Dock.Right); _stop.Margin = new Thickness(0, 0, 6, 0);
            head.Children.Add(open); head.Children.Add(_stop); head.Children.Add(headText);
            var btns = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
            btns.Children.Add(_copy); btns.Children.Add(_save);
            var foot = new DockPanel { Margin = new Thickness(0, 8, 0, 0) };
            DockPanel.SetDock(btns, Dock.Right);
            _calls.VerticalAlignment = VerticalAlignment.Center;
            foot.Children.Add(btns); foot.Children.Add(_calls);
            var viewBox = new Border { Child = _view, BorderBrush = Ui.B(Ui.Line), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6), ClipToBounds = true };
            var root = new DockPanel { Margin = new Thickness(14, 12) };
            foreach (var c in new Control[] { head, viewBox, _bar }) DockPanel.SetDock(c, Dock.Top);
            _bar.Margin = new Thickness(0, 4, 0, 6);
            DockPanel.SetDock(foot, Dock.Bottom);
            root.Children.AddRange(new Control[] { head, viewBox, _bar, foot, _text });
            Content = root;
            Closed += (_, _) => _cts?.Cancel();
        }

        private async Task PickAsync()
        {
            try
            {
                IStorageFolder? dir = null;
                try { if (Directory.Exists(Engine.LogFolder)) dir = await StorageProvider.TryGetFolderFromPathAsync(Engine.LogFolder); } catch { }
                var f = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
                {
                    Title = Lang.T("Apri registrazione", "Open recording", "Aufnahme öffnen", "Ouvrir un enregistrement"), AllowMultiple = false, SuggestedStartLocation = dir,
                    FileTypeFilter = new[] { new FilePickerFileType("WAV, MP3") { Patterns = new[] { "*.wav", "*.WAV", "*.mp3", "*.MP3" } }, FilePickerFileTypes.All },
                });
                if (f.Count > 0 && f[0].TryGetLocalPath() is { } path) await OpenAsync(path);
            }
            catch (Exception ex) { Engine.LogToFile("Aufnahme öffnen: " + ex.Message); }
        }

        /// <summary>Datei lesen, Übersicht zeigen und das stärkste Signal dekodieren.</summary>
        public async Task OpenAsync(string path)
        {
            _cts?.Cancel();
            _rec = null; _file = path;
            _name.Text = Path.GetFileName(path);
            _info.Foreground = Ui.B(Ui.Muted);
            _info.Text = Lang.T("Leggo il file …", "Reading the file …", "Datei wird gelesen …", "Lecture du fichier …");
            _text.Text = ""; _calls.Text = ""; _copy.IsEnabled = _save.IsEnabled = false;
            _view.SignalHz = 0; _view.Progress = 0; _view.SetData(Array.Empty<float[]>());
            try
            {
                var (rec, over, hz) = await Task.Run(() => { var r = Recording.Load(path); return (r, r.Overview(1200), r.StrongestHz()); });
                if (_file != path) return;   // inzwischen eine andere Datei gewählt
                _rec = rec;
                _view.Seconds = rec.Seconds; _view.SetData(over);
                await DecodeAsync(hz);
            }
            catch (Exception ex)
            {
                if (_file != path) return;
                _info.Foreground = Ui.B(Ui.Bad);
                _info.Text = ex is InvalidDataException
                    ? Lang.T("Non è un file WAV o MP3 leggibile.", "This is not a readable WAV or MP3 file.", "Das ist keine lesbare WAV- oder MP3-Datei.", "Ce n’est pas un fichier WAV ou MP3 lisible.")
                    : Lang.T("Il file non si apre: ", "The file cannot be opened: ", "Die Datei lässt sich nicht öffnen: ", "Impossible d’ouvrir le fichier : ") + ex.Message;
                Engine.LogToFile("Aufnahme lesen: " + ex.Message);
            }
        }

        private async Task DecodeAsync(double hz)
        {
            if (_rec is not { } rec) return;
            _cts?.Cancel();
            var cts = _cts = new CancellationTokenSource();
            _view.SignalHz = hz; _view.Progress = 0; _view.InvalidateVisual();
            _text.Text = ""; _calls.Text = ""; _bar.Value = 0; _stop.IsVisible = true; _copy.IsEnabled = _save.IsEnabled = false;
            _info.Foreground = Ui.B(Ui.Muted);
            string len = Recording.Stamp(rec.Seconds) + " min" + (rec.Truncated ? Lang.T(" (solo i primi 60 minuti)", " (first 60 minutes only)", " (nur die ersten 60 Minuten)", " (60 premières minutes seulement)") : "");
            _info.Text = $"{len} · {hz:0} Hz · " + Lang.T("decodifico …", "decoding …", "wird dekodiert …", "décodage …");
            var buf = new StringBuilder();
            double prog = 0;
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
            void Refresh()
            {
                string t; lock (buf) t = buf.ToString();
                if (_text.Text != t) { _text.Text = t; _text.CaretIndex = t.Length; }
                _bar.Value = Volatile.Read(ref prog); _view.Progress = _bar.Value; _view.InvalidateVisual();
            }
            timer.Tick += (_, _) => { if (ReferenceEquals(_cts, cts)) Refresh(); };
            timer.Start();
            bool done = false;
            try
            {
                await Task.Run(() => rec.Decode(_engine.Model, hz, t => { lock (buf) buf.Append(t); }, p => Volatile.Write(ref prog, p), cts.Token));
                done = true;
            }
            catch (OperationCanceledException) { }
            catch (Exception ex) { Engine.LogToFile("Aufnahme dekodieren: " + ex.Message); }
            timer.Stop();
            if (!ReferenceEquals(_cts, cts)) return;   // schon ein anderes Signal gewählt
            Refresh();
            _stop.IsVisible = false; _view.Progress = 0; _view.InvalidateVisual();
            string text = _text.Text ?? "";
            _copy.IsEnabled = _save.IsEnabled = text.Trim().Length > 0;
            _info.Text = $"{len} · {hz:0} Hz · " + (!done ? Lang.T("interrotto", "cancelled", "abgebrochen", "interrompu")
                : text.Trim().Length == 0 ? Lang.T("nessun CW riconosciuto – clicca un'altra traccia", "no CW recognised – click another trace", "keine CW erkannt – klicke eine andere Spur an", "aucune CW reconnue – cliquer sur une autre trace")
                : Lang.T("clic su un'altra traccia per decodificarla", "click another trace to decode it", "andere Station: ihre Spur anklicken", "autre station : cliquer sur sa trace"));
            if (_engine.Cty is { } cty)
            {
                var calls = QsoText.Calls(text, w => cty.Check(w).Valid, _myCall, 12);
                if (calls.Count > 0) _calls.Text = Lang.T("Nominativi: ", "Callsigns: ", "Rufzeichen: ", "Indicatifs : ") + string.Join("  ", calls);
            }
        }

        private async Task SaveAsync()
        {
            try
            {
                var f = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions { SuggestedFileName = Path.GetFileNameWithoutExtension(_file) + ".txt", DefaultExtension = "txt", FileTypeChoices = new[] { FilePickerFileTypes.TextPlain } });
                if (f == null) return;
                await using var s = await f.OpenWriteAsync();
                s.SetLength(0);
                await using var w = new StreamWriter(s, new UTF8Encoding(true));
                await w.WriteAsync($"{Path.GetFileName(_file)} · {_view.SignalHz:0} Hz\r\n{(_text.Text ?? "").Replace("\n", "\r\n")}\r\n");
            }
            catch (Exception ex) { Engine.LogToFile("Text speichern: " + ex.Message); }
        }
    }
}
