// CWKey FT-991A Edition (DA6NEL) — Neuerungen 0.7: Bandauswahl, UTC-Uhr, Rufzeichen übernehmen, QSO-Assistent,
// letzte QSOs, ON AIR mit Messwerten und Sendefortschritt
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using HfSunSdr.Logging;
using HfSunSdr.Morse;
using HfSunSdr.Rig;
using QsoAssist;

namespace HfSunSdr.App
{
    public sealed partial class MainWindow
    {
        private static readonly IBrush TxOrange = new SolidColorBrush(Color.FromRgb(0xFF, 0xA6, 0x57));
        private static readonly IBrush TxRest = new SolidColorBrush(Color.FromRgb(0x5A, 0x63, 0x70));
        private static readonly IBrush WarnFg = new SolidColorBrush(Color.FromRgb(0xE3, 0xB3, 0x41));

        // ---- Kopfzeile
        private ComboBox _bandCombo = null!;
        private Border _bandBar = null!, _bandCw = null!, _bandMark = null!;
        private Canvas _bandCanvas = null!;
        private TextBlock _bandCaption = null!;
        private Control _bandBox = null!, _meterBox = null!;
        private ProgressBar _mPo = null!, _mSwr = null!, _mAlc = null!;
        private TextBlock _vPo = null!, _vSwr = null!, _vAlc = null!, _swrNote = null!;
        private FreqDisplay _utc = null!;
        private TextBlock _utcSub = null!;
        private Control _bandCell = null!, _utcCellRef = null!, _smeterCell = null!;
        private bool _bandUpdating;
        private string _bandShown = "?";
        private const double BandBarWidth = 200;

        // ---- Senden
        private Border _freqCell = null!;
        private TextBlock _freqUnit = null!;
        private bool _txShown;

        // ---- Hinweise der unteren Leiste in der Statuszeile statt als schwebendes Feld
        private string? _hint;
        private readonly string[] _macroHints = new string[8];

        private void ShowHint(string? text)
        {
            _hint = string.IsNullOrEmpty(text) ? null : text;
            if (_hint != null) { _status.Text = _hint; _status.Foreground = Ui.B(Ui.AccentText); }
            else { _status.ClearValue(TextBlock.ForegroundProperty); UpdateStatus(); }
        }

        private void Hint(Control c, string text)
        {
            c.PointerEntered += (_, _) => ShowHint(text);
            c.PointerExited += (_, _) => ShowHint(null);
        }

