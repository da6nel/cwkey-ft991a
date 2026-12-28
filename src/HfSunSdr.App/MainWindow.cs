// HF-Sun-SDR — decodificatore e keyer CW per SunSDR2 DX via TCI
// Copyright (C) 2026 IZ0JNY
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using HfSunSdr.Morse;
using HfSunSdr.Settings;

namespace HfSunSdr.App
{
    /// <summary>Riga dell'elenco dello skimmer.</summary>
    public sealed class SkimmerRow : INotifyPropertyChanged
    {
        public int Id { get; init; }
        public long FrequencyHz { get; set; }
        private string _freq = "", _call = "", _wpm = "", _text = "", _m1 = "", _m2 = "";
        /// <summary>«▶1» se qui è stato decodificato l'ultimo 599.</summary>
        public string Mark1 { get => _m1; set => Set(ref _m1, value, nameof(Mark1)); }
        /// <summary>«▶2» se qui è stato decodificato il penultimo 599.</summary>
        public string Mark2 { get => _m2; set => Set(ref _m2, value, nameof(Mark2)); }
        public string Freq { get => _freq; set => Set(ref _freq, value, nameof(Freq)); }
        public string Call { get => _call; set => Set(ref _call, value, nameof(Call)); }
        private IBrush _callBrush = Brushes.Gold;
        /// <summary>Farbe des Rufzeichens: neu, auf anderem oder auf diesem Band gearbeitet.</summary>
        public IBrush CallBrush
        {
            get => _callBrush;
            set { if (!ReferenceEquals(_callBrush, value)) { _callBrush = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CallBrush))); } }
        }
        public string Wpm { get => _wpm; set => Set(ref _wpm, value, nameof(Wpm)); }
        public string Text { get => _text; set => Set(ref _text, value, nameof(Text)); }
        /// <summary>Tutto il testo decodificato dallo skimmer per questo segnale (si riporta nella decodifica).</summary>
        public string FullText { get; set; } = "";
        public event PropertyChangedEventHandler? PropertyChanged;
        private void Set(ref string f, string v, string n)
        {
            if (f == v) return;
            f = v;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));
        }
    }

    /// <summary>
    /// Finestra principale, piccola: stato della radio, cascata e testo decodificato (oppure l'elenco dello
    /// skimmer), tasti F1–F8 delle macro, riga per scrivere e trasmettere.
    /// </summary>
    public sealed partial class MainWindow : Window
    {
        private readonly AppSettings _s;
        private readonly Engine _engine;
        private readonly HWaterfall _wf = new();
        private readonly Slider _white = new() { Minimum = 0, Maximum = 100, Width = 70, MinHeight = 0, Height = 20, Padding = new Thickness(0), Margin = new Thickness(0, -6, 0, -6), VerticalAlignment = VerticalAlignment.Center };
        private LayoutTransformControl? _zoomHost;
        private readonly TextBox _tx, _call;
        private readonly SelectableTextBlock _rx;
        private readonly ScrollViewer _rxScroll;
        private readonly Avalonia.Controls.Documents.Run _rxPending = new() { Foreground = new SolidColorBrush(Color.FromRgb(140, 150, 160)) };
        private readonly NumericUpDown _txWpm;
        private readonly TextBlock _status, _rxInfo, _echo;
        private readonly Border _dot;
        private readonly Button _link;
        private readonly ListBox _skimList;
        private ToggleButton _skimTrust = null!;
        private readonly SolidColorBrush _textBrush = new(Colors.White);
        private readonly ProgressBar _level;
        private readonly ToggleButton _tabDecode, _tabSkim, _tabMacro, _pin;
        private readonly List<string> _sent599 = new();
        private readonly Panel _decodePanel, _skimPanel;
        private readonly MacroEditor _macroPanel;
        private readonly BandStrip _strip = new() { Height = 64 };
        private readonly SMeter _sMeter = new();
        private TextBlock _macroTitle = null!, _sMeterTitle = null!;
        /// <summary>Nur für Bildschirmfotos: S-Meter in der Sendeanzeige zeigen.</summary>
        internal bool MeterTxPreview;

        /// <summary>S-Meter: beim Empfang die Signalstärke, beim Senden Leistung, SWR und ALC (wie die Sendeanzeige).</summary>
        private void UpdateSMeter()
        {
            var rt = _engine.Tci;
            bool tx = MeterTxPreview || (rt != null && rt.Ready && rt.Trx);
            if (tx)
            {
                var m = rt as HfSunSdr.Rig.ITxMeters;
                double po = m?.TxPowerW ?? double.NaN, swr = m?.TxSwr ?? double.NaN, alc = m?.TxAlc ?? double.NaN;
                if (MeterTxPreview && double.IsNaN(po)) { po = 95; swr = 1.3; alc = 0.2; }
                double max = rt is HfSunSdr.Rig.IRigControls rc && rc.MaxPowerW > 0 ? rc.MaxPowerW : 100;
                _sMeter.SetTx(po, swr, alc, max, _s.SwrLimit);
                _sMeterTitle.Text = "PO · SWR · ALC";
                return;
            }
            double dbm = rt != null && rt.Ready ? rt.RxDbm : double.NaN;
            if (RigPreview && double.IsNaN(dbm)) dbm = -63;
            _sMeter.Set(dbm);
            _sMeterTitle.Text = "S-METER";
        }
        /// <summary>Erhabene Makrotaste: oben etwas heller als unten.</summary>
        private static IBrush MacroBg => Ui.BtnFace;
        private readonly List<(long hz, string call, DateTime utc)> _reports = new();
        private readonly Button[] _macroButtons = new Button[8];
        private readonly ObservableCollection<SkimmerRow> _rows = new();
        private readonly Dictionary<int, SkimmerRow> _rowById = new();
        private readonly Dictionary<int, string> _spotted = new();
        private readonly StringBuilder _rxText = new();
        private readonly StringBuilder _echoText = new();
        private Border? _echoClear;
        private Button? _rxNew;
        private bool _rxFollow = true, _rxOwn;
        /// <summary>Marker im Puffer des dekodierten Textes: Anfang und Ende der eigenen Sendung (Mithörton).</summary>
        private const char OwnOn = '\u0001', OwnOff = '\u0002';
        private static readonly IBrush OwnBrush = new SolidColorBrush(Color.FromRgb(0xC9, 0x8A, 0x40));

        private void OpenOwnLine()
        {
            if (_rxText.Length > 0 && _rxText[^1] != '\n') _rxText.Append('\n');
            _rxText.Append(OwnOn);
            _rxOwn = true;
        }

        /// <summary>
        /// Nur der Text der Gegenstationen: eigene Sendung (zwischen den Markern) fällt heraus, damit z. B. FT991A oder G5RV
        /// aus der eigenen Stationsbeschreibung nicht als Rufzeichen vorgeschlagen werden. Ein Ausschnitt kann mitten in
        /// einer eigenen Zeile beginnen (nur Ende-Marker) oder enden (Anfang ohne Ende).
        /// </summary>
        internal static string OthersOnly(string text)
        {
            var sb = new StringBuilder(text.Length);
            int firstOn = text.IndexOf(OwnOn), firstOff = text.IndexOf(OwnOff);
            bool own = firstOff >= 0 && (firstOn < 0 || firstOff < firstOn);
            foreach (char c in text)
            {
                if (c == OwnOn) { own = true; sb.Append(' '); }
                else if (c == OwnOff) own = false;
                else if (!own) sb.Append(c);
            }
            return sb.ToString();
        }

        private void CloseOwnLine()
        {
            _rxOwn = false;
            // nichts mitgehört: leeren Abschnitt wieder entfernen
            if (_rxText.Length > 0 && _rxText[^1] == OwnOn) { _rxText.Length--; return; }
            while (_rxText.Length > 0 && _rxText[^1] == ' ') _rxText.Length--;
            _rxText.Append(OwnOff).Append('\n');
        }

        private void ClearEcho()
        {
            _echoText.Clear(); _echo.Text = " ";
            if (_echoClear != null) _echoClear.IsVisible = false;
        }
        private readonly ToggleButton _xit;
        private bool _xitSent;
        private int _ticks;
        private int _sentWpm = -1;
        private DateTime _qsoStart = DateTime.UtcNow;
        private DateTime _callSentAt = DateTime.MaxValue, _statusAt = DateTime.MinValue;
        private string? _lastStatusCall;
        private long _lastStatusHz;

        /// <summary>Schrift für Status, Felder und Listen: DA6NEL Mono (eingebettet).</summary>
        private static FontFamily Mono => Ui.DaMono;
        /// <summary>Ersatzschriften hinter einer selbst gewählten Schrift (⚙ › Anzeige).</summary>
        private const string MonoFallback = "Cascadia Mono, Consolas, Menlo, DejaVu Sans Mono, monospace";

        public MainWindow(AppSettings s)
        {
            _s = s;
            _engine = new Engine(s);
            Title = $"{HfSunSdr.Brand.Name} {typeof(MainWindow).Assembly.GetName().Version?.ToString(3)} · {HfSunSdr.Brand.Edition} " + Lang.T("di", "by", "von", "par") + $" {HfSunSdr.Brand.Editor}";
            Width = s.WinW; Height = s.WinH;
            try { using var ico = typeof(MainWindow).Assembly.GetManifestResourceStream("SunKey.icon.png"); if (ico != null) Icon = new WindowIcon(ico); } catch { }
            MinWidth = 400; MinHeight = 300;
            FontSize = 12;
            Topmost = s.Topmost;
            // sfondo regolabile in trasparenza: si appoggia sopra ExpertSDR3 e sotto si vedono cascata e segnali
            TransparencyLevelHint = new[] { WindowTransparencyLevel.Transparent, WindowTransparencyLevel.None };
            Background = Brushes.Transparent;
            Styles.Add(new Avalonia.Styling.Style(x => x.OfType<ListBoxItem>())
            {
                Setters = { new Avalonia.Styling.Setter(PaddingProperty, new Thickness(4, 1)), new Avalonia.Styling.Setter(MinHeightProperty, 0.0) }
            });
            if (!double.IsNaN(s.WinX) && !double.IsNaN(s.WinY)) { WindowStartupLocation = WindowStartupLocation.Manual; Position = new PixelPoint((int)s.WinX, (int)s.WinY); }

            // ---- riga di stato
            _dot = new Border { Width = 9, Height = 9, CornerRadius = new CornerRadius(5), Background = Brushes.Gray, Margin = new Thickness(0, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center };
            _status = new TextBlock { Text = Lang.T($"{HfSunSdr.Brand.Link} non collegato", $"{HfSunSdr.Brand.Link} not connected", $"{HfSunSdr.Brand.Link} nicht verbunden", $"{HfSunSdr.Brand.Link} non connecté"), VerticalAlignment = VerticalAlignment.Center, FontFamily = Mono, TextTrimming = TextTrimming.CharacterEllipsis };
            _rxInfo = new TextBlock { VerticalAlignment = VerticalAlignment.Center, FontFamily = Mono, Foreground = Brushes.LightGreen, Margin = new Thickness(6, 0) };
            _link = new Button { Padding = new Thickness(5, 0), FontSize = 10, Margin = new Thickness(0, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center };
            _link.Click += (_, _) =>
            {
                if (_engine.Tci != null) { _engine.Disconnect(); _sent599.Clear(); _spotted.Clear(); }
                else _engine.Connect();
                UpdateLink();
            };
            _tabDecode = Seg(Lang.T("Decodifica", "Decode", "Dekodieren", "Décoder"), true);
            _tabSkim = Seg("Skimmer", false);
            _tabMacro = Seg("Macro", false);
            _tabDecode.Click += (_, _) => ShowTab(0);
            _tabSkim.Click += (_, _) => ShowTab(1);
            _tabMacro.Click += (_, _) => ShowTab(2);
            _pin = new ToggleButton { Content = Ui.Icon("pin", 14), IsChecked = s.Topmost, Padding = HeadIconPad, FontSize = 11, Classes = { "led" } };
            ToolTip.SetTip(_pin, Lang.T("Sempre in primo piano", "Always on top", "Immer im Vordergrund", "Toujours au premier plan"));
            _pin.Click += (_, _) => { Topmost = _s.Topmost = _pin.IsChecked == true; };
            _opacity = new Button { Content = Ui.Icon("contrast", 14), Padding = HeadIconPad, FontSize = 11, Classes = { "led" } };
            _opacity.Click += (_, _) => StepOpacity(-0.15, wrap: true);
            _opacity.PointerWheelChanged += (_, e) => { StepOpacity(e.Delta.Y > 0 ? 0.05 : -0.05, wrap: false); e.Handled = true; };
            // versione nuova su GitHub: tasto verde che porta al file da scaricare
            _update = new Button { IsVisible = false, Padding = new Thickness(6, 1), FontSize = 11, Background = new SolidColorBrush(Color.FromRgb(40, 110, 60)) };
            _update.Click += (_, _) => { if (_updateInfo != null) CreditsWindow.Open(this, _updateInfo.PageUrl); };
            var gear = _gearBtn = new Button { Content = Ui.Icon("settings", 14), Padding = HeadIconPad, FontSize = 11, Classes = { "led" } };
            ToolTip.SetTip(gear, Lang.T("Impostazioni", "Settings", "Einstellungen", "Réglages"));
            gear.Click += (_, _) => ToggleSettings();
            // piccolo split per i pileup: la trasmissione si sposta di pochi Hz (XIT della radio); clic accende e spegne,
            // rotella ±10 Hz (Maiusc + rotella ±1 Hz), clic destro inverte il segno
            _xit = new ToggleButton { IsChecked = s.XitOn, Padding = new Thickness(5, 1), FontSize = 11, FontFamily = Mono };
            ToolTip.SetTip(_xit, Lang.T("Split di pochi Hz per i pileup (XIT): clic accende/spegne, rotella ±10 Hz, Maiusc + rotella ±1 Hz, clic destro cambia il segno; al massimo ±50 Hz. Vale solo in trasmissione: in ricezione il decodificatore insegue la stazione da solo", "Split of a few Hz for pileups (XIT): click on/off, wheel ±10 Hz, Shift + wheel ±1 Hz, right-click flips the sign; at most ±50 Hz. Transmit only: in receive the decoder follows the station by itself", "Split um wenige Hz für Pile-ups (XIT): Klick an/aus, Mausrad ±10 Hz, Umschalt + Mausrad ±1 Hz, Rechtsklick dreht das Vorzeichen; höchstens ±50 Hz. Nur beim Senden: beim Empfang folgt der Decoder der Station von selbst", "Split de quelques Hz pour les pile-ups (XIT) : clic marche/arrêt, molette ±10 Hz, Maj + molette ±1 Hz, clic droit inverse le signe ; au plus ±50 Hz. Émission seulement : en réception, le décodeur suit lui-même la station"));
            UpdateXitLabel();
            _xit.Click += (_, _) => { _s.XitOn = _xit.IsChecked == true; ApplyXit(); };
            _xit.PointerWheelChanged += (_, e) =>
            {
                int step = (e.KeyModifiers & KeyModifiers.Shift) != 0 ? 1 : 10;
                double d = e.Delta.Y != 0 ? e.Delta.Y : e.Delta.X;
                _s.XitHz = Math.Clamp(_s.XitHz + (d > 0 ? step : -step), -AppSettings.MaxXitHz, AppSettings.MaxXitHz);
                e.Handled = true;
                ApplyXit();
            };
            _xit.PointerPressed += (_, e) =>
            {
                if (!e.GetCurrentPoint(_xit).Properties.IsRightButtonPressed) return;
                _s.XitHz = -_s.XitHz; e.Handled = true; ApplyXit();
            };
            // ---- Kopfbereich im Konsolenstil: große Frequenz, beschriftete Messfelder, rechts Kennzeichnung und Knöpfe
            var lineBrush = Ui.B(Ui.Line);
            _freqLabel = new TextBlock { Text = "VFO A" };   // gravierter Titel auf dem Rahmen (Ui.Titled)
            _freqBig = new FreqDisplay { DigitFont = Ui.DaMonoLight, DigitSize = 40, Mask = "888.888.888", GhostOpacity = 0, VerticalAlignment = VerticalAlignment.Bottom };
            _freqBig.Show(0, "-.---.---");
            _freqBig.Tune += async hz =>
            {
                var t = _engine.Tci;
                if (t == null || !t.Ready || t.Trx) return;
                SelfQsy();
                await t.SetFreqAAsync(hz);
            };
            var freqUnit = _freqUnit = new TextBlock { Text = "Hz", FontFamily = Ui.DaMonoLight, FontSize = 14, Foreground = Ui.B(Ui.Muted), Margin = new Thickness(5, 0, 0, 9), VerticalAlignment = VerticalAlignment.Bottom };
            var freqRow = new StackPanel { Orientation = Orientation.Horizontal };
            freqRow.Children.Add(_freqBig); freqRow.Children.Add(freqUnit);
            ToolTip.SetTip(freqRow, Lang.T("Frequenza del VFO A letta dalla radio. Rotella sopra una cifra: sintonia in quel passo (sulle migliaia 1 kHz)", "VFO A frequency read from the radio. Wheel over a digit: tunes in that step (over the thousands 1 kHz)", "Frequenz von VFO A, aus dem Funkgerät gelesen. Mausrad über einer Ziffer: stimmt in dieser Stelle ab. Klick auf eine Ziffer: Abstimmschritt (Strich), Mausrad daneben stimmt in diesem Schritt ab. Rechtsklick: ab dieser Stelle runden", "Fréquence du VFO A lue sur le transceiver. Molette sur un chiffre : accord à ce pas (sur les milliers, 1 kHz)"));
            // Funkgeräte-Display im Stil aus ⚙ › Anzeige (Nacht-Glas, Bernstein-LCD, Bernstein-VFD, Hell-LCD)
            _freqPanel = new LcdPanel(freqRow) { Margin = new Thickness(5) };
            ApplyFreqLook((FreqLook)Math.Clamp(_s.FreqLook, 0, 3));
            _freqPanel.PointerWheelChanged += (_, e) =>
            {
                if (e.Handled) return;
                double d = e.Delta.Y != 0 ? e.Delta.Y : e.Delta.X;
                if (d == 0) return;
                e.Handled = true;
                _freqBig.Nudge(d > 0 ? 1 : -1);
            };
            var freqCell = _freqCell = HeadBox(_freqPanel);

            _fMode = FieldValue(); _fWpm = FieldValue(); _fSnr = FieldValue(); _fRatio = FieldValue(); _fLink = FieldValue();
            _xitVal = FieldValue();
            UpdateXitLabel();
            var fields = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,Auto,Auto"), RowDefinitions = new RowDefinitions("*,*") };
            var linkRow = new StackPanel { Orientation = Orientation.Horizontal };
            _dot.Margin = new Thickness(0, 0, 7, 0);
            linkRow.Children.Add(_dot); linkRow.Children.Add(_fLink);
            // XIT bleibt ein Schalter (Klick, Mausrad, Rechtsklick), sieht aber wie ein Messfeld aus
            _xit.Content = FieldStack("XIT", _xitVal);
            _xit.Padding = new Thickness(0); _xit.Margin = new Thickness(0); _xit.MinHeight = 0;
            _xit.HorizontalAlignment = HorizontalAlignment.Stretch; _xit.VerticalAlignment = VerticalAlignment.Stretch;
            _xit.HorizontalContentAlignment = HorizontalAlignment.Left; _xit.VerticalContentAlignment = VerticalAlignment.Center;
            _xit.BorderThickness = new Thickness(0); _xit.CornerRadius = new CornerRadius(0);
            foreach (var k in new[] { "ToggleButtonBackground", "ToggleButtonBackgroundChecked", "ToggleButtonBackgroundCheckedPointerOver", "ToggleButtonBackgroundCheckedPressed", "ToggleButtonBackgroundPressed" })
                _xit.Resources[k] = Brushes.Transparent;
            _xit.Resources["ToggleButtonBackgroundPointerOver"] = Ui.B(Ui.Card);
            var cells = new (Control c, int r, int col)[]
            {
                (FieldStack("MODE", _fMode), 0, 0), (FieldStack(Lang.T("VELOCITÀ", "SPEED", "TEMPO", "VITESSE"), _fWpm), 0, 1), (FieldStack("S/N", _fSnr), 0, 2),
                (_xit, 1, 0), (FieldStack(Lang.T("LINEA/PUNTO", "DASH/DOT", "STRICH/PUNKT", "TRAIT/POINT"), _fRatio), 1, 1), (FieldStack("LINK", linkRow), 1, 2),
            };
            foreach (var (c, r, col) in cells)
            {
                var cell = c == _xit ? (Control)new Border { Child = _xit } : new Border { Child = c, Padding = new Thickness(10, r == 0 ? 9 : 5, 10, 5) };
                if (c == _xit) _xit.Padding = new Thickness(10, 5);
                ((Border)cell).BorderBrush = lineBrush;
                ((Border)cell).BorderThickness = new Thickness(0, 0, col < 2 ? 1 : 0, r == 0 ? 1 : 0);
                ((Border)cell).MinWidth = 90;
                Grid.SetRow(cell, r); Grid.SetColumn(cell, col);
                fields.Children.Add(cell);
            }
            ToolTip.SetTip(_fRatio.Parent as Control ?? _fRatio, Lang.T("Rapporto linea/punto misurato sul segnale", "Measured dash/dot ratio of the signal", "Gemessenes Strich/Punkt-Verhältnis des Signals", "Rapport trait/point mesuré du signal"));
            var fieldsCell = HeadBox(fields);

            var right = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, HorizontalAlignment = HorizontalAlignment.Right };
            // Kennzeichnung der Fassung: auf den ersten Blick sichtbar, Klick öffnet die Info
            var badge = new Button
            {
                Content = $"{HfSunSdr.Brand.Edition} · {HfSunSdr.Brand.Editor}", FontSize = 11, Padding = new Thickness(9, 3),
                Background = Brushes.Transparent, BorderBrush = Ui.B(Ui.Accent), BorderThickness = new Thickness(1), Foreground = Ui.B(Ui.AccentText), HorizontalAlignment = HorizontalAlignment.Right,
            };
            ToolTip.SetTip(badge, Lang.T($"Versione sviluppata da {HfSunSdr.Brand.Editor} sulla base di CWKey di IZ0JNY", $"Edition developed by {HfSunSdr.Brand.Editor}, based on CWKey by IZ0JNY", $"Weiterentwickelt von {HfSunSdr.Brand.Editor}, basiert auf CWKey von IZ0JNY", $"Édition développée par {HfSunSdr.Brand.Editor}, d’après CWKey d’IZ0JNY"));
            badge.Click += async (_, _) => await new CreditsWindow().ShowDialog(this);
            // die Makros stehen jetzt in den Einstellungen (⚙ › Makros)
            _tabMacro.IsVisible = false;
            _link.Padding = new Thickness(10, 4); _link.FontSize = 12; _link.Margin = new Thickness(0);
            // 0.9.10: Info steht jetzt in den Einstellungen (⚙ › Info); das Zahnrad sitzt ganz rechts
            right.Children.AddRange(new Control[] { _update, _link, _tabDecode, _tabSkim, _tabMacro });
            var icons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, Margin = new Thickness(4, 0, 0, 0) };
            icons.Children.AddRange(new Control[] { BuildLogButton(), _opacity, _pin });
            icons.Children.AddRange(BuildFullButtons());
            icons.Children.Add(gear);
            // Statuszeile (Meldungen, Fehler, Gerät) links neben der Kennzeichnung
            _status.FontFamily = FontFamily.Default; _status.FontSize = 11; _status.Foreground = Ui.B(Ui.Muted);
            _status.Margin = new Thickness(0, 0, 10, 0);
            var rightTop = new DockPanel { LastChildFill = true };
            DockPanel.SetDock(badge, Dock.Right);
            rightTop.Children.Add(badge); rightTop.Children.Add(_status);
            var rightCol = new Grid { RowDefinitions = new RowDefinitions("Auto,*,Auto"), Margin = new Thickness(4, 2, 6, 2), ClipToBounds = true };
            // Knopfreihe: muss immer ganz zu sehen sein (vor allem das Zahnrad). Reicht der Platz nicht,
            // rücken die Knöpfe zusammen und werden notfalls leicht verkleinert – gemessen, nicht geschätzt.
            // Die Symbolknöpfe (Logbuch, Deckkraft, Pinnnadel, Zahnrad) haben eine feste Spalte ganz rechts und werden nie abgeschnitten;
            // nur Trennen/Dekodieren/Skimmer werden bei Platzmangel verkleinert.
            _headRight = right;
            _headFit = new LayoutTransformControl { HorizontalAlignment = HorizontalAlignment.Right, Child = right };
            var segCell = new Border { ClipToBounds = true, Child = _headFit };
            segCell.SizeChanged += (_, _) => PostFitHead();
            var rightFit = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
            Grid.SetColumn(icons, 1);
            rightFit.Children.Add(segCell); rightFit.Children.Add(icons);
            Grid.SetRow(rightTop, 0); Grid.SetRow(rightFit, 2);
            rightCol.Children.Add(rightTop); rightCol.Children.Add(rightFit);
            _headCol = rightCol; _headRow = rightFit; _headIcons = icons; _headSeg = segCell;
            rightCol.SizeChanged += (_, _) => PostFitHead();
            // kleine UTC-Uhr ohne Rahmen im freien Feld zwischen Statuszeile und Knöpfen (wenn die UTC-Gruppe keinen Platz hat)
            var utcMini = BuildUtcMini();
            Grid.SetRow(utcMini, 1);
            rightCol.Children.Add(utcMini);
            // Geräteleiste (FT-991A): in der Kopfzeile zwischen Kennzeichnung und Knöpfen, wenn Platz ist
            var rigRow = BuildRigBar();
            AttachRigHead(rightCol);
            var bandBox = HeadBox(BuildBandCell()); bandBox.Width = 204;
            // Nachtthema: jede Gruppe mit graviertem Titel auf dem Rahmen, dazu das S-Meter mit Zeiger
            var behind = Ui.B(Ui.Panel);
            _sMeter.Look = (MeterLook)Math.Clamp(_s.MeterLook, 0, 3);
            var meterBox = HeadBox(_sMeter);
            var freqGroup = Ui.Titled(_freqLabel, freqCell, behind);
            _sMeterTitle = new TextBlock { Text = "S-METER" };
            var meterGroup = Ui.Titled(_sMeterTitle, meterBox, behind);
            var bandGroup = Ui.Titled("BAND", bandBox, behind);
            var fieldsGroup = Ui.Titled(Lang.T("ESERCIZIO", "OPERATION", "BETRIEB", "EXPLOITATION"), fieldsCell, behind);
            var utcGroup = Ui.Titled("UTC", HeadBox(BuildUtcCell()), behind);
            _bandCell = bandGroup; _utcCellRef = utcGroup; _smeterCell = meterGroup;
            var top = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,Auto,Auto,Auto,Auto,*"), Background = Ui.B(Ui.Panel), Margin = new Thickness(8, 4, 2, 8) };
            Grid.SetColumn(freqGroup, 0); Grid.SetColumn(meterGroup, 1); Grid.SetColumn(bandGroup, 2); Grid.SetColumn(fieldsGroup, 3); Grid.SetColumn(utcGroup, 4); Grid.SetColumn(rightCol, 5);
            top.Children.AddRange(new Control[] { freqGroup, meterGroup, bandGroup, fieldsGroup, utcGroup, rightCol });
            _rxInfo.IsVisible = false;

            // ---- decodifica
            // testo: definitivo in bianco, provvisorio (ultimi 2 s di DeepCW) in grigio subito dopo
            _rx = new SelectableTextBlock { TextWrapping = TextWrapping.Wrap, FontFamily = Mono, FontSize = 15, Padding = new Thickness(6, 4), Foreground = Brushes.White };
            _rx.Inlines!.Add(_rxPending);
            _rx.Tapped += (_, _) => PickScpCall();
            // doppio clic su una parola: se cty.dat la riconosce come nominativo va nella casella in basso (e a Log4OM)
            _rx.DoubleTapped += (_, _) => PickCall();
            ToolTip.SetTip(_rx, Lang.T("Doppio clic su un nominativo: se è valido (prefisso in cty.dat) va nella casella del nominativo e in Log4OM", "Double-click a callsign: if valid (prefix in cty.dat) it goes to the callsign box and to Log4OM", "Doppelklick auf ein Rufzeichen: wenn gültig (Präfix in cty.dat), kommt es ins Rufzeichenfeld und zu Log4OM", "Double-clic sur un indicatif : s’il est valable (préfixe dans cty.dat), il va dans le champ d’indicatif et vers Log4OM"));
            _rxScroll = new ScrollViewer { Content = _rx, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
            _level = new ProgressBar { Height = 3, MinHeight = 3, Minimum = 0, Maximum = 1, Margin = new Thickness(0, 1, 0, 0) };
            _wf.PitchHz = s.PitchHz;
            _wf.Intensity = s.Intensity;
            _wf.Seconds = s.WaterfallSeconds;
            _wf.White = s.WaterfallWhite;
            _white.Value = s.WaterfallWhite;
            _wf.ViewChanged += () => { _s.WaterfallSeconds = _wf.Seconds; _s.Intensity = _wf.Intensity; _s.WaterfallWhite = _wf.White; _white.Value = _wf.White; _dirty = true; };
            _white.PropertyChanged += (_, e) =>
            {
                if (e.Property != RangeBase.ValueProperty || Math.Abs(_white.Value - _wf.White) < 0.5) return;
                _wf.White = Math.Round(_white.Value); _s.WaterfallWhite = _wf.White; _dirty = true; _wf.InvalidateVisual();
            };
            ToolTip.SetTip(_white, Lang.T("Bianco dei segnali forti nella cascata: a sinistra i picchi restano color ambra e non abbagliano, a destra arrivano al bianco (anche Maiusc + rotella sulla cascata)", "White of strong signals in the waterfall: to the left peaks stay amber and do not dazzle, to the right they reach white (also Shift + wheel on the waterfall)", "Weiß starker Signale im Wasserfall: links bleiben die Spitzen bernsteinfarben und blenden nicht, rechts werden sie weiß (auch Umschalt + Mausrad auf dem Wasserfall)", "Blanc des signaux forts dans la cascade : à gauche, les crêtes restent ambre et n’éblouissent pas, à droite elles deviennent blanches (aussi Maj + molette sur la cascade)"));
            _wf.FrequencyClicked += async hz =>
            {
                var t = _engine.Tci;
                if (t != null && t.Ready && t.IsCw && !t.Trx)
                {
                    // un clic su una traccia: la radio si sposta e il segnale cade sul pitch
                    double off = hz - _engine.Receiver.PitchHz;
                    _engine.Receiver.SetPitch(_engine.Receiver.PitchHz);
                    SelfQsy(); await t.SetFreqAAsync(t.FreqA + (long)Math.Round(t.IsCwLower ? -off : off));
                    _afcHold = DateTime.UtcNow.AddSeconds(2);
                    return;
                }
                // senza radio: si decodifica quel segnale (il pitch non si tocca più per 20 s)
                _s.PitchHz = Math.Clamp(hz, 200, 1500);
                _engine.Receiver.SetPitch(_s.PitchHz);
                _wf.PitchHz = _s.PitchHz;
                _manualPitchUntil = DateTime.UtcNow.AddSeconds(20);
            };
            ToolTip.SetTip(_wf, Lang.T("Clic su una traccia: la radio va su quel segnale e lo mette sul pitch. Rotella: velocità della cascata; Ctrl + rotella: intensità; Maiusc + rotella: bianco dei segnali forti. Il bordo sotto la cascata si trascina per allargarla. Le lettere compaiono sotto i segni che le hanno prodotte (grigie finché non sono sicure)", "Click a trace: the radio goes to that signal and puts it on the pitch. Wheel: waterfall speed; Ctrl + wheel: intensity; Shift + wheel: white of strong signals. Drag the edge below the waterfall to enlarge it. Letters appear under the marks that produced them (grey until they are certain)", "Klick auf eine Spur: das Gerät geht auf dieses Signal und legt es auf den Pitch. Mausrad: Geschwindigkeit des Wasserfalls; Strg + Mausrad: Helligkeit; Umschalt + Mausrad: Weiß starker Signale. Den Rand unter dem Wasserfall ziehen, um ihn zu vergrößern. Unter den Zeichen stehen die Buchstaben, die daraus wurden (grau, bis sie sicher sind)", "Clic sur une trace : le transceiver va sur ce signal et le place sur le pitch. Molette : vitesse de la cascade ; Ctrl + molette : intensité ; Maj + molette : blanc des signaux forts. Tirer le bord sous la cascade pour l’agrandir. Les lettres apparaissent sous les signes qui les ont produites (en gris tant qu’elles sont incertaines)"));
            var clear = new Button { Content = Lang.T("✕ Pulisci", "✕ Clear", "✕ Leeren", "✕ Effacer"), Padding = new Thickness(9, 5), FontSize = 11, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 2, 2, 0) };
            ToolTip.SetTip(clear, Lang.T("Pulisce lo schermo di decodifica: testo e lettere sotto la cascata (Ctrl + Canc)", "Clears the decode screen: text and letters under the waterfall (Ctrl + Del)", "Leert das Dekodierfenster: Text und Buchstaben unter dem Wasserfall (Strg + Entf)", "Efface l’écran de décodage : texte et lettres sous la cascade (Ctrl + Suppr)"));
            clear.Click += (_, _) => ClearDecode();
            _afc = new ToggleButton { Content = "AFC", IsChecked = s.AutoCenter, Padding = new Thickness(9, 8, 9, 2), FontSize = 11, Classes = { "led" } };
            ToolTip.SetTip(_afc, Lang.T("Autocentratura: la radio segue il segnale decodificato e lo tiene sul pitch. In pausa con split e XIT", "Auto-centering: the radio follows the decoded signal and keeps it on the pitch. Pauses with split and XIT", "Automatische Mitte: das Gerät folgt dem dekodierten Signal und hält es auf dem Pitch. Pausiert bei Split und XIT", "Centrage automatique : le transceiver suit le signal décodé et le garde sur le pitch. En pause avec split et XIT"));
            _afc.Click += (_, _) => { _s.AutoCenter = _afc.IsChecked == true; _dirty = true; };
            _cluster = new ToggleButton { Content = "Cluster", IsChecked = s.ClusterOn, Padding = new Thickness(9, 8, 9, 2), FontSize = 11, Classes = { "led" } };
            ToolTip.SetTip(_cluster, Lang.T("Cluster sì / no: nominativi del DX cluster (via Log4OM) sulla cascata in azzurro ◆, accanto a quelli decodificati in verde. Indirizzo e porta in ⚙", "Cluster on / off: DX cluster callsigns (via Log4OM) on the waterfall in light blue ◆, next to the decoded ones in green. Address and port in ⚙", "Cluster an/aus: DX-Cluster-Rufzeichen (über Log4OM) hellblau ◆ auf dem Wasserfall, neben den dekodierten in Grün. Adresse und Port in ⚙", "Cluster marche/arrêt : indicatifs du DX-cluster (par Log4OM) sur la cascade en bleu clair ◆, à côté des indicatifs décodés en vert. Adresse et port sous ⚙"));
            _cluster.Click += (_, _) => { _s.ClusterOn = _cluster.IsChecked == true; _dirty = true; _engine.StartCluster(); UpdateLabels(); };
            // Punkt/Strich unter den Buchstaben im Wasserfall (0.9.8)
            _wf.ShowMorse = s.MorseBarsOn;
            var morse = new ToggleButton { Content = "·–", IsChecked = s.MorseBarsOn, Padding = new Thickness(9, 8, 9, 2), FontSize = 11, FontFamily = Ui.DaMono, Classes = { "led" } };
            ToolTip.SetTip(morse, Lang.T("Punto e linea sotto le lettere della cascata: barra corta = punto, lunga = linea. Così si vede quello che si sente",
                "Dot and dash under the letters in the waterfall: short bar = dot, long bar = dash. So you see what you hear",
                "Punkt und Strich unter den Buchstaben im Wasserfall: kurzer Balken = Punkt, langer = Strich. So siehst du, was du hörst", "Points et traits sous les lettres dans la cascade : barre courte = point, barre longue = trait. On voit ainsi ce que l’on entend"));
            var rec = new Button { Content = "● Rec", Padding = new Thickness(9, 8, 9, 2), FontSize = 11, Foreground = Brushes.IndianRed, Classes = { "led" } };
            ToolTip.SetTip(rec, Lang.T($"Salva l'ultimo minuto di audio in un file WAV (Documenti › {HfSunSdr.Brand.Name}): mandalo se qualcosa non decodifica bene", $"Saves the last minute of audio to a WAV file (Documents › {HfSunSdr.Brand.Name}): send it if something does not decode well", $"Speichert die letzte Minute Audio als WAV-Datei (Dokumente › {HfSunSdr.Brand.Name}): schick sie, wenn etwas schlecht dekodiert wird", $"Enregistre la dernière minute d’audio dans un fichier WAV (Documents › {HfSunSdr.Brand.Name}) : à envoyer si quelque chose se décode mal"));
            rec.Click += (_, _) => SaveRecording();
            var open = new Button { Content = Lang.T("Apri …", "Open …", "Öffnen …", "Ouvrir …"), Padding = new Thickness(9, 8, 9, 2), FontSize = 11, Classes = { "led" } };
            ToolTip.SetTip(open, Lang.T("Apre una registrazione (WAV o MP3) e la decodifica, anche senza radio", "Opens a recording (WAV or MP3) and decodes it, also without a radio", "Öffnet eine Aufnahme (WAV oder MP3) und dekodiert sie, auch ohne Funkgerät", "Ouvre un enregistrement (WAV ou MP3) et le décode, même sans transceiver"));
            open.Click += (_, _) => OpenRecording();
            var tools = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 2, 2, 0) };
            clear.Margin = new Thickness(0);
            var whiteLabel = new TextBlock { Text = "☀", FontSize = 11, Foreground = Brushes.Gray, VerticalAlignment = VerticalAlignment.Center };
            tools.Children.AddRange(new Control[] { whiteLabel, _white, morse, _cluster, BuildDxButton(), _afc, rec, open, clear });
            // cascata | bordo da trascinare | livello | testo
            var dp = new Grid { RowDefinitions = new RowDefinitions($"{s.WaterfallHeight.ToString(CultureInfo.InvariantCulture)},5,Auto,*") };
            var split = new GridSplitter { ResizeDirection = GridResizeDirection.Rows, Background = Brushes.Transparent, MinHeight = 5, Cursor = new Cursor(StandardCursorType.SizeNorthSouth) };
            ToolTip.SetTip(split, Lang.T("Trascina per allargare o stringere la cascata", "Drag to enlarge or shrink the waterfall", "Ziehen, um den Wasserfall zu vergrößern oder zu verkleinern", "Tirer pour agrandir ou réduire la cascade"));
            Grid.SetRow(split, 1); Grid.SetRow(_level, 2);
            // Wasserfall in runder Einfassung wie die Felder oben
            dp.Children.Add(Ui.Titled(Lang.T("CASCATA", "WATERFALL", "WASSERFALL", "CASCADE"), new Border { Child = _wf, CornerRadius = new CornerRadius(8), BorderBrush = Ui.B(Ui.Line), BorderThickness = new Thickness(1), ClipToBounds = true }, _rootBrush));
            dp.Children.Add(split);
            dp.Children.Add(_level);
            dp.RowDefinitions[0].MinHeight = 60;
            dp.RowDefinitions[3].MinHeight = 40;
            split.DragCompleted += (_, _) => { _s.WaterfallHeight = Math.Round(dp.RowDefinitions[0].ActualHeight); _dirty = true; };
            // Balken an/aus: die Buchstabenzeile wird 12 px höher bzw. niedriger, der Wasserfall selbst bleibt gleich groß
            morse.Click += (_, _) =>
            {
                bool on = morse.IsChecked == true;
                if (on == _s.MorseBarsOn) return;
                _s.MorseBarsOn = on; _wf.ShowMorse = on;
                double cur = dp.RowDefinitions[0].ActualHeight > 0 ? dp.RowDefinitions[0].ActualHeight : _s.WaterfallHeight;
                double next = Math.Max(60, cur + (on ? 12 : -12));
                dp.RowDefinitions[0].Height = new GridLength(next);
                _s.WaterfallHeight = Math.Round(next);
                _dirty = true;
                _wf.InvalidateVisual();
            };
            // pulsanti su un rigo loro, sopra il testo: non lo coprono più
            // dekodierter Text als Karte: Kopfzeile mit Titel und Werkzeugen, darunter der Text
            var rxGrid = new Grid { RowDefinitions = new RowDefinitions("Auto,*,Auto") };
            var cardHead = new DockPanel { Margin = new Thickness(12, 5, 8, 5) };
            var cardTitle = Ui.Engraved(new TextBlock { Text = Lang.T("DECODIFICATO", "DECODED", "DEKODIERT", "DÉCODÉ"), VerticalAlignment = VerticalAlignment.Center });
            DockPanel.SetDock(tools, Dock.Right);
            tools.Margin = new Thickness(0); tools.VerticalAlignment = VerticalAlignment.Center;
            cardHead.Children.Add(tools); cardHead.Children.Add(cardTitle);
            var headBox = new Border { Child = cardHead, BorderBrush = Ui.B(Ui.Line), BorderThickness = new Thickness(0, 0, 0, 1) };
            _rxNew = new Button
            {
                Content = Lang.T("↓ testo nuovo", "↓ new text", "↓ neuer Text", "↓ nouveau texte"), FontSize = 11, Padding = new Thickness(10, 3), IsVisible = false,
                HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 18, 8),
                Background = Ui.B(Color.FromArgb(0xE6, 0x2A, 0x1F, 0x14)), BorderBrush = Ui.B(Ui.Accent), BorderThickness = new Thickness(1), Foreground = Ui.B(Ui.Accent), CornerRadius = new CornerRadius(10),
            };
            _rxNew.Click += (_, _) => { _rxFollow = true; _rxNew.IsVisible = false; _rxScroll.ScrollToEnd(); };
            // Nur Bewegungen ohne neuen Inhalt kommen vom Nutzer: dann mitlaufen nur, wenn er ganz unten ist
            _rxScroll.ScrollChanged += (_, e) =>
            {
                if (e.ExtentDelta.Y != 0 || e.ViewportDelta.Y != 0) return;
                bool bottom = _rxScroll.Offset.Y + _rxScroll.Viewport.Height >= _rxScroll.Extent.Height - 6;
                _rxFollow = bottom;
                if (bottom) _rxNew.IsVisible = false;
            };
            Grid.SetRow(_rxNew, 1);
            Grid.SetRow(headBox, 0); Grid.SetRow(_rxScroll, 1);
            _rx.Padding = new Thickness(14, 8);
            rxGrid.Children.Add(headBox);
            rxGrid.Children.Add(_rxScroll);
            rxGrid.Children.Add(_rxNew);
            var chipBar = BuildChips();
            Grid.SetRow(chipBar, 2);
            rxGrid.Children.Add(chipBar);
            var rxCard = new Border { Child = rxGrid, Background = Ui.B(Ui.Card), BorderBrush = Ui.B(Ui.Line), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Margin = new Thickness(0, 2, 0, 0), ClipToBounds = true };
            // Text links, QSO-Assistent und letzte QSOs rechts
            // beide Karten enden auf derselben Linie, mit gleichem Abstand zur Makro-Leiste
            var rxRow = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ClipToBounds = true, Margin = new Thickness(0, 0, 0, 4) };
            var assist = BuildAssistant();
            Grid.SetColumn(assist, 1);
            rxRow.Children.Add(rxCard); rxRow.Children.Add(assist);
            Grid.SetRow(rxRow, 3);
            dp.Children.Add(rxRow);
            _decodePanel = dp;

            // ---- skimmer
            var list = _skimList = new ListBox { ItemsSource = _rows, FontFamily = Mono, FontSize = 12, Background = Brushes.Transparent };
            list.ItemTemplate = new FuncDataTemplate<SkimmerRow>((r, _) =>
            {
                var g = new Grid { ColumnDefinitions = new ColumnDefinitions("20,70,76,24,*") };
                g.Children.Add(Cell("Mark1", 0, BandStrip.LastBrush));
                g.Children.Add(Cell("Mark2", 0, BandStrip.PrevBrush));
                g.Children.Add(Cell("Freq", 1, Brushes.LightSkyBlue));
                var callCell = Cell("Call", 2, Brushes.Gold);
                callCell.Bind(TextBlock.ForegroundProperty, new Avalonia.Data.Binding("CallBrush"));
                g.Children.Add(callCell);
                g.Children.Add(Cell("Wpm", 3, Brushes.Gray));
                g.Children.Add(Cell("Text", 4, _textBrush));
                return g;
            });
            list.DoubleTapped += (_, _) => { if (list.SelectedItem is SkimmerRow r) OpenFromSkimmer(r); };
            ToolTip.SetTip(list, Lang.T("Doppio clic: la radio va sul segnale e si passa alla decodifica, con il testo che lo skimmer aveva già decodificato", "Double-click: the radio goes to the signal and switches to Decode, with the text the skimmer had already decoded", "Doppelklick: das Gerät geht auf das Signal und wechselt zu Dekodieren, mit dem Text, den der Skimmer schon dekodiert hatte", "Double-clic : le transceiver va sur le signal et passe à Décoder, avec le texte déjà décodé par le skimmer"));
            var skimInfo = new TextBlock { Name = "skimInfo", FontSize = 10, Foreground = Brushes.Gray, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0) };
            var skBar = new DockPanel { Margin = new Thickness(0, 0, 0, 2) };
            _skimOn = new ToggleButton { Content = Lang.T("Skimmer acceso", "Skimmer on", "Skimmer an", "Skimmer en marche"), IsChecked = true, FontSize = 10, Padding = new Thickness(6, 1) };
            ToolTip.SetTip(_skimOn, Lang.T("Lo skimmer continua a lavorare anche quando passi alla decodifica o alle macro (spot verdi e 599 compresi). Spegnilo qui se non ti serve", "The skimmer keeps working when you switch to Decode or Macros (green spots and 599s included). Turn it off here when you don't need it", "Der Skimmer läuft weiter, wenn du zu Dekodieren oder Makros wechselst (grüne Spots und 599 inklusive). Schalte ihn hier aus, wenn du ihn nicht brauchst", "Le skimmer continue quand on passe à Décoder ou aux macros (spots verts et 599 compris). L’arrêter ici s’il n’est pas utile"));
            _skimOn.Click += (_, _) => SetSkimmerOn(_skimOn.IsChecked == true);
            DockPanel.SetDock(_skimOn, Dock.Right);
            skBar.Children.Add(_skimOn);
            // CWK 1.4: Trust – nur sicher gelesene Zeilen, gleiche Größe wie «Skimmer an», direkt links daneben
            _skimTrust = new ToggleButton { Content = "Trust", IsChecked = s.SkimTrust, FontSize = 10, Padding = new Thickness(6, 1), Margin = new Thickness(0, 0, 4, 0) };
            ToolTip.SetTip(_skimTrust, Lang.T("Trust: solo le righe decodificate bene (nominativo affidabile o testo leggibile secondo DeepCW)", "Trust: only well-decoded lines (reliable callsign or text DeepCW read with confidence)", "Trust: nur sicher gelesene Zeilen (verlässliches Rufzeichen oder Text, den DeepCW sicher gelesen hat). Rauschzeilen werden immer ausgeblendet", "Trust : seulement les lignes bien décodées (indicatif fiable ou texte lu avec certitude par DeepCW)"));
            _skimTrust.Click += (_, _) => { _s.SkimTrust = _skimTrust.IsChecked == true; _dirty = true; UpdateSkimmer(); };
            DockPanel.SetDock(_skimTrust, Dock.Right);
            skBar.Children.Add(_skimTrust);
            skBar.Children.Add(skimInfo);
            var sp = new DockPanel { IsVisible = false };
            DockPanel.SetDock(skBar, Dock.Top);
            DockPanel.SetDock(_strip, Dock.Top);
            sp.Children.Add(skBar);
            sp.Children.Add(_strip);
            ToolTip.SetTip(_strip, Lang.T("Frecce: rossa = ultimo 599, arancione = penultimo. Clic: ascolto (VFO A). Clic destro: trasmissione in split (VFO B). Rotella: zoom", "Arrows: red = last 599, orange = the one before. Click: listen (VFO A). Right-click: transmit in split (VFO B). Wheel: zoom", "Pfeile: rot = letzter 599, orange = der davor. Klick: hören (VFO A). Rechtsklick: im Split senden (VFO B). Mausrad: Zoom", "Flèches : rouge = dernier 599, orange = le précédent. Clic : écouter (VFO A). Clic droit : émettre en split (VFO B). Molette : zoom"));
            _strip.LeftClicked += async hz => { if (_engine.Tci != null) await _engine.Tci.SetFreqAAsync(hz); };
            _strip.RightClicked += async hz =>
            {
                if (_engine.Tci == null) return;
                // uno split scelto a mano sulla striscia prende il posto dell'XIT
                if (_s.XitOn) { _s.XitOn = false; _xitSplit = false; _xit.IsChecked = false; _dirty = true; }
                await _engine.Tci.SetFreqBAsync(hz);
                if (!_engine.Tci.Split) await _engine.Tci.SetSplitAsync(true);
            };
            sp.Children.Add(list);
            _skimPanel = sp;
            _skimInfo = skimInfo;

            // ---- trasmissione
            // Makros als einzelne Tasten in einer Reihe, jeweils mit F-Kürzel davor
            var macros = new UniformGrid { Columns = 8, Rows = 1, Margin = new Thickness(-4, 6, -4, 0) };
            for (int i = 0; i < 8; i++)
            {
                int idx = i;
                // Makrotaste im Frontplatten-Stil (Entwurf Dez. 2026): erhaben, LED-Strich oben, F-Kürzel in Bernstein, DA6NEL Mono fett
                var b = new Button { Padding = new Thickness(12, 11, 12, 7), FontSize = 12, HorizontalAlignment = HorizontalAlignment.Stretch, Margin = new Thickness(4, 0), HorizontalContentAlignment = HorizontalAlignment.Left, Background = MacroBg, BorderBrush = Ui.B(Ui.BtnEdge), CornerRadius = new CornerRadius(6), Classes = { "led" } };
                b.Click += (_, _) => SendMacro(_s.MacroBank * 8 + idx);
                b.PointerEntered += (_, _) => ShowHint(_macroHints[idx]);
                b.PointerExited += (_, _) => ShowHint(null);
                _macroButtons[i] = b;
                // F1: mit ↻ für die CQ-Automatik und dem Balken der Pause
                // jede Taste mit kleinem Stift zum Bearbeiten (Makro-Schnellbearbeitung)
                macros.Children.Add(BuildMacroSlot(idx, b, i == 0 ? BuildCqSlot(b) : b));
            }
            _tx = new TextBox { Watermark = Lang.T("Testo da trasmettere (Invio)", "Text to send (Enter)", "Text zum Senden (Enter)", "Texte à émettre (Entrée)"), FontFamily = Mono, Padding = new Thickness(4, 2), MinHeight = 24 };
            // Tippen im Sendefeld beendet die CQ-Automatik
            _tx.TextChanged += (_, _) => { if (!string.IsNullOrEmpty(_tx.Text)) _cq.Stop(HfSunSdr.Morse.CqRepeat.StopReason.Typing); };
            _tx.KeyDown += (_, e) => { if (e.Key == Key.Enter) { SendText(_tx.Text ?? ""); _tx.Text = ""; e.Handled = true; } };
            _txWpm = new NumericUpDown { Minimum = 5, Maximum = 60, Value = s.TxWpm, Increment = 1, FormatString = "0", Width = 40, MinWidth = 40, MinHeight = 24, Padding = new Thickness(4, 0), ShowButtonSpinner = false, FontFamily = Mono, HorizontalContentAlignment = HorizontalAlignment.Center };
            Hint(_txWpm, Lang.T("Velocità di trasmissione in WPM (rotella o frecce su e giù)", "Transmit speed in WPM (wheel or up/down arrows)", "Sendetempo in WPM (Mausrad oder Pfeiltasten)", "Vitesse d’émission en WPM (molette ou flèches haut/bas)"));
            _txWpm.ValueChanged += (_, _) => _s.TxWpm = (int)(_txWpm.Value ?? 22);
            _call = new TextBox { Watermark = Lang.T("Nominativo", "Callsign", "Rufzeichen", "Indicatif"), Text = s.Call, Width = 102, FontFamily = Mono, Padding = new Thickness(4, 2), MinHeight = 24 };
            _call.InnerRightContent = BuildCallClear();
            _call.TextChanged += (_, _) =>
            {
                string c = (_call.Text ?? "").Trim().ToUpperInvariant();
                // un nominativo nuovo (non la correzione di quello scritto) fa partire l'ora d'inizio del QSO
                bool fresh = c.Length > 0 && (_s.Call.Length == 0 || (!c.StartsWith(_s.Call, StringComparison.Ordinal) && !_s.Call.StartsWith(c, StringComparison.Ordinal)));
                if (fresh) _qsoStart = DateTime.UtcNow;
                _s.Call = c;
                CallEdited(fresh);
                _callSentAt = DateTime.UtcNow.AddMilliseconds(400);   // a Log4OM appena si smette di scrivere
                if (_callClear != null) _callClear.IsVisible = c.Length > 0;
            };
            // Log QSO und Stop im Frontplatten-Stil wie die übrigen Tasten (Entwurf 37, Variante B): grüne bzw. rote Schrift, getönter Rand, LED
            // gleiche Höhe wie Rufzeichen- und Eingabefeld: über die ganze Zeilenhöhe strecken
            var log = new Button { Content = KeyLabelFp("LOG QSO", Lang.T("Ctrl ↵", "Ctrl ↵", "Strg ↵", "Ctrl ↵"), Ui.LogText), Padding = new Thickness(12, 2), VerticalAlignment = VerticalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Center };
            log.Classes.Add("led"); log.Classes.Add("green");
            _logQsoBtn = log;
            Hint(log, Lang.T("Log QSO: ADIF a Log4OM (UDP), file .adi, QRZ e HRDLog se accesi · Ctrl + Invio", "Log QSO: ADIF to Log4OM (UDP), .adi file, QRZ and HRDLog if enabled · Ctrl + Enter", "Log QSO: ADIF an Log4OM (UDP), .adi-Datei, QRZ und HRDLog, falls eingeschaltet · Strg + Enter", "Log QSO : ADIF vers Log4OM (UDP), fichier .adi, QRZ et HRDLog si activés · Ctrl + Entrée"));
            log.Click += (_, _) => { if (!_s.ContestMode) LogQso(); };
            var stop = new Button { Content = KeyLabelFp("STOP", "Esc", Ui.StopText), Padding = new Thickness(12, 2), VerticalAlignment = VerticalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Center };
            stop.Classes.Add("led"); stop.Classes.Add("red");
            _stopBtn = stop;
            Hint(stop, Lang.T("Ferma la trasmissione · Esc", "Stops transmitting · Esc", "Senden abbrechen · Esc", "Arrête l’émission · Échap"));
            stop.Click += (_, _) => StopTx();
            // gleich weit eingerückt wie die Makrotasten in ihrem Rahmen (1 px Rand + 6 px Abstand): Stop endet bündig mit F8
            var txRow = new DockPanel { Margin = new Thickness(7, 3, 7, 0) };
            var txRight = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 3, Margin = new Thickness(3, 0, 0, 0) };
            var wpmLabel = new TextBlock { Text = "WPM", FontSize = 10, Foreground = Brushes.Gray, VerticalAlignment = VerticalAlignment.Center };
            txRight.Children.AddRange(new Control[] { _call, _txWpm, wpmLabel, log, stop });
            DockPanel.SetDock(txRight, Dock.Right);
            txRow.Children.Add(txRight);
            txRow.Children.Add(_tx);
            _echo = new TextBlock { FontFamily = Mono, FontSize = 11, Foreground = Brushes.Orange, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(2, 2, 0, 0), Text = " " };

            var bottom = new StackPanel { Margin = new Thickness(6, 0, 6, 6) };
            // la riga arancione con lo storico di ciò che è stato trasmesso: clic destro la cancella
            _echo.Background = Brushes.Transparent;
            ToolTip.SetTip(_echo, Lang.T("Testo trasmesso. Clic destro: cancella lo storico", "Transmitted text. Right-click: clears the history", "Gesendeter Text. Rechtsklick: Verlauf löschen", "Texte émis. Clic droit : efface l’historique"));
            _echo.PointerPressed += (_, e) =>
            {
                if (!e.GetCurrentPoint(_echo).Properties.IsRightButtonPressed) return;
                ClearEcho(); e.Handled = true;
            };
            // kleines ✕ am Zeilenanfang: Sendeverlauf leeren (wie beim Rufzeichenfeld, nur sichtbar, wenn etwas drinsteht)
            var echoX = new TextBlock { Text = "✕", FontSize = 9, Foreground = Ui.B(Ui.Text), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            _echoClear = new Border
            {
                Width = 15, Height = 15, CornerRadius = new CornerRadius(8), Background = ClearBg, Child = echoX, IsVisible = false,
                Margin = new Thickness(0, 2, 5, 0), VerticalAlignment = VerticalAlignment.Center, Cursor = new Cursor(StandardCursorType.Hand),
            };
            ToolTip.SetTip(_echoClear, Lang.T("Cancella lo storico trasmesso", "Clear the transmit history", "Sendeverlauf leeren", "Effacer l’historique d’émission"));
            _echoClear.PointerEntered += (_, _) => { _echoClear.Background = ClearHot; echoX.Foreground = Brushes.White; };
            _echoClear.PointerExited += (_, _) => { _echoClear.Background = ClearBg; echoX.Foreground = Ui.B(Ui.Text); };
            _echoClear.PointerPressed += (_, e) => { e.Handled = true; ClearEcho(); };
            var echoRow = new DockPanel { Margin = new Thickness(0) };
            DockPanel.SetDock(_echoClear, Dock.Left);
            echoRow.Children.Add(_echoClear); echoRow.Children.Add(_echo);
            // kleine Ebenen-Wahl 1 · 2 · 3 links neben F1–F8
            var macroRow = new DockPanel { Margin = new Thickness(6, 2, 6, 6) };
            var bankSel = BuildBankSelector();
            DockPanel.SetDock(bankSel, Dock.Left);
            var contestKeys = BuildContestKeys();
            DockPanel.SetDock(contestKeys, Dock.Right);
            macroRow.Children.Add(bankSel); macroRow.Children.Add(contestKeys); macroRow.Children.Add(macros);
            _audioOnlyBar = BuildAudioOnlyBar();
            // Makros als Gruppe mit graviertem Titel „MAKROS · EBENE n“
            _macroTitle = new TextBlock();
            var macroGroup = Ui.Titled(_macroTitle, new Border { Child = macroRow, Background = Ui.B(Ui.Box), BorderBrush = Ui.B(Ui.Line), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Margin = new Thickness(0, 2, 0, 0) }, _rootBrush);
            _sendRows = new Control[] { macroGroup, txRow, echoRow };
            bottom.Children.AddRange(new Control[] { BuildContestBar(), BuildCqBar(), macroGroup, _logBar, txRow, BuildTxPanel(), echoRow, _audioOnlyBar });
            ApplyAudioOnly();

            var editor = new MacroEditor(_s) { IsVisible = false };
            editor.Changed += () => { RefreshMacros(); _dirty = true; };
            _macroPanel = editor;
            var center = new Grid { Margin = new Thickness(6, 0), ClipToBounds = true };
            center.Children.Add(_decodePanel);
            center.Children.Add(_skimPanel);
            center.Children.Add(_macroPanel);

            var root = new DockPanel { Background = _rootBrush };
            var topStack = new StackPanel();
            topStack.Children.Add(top);
            topStack.Children.Add(rigRow);
            topStack.Children.Add(BuildAwardBar());
            topStack.Children.Add(BuildDxBar());
            var topBox = new Border { Child = topStack, Background = Ui.B(Ui.Panel) };
            DockPanel.SetDock(topBox, Dock.Top);
            DockPanel.SetDock(bottom, Dock.Bottom);
            root.Children.Add(topBox);
            root.Children.Add(bottom);
            root.Children.Add(center);
            // ingrandimento di tutta l'interfaccia (Ctrl + «+» / «−» / «0»), per gli schermi grandi ad alta risoluzione
            // Einstellungen als Seitenleiste rechts: Wasserfall und Text rücken zusammen, nichts wird verdeckt
            var outer = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
            Grid.SetColumn(_settingsHost, 1);
            outer.Children.Add(root);
            // bei offenen Einstellungen: Hauptbereich auf 25 % Helligkeit abgedunkelt; alles läuft darunter weiter,
            // lässt sich aber nicht anklicken, bis die Einstellungen geschlossen sind
            var dim = new Border { Background = new SolidColorBrush(Color.FromArgb(0xBF, 0, 0, 0)), IsVisible = false };
            ToolTip.SetTip(dim, Lang.T("Impostazioni aperte: chiudi con ✕, Annulla o Salva", "Settings are open: close with ✕, Cancel or Save", "Einstellungen offen: schließen mit ✕, Abbrechen oder Speichern", "Les réglages sont ouverts : fermer avec ✕, Annuler ou Enregistrer"));
            _settingsHost.PropertyChanged += (_, e) => { if (e.Property == IsVisibleProperty) dim.IsVisible = _settingsHost.IsVisible; };
            outer.Children.Add(dim);
            outer.Children.Add(_settingsHost);
            _zoomHost = new LayoutTransformControl { Child = outer };
            Content = _zoomHost;
            Opened += (_, _) => { ApplyZoom(); FitWidth(); RestoreFullScreen(); };
            SizeChanged += (_, _) => { FitWidth(); UpdateFullButtons(); };

            _opacityValue = s.BackgroundOpacity;
            ApplyOpacity();
            ApplyLook();
            ToolTip.SetServiceEnabled(this, _s.TooltipsOn);
            RefreshMacros();
            KeyDown += OnKey;
            AddHandler(KeyDownEvent, OnKeyTunnel, Avalonia.Interactivity.RoutingStrategies.Tunnel);

            var timer = new DispatcherTimer(TimeSpan.FromMilliseconds(40), DispatcherPriority.Background, (_, _) => Tick());
            timer.Start();
            _engine.Connect();
            UpdateLink();
            _engine.StartSpotServer();
            _engine.StartCluster();
            _engine.LoadCalls();
            _engine.LoadCty();
            // aggiornamenti: all'avvio e poi ogni 2 ore finché SunKey è aperto
            DispatcherTimer.RunOnce(() => { if (_s.CheckUpdates) CheckForUpdate(); }, TimeSpan.FromSeconds(4));
            new DispatcherTimer(TimeSpan.FromHours(2), DispatcherPriority.Background, (_, _) => { if (_s.CheckUpdates) CheckForUpdate(); }).Start();
            // Start immer im Dekodieren; ein eingeschalteter Skimmer läuft im Hintergrund weiter
            if (_s.SkimmerOn) SetSkimmerOn(true);
            ShowTab(0);
            Closing += (_, _) =>
            {
                var b = BoundsToSave();
                _s.WinX = b.pos.X; _s.WinY = b.pos.Y; _s.WinW = b.w; _s.WinH = b.h;
                _s.Save();
                if (_s.AutoBackup && !_s.Frozen)
                    try { HfSunSdr.Settings.Backup.Auto(_s, string.IsNullOrWhiteSpace(_s.LogFile) ? DefaultLogFile() : _s.LogFile, CreditsWindow.AppVersion.ToString(3)); } catch (Exception ex) { Log("Sicherung: " + ex.Message); }
                _engine.Dispose();
            };
        }

        private readonly TextBlock _skimInfo;
        private ToggleButton? _skimOn;
        private readonly Button _opacity;
        private double _opacityValue;

        // clic: 100 → 85 → 70 → … → 25 % e di nuovo 100 %; rotella del mouse: passi del 5 %
        private void StepOpacity(double delta, bool wrap)
        {
            double v = Math.Round(_opacityValue + delta, 2);
            if (v < 0.15) v = wrap ? 1 : 0.15;
            _opacityValue = Math.Clamp(v, 0.15, 1);
            ApplyOpacity();
        }
        private readonly SolidColorBrush _rootBrush = new(Ui.Bg);

        private void ApplyOpacity()
        {
            _s.BackgroundOpacity = _opacityValue;
            _rootBrush.Color = Color.FromArgb((byte)Math.Round(255 * _opacityValue), Ui.Bg.R, Ui.Bg.G, Ui.Bg.B);
            _wf.BitmapOpacity = Math.Max(0.35, _opacityValue);
            ToolTip.SetTip(_opacity, Lang.T($"Sfondo opaco al {_opacityValue * 100:0} % (clic o rotella per la trasparenza)", $"Background {_opacityValue * 100:0} % opaque (click or wheel for transparency)", $"Hintergrund {_opacityValue * 100:0} % deckend (Klick oder Mausrad für Transparenz)", $"Fond opaque à {_opacityValue * 100:0} % (clic ou molette pour la transparence)"));
        }

        private FreqDisplay _freqBig = null!;
        private LcdPanel _freqPanel = null!;
        private IBrush _freqDigit = Brushes.White;

        /// <summary>Farben, Hintergrund und Schatten der Frequenzanzeige; Größen bleiben gleich, damit nichts springt.</summary>
        private void ApplyFreqLook(FreqLook look)
        {
            static IBrush V(string top, string bottom) => new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0.5, 0, RelativeUnit.Relative), EndPoint = new RelativePoint(0.5, 1, RelativeUnit.Relative),
                GradientStops = { new GradientStop(Color.Parse(top), 0), new GradientStop(Color.Parse(bottom), 1) },
            };
            // Farbe der Zeichen, Schrift in hervorgehobenen Feldern, Hintergrund beim Empfang und beim Senden, Raster, Schatten/Glühen
            var (ink, paper, bg, bgTx, raster, effect) = look switch
            {
                FreqLook.BernsteinLcd => ("#2A1604", "#F0993A", V("#F4B458", "#D57419"), V("#FF8D4A", "#DF5A22"), "#1F783C00", Shadow("#2A000000")),
                FreqLook.BernsteinVfd => ("#FFB862", "#0C0805", V("#0C0805", "#120B06"), V("#260803", "#180502"), "#2C000000", Glow()),
                FreqLook.HellLcd => ("#151008", "#F4D9A0", V("#F8E3B4", "#EFCF8C"), V("#FFC9A0", "#F3A473"), "#1A785A14", Shadow("#20000000")),
                _ => ("#E9EEF5", "#0D1218", V("#10161F", "#0B1016"), V("#2B1014", "#1A090C"), "#26000000", (IEffect?)null),
            };
            static IEffect Shadow(string c) => new DropShadowEffect { OffsetX = 1, OffsetY = 1.5, BlurRadius = 0, Color = Color.Parse(c), Opacity = 1 };
            static IEffect Glow() => new DropShadowEffect { OffsetX = 0, OffsetY = 0, BlurRadius = 9, Color = Color.Parse("#FF9A2E"), Opacity = 0.8 };
            _freqDigit = Ui.B(Color.Parse(ink));
            _freqBig.DigitBrush = _freqBig.StepBrush = _freqUnit.Foreground = _freqDigit;
            _freqBig.DigitEffect = effect;
            _freqPanel.SetLook(_freqDigit, Ui.B(Color.Parse(paper)), bg, bgTx, Color.Parse(raster), effect);
            // Flachinstrument: dieselben Farben, damit beide Anzeigen wie aus einem Gerät aussehen
            _sMeter.SetDisplay(_freqDigit, bg, bgTx, Color.Parse(raster), look is FreqLook.BernsteinLcd or FreqLook.HellLcd, look == FreqLook.BernsteinLcd);
            _freqPanel.Lit = look == FreqLook.BernsteinLcd;   // beleuchtet wie das Zeigerinstrument
        }
        private TextBlock _freqLabel = null!, _fMode = null!, _fWpm = null!, _fSnr = null!, _fRatio = null!, _fLink = null!, _xitVal = null!;

        /// <summary>Feld im Kopfbereich: eigene runde Einfassung mit Abstand zum nächsten.</summary>
        private static Border HeadBox(Control child) => new()
        {
            Child = child, Background = Ui.B(Ui.Box), BorderBrush = Ui.B(Ui.Line), BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8), Margin = new Thickness(0, 0, 6, 0), ClipToBounds = true,
        };

        /// <summary>Wert eines Messfeldes im Kopfbereich (Schrift DA6NEL Mono).</summary>
        private static TextBlock FieldValue() => new() { Text = "—", FontFamily = Ui.DaMono, FontSize = 19, Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center };

        /// <summary>Messfeld: kleine Beschriftung oben, Wert darunter.</summary>
        private static StackPanel FieldStack(string label, Control value)
        {
            var p = new StackPanel { Spacing = 1 };
            p.Children.Add(Ui.Engraved(new TextBlock { Text = label }, 1.6));
            p.Children.Add(value);
            return p;
        }

        /// <summary>Frequenz in Hz mit Tausenderpunkten: 3558600 → 3.558.600</summary>
        private static string BigQrg(long hz) => hz <= 0 ? "-.---.---" : hz.ToString("#,0", CultureInfo.InvariantCulture).Replace(',', '.');

        private static readonly IBrush UnitBrush = Ui.B(Ui.Muted);

        /// <summary>Wert mit kleiner, grauer Einheit dahinter.</summary>
        private static Avalonia.Controls.Documents.InlineCollection Unit(string value, string unit) => new()
        {
            new Avalonia.Controls.Documents.Run(value),
            new Avalonia.Controls.Documents.Run(" " + unit) { FontSize = 11, Foreground = UnitBrush },
        };

        /// <summary>Nur für Bildschirmfotos: Zustand des Displays erzwingen.</summary>
        internal LcdMode? LcdPreview;
        private object? _linkSeen;
        private bool _linkWasReady;
        private DateTime _linkSince, _lcdTxStart, _lcdTxLast;

        /// <summary>
        /// Display: OFFLINE, CONNECTING (die ersten Sekunden eines Verbindungsversuchs), Empfang oder Senden. Antwortet das Gerät
        /// nicht (aus, falsche Schnittstelle), steht danach OFFLINE; CWKey versucht es im Hintergrund weiter.
        /// </summary>
        private void ShowLcd(HfSunSdr.Rig.IRadio? t, bool ready)
        {
            var now = DateTime.UtcNow;
            if (!ReferenceEquals(t, _linkSeen) || (_linkWasReady && !ready)) _linkSince = now;
            _linkSeen = t; _linkWasReady = ready;
            double wait = (now - _linkSince).TotalSeconds;
            var mode = LcdPreview ?? (ready ? (t!.Trx ? LcdMode.Tx : LcdMode.Rx) : t != null && wait < 8 ? LcdMode.Connecting : LcdMode.Offline);
            string link = _s.YaesuLink switch { 1 => "RIGCTL", 2 => "AUDIO", _ => "CAT" };
            var (port, rate) = _s.YaesuLink switch
            {
                1 => ("TCP", _s.RigctldPort.ToString(CultureInfo.InvariantCulture)),
                2 => _s.N1mmUdp ? ("N1MM", "UDP " + _s.N1mmPort.ToString(CultureInfo.InvariantCulture)) : ("USB", "AUDIO"),
                _ => (_s.YaesuCatPort.ToUpperInvariant(), _s.YaesuBaud.ToString(CultureInfo.InvariantCulture) + " BD"),
            };
            string b1 = "FT-991A", b2 = port, b3 = rate, b4;
            int progress = 0;
            if (mode == LcdMode.Tx)
            {
                // kurze Pausen (BK-IN) zählen zur selben Sendung
                if ((now - _lcdTxLast).TotalSeconds > 3) _lcdTxStart = now;
                _lcdTxLast = now;
                var m = t as HfSunSdr.Rig.ITxMeters;
                double po = m?.TxPowerW ?? double.NaN, swr = m?.TxSwr ?? double.NaN;
                if (LcdPreview != null && double.IsNaN(po)) { po = 50; swr = 1.2; }
                var el = now - _lcdTxStart;
                b1 = "ON AIR";
                b2 = double.IsNaN(po) ? "" : $"{po:0} W";
                b3 = double.IsNaN(swr) || swr < 1 ? "" : "SWR " + swr.ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ',');
                b4 = $"{(int)el.TotalMinutes:00}:{el.Seconds:00}";
            }
            else if (mode == LcdMode.Rx)
            {
                long st = _freqBig.TuneStep;
                b4 = st <= 0 ? "" : st >= 1_000_000 ? $"STEP {st / 1_000_000} MHz" : st >= 1000 ? $"STEP {st / 1000} kHz" : $"STEP {st} Hz";
            }
            else { b4 = mode == LcdMode.Offline ? "--- Hz" : ""; progress = LcdPreview != null ? 2 : (int)(wait / 0.5) % 20; }
            _freqCell.BorderBrush = mode == LcdMode.Tx ? Ui.B(Color.FromRgb(0xFF, 0x4D, 0x3D)) : Ui.B(Ui.Line);
            _freqPanel.Show(new LcdState(mode, link, ready ? t!.Modulation.ToUpperInvariant() : "CW", ready && t!.Split,
                ready ? PrettyBand(HfSunSdr.Logging.Adif.Band(t!.FreqA)) : "", b1, b2, b3, b4, progress));
        }

        /// <summary>Kopfbereich: Frequenz, VFO-Zeile, Betriebsart und Verbindung.</summary>
        private void ShowHead(HfSunSdr.Rig.IRadio? t)
        {
            bool ready = t != null && t.Ready;
            if (ready) _freqBig.Show(t!.FreqA, BigQrg(t.FreqA));
            _freqBig.CanTune = ready && !t!.Trx;
            ShowLcd(t, ready);
            ShowBand(ready ? t!.FreqA : 0);
            _freqLabel.Text = !ready ? "VFO A" : $"{(t!.Trx ? "● ON AIR · VFO A" : "VFO A")}{(t.Split ? " · SPLIT " + BigQrg(t.FreqB) : "")}";
            _fMode.Text = ready ? t!.Modulation.ToUpperInvariant() : "—";
            _fLink.Text = t == null ? Lang.T("off", "off", "aus", "arrêt") : t.LinkName;
            _fLink.Foreground = t == null ? UnitBrush : !t.Connected ? Ui.B(Ui.Bad) : ready ? Ui.B(Ui.Good) : Brushes.Orange;
        }

        private static ToggleButton Seg(string text, bool on) => new() { Content = text, IsChecked = on, Padding = new Thickness(10, 3), FontSize = 12 };

        private static TextBlock Cell(string path, int col, IBrush brush)
        {
            var t = new TextBlock { Foreground = brush, TextTrimming = TextTrimming.CharacterEllipsis, [!TextBlock.TextProperty] = new Binding(path) };
            Grid.SetColumn(t, col);
            return t;
        }

        /// <summary>
        /// Doppio clic su un segnale dello skimmer: la radio va lì, si passa alla decodifica e nel testo compare
        /// prima quello che lo skimmer aveva già decodificato su quella frequenza.
        /// </summary>
        internal async void OpenFromSkimmer(SkimmerRow r)
        {
            if (r.FrequencyHz <= 0) return;
            if (!string.IsNullOrEmpty(r.Call)) _call!.Text = r.Call;
            // nella decodifica: prima il testo che lo skimmer aveva già decodificato su quella frequenza,
            // poi continua la decodifica dal vivo (lo skimmer resta acceso dietro, l'elenco non si perde)
            // con il cambio di frequenza lo schermo si pulisce (se l'opzione è accesa) e riparte dal testo dello skimmer
            if (_s.ClearOnQsy && Math.Abs((_engine.Tci?.FreqA ?? 0) - r.FrequencyHz) >= QsyMinHz) ClearDecode();
            CopyFromSkimmer(r.FrequencyHz, r.Call, r.FullText);
            ShowTab(0);
            _rxScroll.ScrollToEnd();
            if (_engine.Tci != null)
            {
                _afcHold = DateTime.UtcNow.AddSeconds(2);
                SelfQsy();
                await _engine.Tci.SetFreqAAsync(r.FrequencyHz);
            }
            }

        /// <summary>Aggiunge allo schermo di decodifica il testo che lo skimmer aveva già decodificato su quella frequenza.</summary>
        private void CopyFromSkimmer(long hz, string? call, string text)
        {
            string head = Lang.T($"[{Qrg(hz)}{(string.IsNullOrEmpty(call) ? "" : " " + call)} dallo skimmer]", $"[{Qrg(hz)}{(string.IsNullOrEmpty(call) ? "" : " " + call)} from the skimmer]", $"[{Qrg(hz)}{(string.IsNullOrEmpty(call) ? "" : " " + call)} vom Skimmer]", $"[{Qrg(hz)}{(string.IsNullOrEmpty(call) ? "" : " " + call)} du skimmer]");
            if (_rxText.Length > 0 && _rxText[^1] != '\n') _rxText.Append('\n');
            _rxText.Append(head).Append(' ').Append(text.Trim()).Append('\n');
            if (_rxHeard.Length > 0 && _rxHeard[^1] != '\n') _rxHeard.Append('\n');
            _rxHeard.Append(text.Trim()).Append('\n');
            _rxPending.Text = "";
            RenderRx();
            _wf.ClearChars();
            _rxScroll.ScrollToEnd();
        }

        private void ShowTab(int tab)
        {
            _tabDecode.IsChecked = tab == 0;
            _tabSkim.IsChecked = tab == 1;
            _tabMacro.IsChecked = tab == 2;
            _decodePanel.IsVisible = tab == 0;
            _skimPanel.IsVisible = tab == 1;
            _macroPanel.IsVisible = tab == 2;
            // lo skimmer si accende aprendo la sua scheda e poi resta acceso anche nella decodifica e nelle macro:
            // l'elenco, gli spot verdi e i 599 continuano ad arrivare. Si spegne solo con il suo tasto.
            if (tab == 1 && !_engine.SkimmerOn) SetSkimmerOn(true);
        }

        private void SetSkimmerOn(bool on)
        {
            _s.SkimmerOn = on;
            _dirty = true;
            if (_engine.SkimmerOn != on) _engine.SetSkimmer(on);
            if (_skimOn != null) _skimOn.IsChecked = on;
            _tabSkim.Content = on ? Lang.T("Skimmer ●", "Skimmer ●", "Skimmer ●", "Skimmer ●") : "Skimmer";
        }

        private bool _dirty;

        private Control _audioOnlyBar = null!;
        private Control[] _sendRows = Array.Empty<Control>();

        /// <summary>„Nur Audio“: blaue Leiste statt Makros, Texteingabe und Log QSO – CWKey dekodiert nur mit.</summary>
        private Control BuildAudioOnlyBar()
        {
            var line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12, VerticalAlignment = VerticalAlignment.Center };
            line.Children.Add(new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(0x33, 0x1F, 0x6F, 0xEB)), CornerRadius = new CornerRadius(4), Padding = new Thickness(6, 1),
                Child = new TextBlock { Text = Lang.T("SOLO AUDIO", "AUDIO ONLY", "NUR AUDIO", "AUDIO SEUL"), FontSize = 11, FontWeight = FontWeight.Bold, Foreground = new SolidColorBrush(Color.FromRgb(0x79, 0xC0, 0xFF)) },
            });
            line.Children.Add(new TextBlock
            {
                Text = Lang.T("CWKey decodifica soltanto. Trasmissione e log nell'altro programma (es. N1MM).", "CWKey only decodes. Sending and logging in the other program (e.g. N1MM).", "CWKey dekodiert nur mit. Senden und Loggen im anderen Programm (z. B. N1MM).", "CWKey ne fait que décoder. Émission et carnet dans l’autre programme (p. ex. N1MM)."),
                FontSize = 13, VerticalAlignment = VerticalAlignment.Center,
            });
            var b = new Border
            {
                BorderBrush = new SolidColorBrush(Color.FromRgb(0x2F, 0x81, 0xF7)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8),
                Background = new SolidColorBrush(Color.FromArgb(0x14, 0x1F, 0x6F, 0xEB)), Padding = new Thickness(12, 8), Margin = new Thickness(0, 4, 0, 0),
                Child = line, IsVisible = false,
            };
            ToolTip.SetTip(b, Lang.T("⚙ › Radio › Collegamento: «CAT diretto» o «rigctld» per trasmettere con CWKey", "⚙ › Radio › Connection: \"Direct CAT\" or \"rigctld\" to transmit with CWKey", "⚙ › Funkgerät › Verbindung: „CAT direkt“ oder „rigctld“, um mit CWKey zu senden", "⚙ › Radio › Liaison : « CAT direct » ou « rigctld » pour émettre avec CWKey"));
            return b;
        }

        private void ApplyAudioOnly()
        {
            bool a = _s.AudioOnly;
            if (_audioOnlyBar != null) _audioOnlyBar.IsVisible = a;
            foreach (var c in _sendRows) c.IsVisible = !a;
        }

        private void ApplySettings()
        {
            ApplyAudioOnly();
            var rx = _engine.Receiver;
            rx.AutoTrack = _s.AutoTrack;
            rx.UseDeep = _s.UseDeep;
            rx.SetWidth(_s.FilterHz);
            rx.SetPitch(_s.PitchHz);
            rx.Decoder.ThresholdFactor = _s.Threshold;
            rx.Decoder.FixedWpm = _s.FixedRxWpm;
            _wf.PitchHz = _s.PitchHz;
            _wf.Intensity = _s.Intensity;
            _wf.White = _s.WaterfallWhite; _white.Value = _s.WaterfallWhite;
            _wf.InvalidateVisual();
            ApplyZoom();
            _afc.IsChecked = _s.AutoCenter;
            if (_engine.Skimmer is { } sk) { sk.DetectDb = _s.SkimmerDetectDb; sk.Mirror = _s.SkimmerMirror; sk.MaxDeepChannels = _s.SkimmerDeepChannels; sk.DeepModel = _s.UseDeep ? _engine.Model : null; }
            ApplyLook();
            RefreshMacros();
            ToolTip.SetServiceEnabled(this, _s.TooltipsOn);
            _qrz.SetLogin(_s.QrzUser, _s.QrzPassword);
            _assistCall = "";
            _callLookupAt = DateTime.UtcNow;
            FitWidth();
            UpdateClock();
        }

        /// <summary>Tasto Collega / Scollega: testo e suggerimento secondo lo stato.</summary>
        private void UpdateLink()
        {
            bool on = _engine.Tci != null;
            _link.Content = on ? Lang.T("Scollega", "Disconnect", "Trennen", "Déconnecter") : Lang.T("Collega", "Connect", "Verbinden", "Connecter");
            ToolTip.SetTip(_link, on
                ? Lang.T($"Chiude il collegamento con {HfSunSdr.Brand.RadioApp} senza chiudere {HfSunSdr.Brand.Name}", $"Closes the link to {HfSunSdr.Brand.RadioApp} without closing {HfSunSdr.Brand.Name}", $"Trennt die Verbindung zu {HfSunSdr.Brand.RadioApp}, ohne {HfSunSdr.Brand.Name} zu schließen", $"Coupe la liaison avec {HfSunSdr.Brand.RadioApp} sans fermer {HfSunSdr.Brand.Name}")
                : Lang.T($"Si collega a {HfSunSdr.Brand.RadioApp} con le impostazioni di ⚙", $"Connects to {HfSunSdr.Brand.RadioApp} with the settings in ⚙", $"Verbindet mit {HfSunSdr.Brand.RadioApp} mit den Einstellungen aus ⚙", $"Se connecte à {HfSunSdr.Brand.RadioApp} avec les réglages de ⚙"));
            _link.Foreground = on ? Brushes.LightGray : Brushes.LightGreen;
        }

        /// <summary>Carattere, dimensioni e colore del testo scelti in ⚙ › Aspetto.</summary>
        private void ApplyLook()
        {
            // ohne eigene Wahl: die eingebettete Schrift DA6NEL Mono
            FontFamily f = Ui.DaMono;
            if (!string.IsNullOrWhiteSpace(_s.TextFont)) { try { f = new FontFamily(_s.TextFont + ", " + MonoFallback); } catch { } }
            _rx.FontFamily = f;
            _rx.FontSize = Math.Clamp(_s.DecodeFontSize, 8, 48);
            _textBrush.Color = Color.FromUInt32(_s.TextColor | 0xFF000000u);
            _rx.Foreground = _textBrush;
            _skimList.FontFamily = f;
            _skimList.FontSize = Math.Clamp(_s.SkimFontSize, 8, 36);
            _tx.FontFamily = f;
            _echo.FontFamily = f;
            _echo.FontSize = Math.Clamp(_s.TxFontSize, 8, 36);
            _echo.Foreground = new SolidColorBrush(Color.FromUInt32(_s.TxColor | 0xFF000000u));
            foreach (var b in _macroButtons)
            {
                if (b == null) continue;
                b.FontSize = Math.Clamp(_s.MacroFontSize, 8, 28) + 3;   // Standard 11 → 14 px wie im Entwurf
                // Makrotasten in DA6NEL Mono, bis eine andere Schrift gewählt wird (⚙ › Anzeige)
                b.FontFamily = string.IsNullOrWhiteSpace(_s.TextFont) ? Ui.DaMono : f;
            }
            UpdateCqLook();   // Wiederholungszeichen an die Makro-Schrift anpassen
            UpdatePenLook();  // Stifte ebenso
        }

        private void RefreshMacros()
        {
            int bank = Math.Clamp(_s.MacroBank, 0, AppSettings.BankCount - 1);
            var accent = BankColor(bank);
            for (int i = 0; i < 8; i++)
            {
                var m = _s.Macros[bank * 8 + i];
                string label = m.Name.Replace("{MYCALL}", _s.MyCall, StringComparison.OrdinalIgnoreCase).Replace("{CALL}", _s.Call.Length > 0 ? _s.Call : "CALL", StringComparison.OrdinalIgnoreCase);
                var key = new Border
                {
                    Child = new TextBlock { Text = $"F{i + 1}", FontFamily = Ui.DaMono, FontSize = 11, Foreground = new SolidColorBrush(accent) },
                    // F-Kürzel wie im Entwurf (.mk .fk): Bernstein auf dunklem Rand #6B4520 (Ebene 2/3 in ihrer Farbe)
                    BorderBrush = bank == 0 ? new SolidColorBrush(Color.FromRgb(0x6B, 0x45, 0x20)) : new SolidColorBrush(Color.FromArgb(0x90, accent.R, accent.G, accent.B)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(3),
                    Background = Brushes.Transparent, Padding = new Thickness(4, 0), Margin = new Thickness(0, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center,
                };
                var row = new DockPanel();
                DockPanel.SetDock(key, Dock.Left);
                row.Children.Add(key);
                row.Children.Add(new TextBlock { Text = label.ToUpperInvariant(), FontWeight = FontWeight.Bold, LetterSpacing = 0.3, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center });
                _macroButtons[i].Content = row;
                _macroButtons[i].Foreground = Brushes.White;
                _macroHints[i] = $"{BankName(bank)} · F{i + 1}: " + (string.IsNullOrWhiteSpace(m.Text) ? Lang.T("(vuota)", "(empty)", "(leer)", "(vide)") : m.Text) + "   ·   " + Lang.T("Ctrl + 1/2/3 cambia livello", "Ctrl + 1/2/3 switches level", "Strg + 1/2/3 wechselt die Ebene", "Ctrl + 1/2/3 change de niveau");
            }
            UpdateBankSelector();
            UpdateCqLook();
        }

        /// <summary>Früher: Umschalt zeigte die zweite Ebene. Seit 0.8 gibt es die Ebenen 1 · 2 · 3; bleibt für ältere Werkzeuge.</summary>
        private void SetShiftBank(bool on) { }

        // F1–F8 ed Esc funzionano anche con il cursore nella casella di testo
        private void OnKeyTunnel(object? sender, KeyEventArgs e)
        {
            if (e.Key == Key.F1 && (e.KeyModifiers & KeyModifiers.Shift) != 0) { ToggleCq(); e.Handled = true; }
            else if (e.Key >= Key.F1 && e.Key <= Key.F8) { SendMacro(_s.MacroBank * 8 + (e.Key - Key.F1)); e.Handled = true; }
            else if (e.Key == Key.F9 && _s.ContestMode) { ContestLogNext(); e.Handled = true; }
            else if (e.Key == Key.F10 && _s.ContestMode) { ContestDiscard(); e.Handled = true; }
            else if ((e.KeyModifiers & KeyModifiers.Control) != 0 && e.Key is Key.D1 or Key.D2 or Key.D3 or Key.NumPad1 or Key.NumPad2 or Key.NumPad3)
            {
                SetBank(e.Key is Key.D1 or Key.NumPad1 ? 0 : e.Key is Key.D2 or Key.NumPad2 ? 1 : 2);
                e.Handled = true;
            }
            else if (e.Key == Key.F11) { ToggleFullScreen(); e.Handled = true; }
            else if (e.Key == Key.Escape) { StopTx(); e.Handled = true; }
            else if ((e.KeyModifiers & KeyModifiers.Control) != 0 && e.Key == Key.T) { StartTune(); e.Handled = true; }
            else if ((e.KeyModifiers & KeyModifiers.Control) != 0 && e.Key == Key.L) { OpenLogbook(); e.Handled = true; }
            else if ((e.KeyModifiers & KeyModifiers.Control) != 0 && e.Key == Key.Enter) { if (_s.ContestMode) ContestLogNext(); else LogQso(); e.Handled = true; }
            else if ((e.KeyModifiers & KeyModifiers.Control) != 0 && e.Key == Key.Delete) { ClearDecode(); e.Handled = true; }
            else if ((e.KeyModifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0 && e.Key is Key.OemPlus or Key.Add) { StepZoom(1); e.Handled = true; }
            else if ((e.KeyModifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0 && e.Key is Key.OemMinus or Key.Subtract) { StepZoom(-1); e.Handled = true; }
            else if ((e.KeyModifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0 && e.Key is Key.D0 or Key.NumPad0) { StepZoom(0); e.Handled = true; }
        }

        private void OnKey(object? sender, KeyEventArgs e) { }

        /// <summary>Ingrandimento effettivo: quello scelto, o in automatico secondo la larghezza dello schermo.</summary>
        private double Zoom
        {
            get
            {
                if (_s.UiScale > 0) return _s.UiScale;
                // automatico: Windows scala già con i DPI; se lo schermo resta molto largo in punti logici
                // (4K al 100 %, 1440p al 100 % su un monitor grande) si ingrandisce un po'
                var sc = Screens.ScreenFromWindow(this) ?? Screens.Primary;
                if (sc == null) return 1;
                double logical = sc.Bounds.Width / sc.Scaling;
                return logical >= 3400 ? 1.75 : logical >= 2500 ? 1.4 : logical >= 1900 ? 1.15 : 1;
            }
        }

        internal void ApplyZoom()
        {
            if (_zoomHost == null) return;
            double z = Zoom;
            _zoomHost.LayoutTransform = Math.Abs(z - 1) < 0.01 ? null : new ScaleTransform(z, z);
        }

        private void StepZoom(int dir)
        {
            double z = dir == 0 ? 1 : Math.Clamp(Math.Round((Zoom + dir * 0.1) * 10) / 10, 0.8, 3);
            _s.UiScale = z; _dirty = true;
            ApplyZoom();
            _flash = $"Zoom {z * 100:0} %"; _flashUntil = DateTime.UtcNow.AddSeconds(3); _status.Text = _flash;
        }

        private void SendMacro(int i)
        {
            CqOtherSend(i);
            var m = _s.Macros[i];
            if (string.IsNullOrWhiteSpace(m.Text)) return;
            if (_engine.Tci?.Ready == true) SetActiveMacro(i % 8);
            SendText(_s.Expand(m.Text));
            if (m.Text.Contains("{NR}", StringComparison.OrdinalIgnoreCase)) _s.Nr++;
        }

        private async void SendText(string text)
        {
            var t = _engine.Tci;
            text = text.Trim();
            if (t == null || text.Length == 0) return;
            if (!t.Ready) { Log(Lang.T("Radio non collegata: niente trasmissione", "Radio not connected: nothing sent", "Funkgerät nicht verbunden: nichts gesendet", "Transceiver non connecté : rien n’est émis")); return; }
            if (_s.AudioOnly) { Log(Lang.T("Solo audio: CWKey non trasmette", "Audio only: CWKey does not transmit", "Nur Audio: CWKey sendet nicht – Senden im anderen Programm", "Audio seul : CWKey n’émet pas")); return; }
            if (!await LicenseGateAsync(text.Length > 24 ? text[..24] + "…" : text)) return;
            BeginTx(text);
            if (_sentWpm != _s.TxWpm || t.CwMacrosSpeed != _s.TxWpm)
            {
                HoldSpeed();
                await t.SetCwMacrosSpeedAsync(_s.TxWpm);
                _sentWpm = _s.TxWpm;
            }
            // ritardo tra PTT e CW (relè dell'amplificatore), mandato quando cambia o se la radio ne ha un altro
            if (t.CwMacrosDelay != _s.PttDelayMs) await t.SetCwMacrosDelayAsync(_s.PttDelayMs);
            // «>» e «<» come in N1MM: ±2 WPM da quel punto; il testo va a pezzi, ognuno quando il precedente è finito
            var parts = HfSunSdr.Morse.CwSpeed.Split(text, _s.TxWpm);
            if (parts.Count <= 1 || parts.TrueForAll(p => p.wpm == _s.TxWpm))
            {
                // dopo il testo c'è uno spazio: le macro di fila non si attaccano
                await t.SendCwAsync(string.Concat(parts.ConvertAll(p => p.text)).Trim() + " ");
                _engine.TxQueueEmpty = false;
                return;
            }
            _txSeq?.Cancel();
            var cts = _txSeq = new System.Threading.CancellationTokenSource();
            try
            {
                for (int i = 0; i < parts.Count && !cts.IsCancellationRequested; i++)
                {
                    var (seg, wpm) = parts[i];
                    if (t.CwMacrosSpeed != wpm) await t.SetCwMacrosSpeedAsync(wpm);
                    var done = new System.Threading.Tasks.TaskCompletionSource();
                    void Empty() => done.TrySetResult();
                    t.CwQueueEmpty += Empty;
                    try
                    {
                        await t.SendCwAsync(i == parts.Count - 1 ? seg.TrimEnd() + " " : seg);
                        _engine.TxQueueEmpty = false;
                        // al massimo il tempo del pezzo a quella velocità (50 punti per parola di 5 lettere) più un margine
                        double ms = seg.Length * 1200.0 / Math.Max(5, wpm) * 10 + 1500;
                        await System.Threading.Tasks.Task.WhenAny(done.Task, System.Threading.Tasks.Task.Delay((int)ms, cts.Token));
                    }
                    finally { t.CwQueueEmpty -= Empty; }
                }
            }
            catch (OperationCanceledException) { }
            finally
            {
                HoldSpeed();
                if (_sentWpm != t.CwMacrosSpeed) await t.SetCwMacrosSpeedAsync(_s.TxWpm);
                if (ReferenceEquals(_txSeq, cts)) _txSeq = null;
            }
        }
        private System.Threading.CancellationTokenSource? _txSeq;

        private readonly HfSunSdr.Rig.SpeedFollow _speed = new();
        /// <summary>CWKey hat gerade selbst ein Tempo gesetzt: die nächsten Meldungen des Geräts können noch das alte sein.</summary>
        private void HoldSpeed() => _speed.Set(_s.TxWpm, DateTime.UtcNow);

        /// <summary>Tempo am Funkgerät verstellt: das WPM-Feld folgt (Idee von JI0VIF). Beim Verbinden gilt das Tempo des Geräts.</summary>
        private void FollowRadioSpeed(HfSunSdr.Rig.IRadio? t)
        {
            bool ready = t?.Ready == true && !_s.AudioOnly;
            if (_speed.Next(ready, ready ? t!.CwMacrosSpeed : 0, _txSeq != null || _txPlan.Length > 0, DateTime.UtcNow) is not { } wpm) return;
            wpm = Math.Clamp(wpm, 5, 60);
            _sentWpm = wpm;
            if (wpm == _s.TxWpm) return;
            _txWpm.Value = wpm;
            _dirty = true;
        }
        private void StopTx() { _cq.Stop(HfSunSdr.Morse.CqRepeat.StopReason.User); _txSeq?.Cancel(); _ = _engine.Tci?.StopCwAsync(); EndTx(); }

        private readonly LogInfoBar _logBar = new();

        /// <summary>Ein Upload ohne Infoleiste: Fehler nur ins Protokoll.</summary>
        private async Task<bool> RunQuietAsync(string name, Func<Task<(bool ok, string msg)>> job)
        {
            try { var r = await job(); if (!r.ok) Log($"{name}: {r.msg}"); return r.ok; }
            catch (Exception ex) { Log($"{name}: {ex.Message}"); return false; }
        }
        private readonly Border _settingsHost = new() { IsVisible = false };

        /// <summary>Einstellungen rechts ein- oder ausblenden (Ausblenden über ⚙ = ohne Speichern).</summary>
        private void ToggleSettings()
        {
            if (_settingsHost.IsVisible) { _settingsHost.Child = null; _settingsHost.IsVisible = false; return; }
            var old = (_s.Radio, _s.TciHost, _s.TciPort, _s.Receiver, _s.FlexHost, _s.FlexPort, _s.FlexSlice, _s.DaxChannel, _s.YaesuSignature());
#if MB1
            var oldCat = (_s.CatEnabled, _s.CatPort, _s.CatBaud, _s.CatId, _s.CatAutoSend);
#endif
            string oldScp = _s.ScpPath, oldLang = _s.Language;
            int oldIq = _s.IqRate;
            var panel = new SettingsPanel(_s);
            panel.MacrosChanged += () => { RefreshMacros(); _dirty = true; };
            panel.SetupCheckRequested += () => { _settingsHost.Child = null; OpenSetupCheck(); };
            panel.Done += saved =>
            {
                _settingsHost.Child = null;
                _settingsHost.IsVisible = false;
                if (!saved) return;
                ApplySettings();
                RefreshBandItems();
                _macroPanel.Reload();
                ApplySpotPlaces();
                if (old != (_s.Radio, _s.TciHost, _s.TciPort, _s.Receiver, _s.FlexHost, _s.FlexPort, _s.FlexSlice, _s.DaxChannel, _s.YaesuSignature())) { if (_engine.Tci != null) _engine.Connect(); }
                // nuova larghezza di banda dello skimmer: subito, senza spegnerlo e riaccenderlo
                else if (oldIq != _s.IqRate && _engine.SkimmerOn) _engine.SetSkimmer(true);
                _engine.StartSpotServer();
#if MB1
                if (oldCat != (_s.CatEnabled, _s.CatPort, _s.CatBaud, _s.CatId, _s.CatAutoSend)) _engine.StartCat();
#endif
                _engine.StartCluster(); _cluster.IsChecked = _s.ClusterOn;
                if (oldScp != _s.ScpPath) _engine.LoadCalls();
                if (oldLang != _s.Language) Flash(Lang.T($"Riavvia {HfSunSdr.Brand.Name} per la nuova lingua", $"Restart {HfSunSdr.Brand.Name} for the new language", $"{HfSunSdr.Brand.Name} neu starten für die neue Sprache", $"Redémarrer {HfSunSdr.Brand.Name} pour la nouvelle langue"), 8);
                _s.Save();
            };
            _settingsHost.Child = panel;
            _settingsHost.IsVisible = true;
        }

        /// <summary>Log QSO: finestra con i dati, poi ADIF a Log4OM via UDP e in coda al file .adi.</summary>
        private async void LogQso()
        {
            _cq.Stop(HfSunSdr.Morse.CqRepeat.StopReason.Logged);
            var t = _engine.Tci;
            long rx = t?.FreqA ?? 0;
            var q = new HfSunSdr.Logging.Qso
            {
                Call = _s.Call, StartUtc = _qsoStart, EndUtc = DateTime.UtcNow, FrequencyHz = rx,
                TxFrequencyHz = t != null && t.Split ? t.FreqB : 0, StationCall = _s.MyCall,
                RstSent = string.IsNullOrWhiteSpace(_assist.RstSent.Text) ? _s.Rst : _assist.RstSent.Text.Trim().ToUpperInvariant(),
                RstRcvd = string.IsNullOrWhiteSpace(_assist.RstRcvd.Text) ? "599" : _assist.RstRcvd.Text.Trim().ToUpperInvariant(),
                Name = (_assist.OpName.Text ?? "").Trim(),
                Qth = _s.ContestMode ? "" : (_assist.OpQth.Text ?? "").Trim(),
            };
            if (q.StartUtc > q.EndUtc || (q.EndUtc - q.StartUtc).TotalHours > 6) q.StartUtc = q.EndUtc;
            // Contest (Ebene 3): sofort ins Contest-Log, ohne Fenster; ins normale Log nur, wenn eingeschaltet
            if (_s.ContestMode)
            {
                if (q.Call.Length < 3) { Flash(Lang.T("Manca il nominativo", "Callsign missing", "Rufzeichen fehlt", "Indicatif manquant"), 3, error: true); return; }
                LogContest(q);
                if (!_s.ContestAlsoNormal) { _call!.Text = ""; return; }
            }
            else if (!await new QsoWindow(q).ShowDialog<bool>(this)) return;
            string rec = HfSunSdr.Logging.Adif.Record(q);
            string file = string.IsNullOrWhiteSpace(_s.LogFile)
                ? DefaultLogFile()
                : _s.LogFile;
            var parts = new List<string>();
            var bar = _s.LogInfoOn ? _logBar : null;
            long txHz = q.TxFrequencyHz > 0 ? q.TxFrequencyHz : q.FrequencyHz;
            bar?.Start(q.Call, $"{HfSunSdr.Logging.Adif.Band(txHz)} · {q.Mode} · {q.EndUtc:HH:mm} UTC");
            try { HfSunSdr.Logging.Adif.AppendToFile(rec, file); parts.Add(Lang.T("file", "file", "Datei", "fichier")); }
            catch (Exception ex) { Log("File ADIF: " + ex.Message); bar?.Report(Lang.T("File ADIF", "ADIF file", "ADIF-Datei", "Fichier ADIF"), false, ex.Message); }
            var jobs = new List<(string name, Func<Task<(bool ok, string msg)>> job)>();
            if (_s.LogUdpOn)
                jobs.Add(("Log4OM", async () =>
                {
                    // come JTDX (protocollo WSJT-X, connessione JT_MESSAGE di Log4OM) oppure ADIF in testo (ADIF_MESSAGE)
                    if (_s.LogFormat == 2) await HfSunSdr.Logging.Adif.SendUdpAsync(rec, _s.LogUdpHost, _s.LogUdpPort);
                    else await HfSunSdr.Logging.WsjtxUdp.SendAsync(q, _s.LogUdpHost, _s.LogUdpPort, qsoLoggedMessage: _s.LogFormat == 1);
                    return (true, Lang.T("inviato", "sent", "gesendet", "envoyé") + $" (UDP {_s.LogUdpPort})");
                }));
            // Upload-Status je QSO (für das Logbuch-Fenster): Schlüssel Rufzeichen|Datum|Zeit|Band
            string upKey = $"{q.Call.ToUpperInvariant()}|{q.StartUtc:yyyyMMdd}|{q.StartUtc:HHmmss}|{HfSunSdr.Logging.Adif.Band(txHz)}";
            var upState = HfSunSdr.Logging.UploadState.Load(file);
            var up = upState.Get(upKey);
            if (_s.QrzOn)
                jobs.Add(("QRZ.com", async () =>
                {
                    var (ok, msg) = await HfSunSdr.Logging.QrzLogbook.InsertAsync(_s.QrzApiKey, rec);
                    Log("QRZ.com: " + (ok ? msg : Lang.T("rifiutato: ", "refused: ", "abgelehnt: ", "refusé : ") + msg));
                    up.Qrz = ok ? "ok" : "fail"; up.QrzMsg = ok ? "" : HfSunSdr.Logging.QrzLogbook.QrzReason(msg);
                    if (ok && msg.StartsWith("LOGID ", StringComparison.Ordinal)) up.QrzId = msg[6..].Trim();
                    return (ok, ok ? Lang.T("caricato", "uploaded", "hochgeladen", "envoyé") : HfSunSdr.Logging.QrzLogbook.QrzReason(msg));
                }));
            if (_s.HrdLogOn)
                jobs.Add(("HRDLog", async () =>
                {
                    string call = string.IsNullOrWhiteSpace(_s.HrdLogCall) ? _s.MyCall : _s.HrdLogCall;
                    var (ok, msg) = await HfSunSdr.Logging.HrdLog.UploadAsync(call, _s.HrdLogCode, rec);
                    Log("HRDLog: " + msg);
                    up.Hrd = ok ? "ok" : "fail"; up.HrdMsg = ok ? "" : msg;
                    return (ok, ok ? Lang.T("caricato", "uploaded", "hochgeladen", "envoyé") + (msg == "OK" ? "" : $" ({msg})") : msg);
                }));
            var tasks = new List<Task<bool>>();
            foreach (var (name, job) in jobs)
            {
                if (bar != null) tasks.Add(bar.RunAsync(name, job));
                else tasks.Add(RunQuietAsync(name, job));
            }
            bar?.Finish();
            var results = await Task.WhenAll(tasks);
            upState.Save();
            UpdateLogDot();
            for (int i = 0; i < jobs.Count; i++) if (results[i]) parts.Add(jobs[i].name);
            AddRecent(q, jobs.Select((j, i) => (j.name, results[i])).ToList());
            _flash = parts.Count > 0 ? Lang.T($"QSO con {q.Call} registrato: {string.Join(" e ", parts)}", $"QSO with {q.Call} logged: {string.Join(" and ", parts)}", $"QSO mit {q.Call} geloggt: {string.Join(" und ", parts)}", $"QSO avec {q.Call} enregistré : {string.Join(" et ", parts)}") : Lang.T($"QSO con {q.Call} NON registrato", $"QSO with {q.Call} NOT logged", $"QSO mit {q.Call} NICHT geloggt", $"QSO avec {q.Call} NON enregistré");
            _flashUntil = DateTime.UtcNow.AddSeconds(6); _status.Text = _flash;
            Log($"QSO {q.Call} {Qrg(q.FrequencyHz)} → {string.Join(", ", parts)}");
            _call!.Text = "";
        }

        private static readonly IBrush ScpBrush = new SolidColorBrush(Color.FromRgb(255, 165, 40));
        private string _rxShown = "";
        private readonly List<(int start, int end, string call)> _scpHits = new();

        /// <summary>
        /// Riscrive il testo decodificato: le parole che sono nominativi del database (MASTER.SCP, MASTER.DTA o
        /// SCP.DB) vanno in arancione; un clic su una di queste la copia nella casella del nominativo.
        /// </summary>
        private void RenderRx()
        {
            var own = new List<(int s, int e)>();
            var sbv = new StringBuilder(_rxText.Length + 16);
            int ownStart = -1;
            for (int k = 0; k < _rxText.Length; k++)
            {
                char ch = _rxText[k];
                if (ch == OwnOn) { ownStart = sbv.Length; sbv.Append("› "); }
                else if (ch == OwnOff) { if (ownStart >= 0) own.Add((ownStart, sbv.Length)); ownStart = -1; }
                else sbv.Append(ch);
            }
            if (ownStart >= 0) own.Add((ownStart, sbv.Length));
            string text = sbv.ToString();
            _rxShown = text;
            _scpHits.Clear();
            var inl = _rx.Inlines!;
            inl.Clear();
            // Teilstück hinzufügen; was in einem eigenen Abschnitt liegt, in Bernstein (gedämpft)
            void AddRun(int from, int to, IBrush? fg = null, FontWeight? fw = null)
            {
                int pos = from;
                while (pos < to)
                {
                    var hit = own.FirstOrDefault(o => o.e > pos && o.s < to);
                    if (hit == default || hit.s >= to) { inl.Add(MkRun(text[pos..to], fg, fw)); return; }
                    if (hit.s > pos) { inl.Add(MkRun(text[pos..hit.s], fg, fw)); pos = hit.s; }
                    int end = Math.Min(hit.e, to);
                    inl.Add(MkRun(text[pos..end], fg ?? OwnBrush, fw));
                    pos = end;
                }
            }
            static Avalonia.Controls.Documents.Run MkRun(string t, IBrush? fg, FontWeight? fw)
            {
                var r = new Avalonia.Controls.Documents.Run(t);
                if (fg != null) r.Foreground = fg;
                if (fw is { } w) r.FontWeight = w;
                return r;
            }
            var db = _engine.Calls;
            int last = 0;
            if (db != null)
            {
                static bool In(char c) => char.IsAsciiLetterOrDigit(c) || c == '/';
                int i = 0;
                while (i < text.Length)
                {
                    if (!In(text[i])) { i++; continue; }
                    int s = i;
                    while (i < text.Length && In(text[i])) i++;
                    string w = text[s..i].Trim('/');
                    if (w.Length < 3 || !w.Any(char.IsAsciiDigit) || !w.Any(char.IsAsciiLetter) || !db.Contains(w)) continue;
                    if (s > last) AddRun(last, s);
                    AddRun(s, i, ScpBrush, FontWeight.Bold);
                    _scpHits.Add((s, i, w));
                    last = i;
                }
            }
            if (last < text.Length) AddRun(last, text.Length);
            inl.Add(_rxPending);
        }

        /// <summary>Clic su un nominativo arancione (del database): si copia solo quello nella casella del nominativo.</summary>
        private void PickScpCall()
        {
            if (_rx.SelectionEnd != _rx.SelectionStart || _scpHits.Count == 0) return;
            int at = _rx.SelectionStart;
            foreach (var h in _scpHits)
                if (at >= h.start && at <= h.end)
                {
                    _call!.Text = h.call;
                    Flash(Lang.T($"✓ {h.call} (dal database nominativi)", $"✓ {h.call} (from the callsign database)", $"✓ {h.call} (aus der Rufzeichen-Datenbank)", $"✓ {h.call} (de la base d’indicatifs)"), 4);
                    return;
                }
        }

        /// <summary>La parola sotto il doppio clic, controllata con cty.dat: valida → casella del nominativo, altrimenti avviso.</summary>
        private void PickCall()
        {
            string text = _rxShown + (_rxPending.Text ?? "");
            int a = Math.Min(_rx.SelectionStart, _rx.SelectionEnd), b = Math.Max(_rx.SelectionStart, _rx.SelectionEnd);
            if (text.Length == 0 || a < 0 || a > text.Length) return;
            static bool In(char c) => char.IsAsciiLetterOrDigit(c) || c == '/';
            int i = Math.Min(a, text.Length - 1);
            if (!In(text[i]) && i > 0 && In(text[i - 1])) i--;
            if (!In(text[i])) return;
            int s = i, e = Math.Max(i, Math.Min(b, text.Length) - 1);
            while (s > 0 && In(text[s - 1])) s--;
            while (e + 1 < text.Length && In(text[e + 1])) e++;
            string word = text[s..(e + 1)].Trim('/');
            var cty = _engine.Cty;
            if (cty == null) { Flash(Lang.T("cty.dat non ancora caricato", "cty.dat not loaded yet", "cty.dat noch nicht geladen", "cty.dat pas encore chargé"), 3); return; }
            var r = cty.Check(word);
            if (r.Valid)
            {
                _call!.Text = r.Call;
                Flash($"✓ {r.Call} · {r.Entity!.Name} ({r.Entity.Continent}, CQ {r.Entity.CqZone})", 5);
                Log(Lang.T($"Nominativo dal testo: {r.Call} ({r.Entity.Name})", $"Callsign from the text: {r.Call} ({r.Entity.Name})", $"Rufzeichen aus dem Text: {r.Call} ({r.Entity.Name})", $"Indicatif du texte : {r.Call} ({r.Entity.Name})"));
            }
            else
            {
                Flash($"✗ {r.Call}: {r.Reason}", 5, error: true);
                Log(Lang.T($"«{r.Call}» non è un nominativo valido: {r.Reason}", $"\"{r.Call}\" is not a valid callsign: {r.Reason}", $"„{r.Call}“ ist kein gültiges Rufzeichen: {r.Reason}", $"« {r.Call} » n’est pas un indicatif valable : {r.Reason}"));
            }
            _rx.ClearSelection();
        }

        private void Flash(string text, double seconds, bool error = false)
        {
            _flash = text; _flashUntil = DateTime.UtcNow.AddSeconds(seconds); _status.Text = text;
            if (error) _status.Foreground = Brushes.OrangeRed; else _status.ClearValue(TextBlock.ForegroundProperty);
            _flashError = error;
        }

        /// <summary>Documenti › CWKey › cwkey.adi; il log delle versioni con i vecchi nomi (SunKey, HF-Sun-CW) continua dov'era.</summary>
        internal static string DefaultLogFile()
        {
            string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            string now = System.IO.Path.Combine(docs, HfSunSdr.Brand.DocsFolder, HfSunSdr.Brand.AdiFile), old = System.IO.Path.Combine(docs, "HF-Sun-CW", "hfsun-cw.adi");
            if (HfSunSdr.Brand.IsSideEdition) return now;
            if (System.IO.File.Exists(now)) return now;
            string sunkey = System.IO.Path.Combine(docs, "SunKey", "sunkey.adi");
            if (System.IO.File.Exists(sunkey)) return sunkey;
            return System.IO.File.Exists(old) ? old : now;
        }

        // pulizia dello schermo quando si cambia frequenza (non per i piccoli ritocchi e non per i nostri spostamenti)
        private long _qsyBase, _qsyPending;
        private DateTime _qsyAt, _selfQsyUntil;
        private const long QsyMinHz = 300;
        private void SelfQsy() => _selfQsyUntil = DateTime.UtcNow.AddSeconds(2);

        private void WatchQsy()
        {
            var t = _engine.Tci;
            long f = t?.Ready == true ? t.FreqA : 0;
            if (f <= 0) return;
            var now = DateTime.UtcNow;
            if (_qsyBase == 0 || now < _selfQsyUntil) { _qsyBase = f; _qsyPending = 0; return; }
            if (Math.Abs(f - _qsyBase) < QsyMinHz) { _qsyPending = 0; return; }
            // si aspetta che la manopola si fermi (0,8 s sulla stessa frequenza)
            if (f != _qsyPending) { _qsyPending = f; _qsyAt = now.AddMilliseconds(800); return; }
            if (now < _qsyAt) return;
            if (_s.ClearOnQsy)
            {
                if (_rxText.Length > 0) ClearDecode();
                // un segnale che lo skimmer stava già seguendo: si riparte dal suo testo
                var ch = _engine.SkimmerOn ? _engine.Skimmer?.Channels.Where(c => Math.Abs(c.FrequencyHz - f) <= 60 && c.CharCount >= 3)
                    .OrderBy(c => Math.Abs(c.FrequencyHz - f)).FirstOrDefault() : null;
                if (ch != null)
                {
                    string text = ch.Text.Trim();
                    CopyFromSkimmer(ch.FrequencyHz, _engine.CallOf(ch, text), text);
                }
                Log(Lang.T($"Nuova frequenza {Qrg(f)}: schermo pulito", $"New frequency {Qrg(f)}: screen cleared", $"Neue Frequenz {Qrg(f)}: Fenster geleert", $"Nouvelle fréquence {Qrg(f)} : écran effacé") + (ch != null ? Lang.T(", testo dallo skimmer", ", text from the skimmer", ", Text vom Skimmer", ", texte du skimmer") : ""));
            }
            _qsyBase = f; _qsyPending = 0;
        }

        private void UpdateXitLabel()
        {
            if (_xitVal == null) return;
            _xitVal.Text = $"{_s.XitHz:+0;-0;0} Hz";
            _xitVal.Foreground = _s.XitOn ? Ui.B(Ui.AccentText) : Ui.B(Ui.Muted);
        }

        /// <summary>
        /// Manda lo spostamento di trasmissione alla radio. L'XIT di ExpertSDR3 via TCI non agisce su tutte le versioni,
        /// quindi si usa lo split vero: VFO B = VFO A ± pochi Hz e SPLIT acceso; il VFO B segue il VFO A (WatchXit).
        /// </summary>
        private async void ApplyXit(bool quiet = false)
        {
            UpdateXitLabel();
            _dirty = true;
            var t = _engine.Tci;
            if (t == null || !t.Ready || t.FreqA <= 0) return;
            if (t.Xit) await t.SetXitAsync(false, 0);   // niente XIT della radio insieme allo split
            if (_s.XitOn)
            {
                _xitBase = t.FreqA;
                await t.SetFreqBAsync(t.FreqA + _s.XitHz);
                if (!t.Split || !_xitSplit) await t.SetSplitAsync(true);
                _xitSplit = true;
            }
            else if (_xitSplit)
            {
                await t.SetSplitAsync(false);
                _xitSplit = false;
            }
            _xitSent = true;
            _xitAt = DateTime.UtcNow;
            if (quiet) return;
            Flash(_s.XitOn ? Lang.T($"XIT acceso: trasmetto a {_s.XitHz:+0;-0;0} Hz (split su VFO B)", $"XIT on: transmitting at {_s.XitHz:+0;-0;0} Hz (split on VFO B)", $"XIT an: sende auf {_s.XitHz:+0;-0;0} Hz (Split auf VFO B)", $"XIT en marche : émission à {_s.XitHz:+0;-0;0} Hz (split sur VFO B)") : Lang.T("XIT spento", "XIT off", "XIT aus", "XIT arrêté"), 3);
        }
        private long _xitBase;
        private bool _xitSplit;
        private DateTime _xitAt;

        /// <summary>Con l'XIT acceso il VFO B segue il VFO A; se lo split si spegne dalla radio, si spegne anche l'XIT.</summary>
        private void WatchXit(HfSunSdr.Rig.IRadio t)
        {
            if (!t.Ready) { _xitSent = false; return; }
            if (!_s.XitOn) return;
            if (!_xitSent) { ApplyXit(quiet: true); return; }
            if (t.FreqA > 0 && t.FreqA != _xitBase) { ApplyXit(quiet: true); return; }
            if (_xitSplit && !t.Split && (DateTime.UtcNow - _xitAt).TotalSeconds > 2)
            {
                _s.XitOn = false; _xitSplit = false; _xit.IsChecked = false; _dirty = true;
                Flash(Lang.T("Split spento dalla radio: XIT spento", "Split turned off on the radio: XIT off", "Split am Gerät ausgeschaltet: XIT aus", "Split coupé sur le transceiver : XIT arrêté"), 3);
            }
        }

        /// <summary>
        /// Stato a Log4OM come fa JTDX (messaggio Status sulla stessa porta del Log QSO): il nominativo scritto
        /// qui compare nella casella di Log4OM. Si manda quando cambia il nominativo o la frequenza, e ogni 15 s.
        /// </summary>
        private async void SendLogStatus()
        {
            if (!_s.LogUdpOn || _s.LogFormat == 2) return;
            var now = DateTime.UtcNow;
            long hz = _engine.Tci?.Ready == true ? _engine.Tci.FreqA : 0;
            bool callDue = now >= _callSentAt;
            bool changed = _lastStatusCall != _s.Call && callDue || Math.Abs(hz - _lastStatusHz) >= 100;
            if (!changed && now - _statusAt < TimeSpan.FromSeconds(15)) return;
            if (_lastStatusCall != _s.Call && !callDue) return;   // si sta ancora scrivendo
            _callSentAt = DateTime.MaxValue;
            _lastStatusCall = _s.Call; _lastStatusHz = hz; _statusAt = now;
            try { await HfSunSdr.Logging.WsjtxUdp.SendStatusAsync(_s.LogUdpHost, _s.LogUdpPort, hz, _s.Call, _s.MyCall, _engine.Tci?.Trx == true); }
            catch (Exception ex) { Log(Lang.T("Stato a Log4OM: ", "Status to Log4OM: ", "Status an Log4OM: ", "État vers Log4OM : ") + ex.Message); }
        }

        private void ClearDecode()
        {
            _rxText.Clear(); _rxHeard.Clear(); _rxPending.Text = ""; _rxOwn = false; _rxFollow = true; if (_rxNew != null) _rxNew.IsVisible = false; RenderRx(); _wf.ClearChars();
            // das Nachlesen der Rufzeichen beginnt nach dem Leeren neu
            if (_engine.Receiver.Deep is { } d) _engine.MainFromFrame = HfSunSdr.Morse.CallReader.LastFrame(d) + 1;
        }

        private void Log(string l) => _engine.LogLines.Enqueue($"{DateTime.Now:HH:mm:ss} {l}");

        private void Tick()
        {
            _ticks++;
            bool any = false;
            while (_engine.Rows.TryDequeue(out var row)) { _wf.Add(row.row, row.t); any = true; }
            while (_engine.DeepChars.TryDequeue(out var chars)) _wf.AddChars(chars);
            _wf.DecodeHz = _engine.Receiver.DecodeHz;
            if (_ticks % 25 == 0) AutoPitch();
            if (_ticks % 10 == 0) AutoCenter();
            if (_ticks % 5 == 0) SendLogStatus();
            if (_ticks % 5 == 1) WatchQsy();
            if (_ticks % 25 == 3) UpdateLabels();
            if (_ticks % 3 == 0) { UpdateTx(); CqTick(); UpdateLogStopLeds(); }
            if (_ticks % 12 == 0) UpdateClock();
            if (_ticks % 5 == 4) UpdateRigBar();
            if (_sMeter.IsEffectivelyVisible) { var rt = _engine.Tci; UpdateSMeter(); }
            if (_ticks % 50 == 7) RememberBandSettings();
            if (_ticks % 250 == 11) UpdateLogDot();
            if (_ticks % 50 == 25) { AwardTick(); DxTick(); }
            if (_ticks % 25 == 9) WatchChipBand();
            if (_ticks % 5 == 2) CheckCallLookup();
            if (_ticks % 12 == 6 && _chipsDirty) UpdateChips();
            if (any && _decodePanel.IsVisible) _wf.InvalidateVisual();

            bool txt = false;
            // was während der eigenen Sendung dekodiert wird (Mithörton), steht im Fenster, aber der QSO-Assistent wertet es nicht aus
            bool quiet = TxQuiet;
            while (_engine.RxText.TryDequeue(out var t))
            {
                if (quiet && !_rxOwn) OpenOwnLine();
                else if (!quiet && _rxOwn) CloseOwnLine();
                _rxText.Append(t); _probeRx?.Append(t); if (!quiet) { _qsoText.Append(t); _rxHeard.Append(t); AwardHeardText(t); DxHeardText(t); } CqHeardText(t); txt = true;
            }
            // Sendung vorbei, aber noch nichts Neues gehört: Zeile trotzdem schließen, damit die Antwort unten neu beginnt
            if (!quiet && _rxOwn) { CloseOwnLine(); txt = true; }
            if (txt)
            {
                if (_qsoText.Length > 3000) _qsoText.Remove(0, _qsoText.Length - 2000);
                _chipsDirty = true;
                AutoFillFromText();
                if (_rxText.Length > 6000) _rxText.Remove(0, _rxText.Length - 5000);
                if (_rxHeard.Length > 6000) _rxHeard.Remove(0, _rxHeard.Length - 5000);
                RenderRx();
            }
            var pend = _engine.Pending;
            if (pend is { } pv && !ReferenceEquals(pv.chars, _lastPendingChars))
            {
                _lastPendingChars = pv.chars;
                _rxPending.Text = pv.text;
                _wf.SetPending(pv.chars);
                txt = true;
            }
            if (!_engine.DeepActive && _rxPending.Text?.Length > 0) _rxPending.Text = "";
            if (txt) { if (_rxFollow) _rxScroll.ScrollToEnd(); else if (_rxNew != null) _rxNew.IsVisible = true; }
            bool echo = false;
            while (_engine.TxEcho.TryDequeue(out var c)) { _echoText.Append(c); OnTxEcho(c); echo = true; }
            if (echo)
            {
                if (_echoText.Length > 200) _echoText.Remove(0, _echoText.Length - 200);
                _echo.Text = "TX › " + _echoText;
                if (_echoClear != null) _echoClear.IsVisible = true;
            }
            _level.Value = _engine.Receiver.Decoder.Level;

            if (_dirty && _ticks % 50 == 0) { _dirty = false; _s.Save(); }
            while (_engine.Reports.TryDequeue(out var rep)) On599(rep.hz, rep.call);
            if (_ticks % 6 == 0) UpdateStatus();
            if (_ticks % 12 == 0 && (_skimPanel.IsVisible || _engine.SkimmerOn)) UpdateSkimmer();
        }

        private string? _lastLog;
        private DateTime _manualPitchUntil, _afcHold;
        private object? _lastPendingChars;
        private string _flash = "";
        private DateTime _flashUntil;
        private bool _flashError;
        private readonly ToggleButton _afc;
        private readonly ToggleButton _cluster;
        private readonly Button _update;
        private HfSunSdr.Update.UpdateInfo? _updateInfo;

        /// <summary>Controllo degli aggiornamenti su GitHub (in silenzio se la rete non risponde).</summary>
        private async void CheckForUpdate()
        {
            try
            {
                var u = await HfSunSdr.Update.UpdateCheck.CheckAsync(CreditsWindow.AppVersion);
                if (u == null) return;
                bool fresh = _updateInfo == null || _updateInfo.Version != u.Version;   // si avvisa una volta sola per versione
                _updateInfo = u;
                _update.Content = $"⬆ {u.Version.ToString(3)}";
                ToolTip.SetTip(_update, Lang.T($"È uscito {HfSunSdr.Brand.Name} {u.Version.ToString(3)}: clic per aprire la pagina della release e scegliere il file", $"{HfSunSdr.Brand.Name} {u.Version.ToString(3)} is out: click to open the release page and pick the file", $"{HfSunSdr.Brand.Name} {u.Version.ToString(3)} ist erschienen: Klick öffnet die Release-Seite zum Herunterladen", $"{HfSunSdr.Brand.Name} {u.Version.ToString(3)} est disponible : cliquer pour ouvrir la page et choisir le fichier"));
                _update.IsVisible = true;
                if (!fresh) return;
                Flash(Lang.T($"Nuova versione {HfSunSdr.Brand.Name} {u.Version.ToString(3)}: clic su ⬆ in alto", $"New version {HfSunSdr.Brand.Name} {u.Version.ToString(3)}: click ⬆ at the top", $"Neue Version {HfSunSdr.Brand.Name} {u.Version.ToString(3)}: oben auf ⬆ klicken", $"Nouvelle version {HfSunSdr.Brand.Name} {u.Version.ToString(3)} : cliquer sur ⬆ en haut"), 8);
                Log(Lang.T($"Aggiornamento disponibile: {u.Tag} → {u.DownloadUrl}", $"Update available: {u.Tag} → {u.DownloadUrl}", $"Update verfügbar: {u.Tag} → {u.DownloadUrl}", $"Mise à jour disponible : {u.Tag} → {u.DownloadUrl}"));
            }
            catch (Exception ex) { Log(Lang.T("Controllo aggiornamenti non riuscito: ", "Update check failed: ", "Update-Prüfung fehlgeschlagen: ", "Échec de la recherche de mise à jour : ") + ex.Message); }
        }
        private static readonly IBrush ClusterTextBrush = new SolidColorBrush(Color.FromRgb(90, 210, 255));
        private double _afcLast = double.NaN;
        private int _afcSame;

        /// <summary>
        /// Autocentratura: se il segnale decodificato sta fuori dal pitch di più di 8 Hz, in modo stabile per
        /// 0,8 s, la radio si sposta di quanto serve (VFO A); in CWL lo spostamento è al contrario.
        /// </summary>
        private async void AutoCenter()
        {
            var t = _engine.Tci;
            var rx = _engine.Receiver;
            if (!_s.AutoCenter || t == null || !t.Ready || !t.IsCw || t.Trx || DateTime.UtcNow < _afcHold) { _afcSame = 0; return; }
            // Senden mit Versatz (Split, XIT) oder gerade in Sendung: das VFO bleibt stehen, sonst wandert die Sendefrequenz mit (Idee von JI0VIF)
            if (t.Split || _xitSplit || (_s.XitOn && _s.XitHz != 0) || _txPlan.Length > 0) { _afcSame = 0; _afcLast = double.NaN; return; }
            double off = rx.DecodeHz - rx.PitchHz;
            if (Math.Abs(off) < 8 || rx.Decoder.SnrDb < 8) { _afcSame = 0; _afcLast = double.NaN; return; }
            _afcSame = !double.IsNaN(_afcLast) && Math.Abs(off - _afcLast) < 6 ? _afcSame + 1 : 0;
            _afcLast = off;
            if (_afcSame < 2) return;
            _afcSame = 0; _afcLast = double.NaN;
            _afcHold = DateTime.UtcNow.AddSeconds(1.5);
            rx.SetPitch(rx.PitchHz);   // il decodificatore torna sul pitch: il segnale ci arriva con la radio
            SelfQsy(); await t.SetFreqAAsync(t.FreqA + (long)Math.Round(t.IsCwLower ? -off : off));
        }

        private RecordingWindow? _recWin;
        private void OpenRecording()
        {
            if (_recWin != null) { _recWin.Activate(); return; }
            _recWin = new RecordingWindow(_engine, _s.MyCall);
            _recWin.Closed += (_, _) => _recWin = null;
            _recWin.Show(this);
        }

        private void SaveRecording()
        {
            try
            {
                var a = _engine.Receiver.LastAudio(60);
                if (a.Length < 8000) { Log(Lang.T("Niente da registrare: manca l'audio della radio", "Nothing to record: no audio from the radio", "Nichts aufzunehmen: kein Audio vom Gerät", "Rien à enregistrer : pas d’audio du transceiver")); return; }
                string dir = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), HfSunSdr.Brand.DocsFolder);
                System.IO.Directory.CreateDirectory(dir);
                long qrg = _engine.Tci?.FreqA ?? 0;
                string path = System.IO.Path.Combine(dir, $"rx-{DateTime.Now:yyyyMMdd-HHmmss}-{qrg / 1000.0:0.00}kHz-pitch{_engine.Receiver.PitchHz:0}.wav".Replace(',', '.'));
                HfSunSdr.Dsp.WavFile.WriteMono16(path, a, HfSunSdr.Dsp.CwReceiver.Rate);
                Log(Lang.T($"Registrato: {path}", $"Recorded: {path}", $"Aufgenommen: {path}", $"Enregistrement : {path}"));
                _flash = Lang.T($"Salvato in Documenti › {HfSunSdr.Brand.Name}: ", $"Saved in Documents › {HfSunSdr.Brand.Name}: ", $"Gespeichert in Dokumente › {HfSunSdr.Brand.Name}: ", $"Enregistré dans Documents › {HfSunSdr.Brand.Name} : ") + System.IO.Path.GetFileName(path);
                _flashUntil = DateTime.UtcNow.AddSeconds(8);
                _status.Text = _flash;
            }
            catch (Exception ex) { Log(Lang.T("Registrazione non riuscita: ", "Recording failed: ", "Aufnahme fehlgeschlagen: ", "Échec de l’enregistrement : ") + ex.Message); }
        }

        /// <summary>Pitch preso dalla radio: si segue se cambia di almeno 8 Hz.</summary>
        private void AutoPitch()
        {
            if (!_s.AutoPitch || DateTime.UtcNow < _manualPitchUntil) return;
            var p = _engine.RadioPitch(out string src);
            if (p is not double hz || Math.Abs(hz - _engine.Receiver.PitchHz) < 8) return;
            _s.PitchHz = hz;
            _engine.Receiver.SetPitch(hz);
            _wf.PitchHz = hz;
            Log($"Pitch {hz:0} Hz ({src})");
            _dirty = true;
        }

        /// <summary>
        /// 599 sul panorama di ExpertSDR3: «599-NOMINATIVO» rosso per l'ultimo e arancione per il penultimo. I vecchi si
        /// tolgono; con l'opzione spenta si tolgono tutti.
        /// </summary>
        private void Send599Spots()
        {
            var t = _engine.Tci;
            if (t == null || !t.Ready) return;
            foreach (var old in _sent599) _ = t.SpotDeleteAsync(old);
            _sent599.Clear();
            if (!AppSettings.InExpert(_s.Where599)) return;
            for (int i = 0; i < _reports.Count; i++)
            {
                string label = "599-" + (string.IsNullOrEmpty(_reports[i].call) ? (i + 1).ToString(CultureInfo.InvariantCulture) : _reports[i].call);
                _ = t.SpotAsync(label, _reports[i].hz, i == 0 ? _s.Spot599LastColor : _s.Spot599PrevColor, i == 0 ? Lang.T("ultimo 599", "last 599", "letzter 599", "dernier 599") : Lang.T("penultimo 599", "previous 599", "vorletzter 599", "599 précédent"));
                _sent599.Add(label);
            }
        }

        /// <summary>Frecce del 599 nella striscia (se si vedono su SunKey) e spot su ExpertSDR3 (se scelto).</summary>
        private void Show599()
        {
            _strip.Reports.Clear();
            if (AppSettings.InSunKey(_s.Where599)) _strip.Reports.AddRange(_reports);
            _strip.InvalidateVisual();
            Send599Spots();
        }

        /// <summary>Dopo le impostazioni: toglie da ExpertSDR3 gli spot che non ci devono più stare e rimette il resto.</summary>
        private void ApplySpotPlaces()
        {
            if (!AppSettings.InExpert(_s.SpotsWhere) && _engine.Tci is { Ready: true } t)
                foreach (var call in _spotted.Values.Distinct()) _ = t.SpotDeleteAsync(call);
            _spotted.Clear();
            Show599();
            UpdateLabels();
        }

        /// <summary>Nuovo 599: diventa l'ultimo; il precedente diventa il penultimo (se su un'altra frequenza).</summary>
        private void On599(long hz, string call)
        {
            if (_reports.Count > 0 && Math.Abs(_reports[0].hz - hz) < 80) _reports[0] = (hz, call, DateTime.UtcNow);
            else
            {
                _reports.Insert(0, (hz, call, DateTime.UtcNow));
                if (_reports.Count > 2) _reports.RemoveAt(2);
            }
            Show599();
            _strip.InvalidateVisual();
        }

        private void UpdateStatus()
        {
            var t = _engine.Tci;
            FollowRadioSpeed(t);
            while (_engine.LogLines.TryDequeue(out var l)) _lastLog = l;
            if (t == null)
            {
                if (_hint != null) _status.Text = _hint;
                else if (DateTime.UtcNow < _flashUntil) _status.Text = _flash;
                else _status.Text = Lang.T("Radio scollegata (tasto Collega)", "Radio disconnected (Connect button)", "Funkgerät getrennt (Taste Verbinden)", "Transceiver déconnecté (touche Connecter)");
                _dot.Background = Brushes.Gray;
                ToolTip.SetTip(_dot, Lang.T("Scollegato", "Disconnected", "Getrennt", "Déconnecté"));
                ShowHead(null);
                return;
            }
            var d = _engine.Receiver.Decoder;
            WatchXit(t);
            if (_flashError && DateTime.UtcNow >= _flashUntil) { _flashError = false; _status.ClearValue(TextBlock.ForegroundProperty); }
            if (_hint != null) _status.Text = _hint;
            else if (DateTime.UtcNow < _flashUntil) _status.Text = _flash;
            else if (t.Ready)
            {
                string mode = t.Modulation.ToUpperInvariant();
                _status.Text = $"{t.Device} · {t.LinkName} {t.Endpoint} · {mode}{(t.Split ? " SPLIT" : "")}";
                ToolTip.SetTip(_status, $"{t.Device} via {t.LinkName} {t.Endpoint}" + (t.Split ? Lang.T($" · TX su {Qrg(t.FreqB)}", $" · TX on {Qrg(t.FreqB)}", $" · TX auf {Qrg(t.FreqB)}", $" · TX sur {Qrg(t.FreqB)}") : ""));
                _dot.Background = t.Trx ? Brushes.Red : t.IsCw ? Brushes.LimeGreen : Brushes.Orange;
                ToolTip.SetTip(_dot, t.IsCw ? Lang.T("Collegato, modo CW", "Connected, CW mode", "Verbunden, Betriebsart CW", "Connecté, mode CW") : Lang.T("Collegato: per decodificare metti la radio in CW", "Connected: put the radio in CW to decode", "Verbunden: zum Dekodieren das Gerät auf CW stellen", "Connecté : mettre le transceiver en CW pour décoder"));
            }
            else
            {
                _status.Text = t.Connected ? Lang.T($"{t.LinkName} collegato, attendo la radio", $"{t.LinkName} connected, waiting for the radio", $"{t.LinkName} verbunden, warte auf das Funkgerät", $"{t.LinkName} connecté, attente du transceiver") : Lang.T($"{t.LinkName} {t.Endpoint} non raggiungibile", $"{t.LinkName} {t.Endpoint} not reachable", $"{t.LinkName} {t.Endpoint} nicht erreichbar", $"{t.LinkName} {t.Endpoint} injoignable");
                _dot.Background = t.Connected ? Brushes.Orange : Brushes.Gray;
                ToolTip.SetTip(_dot, _lastLog ?? t.Status);
            }
            // con un segnale: velocità, rapporto linea/punto misurato e S/N (il pitch passa nel suggerimento)
            string ratio = d.DashRatio.ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ',');
            ShowHead(t);
            _fWpm.Inlines = Unit(d.SnrDb > 6 ? $"{d.Wpm:0}" : "—", "WPM");
            _fSnr.Inlines = Unit(d.SnrDb > 6 ? $"{d.SnrDb:0}" : "—", "dB");
            _fRatio.Inlines = Unit(d.SnrDb > 6 ? ratio : "—", ":1");
            _rxInfo.Text = d.SnrDb > 6 ? $"{d.Wpm:0} WPM {ratio}:1 {d.SnrDb:0} dB" : $"{_engine.Receiver.PitchHz:0} Hz";
            ToolTip.SetTip(_rxInfo, (_engine.DeepActive ? Lang.T("Decodifica DeepCW", "DeepCW decoding", "Dekodierung mit DeepCW", "Décodage DeepCW") : Lang.T("Decodifica classica", "Classic decoding", "Klassische Dekodierung", "Décodage classique")) + Lang.T($" · pitch {_engine.Receiver.PitchHz:0} Hz, segnale a {_engine.Receiver.DecodeHz:0} Hz · linea/punto {ratio}:1 (si adatta da 2:1 a 4:1), peso {d.Weight * 100:+0;-0;0} %", $" · pitch {_engine.Receiver.PitchHz:0} Hz, signal at {_engine.Receiver.DecodeHz:0} Hz · dash/dot {ratio}:1 (adapts from 2:1 to 4:1), weight {d.Weight * 100:+0;-0;0} %", $" · Pitch {_engine.Receiver.PitchHz:0} Hz, Signal bei {_engine.Receiver.DecodeHz:0} Hz · Strich/Punkt {ratio}:1 (passt sich von 2:1 bis 4:1 an), Gewichtung {d.Weight * 100:+0;-0;0} %", $" · pitch {_engine.Receiver.PitchHz:0} Hz, signal à {_engine.Receiver.DecodeHz:0} Hz · trait/point {ratio}:1 (s’adapte de 2:1 à 4:1), poids {d.Weight * 100:+0;-0;0} %"));
        }

        /// <summary>
        /// Nominativi sulla cascata: quelli del cluster (se acceso) e quelli decodificati (skimmer e decodificatore
        /// principale), alla loro frequenza audio = pitch ± (frequenza − VFO A).
        /// </summary>
        private void UpdateLabels()
        {
            _wf.Labels.Clear();
            var tci = _engine.Tci;
            long dial = tci?.FreqA ?? 0;
            if (dial > 0)
            {
                double pitch = _engine.Receiver.PitchHz;
                int sign = tci!.IsCwLower ? -1 : 1;
                double Audio(long hz) => pitch + sign * (hz - dial);
                long span = (long)(HWaterfall.MaxHz - HWaterfall.MinHz);
                if (_s.ClusterOn && _engine.Cluster is { } cl)
                    foreach (var sp in cl.Spots(dial - span, dial + span))
                    {
                        double a = Audio(sp.FrequencyHz);
                        if (a >= HWaterfall.MinHz && a <= HWaterfall.MaxHz) _wf.Labels.Add((a, sp.Call, true, StateOf(sp.Call, sp.FrequencyHz, out var _)));
                    }
                bool show = AppSettings.InSunKey(_s.SpotsWhere);
                if (_engine.Skimmer is { } sk)
                    foreach (var c in sk.Channels)
                    {
                        double a = Audio(c.FrequencyHz);
                        if (a < HWaterfall.MinHz || a > HWaterfall.MaxHz) continue;
                        if (show && _engine.CallOf(c, c.Text) is { } call) _wf.Labels.Add((a, call, false, StateOf(call, c.FrequencyHz, out var _)));
                    }
            }
            // il decodificatore principale: l'ultimo nominativo nel testo recente, sul segnale che sta seguendo
            int n = Math.Min(_rxText.Length, 160);
            if (n > 0 && AppSettings.InSunKey(_s.SpotsWhere) && _engine.MainCall(OthersOnly(_rxText.ToString(_rxText.Length - n, n))) is { } mine
                && !_wf.Labels.Any(l => !l.cluster && l.call == mine))
                _wf.Labels.Add((_engine.Receiver.DecodeHz, mine, false, StateOf(mine, dial, out var _)));
            if (_decodePanel.IsVisible) _wf.InvalidateVisual();
        }

        private void UpdateSkimmer()
        {
            var sk = _engine.Skimmer;
            if (sk == null) { _skimInfo.Text = _engine.Tci?.Ready == true ? Lang.T("attendo il flusso IQ…", "waiting for the IQ stream…", "warte auf den IQ-Strom…", "attente du flux IQ…") : Lang.T("radio non collegata", "radio not connected", "Funkgerät nicht verbunden", "transceiver non connecté"); return; }
            var chans = sk.Channels;
            var seen = new HashSet<int>();
            int hidden = 0;
            foreach (var c in chans)
            {
                if (c.CharCount < 3) continue;   // niente righe per i segnali che non hanno ancora dato testo
                // CWK 1.4: reine Rauschzeilen («EEIETIS», «ESIESIESI») immer weg, mit Trust auch unsicher Gelesenes
                string text0 = c.Text;
                string? call0 = _engine.CallOf(c, text0.Trim());
                string tail = text0.Length > 60 ? text0[^60..] : text0;
                if (call0 != null) tail = tail.Replace(call0, " ");
                if (HfSunSdr.Morse.NoiseText.IsNoise(tail, call0 != null)) { hidden++; continue; }
                if (_s.SkimTrust && HfSunSdr.Morse.DecodeQuality.Score(text0, c.DeepStream, _engine.Calls)
                    < (call0 != null ? HfSunSdr.Morse.DecodeQuality.CallThreshold : HfSunSdr.Morse.DecodeQuality.Threshold)) { hidden++; continue; }
                seen.Add(c.Id);
                if (!_rowById.TryGetValue(c.Id, out var r))
                {
                    r = new SkimmerRow { Id = c.Id };
                    _rowById[c.Id] = r;
                    int pos = 0;
                    while (pos < _rows.Count && _rows[pos].FrequencyHz < c.FrequencyHz) pos++;
                    _rows.Insert(pos, r);
                }
                r.FrequencyHz = c.FrequencyHz;
                r.Freq = Qrg(c.FrequencyHz);
                string text = c.Text.Trim();
                string? call = call0;
                r.Call = call ?? "";
                r.CallBrush = !_s.WorkedColors || call == null ? Brushes.Gold : HWaterfall.WorkedBrush(StateOf(call, c.FrequencyHz, out var _), HWaterfall.DecodedBrush);
                r.Wpm = c.Wpm.ToString("0", CultureInfo.InvariantCulture);
                r.Text = text.Length > 60 ? text[^60..] : text;
                r.FullText = text;
                if (call != null) _engine.SpotServer?.Spot(c.FrequencyHz, call, c.SnrDb, c.Wpm, text.Contains("CQ"));
                if (call != null && AppSettings.InExpert(_s.SpotsWhere) && _engine.Tci?.Ready == true && (!_spotted.TryGetValue(c.Id, out var sc) || sc != call))
                {
                    // il nominativo si completa man mano (IK0A → IK0ABC): lo spot parziale si toglie
                    if (sc != null && !_spotted.Where(kv => kv.Key != c.Id).Any(kv => kv.Value == sc)) _ = _engine.Tci.SpotDeleteAsync(sc);
                    _spotted[c.Id] = call;
                    _ = _engine.Tci.SpotAsync(call, c.FrequencyHz, _s.SpotColor, $"{c.Wpm:0}WPM");
                }
            }
            for (int i = _rows.Count - 1; i >= 0; i--)
                if (!seen.Contains(_rows[i].Id)) { _rowById.Remove(_rows[i].Id); _spotted.Remove(_rows[i].Id); _rows.RemoveAt(i); }
            // frecce 599 nell'elenco e striscia della banda
            bool arrows = AppSettings.InSunKey(_s.Where599);
            foreach (var r in _rows)
            {
                r.Mark1 = arrows && _reports.Count > 0 && Math.Abs(_reports[0].hz - r.FrequencyHz) < 80 ? "▶" : "";
                r.Mark2 = arrows && r.Mark1 == "" && _reports.Count > 1 && Math.Abs(_reports[1].hz - r.FrequencyHz) < 80 ? "▶" : "";
            }
            _strip.Stations.Clear();
            foreach (var c in chans) _strip.Stations.Add((c.FrequencyHz, ""));
            _strip.ClusterSpots.Clear();
            if (_s.ClusterOn && _engine.Cluster is { } cl)
                foreach (var sp in cl.Spots(sk.CenterHz - sk.SampleRate / 2, sk.CenterHz + sk.SampleRate / 2)) _strip.ClusterSpots.Add((sp.FrequencyHz, sp.Call));
            if (_engine.LastSkimmerRow is { } row) _strip.SetSpectrum(row, sk.CenterHz, sk.SampleRate);
            if (_engine.Tci is { } tci) { _strip.VfoA = tci.FreqA; _strip.VfoB = tci.FreqB; _strip.Split = tci.Split; }
            _strip.InvalidateVisual();
            int logs = _engine.SpotServer?.ClientCount ?? 0;
            int deepN = sk.DeepChannelCount;
            _skimInfo.Text = Lang.T($"{_rows.Count} stazioni · {sk.SampleRate / 1000} kHz · {chans.Count} segnali", $"{_rows.Count} stations · {sk.SampleRate / 1000} kHz · {chans.Count} signals", $"{_rows.Count} Stationen · {sk.SampleRate / 1000} kHz · {chans.Count} Signale", $"{_rows.Count} stations · {sk.SampleRate / 1000} kHz · {chans.Count} signaux") + (deepN > 0 ? $" ({deepN} DeepCW)" : "")
                + (hidden > 0 ? Lang.T($" · {hidden} nascoste", $" · {hidden} hidden", $" · {hidden} ausgeblendet", $" · {hidden} masquées") : "") + (logs > 0 ? Lang.T($" · {logs} log collegati", $" · {logs} loggers connected", $" · {logs} Logprogramme verbunden", $" · {logs} logiciels de carnet connectés") : "");
        }

        private static string Qrg(long hz) => hz <= 0 ? "—" : (hz / 1000.0).ToString("0.00", CultureInfo.InvariantCulture);
    }
}