        /// <summary>Frontplatten-Taste: Text in Farbe, Tastenkürzel als kleines dunkles Schild («LOG QSO  Strg ↵»).</summary>
        private static Control KeyLabelFp(string text, string key, Color fg)
        {
            var p = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 3, 0, 0) };
            p.Children.Add(new TextBlock { Text = text, Foreground = new SolidColorBrush(fg), VerticalAlignment = VerticalAlignment.Center });
            p.Children.Add(new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(0x14, 0x19, 0x20)), BorderBrush = new SolidColorBrush(Color.FromRgb(0x3A, 0x41, 0x4D)), BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4), Padding = new Thickness(5, 0), VerticalAlignment = VerticalAlignment.Center,
                Child = new TextBlock { Text = key, FontFamily = Ui.DaMono, FontSize = 10, FontWeight = FontWeight.Normal, Foreground = Ui.B(Ui.Engrave) },
            });
            return p;
        }

        /// <summary>LED an Log QSO (grün: Rufzeichen da, bereit zum Loggen) und Stop (rot blinkend: es wird gesendet oder die CQ-Automatik läuft).</summary>
        private void UpdateLogStopLeds()
        {
            if (_gearBtn != null) Ui.SetLed(_gearBtn, _settingsHost.IsVisible);
            Ui.SetLed(_opacity, _opacityValue < 0.999);
            bool sending = _txPlan.Length > 0 || _engine.Tci?.Trx == true || _cq.Active;
            bool contest = _s.ContestMode;
            if (_logQsoBtn.IsEnabled == contest) _logQsoBtn.IsEnabled = !contest;   // im Contest loggt F9 (auch Strg + Enter) ins Contest-Logbuch
            Ui.SetLed(_logQsoBtn, !contest && !sending && !string.IsNullOrWhiteSpace(_call.Text));
            if (_contestPlus != null) Ui.SetLed(_contestPlus, contest && !sending && !string.IsNullOrWhiteSpace(_call.Text));
            Ui.SetLed(_stopBtn, sending && (_ticks / 12) % 2 == 0);
        }

        private readonly SwrGuard _swrGuard = new();
        private readonly StringBuilder _txPlan = new();
        private int _txDone;
        private DateTime _txActive;
        private StackPanel _txPanel = null!;
        private TextBlock _txText = null!, _txMorse = null!;
        private ProgressBar _txBar = null!;
        private int _activeMacro = -1;
        private Button _logQsoBtn = null!, _stopBtn = null!;

        // ---- Rufzeichen, Assistent, letzte QSOs
        private WrapPanel _chips = null!;
        private Border _chipBar = null!;
        private bool _chipsDirty;
        private readonly StringBuilder _qsoText = new();
        /// <summary>Empfangener Text ohne das, was während der eigenen Sendung dekodiert wurde: Grundlage für den QSO-Assistenten.</summary>
        private readonly StringBuilder _rxHeard = new();
        /// <summary>Nachlauf nach dem Senden: so lange gilt Dekodiertes noch als eigene Sendung (Mithörton, Decoder-Verzögerung).</summary>
        private DateTime _txQuietUntil;
        private static readonly TimeSpan TxTail = TimeSpan.FromSeconds(1.5);
        /// <summary>Gerade wird gesendet (oder eben erst aufgehört): Dekodiertes ist die eigene Sendung.</summary>
        private bool TxQuiet => _txPlan.Length > 0 || _engine.Tci?.Trx == true || DateTime.UtcNow < _txQuietUntil;
        /// <summary>Eigene Angaben, die der Assistent nie als Name oder QTH der Gegenstation übernimmt.</summary>
        private string[] OwnWords => new[] { _s.Name, _s.MyQth, _s.MyCall, _s.MyLocator };
        private QsoAssistant _assist = null!;
        private readonly QrzXml _qrz = new();
        private AdifLog _adif = new();
        private readonly List<(DateTime utc, string call, string band, string status, bool ok)> _recent = new();
        private DateTime _callLookupAt = DateTime.MaxValue;
        private string _assistCall = "";

        /// <summary>„40m“ → „40 m“, „70cm“ → „70 cm“.</summary>
        private static string PrettyBand(string b) => b.EndsWith("cm", StringComparison.Ordinal) ? b[..^2] + " cm" : b.EndsWith('m') ? b[..^1] + " m" : b;

        // ================================================================ Band

        private Control BuildBandCell()
        {
            _bandCombo = new ComboBox
            {
                PlaceholderText = "—", FontFamily = Ui.DaMono, FontSize = 17,
                HorizontalAlignment = HorizontalAlignment.Stretch, MinHeight = 30, Padding = new Thickness(10, 2),
                ItemTemplate = BandItemTemplate(), SelectionBoxItemTemplate = BandBoxTemplate(),
            };
            RefreshBandItems();
            ToolTip.SetTip(_bandCombo, Lang.T("Banda: l'apparato va all'ultima frequenza usata su quella banda (la prima volta all'inizio del segmento CW)", "Band: the radio goes to the last frequency used on that band (the first time to the start of the CW segment)", "Band: das Gerät geht auf die zuletzt benutzte Frequenz in diesem Band (beim ersten Mal an den Anfang des CW-Bereichs)", "Bande : le transceiver revient à la dernière fréquence utilisée sur cette bande (la première fois au début du segment CW)"));
            _bandCombo.SelectionChanged += async (_, _) =>
            {
                if (_bandUpdating || _bandCombo.SelectedItem is not BandItem bi) return;
                string name = bi.Name;
                var t = _engine.Tci;
                var b = BandPlan.ByName(name);
                if (b == null || t == null || !t.Ready || t.Trx) return;
                if (b.Contains(t.FreqA)) return;
                long hz = _s.BandFreqs.TryGetValue(b.Name, out long last) && b.Contains(last) ? last : b.DefaultHz;
                await t.SetFreqAAsync(hz);
            };
            _bandBar = new Border { Width = BandBarWidth, Height = 8, CornerRadius = new CornerRadius(4), Background = Ui.B(Ui.Btn) };
            _bandCw = new Border { Height = 8, CornerRadius = new CornerRadius(4), Background = Ui.B(Ui.Accent) };
            _bandMark = new Border { Width = 2, Height = 12, Background = Brushes.White, IsVisible = false };
            _bandCanvas = new Canvas { Width = BandBarWidth, Height = 12 };
            Canvas.SetTop(_bandBar, 2); Canvas.SetTop(_bandCw, 2); Canvas.SetTop(_bandMark, 0);
            _bandCanvas.Children.AddRange(new Control[] { _bandBar, _bandCw, _bandMark });
            _bandCaption = new TextBlock { FontSize = 10, Foreground = Ui.B(Ui.Muted), Text = " " };
            var box = new StackPanel { Spacing = 5, VerticalAlignment = VerticalAlignment.Center };
            box.Children.Add(_bandCombo);
            box.Children.Add(_bandCanvas);
            box.Children.Add(_bandCaption);
            box.Children.Add(BuildLicenseLine());
            _bandBox = box;
            _meterBox = BuildMeters();
            _meterBox.IsVisible = false;
            var host = new Grid { Margin = new Thickness(16, 6, 16, 6) };
            host.Children.Add(_bandBox);
            host.Children.Add(_meterBox);
            return host;
        }

        /// <summary>Bandauswahl, Lage im Bandplan und Hinweis darunter nachführen.</summary>
        private void ShowBand(long hz)
        {
            var b = hz > 0 ? BandPlan.Find(hz) : null;
            if (b != null && (!_s.BandFreqs.TryGetValue(b.Name, out long old) || old != hz)) { _s.BandFreqs[b.Name] = hz; }
            string key = b?.Name ?? "";
            if (key != _bandShown)
            {
                _bandShown = key;
                _bandUpdating = true;
                _bandCombo.SelectedItem = _bandItems.FirstOrDefault(x => x.Name == b?.Name);
                if (b == null) _bandCombo.SelectedIndex = -1;
                _bandUpdating = false;
                if (b != null) OnBandChanged(b);
            }
            ShowLicense(hz);
            if (b == null)
            {
                _bandCw.Width = 0; _bandMark.IsVisible = false;
                _bandCaption.Text = hz > 0 ? Lang.T("Fuori dalle bande radioamatoriali", "Outside the amateur bands", "Außerhalb der Amateurfunkbänder", "Hors des bandes radioamateurs") : " ";
                _bandCaption.Foreground = hz > 0 ? Ui.B(Ui.Bad) : Ui.B(Ui.Muted);
                return;
            }
            double x0 = BandPlan.Position(b, b.CwLowHz) * BandBarWidth, x1 = BandPlan.Position(b, b.CwHighHz) * BandBarWidth;
            Canvas.SetLeft(_bandCw, x0); _bandCw.Width = Math.Max(4, x1 - x0);
            Canvas.SetLeft(_bandMark, Math.Clamp(BandPlan.Position(b, hz) * BandBarWidth - 1, 0, BandBarWidth - 2));
            _bandMark.IsVisible = true;
            bool cw = b.InCw(hz);
            string seg = $"{BandPlan.Mhz(b.CwLowHz)}–{BandPlan.Mhz(b.CwHighHz)}";
            // außerhalb kurz, damit es ins Feld passt; der ganze Satz steht im Hinweis beim Überfahren
            _bandCaption.Text = cw
                ? Lang.T($"Nel segmento CW ({seg})", $"In the CW segment ({seg})", $"Im CW-Bereich ({seg})", $"Segment CW ({seg})")
                : Lang.T($"⚠ No CW · {seg}", $"⚠ No CW · {seg}", $"⚠ Kein CW · {seg}", $"⚠ Pas de CW · {seg}");
            ToolTip.SetTip(_bandCaption, cw ? null : Lang.T($"Fuori dal segmento CW del band plan IARU ({seg} MHz)", $"Outside the CW segment of the IARU band plan ({seg} MHz)", $"Außerhalb des CW-Bereichs im IARU-Bandplan ({seg} MHz)", $"Hors du segment CW du plan de bandes IARU ({seg} MHz)"));
            _bandCaption.Foreground = cw ? Ui.B(Ui.Muted) : WarnFg;
        }

        // ================================================================ UTC

        private Control BuildUtcCell()
        {
            // UTC im LCD-Stil wie die Frequenz: dünne Ziffern, blasse 8 dahinter
            _utc = new FreqDisplay { DigitFont = Ui.DaMonoLight, DigitSize = 21, Mask = "88:88:88", GhostOpacity = 0.07 };
            _utcSub = new TextBlock { FontSize = 10, Foreground = Ui.B(Ui.Muted) };
            var p = new StackPanel { Spacing = 1, Margin = new Thickness(10, 6, 10, 6), VerticalAlignment = VerticalAlignment.Center };
            p.Children.Add(_utc);
            p.Children.Add(_utcSub);
            ToolTip.SetTip(p, Lang.T("Ora UTC per il log; sotto l'ora locale e il tuo locator (⚙ › Operatore)", "UTC time for the log; below it local time and your locator (⚙ › Operator)", "UTC-Zeit fürs Log; darunter Ortszeit und dein Locator (⚙ › Operator)", "Heure UTC pour le carnet ; dessous l’heure locale et votre locator (⚙ › Opérateur)"));
            UpdateClock();
            return p;
        }

        private void UpdateClock()
        {
            var now = DateTime.Now;
            string utc = now.ToUniversalTime().ToString("HH:mm:ss", CultureInfo.InvariantCulture);
            _utc.Show(0, utc);
            string loc = (_s.MyLocator ?? "").Trim().ToUpperInvariant();
            _utcSub.Text = Lang.T("Locale ", "Local ", "Lokal ", "Local ") + now.ToString("HH:mm", CultureInfo.InvariantCulture) + (loc.Length > 0 ? " · " + loc : "");
            if (_utcMini != null && _utcMiniHost!.IsVisible) { _utcMini.Show(0, utc); _utcMiniSub!.Text = _utcSub.Text; }
        }

        // Uhr ohne Rahmen rechts im Kopf (zwischen Statuszeile und Knöpfen), wenn für die UTC-Gruppe kein Platz ist
        private FreqDisplay? _utcMini;
        private TextBlock? _utcMiniSub;
        private StackPanel? _utcMiniRow;
        private LayoutTransformControl? _utcMiniHost;

        private Control BuildUtcMini()
        {
            _utcMini = new FreqDisplay { DigitFont = Ui.DaMonoLight, DigitSize = 20, Mask = "88:88:88", GhostOpacity = 0.07, VerticalAlignment = VerticalAlignment.Center };
            _utcMiniSub = new TextBlock { FontSize = 10, Foreground = Ui.B(Ui.Muted), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 3, 0, 0) };
            var label = Ui.Engraved(new TextBlock { Text = "UTC", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 2, 10, 0) });
            var p = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 2, 0, 2) };
            p.Children.Add(label); p.Children.Add(_utcMini); p.Children.Add(_utcMiniSub);
            ToolTip.SetTip(p, Lang.T("Ora UTC per il log; accanto l'ora locale e il tuo locator", "UTC time for the log; next to it local time and your locator", "UTC-Zeit fürs Log; daneben Ortszeit und dein Locator", "Heure UTC pour le carnet ; à côté l’heure locale et votre locator"));
            _utcMiniRow = p;
            return _utcMiniHost = new LayoutTransformControl { Child = p, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center, IsVisible = false };
        }

        /// <summary>Kleine Uhr zeigen, wenn die UTC-Gruppe ausgeblendet ist und die Geräteleiste nicht in der Kopfzeile steht.</summary>
        private void UpdateUtcMini()
        {
            if (_utcMiniHost == null) return;
            bool show = _utcCellRef is { IsVisible: false } && !_rigInHead;
            if (show == _utcMiniHost.IsVisible) return;
            _utcMiniHost.IsVisible = show;
            if (show) UpdateClock();
        }

        /// <summary>Schmale Fenster: Band, Uhr und Assistent weglassen, damit Frequenz und Knöpfe Platz haben.</summary>
        private StackPanel? _headRight;
        private LayoutTransformControl? _headFit;
        private Grid? _headCol, _headRow;
        private StackPanel? _headIcons;
        private Border? _headSeg;
        private Button? _gearBtn;
        /// <summary>Alle Symbolknöpfe oben rechts (Logbuch, Deckkraft, Pinnnadel, Zahnrad) im Stil der Pinnnadel: Leuchtstrich oben.</summary>
        private static readonly Thickness HeadIconPad = new(8, 8, 8, 3);

        /// <summary>Erst nach dem laufenden Layout: mittendrin dürfen keine Knöpfe umziehen.</summary>
        private void PostFitHead() => Avalonia.Threading.Dispatcher.UIThread.Post(FitHeadButtons, Avalonia.Threading.DispatcherPriority.Background);

        /// <summary>Trennen/Dekodieren/Skimmer verkleinern, wenn ihr Feld schmaler ist als sie selbst.</summary>
        private void FitHeadButtons()
        {
            if (_headRight == null || _headFit == null || _headCol == null || _headRow == null || _headIcons == null || _headSeg == null) return;
            double col = _headCol.Bounds.Width, beside = col - _headIcons.DesiredSize.Width - 4;
            if (col <= 0) return;
            _headRight.Measure(Size.Infinity);
            double need = _headRight.DesiredSize.Width;
            // neben den Symbolen zu eng und die Zeile darüber ist frei: dorthin, in voller Größe
            bool above = need > beside && !_rigInHead;
            if (above != ReferenceEquals(_headSeg.Parent, _headCol))
            {
                ((Panel)_headSeg.Parent!).Children.Remove(_headSeg);
                if (above) { Grid.SetRow(_headSeg, 1); _headSeg.VerticalAlignment = VerticalAlignment.Center; _headCol.Children.Add(_headSeg); }
                else { Grid.SetRow(_headSeg, 0); _headSeg.VerticalAlignment = VerticalAlignment.Stretch; _headRow.Children.Add(_headSeg); }
            }
            FitUtcMini(above, col - need - 8, beside);
            double avail = Math.Max(1, above ? col : beside);
            double scale = need > avail ? Math.Max(0.5, Math.Floor(avail / need * 100) / 100) : 1;
            double cur = _headFit.LayoutTransform is ScaleTransform st ? st.ScaleX : 1;
            if (Math.Abs(cur - scale) < 0.005) return;
            _headFit.LayoutTransform = scale < 1 ? new ScaleTransform(scale, scale) : null;
        }

        /// <summary>
        /// Kleine Uhr: links neben Trennen/Dekodieren/Skimmer; reicht der Platz nicht, eine Zeile tiefer neben den Symbolen
        /// (notfalls etwas kleiner). Ortszeit und Locator nur, wenn sie die Zeile für sich hat.
        /// </summary>
        private void FitUtcMini(bool shared, double left, double beside)
        {
            if (_utcMiniHost == null || _utcMiniRow == null || _utcMiniSub == null || !_utcMiniHost.IsVisible) return;
            _utcMiniSub.IsVisible = !shared;
            _utcMiniRow.Children[0].IsVisible = true;
            _utcMiniRow.Measure(Size.Infinity);
            double need = _utcMiniRow.DesiredSize.Width;
            bool low = shared && need > left;
            // sehr schmal: nur die Ziffern, ohne „UTC“ davor
            if (low && need * 0.8 > beside)
            {
                _utcMiniRow.Children[0].IsVisible = false;
                _utcMiniRow.Measure(Size.Infinity);
                need = _utcMiniRow.DesiredSize.Width;
            }
            Panel to = low ? _headRow! : _headCol!;
            if (!ReferenceEquals(_utcMiniHost.Parent, to))
            {
                ((Panel)_utcMiniHost.Parent!).Children.Remove(_utcMiniHost);
                Grid.SetRow(_utcMiniHost, low ? 0 : 1);
                to.Children.Add(_utcMiniHost);
            }
            double scale = low && need > beside ? Math.Max(0.1, Math.Floor(beside / need * 100) / 100) : 1;
            _utcMiniRow.Opacity = scale < 0.6 ? 0 : 1;   // zu klein zum Lesen: weglassen
            double cur = _utcMiniHost.LayoutTransform is ScaleTransform st ? st.ScaleX : 1;
            if (Math.Abs(cur - scale) >= 0.005) _utcMiniHost.LayoutTransform = scale < 1 ? new ScaleTransform(scale, scale) : null;
        }

        private void FitWidth()
        {
            double z = 1;
            try { z = Math.Max(0.5, Zoom); } catch { }
            double w = Bounds.Width / z;
            if (w <= 0) return;
            // S-Meter hat Vorrang vor der Uhr: wird es eng, verschwindet zuerst die UTC-Uhr, dann das S-Meter
            bool meter = w >= 1300;
            if (_smeterCell != null) _smeterCell.IsVisible = meter;
            if (_utcCellRef != null) _utcCellRef.IsVisible = w >= (meter ? 1640 : 1200);
            UpdateUtcMini();
            if (_bandCell != null) _bandCell.IsVisible = w >= 1040;
            Avalonia.Threading.Dispatcher.UIThread.Post(FitHeadButtons, Avalonia.Threading.DispatcherPriority.Background);
            if (_assist != null) _assist.IsVisible = _s.QsoAssistOn && w >= 980;
        }

        // ================================================================ Senden: ON AIR, Messwerte, Fortschritt

        private Control BuildMeters()
        {
            (ProgressBar bar, TextBlock val, Control row) Row(string label, IBrush color)
            {
                var g = new Grid { ColumnDefinitions = new ColumnDefinitions("34,*,52") };
                var l = new TextBlock { Text = label, FontSize = 10, Foreground = Ui.B(Ui.Muted), VerticalAlignment = VerticalAlignment.Center };
                var b = new ProgressBar { Minimum = 0, Maximum = 1, Height = 8, MinHeight = 8, MinWidth = 0, Foreground = color, Background = Ui.B(Ui.Btn), VerticalAlignment = VerticalAlignment.Center, CornerRadius = new CornerRadius(4) };
                var v = new TextBlock { FontFamily = Ui.DaMono, FontSize = 13, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Right, Text = "—" };
                Grid.SetColumn(b, 1); Grid.SetColumn(v, 2);
                g.Children.AddRange(new Control[] { l, b, v });
                return (b, v, g);
            }
            var po = Row("PO", Ui.B(Ui.Good));
            var swr = Row("SWR", WarnFg);
            var alc = Row("ALC", Ui.B(Ui.AccentText));
            _mPo = po.bar; _vPo = po.val; _mSwr = swr.bar; _vSwr = swr.val; _mAlc = alc.bar; _vAlc = alc.val;
            _swrNote = new TextBlock { FontSize = 10, Foreground = WarnFg, TextWrapping = TextWrapping.Wrap, IsVisible = false };
            var p = new StackPanel { Spacing = 5, VerticalAlignment = VerticalAlignment.Center };
            p.Children.AddRange(new[] { po.row, swr.row, alc.row, (Control)_swrNote });
            ToolTip.SetTip(p, Lang.T("Valori durante la trasmissione letti dalla radio (FT-991A: approssimati come in Hamlib)", "Values during transmit read from the radio (FT-991A: approximate, as in Hamlib)", "Messwerte beim Senden vom Gerät (FT-991A: Näherungswerte wie in Hamlib)", "Valeurs pendant l’émission lues sur le transceiver (FT-991A : approchées, comme dans Hamlib)"));
            return p;
        }

        private Control BuildTxPanel()
        {
            _txText = new TextBlock { FontFamily = Ui.DaMono, FontSize = 18, TextWrapping = TextWrapping.Wrap, MaxLines = 2, TextTrimming = TextTrimming.CharacterEllipsis };
            _txBar = new ProgressBar { Minimum = 0, Maximum = 1, Height = 4, MinHeight = 4, MinWidth = 0, Foreground = TxOrange, Background = Ui.B(Ui.Btn), Margin = new Thickness(0, 4, 0, 2) };
            _txMorse = new TextBlock { FontFamily = Ui.DaMono, FontSize = 14, Foreground = TxOrange, LetterSpacing = 2 };
            _txPanel = new StackPanel { Margin = new Thickness(2, 6, 0, 0), IsVisible = false };
            _txPanel.Children.AddRange(new Control[] { _txText, _txBar, _txMorse });
            ToolTip.SetTip(_txPanel, Lang.T("Trasmissione in corso: in arancione il testo già trasmesso, sottolineato il carattere attuale (Esc ferma)", "Transmitting: already sent text in orange, current character underlined (Esc stops)", "Sendet gerade: Gesendetes in Orange, das aktuelle Zeichen unterstrichen (Esc bricht ab)", "Émission : texte déjà envoyé en orange, caractère en cours souligné (Échap arrête)"));
            return _txPanel;
        }

        /// <summary>Neuer Text geht raus: an den geplanten Text anhängen (oder neu beginnen, wenn gerade nichts läuft).</summary>
        private void BeginTx(string text)
        {
            bool idle = _txPlan.Length == 0 || _txDone >= NonSpace(_txPlan.ToString());
            if (idle) { _txPlan.Clear(); _txDone = 0; _swrGuard.Reset(); }
            if (_txPlan.Length > 0) _txPlan.Append(' ');
            _txPlan.Append(text.ToUpperInvariant().Replace("|", ""));
            _txActive = DateTime.UtcNow;
            // eigene Sendung beginnt: Zeilenende, damit sie nicht an den Empfang davor angehängt wird
            if (_rxHeard.Length > 0 && _rxHeard[^1] != '\n') _rxHeard.Append('\n');
            if (_qsoText.Length > 0 && _qsoText[^1] != '\n') _qsoText.Append('\n');
            // in der Zeile „TX ›“ ein Leerzeichen zwischen zwei Aussendungen
            if (idle && _echoText.Length > 0 && _echoText[^1] != ' ') _echoText.Append(' ');
            AssistSent(text);
            RenderTx();
        }

        private static int NonSpace(string s) { int n = 0; foreach (char c in s) if (!char.IsWhiteSpace(c)) n++; return n; }

        private void OnTxEcho(string c)
        {
            if (_txPlan.Length == 0) return;
            foreach (char ch in c) if (!char.IsWhiteSpace(ch) && ch != '|') _txDone++;
            _txActive = DateTime.UtcNow;
            RenderTx();
        }

        private void EndTx()
        {
            _txQuietUntil = DateTime.UtcNow + TxTail;
            _txPlan.Clear(); _txDone = 0;
            _txPanel.IsVisible = false;
            _echo.IsVisible = true;
            SetActiveMacro(-1);
            CqTxEnded();
        }

        private void RenderTx()
        {
            string plan = _txPlan.ToString();
            int total = NonSpace(plan);
            if (total == 0) { _txPanel.IsVisible = false; _echo.IsVisible = true; return; }
            int done = Math.Min(_txDone, total);
            var inl = new InlineCollection();
            var sb = new StringBuilder();
            int k = 0, state = 0;   // 0 gesendet, 1 aktuell, 2 Rest
            char current = '\0';
            void Flush()
            {
                if (sb.Length == 0) return;
                var r = new Run(sb.ToString()) { Foreground = state == 0 ? TxOrange : TxRest };
                inl.Add(r); sb.Clear();
            }
            foreach (char ch in plan)
            {
                int st = char.IsWhiteSpace(ch) ? (k < done ? 0 : 2) : k < done ? 0 : k == done ? 1 : 2;
                if (st == 1)
                {
                    Flush();
                    current = ch;
                    inl.Add(new Run(ch.ToString()) { Foreground = Brushes.White, FontWeight = FontWeight.Bold, TextDecorations = TextDecorations.Underline });
                    state = 2;
                    k++;
                    continue;
                }
                if (st != state) { Flush(); state = st; }
                sb.Append(ch);
                if (!char.IsWhiteSpace(ch)) k++;
            }
            Flush();
            _txText.Inlines = inl;
            _txBar.Value = total == 0 ? 0 : (double)done / total;
            _txMorse.Text = current != '\0' && MorseCode.Encode.TryGetValue(current, out var code)
                ? current + "   " + string.Join(' ', code.Select(e => e == '.' ? '·' : '−'))
                : " ";
            _txPanel.IsVisible = true;
            _echo.IsVisible = false;
        }

        private void SetActiveMacro(int i)
        {
            if (_activeMacro == i) return;
            if (_activeMacro >= 0 && _activeMacro < 8)
            {
                var old = _macroButtons[_activeMacro];
                old.BorderBrush = Ui.B(Ui.BtnEdge); old.ClearValue(Button.BorderThicknessProperty);
                Ui.SetLed(old, _activeMacro == 0 && _cq.Active);
            }
            _activeMacro = i;
            // gerade gesendetes Makro: LED leuchtet, Rahmen orange
            if (i >= 0 && i < 8) { _macroButtons[i].BorderBrush = TxOrange; _macroButtons[i].BorderThickness = new Thickness(1.5); Ui.SetLed(_macroButtons[i], true); }
        }

        /// <summary>Alle 120 ms: ON AIR, Rahmen, Messwerte, SWR-Grenze, Ende des Sendens.</summary>
        private void UpdateTx()
        {
            var t = _engine.Tci;
            bool tx = t != null && t.Ready && t.Trx;
            if (tx != _txShown)
            {
                _txShown = tx;
                // beim Senden roter Rahmen; die Beleuchtung des Displays wechselt in LcdPanel
                _freqCell.BorderBrush = tx ? Ui.B(Color.FromRgb(0xFF, 0x4D, 0x3D)) : Ui.B(Ui.Line);
                _freqLabel.Foreground = tx ? Brushes.White : Ui.B(Ui.Muted);
                _freqLabel.FontWeight = tx ? FontWeight.Bold : FontWeight.Normal;
                _bandBox.IsVisible = !tx;
                _meterBox.IsVisible = tx;
                _swrNote.IsVisible = false;
            }
            if (tx)
            {
                _txActive = DateTime.UtcNow;
                var m = t as ITxMeters;
                double po = m?.TxPowerW ?? double.NaN, swr = m?.TxSwr ?? double.NaN, alc = m?.TxAlc ?? double.NaN;
                _mPo.Value = double.IsNaN(po) ? 0 : Math.Clamp(po / 100.0, 0, 1);
                _vPo.Text = double.IsNaN(po) ? "—" : $"{po:0} W";
                _mSwr.Value = double.IsNaN(swr) ? 0 : Math.Clamp((swr - 1) / 2.0, 0, 1);
                _vSwr.Text = double.IsNaN(swr) ? "—" : swr.ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ',');
                _mAlc.Value = double.IsNaN(alc) ? 0 : alc;
                _vAlc.Text = double.IsNaN(alc) ? "—" : alc < 0.5 ? "OK" : $"{alc * 100:0} %";
                double lim = _s.SwrLimit;
                // nur wenn CWKey selbst sendet (nicht beim Abstimmen des Tuners oder Senden aus einem anderen Programm)
                if (!double.IsNaN(swr) && lim >= 1.1 && _txPlan.Length > 0)
                {
                    _swrNote.IsVisible = swr >= lim * 0.8;
                    _swrNote.Text = Lang.T($"SWR alto – limite {lim:0.0}", $"High SWR – limit {lim:0.0}", $"SWR hoch – Grenze {lim:0.0}".Replace('.', ','), $"SWR élevé – limite {lim:0.0}");
                    // zwei Messungen hintereinander über der Grenze: Senden abbrechen
                    if (_swrGuard.Trips(swr, lim, m?.TxSwrReading ?? -1))
                    {
                        _cq.Stop(HfSunSdr.Morse.CqRepeat.StopReason.Swr);
                        StopTx();
                        string v = swr.ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ',');
                        Flash(Lang.T($"SWR {v} sopra il limite: trasmissione fermata – controlla antenna e accordatore", $"SWR {v} above the limit: transmission stopped – check antenna and tuner", $"SWR {v} über der Grenze: Senden abgebrochen – Antenne und Tuner prüfen", $"SWR {v} au-dessus de la limite : émission arrêtée – vérifier l’antenne et le coupleur"), 10, error: true);
                        Log($"SWR {v} > {lim:0.0}: TX stop");
                    }
                }
            }
            else if (_txPlan.Length > 0 && _engine.TxQueueEmpty && (DateTime.UtcNow - _txActive).TotalSeconds > 1.5) EndTx();
            else if (_txPlan.Length > 0 && (DateTime.UtcNow - _txActive).TotalSeconds > 20) EndTx();   // nichts mehr gehört
        }

        // ================================================================ Rufzeichen aus dem Text

        private Control BuildChips()
        {
            _chips = new WrapPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var label = new TextBlock { Text = Lang.T("Nominativi nel testo:", "Callsigns in the text:", "Rufzeichen erkannt – übernehmen:", "Indicatifs du texte :"), FontSize = 11, Foreground = Ui.B(Ui.Muted), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
            var row = new DockPanel { Margin = new Thickness(12, 6, 8, 6) };
            DockPanel.SetDock(label, Dock.Left);
            row.Children.Add(label); row.Children.Add(_chips);
            _chipBar = new Border { Child = row, BorderBrush = Ui.B(Ui.Line), BorderThickness = new Thickness(0, 1, 0, 0), IsVisible = false };
            ToolTip.SetTip(_chipBar, Lang.T("Clic: il nominativo va nella casella. Verde = nuova, giallo ✓ = già collegata su un'altra banda, rosso ⚠ = già collegata su questa banda, grigio = non nel database SCP, «?» = correzione proposta", "Click: the callsign goes to the box. Green = new, yellow ✓ = worked on another band, red ⚠ = already worked on this band, grey = not in the SCP database, \"?\" = suggested correction", "Klick: Rufzeichen in das Feld übernehmen. Grün = neu, gelb ✓ = auf einem anderen Band gearbeitet, rot ⚠ = auf diesem Band schon gearbeitet, grau = nicht in der SCP-Datenbank, „?“ = Korrekturvorschlag", "Clic : l’indicatif va dans le champ. Vert = nouveau, jaune ✓ = contacté sur une autre bande, rouge ⚠ = déjà contacté sur cette bande, gris = absent de la base SCP, « ? » = correction proposée"));
            return _chipBar;
        }

        private void UpdateChips()
        {
            _chipsDirty = false;
            var cty = _engine.Cty;
            var db = _engine.Calls;
            int n = Math.Min(_rxText.Length, 500);
            string recent = OthersOnly(_rxText.ToString(_rxText.Length - n, n));
            // eigenes Rufzeichen, auch verlesen (DA6NED, DA6NEN beim Mitlesen des eigenen Signals), nicht vorschlagen
            var calls = cty == null ? new List<string>() : QsoText.Calls(recent, w => cty.Check(w).Valid && !(_s.MyCall.Length > 2 && Near(w, _s.MyCall)), _s.MyCall, 4);
            // neuer Motor (CWK 1.4): das aus den DeepCW-Wahrscheinlichkeiten nachgelesene Rufzeichen kommt nach vorn
            // und ersetzt die verlesene Schreibweise aus dem Text (DL1EBC → DL1ABC)
            if (_engine.MainCall(recent) is { } read && !(_s.MyCall.Length > 2 && Near(read, _s.MyCall)))
            {
                calls.RemoveAll(c => c != read && Near(c, read));
                calls.Remove(read);
                calls.Insert(0, read);
            }
            var items = new List<(string call, int kind)>();   // 0 bekannt, 1 unbekannt, 2 Korrektur
            foreach (var c in calls)
            {
                bool known = db?.Contains(c) == true;
                items.Add((c, known ? 0 : 1));
                if (!known && db?.Correct(c) is { } fix && fix != c && !calls.Contains(fix) && !items.Any(x => x.call == fix)) items.Add((fix, 2));
            }
            _chips.Children.Clear();
            foreach (var (call, kind) in items.Take(5))
            {
                bool cur = string.Equals(call, _s.Call, StringComparison.OrdinalIgnoreCase);
                // neu = grün (unbekannt grau), auf anderem Band gearbeitet = gelb, auf diesem Band oder Contest-Dupe = rot
                var worked = StateOf(call, _engine.Tci?.Ready == true ? _engine.Tci.FreqA : 0, out var bands);
                Color? wc = worked == WorkedState.ThisBand ? WorkedHere : worked == WorkedState.OtherBand ? WorkedOther : null;
                string mark = worked == WorkedState.ThisBand ? "  ⚠ " + (_s.ContestMode ? "DUPE" : PrettyBand(Adif.Band(_engine.Tci!.FreqA)))
                    : worked == WorkedState.OtherBand ? "  ✓ " + string.Join(" ", bands.Take(2).Select(PrettyBand)) + (bands.Count > 2 ? " …" : "") : "";
                var b = new Button
                {
                    Content = (kind == 2 ? call + " ?" : call) + mark, FontFamily = Ui.DaMono, FontSize = 12, Padding = new Thickness(10, 1), MinHeight = 0,
                    CornerRadius = new CornerRadius(11), Margin = new Thickness(0, 0, 6, 0), BorderThickness = new Thickness(1),
                    Background = cur ? new SolidColorBrush(Color.FromArgb(0x26, Ui.Accent.R, Ui.Accent.G, Ui.Accent.B)) : wc is { } bg ? new SolidColorBrush(Color.FromArgb(0x26, bg.R, bg.G, bg.B)) : kind == 0 ? new SolidColorBrush(Color.FromRgb(0x12, 0x36, 0x1F)) : Ui.B(Ui.Btn),
                    BorderBrush = cur ? Ui.B(Ui.Accent) : wc is { } bd ? Ui.B(bd) : kind == 0 ? Ui.B(Ui.Good) : Ui.B(Ui.FieldLine),
                    Foreground = wc is { } fg ? Ui.B(fg) : cur ? Ui.B(Ui.AccentText) : kind == 0 ? Ui.B(Ui.Good) : Ui.B(Ui.Text),
                };
                string pick = call;
                b.Click += (_, _) => { _call.Text = pick; _chipsDirty = true; };
                _chips.Children.Add(b);
            }
            _chipBar.IsVisible = _chips.Children.Count > 0;
        }

        /// <summary>Zwei Rufzeichen unterscheiden sich um höchstens ein Zeichen (vertauscht, zu viel oder zu wenig).</summary>
        private static bool Near(string a, string b)
        {
            if (Math.Abs(a.Length - b.Length) > 1) return false;
            int i = 0, j = 0, diff = 0;
            while (i < a.Length && j < b.Length)
            {
                if (a[i] == b[j]) { i++; j++; continue; }
                if (++diff > 1) return false;
                if (a.Length > b.Length) i++; else if (b.Length > a.Length) j++; else { i++; j++; }
            }
            return diff + (a.Length - i) + (b.Length - j) <= 1;
        }

        // ================================================================ QSO-Assistent

        private Control BuildAssistant()
        {
            _assist = new QsoAssistant { Margin = new Thickness(10, 2, 0, 0), IsVisible = _s.QsoAssistOn };
            _assist.RstSent.Text = _s.Rst;
            _assist.OpenQrz += OpenQrzPage;
            _assist.OpenLog += OpenLogbook;
            _assist.OpenLogFor += c => OpenLogbook(c);
            _assist.LogRequested += () => { if (!_s.ContestMode) LogQso(); };
            _assist.GridChanged += ShowWay;
            _assist.SetContestMode(_s.ContestMode);
            _assist.OpName.TextChanged += (_, _) => { if (!_s.ContestMode) _s.OpName = (_assist.OpName.Text ?? "").Trim(); };
            _assist.RstSent.TextChanged += (_, _) =>
            {
                string r = (_assist.RstSent.Text ?? "").Trim().ToUpperInvariant();
                if (r.Length > 0 && r != _s.Rst) { _s.Rst = r; _dirty = true; }
            };
            _qrz.SetLogin(_s.QrzUser, _s.QrzPassword);
            _assist.Clear(QrzActive);
            // ADIF-Datei im Hintergrund lesen: schon gearbeitet und die letzten QSOs
            string file = string.IsNullOrWhiteSpace(_s.LogFile) ? DefaultLogFile() : _s.LogFile;
            Task.Run(() => AdifLog.Load(file)).ContinueWith(t =>
            {
                Avalonia.Threading.Dispatcher.UIThread.Post(() =>
                {
                    _adif = t.Result;
                    foreach (var q in _adif.Recent(10).AsEnumerable().Reverse()) _recent.Insert(0, (q.Utc, q.Call, PrettyBand(q.Band), "", true));
                    ShowRecent();
                    if (_s.Call.Length > 0) OnCallChanged();
                });
            }, TaskScheduler.Default);
            return _assist;
        }

        private bool QrzActive => _s.QrzLookupOn && _qrz.HasLogin;

        private void ShowRecent() => _assist.SetRecent(_recent.Take(QsoAssistant.RecentMax));

        /// <summary>Rufzeichen geändert: nach kurzer Pause Assistent füllen (beim Tippen nicht bei jedem Buchstaben).</summary>
        // ✕ im Rufzeichenfeld (0.9.8): leert das Feld und setzt den QSO-Assistenten zurück
        private Border? _callClear;
        private static readonly IBrush ClearBg = new SolidColorBrush(Color.FromRgb(0x30, 0x36, 0x3D));
        private static readonly IBrush ClearHot = new SolidColorBrush(Color.FromRgb(0xDA, 0x36, 0x33));

        private Control BuildCallClear()
        {
            var x = new TextBlock { Text = "✕", FontSize = 10, Foreground = Ui.B(Ui.Text), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            _callClear = new Border
            {
                Width = 16, Height = 16, CornerRadius = new CornerRadius(8), Background = ClearBg, Child = x,
                Margin = new Thickness(0, 0, 4, 0), VerticalAlignment = VerticalAlignment.Center, Cursor = new Cursor(StandardCursorType.Hand),
                IsVisible = !string.IsNullOrWhiteSpace(_s.Call),
            };
            ToolTip.SetTip(_callClear, Lang.T("Svuota nominativo e assistente QSO", "Clear callsign and QSO assistant", "Rufzeichen und QSO-Assistent leeren", "Vider l’indicatif et l’assistant QSO"));
            _callClear.PointerEntered += (_, _) => { _callClear.Background = ClearHot; x.Foreground = Brushes.White; };
            _callClear.PointerExited += (_, _) => { _callClear.Background = ClearBg; x.Foreground = Ui.B(Ui.Text); };
            _callClear.PointerPressed += (_, e) => { e.Handled = true; ClearCallAndAssistant(); };
            return _callClear;
        }

        private void ClearCallAndAssistant()
        {
            _call.Text = "";
            _s.Call = "";
            _qsoText.Clear();
            _assistCall = "";
            _callLookupAt = DateTime.MaxValue;
            _assist.Clear(QrzActive);
            _chipsDirty = true;
            if (_callClear != null) { _callClear.IsVisible = false; _callClear.Background = ClearBg; }
            _call.Focus();
        }

        private void CallEdited(bool fresh)
        {
            if (fresh)
            {
                // der Rapport kam oft schon vor dem Rufzeichen: ab der Zeile, in der das Rufzeichen zuletzt
                // vorkam, gehört der Text zu diesem QSO (nicht der Rest vom QSO davor)
                _qsoText.Clear();
                int n = Math.Min(_rxHeard.Length, 600);
                string recent = _rxHeard.ToString(_rxHeard.Length - n, n);
                string c = (_s.Call ?? "").Trim().ToUpperInvariant();
                int at = c.Length >= 3 ? recent.LastIndexOf(c, StringComparison.OrdinalIgnoreCase) : -1;
                if (at >= 0)
                {
                    int line = recent.LastIndexOf('\n', at);
                    _qsoText.Append(recent[(line + 1)..]);
                }
            }
            _callLookupAt = DateTime.UtcNow.AddMilliseconds(500);
            _chipsDirty = true;
        }

        private void CheckCallLookup()
        {
            if (DateTime.UtcNow < _callLookupAt) return;
            _callLookupAt = DateTime.MaxValue;
            OnCallChanged();
        }

        private async void OnCallChanged()
        {
            string call = (_s.Call ?? "").Trim().ToUpperInvariant();
            if (call == _assistCall && call.Length > 0) return;
            _assistCall = call;
            _qrz.SetLogin(_s.QrzUser, _s.QrzPassword);
            if (call.Length < 3) { _assist.Clear(QrzActive); return; }
            var ent = _engine.Cty?.Lookup(call);
            var before = _adif.Worked(call);
            var worked = before.Select(q => PrettyBand(q.Band)).Where(b => b.Length > 0).ToList();
            long hz = _engine.Tci?.Ready == true ? _engine.Tci.FreqA : 0;
            string band = PrettyBand(Adif.Band(hz));
            _assist.SetCall(call, ent == null ? null : $"{ent.Prefix} · {ent.Continent}", QrzActive, worked, band.Length > 0 ? band : null,
                ent?.Name, before.Count > 0 ? before[0].Utc : null, before.Count > 0 ? PrettyBand(before[0].Band) : null);
            if (_s.ContestMode && _s.ContestDupeWarn)
            {
                EnsureContest();
                bool dupe = _contest!.IsDupe(call, hz);
                _assist.SetDupe(dupe);
                if (dupe) Flash(Lang.T($"{call} già nel log del contest su questa banda", $"{call} already in the contest log on this band", $"{call} schon im Contest-Log auf diesem Band", $"{call} déjà dans le carnet de contest sur cette bande"), 5, error: true);
            }
            if (!_s.QrzLookupOn) _assist.SetQrzStatus(null, true);   // bewusst ausgeschaltet: kein Hinweis
            else if (!_qrz.HasLogin) _assist.SetQrzStatus(Lang.T("QRZ.com: mancano utente e password (⚙ › Log)", "QRZ.com: user and password missing (⚙ › Log)", "QRZ.com: Benutzername und Passwort fehlen (⚙ › Logbuch)", "QRZ.com : identifiant et mot de passe manquants (⚙ › Carnet)"), false);
            else _assist.SetQrzStatus(Lang.T("QRZ.com: ricerca …", "QRZ.com: looking up …", "QRZ.com: wird abgefragt …", "QRZ.com : recherche …"), true);
            if (ent != null) ToolTip.SetTip(_assist, $"{ent.Name} · CQ {ent.CqZone} · ITU {ent.ItuZone}");
            // ohne QRZ: Entfernung grob bis zur Mitte des Landes
            string? dist = ent != null && (ent.Lat != 0 || ent.Lon != 0) ? Dist(ent.Lat, ent.Lon, approx: true) : null;
            _assist.SetDetails(null, ent?.Name, null, dist);
            _wayRough = dist;
            var known = _adif.Known(call);
            _assist.Fill(FieldSource.Log, known.Name, known.Qth, known.Grid);
            ShowWay();
            AutoFillFromText();
            if (!QrzActive) return;
            var info = await _qrz.LookupAsync(call);
            if (call != _assistCall) return;   // inzwischen ein anderes Rufzeichen
            if (info == null)
            {
                if (_qrz.LastError.Length > 0) Log("QRZ XML: " + _qrz.LastError);
                _assist.SetQrzStatus("QRZ.com: " + (_qrz.LastError.Length > 0 ? _qrz.LastError : Lang.T("nessun dato", "no data", "keine Daten", "pas de données")), false);
                return;
            }
            // geladen: „QRZ.com“ steht über den Feldern, eine eigene Zeile braucht nur der Fehler
            _assist.SetQrzStatus(info.Name.Length > 0 ? null
                : "QRZ.com: " + (_qrz.LastError.Length > 0 ? _qrz.LastError : Lang.T("nessun nome (abbonamento XML?)", "no name (XML subscription?)", "kein Name geliefert (XML-Abo?)", "pas de prénom (abonnement XML ?)")), false);
            string? d2 = Locator.TryParse(info.Grid, out double la, out double lo) ? Dist(la, lo, false)
                : info.Lat != 0 || info.Lon != 0 ? Dist(info.Lat, info.Lon, false) : dist;
            _assist.SetDetails(info.Name, info.Qth.Length > 0 ? info.Qth : ent?.Name, info.Grid, d2);
            _wayRough = d2;
            // was die Station selbst gegeben hat oder im eigenen Log steht, geht vor (nicht das Land als Ersatz fürs QTH)
            _assist.Fill(FieldSource.Qrz, QrzXml.FirstName(info.Name), info.Qth.Trim(), QsoFacts.IsGrid((info.Grid ?? "").Trim().ToUpperInvariant()) ? info.Grid : null);
            ShowWay();
        }

        // Entfernung ohne Locator im Feld: aus den QRZ-Daten oder grob bis zur Landesmitte
        private string? _wayRough;

        /// <summary>Entfernung und Richtung: genau mit dem Locator im Feld, sonst grob.</summary>
        private void ShowWay()
        {
            string g = (_assist.OpGrid.Text ?? "").Trim();
            _assist.SetWay(Locator.TryParse(g, out double la, out double lo) ? Dist(la, lo, false) : _wayRough);
        }

        /// <summary>Entfernung und Richtung vom eigenen Locator; null ohne eigenen Locator.</summary>
        private string? Dist(double lat, double lon, bool approx)
        {
            if (!Locator.TryParse(_s.MyLocator, out double myLat, out double myLon)) return null;
            var (km, deg) = Locator.DistanceBearing(myLat, myLon, lat, lon);
            return (approx ? "≈ " : "") + $"{km:0} km · {deg:0}°";
        }

        private void AutoFillFromText()
        {
            if (_s.Call.Length == 0 || _assist == null) return;
            string t = _qsoText.ToString();
            if (_s.ContestMode)
                _assist.FillHeard(Once(QsoText.ExchangeRst(t)), Once(QsoText.Exchange(t, ContestPreset.Find(_s.ContestPreset).RcvdFields)));
            else
            {
                _assist.FillHeard(QsoFacts.Rst(t), QsoFacts.Name(t, OwnWords), QsoFacts.Qth(t, OwnWords), QsoFacts.Locator(t, _s.MyLocator));
                if (_sentToCall && QsoFacts.Goodbye(t)) _byeHeard = true;
            }
            static Heard? Once(string? v) => v == null ? null : new Heard(v, 2);   // im Contest wie bisher durchgehend grün
        }

        // ---------------------------------------------------------------- Rapport vorschlagen, ans Loggen erinnern

        private bool _sentToCall, _byeHeard, _byeSent;
        private readonly List<(DateTime utc, double dbm, double snr)> _signal = new();

        /// <summary>Neue Station im Rufzeichenfeld oder Feld leer: Erinnerung und Verabschiedung gelten nicht mehr.</summary>
        private void AssistNewStation()
        {
            _sentToCall = _byeHeard = _byeSent = false;
            _assist?.Remind(null);
        }

        /// <summary>Eigene Sendung an die Station im Feld: danach ist der Rapport gegeben, und 73 zählt als Ende des QSOs.</summary>
        private void AssistSent(string text)
        {
            if ((_s.Call ?? "").Length < 3 || _s.ContestMode) return;
            _sentToCall = true;
            if (QsoFacts.Rst(text) != null) _assist.EndSuggestion();
            if (QsoFacts.Goodbye(text)) _byeSent = true;
        }

        private bool LogReminder => (_byeHeard || _byeSent) && !_s.ContestMode && !_s.AudioOnly && (_s.Call ?? "").Length >= 3;

        private void AssistTick()
        {
            var now = DateTime.UtcNow;
            var rt = _engine.Tci;
            double dbm = rt != null && rt.Ready ? rt.RxDbm : double.NaN, snr = _engine.Receiver.Decoder.SnrDb;
            // nur Signale der Gegenstation: nicht beim Senden, und nur solange der Decoder wirklich etwas hört
            if (!TxQuiet && !double.IsNaN(dbm) && snr >= 6) _signal.Add((now, dbm, snr));
            _signal.RemoveAll(x => (now - x.utc).TotalSeconds > 12);
            if (_signal.Count >= 8 && (_s.Call ?? "").Length >= 3 && !_s.ContestMode)
            {
                // CW tastet das S-Meter: die oberen Werte sind das Signal, die unteren die Pausen
                var top = _signal.Select(x => x.dbm).OrderBy(x => x).ToList();
                _assist.Suggest(QsoFacts.SuggestRst(top[(int)(top.Count * 0.8)], _signal.Max(x => x.snr)));
            }
            bool sending = TxQuiet || _cq.Active;
            bool on = LogReminder && !sending;
            _assist.Remind(on ? _byeHeard : null);
            // LOG QSO leuchtet: heller Rand und Schein, solange das QSO noch nicht geloggt ist
            if (on == (_logQsoBtn.Effect != null)) return;
            if (on)
            {
                _logQsoBtn.Effect = new DropShadowEffect { Color = Ui.LogLed, BlurRadius = 14, OffsetX = 0, OffsetY = 0, Opacity = 0.9 };
                _logQsoBtn.BorderBrush = Ui.B(Ui.LogLed);
            }
            else
            {
                _logQsoBtn.Effect = null;
                _logQsoBtn.ClearValue(BorderBrushProperty);
            }
        }

        /// <summary>Nach dem Loggen: in die Liste der letzten QSOs und ins „schon gearbeitet“.</summary>
        private void AddRecent(Qso q, IReadOnlyList<(string name, bool ok)> results)
        {
            long hz = q.TxFrequencyHz > 0 ? q.TxFrequencyHz : q.FrequencyHz;
            string band = Adif.Band(hz);
            _adif.Add(new LoggedQso(q.Call, band, q.StartUtc, q.Name, q.Qth, q.Grid));
            _chipsDirty = true;
            static string Short(string n) => n switch { "QRZ.com" => "QRZ", "Log4OM" => "L4OM", _ => n };
            string status = results.Count == 0 ? Lang.T("file ✓", "file ✓", "Datei ✓", "fichier ✓") : string.Join(" ", results.Select(r => Short(r.name) + (r.ok ? " ✓" : " ✗")));
            _recent.Insert(0, (q.StartUtc, q.Call, PrettyBand(band), status, results.All(r => r.ok)));
            if (_recent.Count > 20) _recent.RemoveAt(_recent.Count - 1);
            ShowRecent();
        }
    }
}
