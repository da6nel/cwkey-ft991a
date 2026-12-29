// CWKey FT-991A Edition (DA6NEL) — Geräteleiste rechts in der Kopfzeile (bei schmalem Fenster darunter): Filter, NB, DNR,
// Notch, ATT, Vorverstärker, RF GAIN, Sendeleistung und TUNE; dazu der Knopf „Logbuch“ oben rechts
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using HfSunSdr.Rig;

namespace HfSunSdr.App
{
    public sealed partial class MainWindow
    {
        // die Leiste selbst (_rigStrip) steht rechts in der Kopfzeile (_rigHead), wenn dort Platz ist,
        // sonst in einer eigenen Zeile darunter (_rigBar)
        private Border _rigBar = null!, _rigHead = null!;
        private StackPanel _rigStrip = null!;
        private Control? _rigHeadCol;
        private bool _rigInHead;
        /// <summary>Nur für Bildschirmfotos: Leiste ohne Gerät zeigen.</summary>
        internal bool RigPreview;
        private static readonly int[] FilterSteps = { 3000, 1200, 500, 300, 200 };
        private Button _fltBtn = null!, _preBtn = null!;
        private TextBlock _fltText = null!;
        private MenuItem[] _fltItems = Array.Empty<MenuItem>();
        private Button _nbBtn = null!, _dnrBtn = null!, _notchBtn = null!, _attBtn = null!, _tuneBtn = null!;
        private Slider _pwr = null!;
        private TextBlock _pwrText = null!, _pwrMax = null!;
        private DateTime _pwrUserAt = DateTime.MinValue, _tuneDoneUntil = DateTime.MinValue;
        private bool _rigUpdating, _wasTuning;
        private double _lastTuneSwr = double.NaN;
        private DispatcherTimer? _pwrTimer;
        // RF GAIN: Knopf „RF 80 % ⌄“, Klick öffnet einen kleinen Regler, Mausrad ±5 %
        private Button _rfBtn = null!;
        private TextBlock _rfText = null!, _rfValue = null!;
        private Slider _rf = null!;
        private DateTime _rfUserAt = DateTime.MinValue;
        private DispatcherTimer? _rfTimer;
        private static readonly IBrush RfFg = Ui.B(Ui.AccentText);

        // Nachtthema: Zustand über den LED-Strich, Werte in Bernstein
        private static readonly IBrush TogOnFg = Ui.B(Ui.AccentText);
        private static readonly IBrush TuneBusyBg = new SolidColorBrush(Color.FromRgb(0x9E, 0x6A, 0x03));

        private static Button BarButton(string text, bool mono) => new()
        {
            Content = text, FontSize = 13, FontWeight = FontWeight.Bold, FontFamily = Ui.DaMono,
            Padding = new Thickness(10, 9, 10, 4), MinHeight = 0, VerticalAlignment = VerticalAlignment.Center,
            Background = Ui.BtnFace, BorderBrush = Ui.B(Ui.BtnEdge), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6),
            Classes = { "led" },
        };

        private static void SetTog(Button b, bool on)
        {
            b.Background = Ui.BtnFace;
            b.BorderBrush = Ui.B(Ui.BtnEdge);
            // Schrift bleibt hell wie im Entwurf; den Zustand zeigt allein der LED-Strich
            b.Foreground = Ui.B(Ui.Text);
            Ui.SetLed(b, on);
        }

        private Control BuildRigBar()
        {
            // Filter: ein Knopf „FILTER 3000 ⌄“, Klick öffnet die Auswahl, Mausrad schmaler/breiter
            _fltText = new TextBlock { Text = "—", FontFamily = Ui.DaMono, Foreground = TogOnFg, VerticalAlignment = VerticalAlignment.Center };
            var fltContent = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
            fltContent.Children.Add(new TextBlock { Text = Lang.T("FILTRO", "FILTER", "FILTER", "FILTRE"), VerticalAlignment = VerticalAlignment.Center });
            fltContent.Children.Add(_fltText);
            fltContent.Children.Add(new TextBlock { Text = "⌄", FontSize = 10, Foreground = Ui.B(Ui.Muted), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, -4, 0, 0) });
            _fltBtn = BarButton("", false);
            _fltBtn.Content = fltContent;
            Ui.SetLed(_fltBtn, true);   // Filter ist immer wirksam
            var menu = new MenuFlyout();
            _fltItems = new MenuItem[FilterSteps.Length];
            for (int i = 0; i < FilterSteps.Length; i++)
            {
                int hz = FilterSteps[i];
                var mi = new MenuItem { Header = $"{hz} Hz", FontFamily = Ui.DaMono };
                mi.Click += async (_, _) => { if (_engine.Tci is IRigControls rc) await rc.SetFilterAsync(hz); UpdateRigBar(); };
                _fltItems[i] = mi;
                menu.Items.Add(mi);
            }
            _fltBtn.Flyout = menu;
            ToolTip.SetTip(_fltBtn, Lang.T("Filtro di ricezione (CAT SH/NA): clic per scegliere, rotella più stretto/largo. Lo skimmer lavora sull'audio: con 500 Hz vede solo quei 500 Hz",
                "Receive filter (CAT SH/NA): click to choose, wheel narrower/wider. The skimmer works on the audio: with 500 Hz it only sees those 500 Hz",
                "Empfangsfilter (CAT SH/NA): Klick zum Auswählen, Mausrad schmaler/breiter. Der Skimmer arbeitet auf dem Empfangsaudio: bei 500 Hz sieht er nur diese 500 Hz", "Filtre de réception (CAT SH/NA) : clic pour choisir, molette plus étroit/plus large. Le skimmer travaille sur l’audio : avec 500 Hz, il ne voit que ces 500 Hz"));
            _fltBtn.PointerWheelChanged += async (_, e) =>
            {
                e.Handled = true;
                if (_engine.Tci is not IRigControls rc || _engine.Tci is { Trx: true }) return;
                int cur = Array.IndexOf(FilterSteps, Nearest(rc.FilterHz));
                int next = Math.Clamp(cur + (e.Delta.Y < 0 ? 1 : -1), 0, FilterSteps.Length - 1);
                if (next != cur) { await rc.SetFilterAsync(FilterSteps[next]); UpdateRigBar(); }
            };

            _nbBtn = BarButton("NB", false);
            _dnrBtn = BarButton("DNR", false);
            _notchBtn = BarButton("NOTCH", false);
            _attBtn = BarButton("ATT", false);
            ToolTip.SetTip(_nbBtn, Lang.T("Noise blanker", "Noise blanker", "Störaustaster (NB)", "Suppresseur de parasites (NB)"));
            ToolTip.SetTip(_dnrBtn, Lang.T("Riduzione digitale del rumore (DNR)", "Digital noise reduction (DNR)", "Digitale Rauschminderung (DNR)", "Réduction numérique du bruit (DNR)"));
            ToolTip.SetTip(_notchBtn, Lang.T("Notch automatico (DNF): attenzione, in CW può togliere il segnale", "Automatic notch (DNF): careful, in CW it can remove the signal", "Automatisches Notch (DNF): Vorsicht, in CW kann es das Signal wegfiltern", "Notch automatique (DNF) : prudence, en CW il peut supprimer le signal"));
            ToolTip.SetTip(_attBtn, Lang.T("Attenuatore 12 dB", "12 dB attenuator", "Abschwächer 12 dB", "Atténuateur 12 dB"));
            _nbBtn.Click += async (_, _) => { if (_engine.Tci is IRigControls rc) await rc.SetNoiseBlankerAsync(!rc.NoiseBlanker); UpdateRigBar(); };
            _dnrBtn.Click += async (_, _) => { if (_engine.Tci is IRigControls rc) await rc.SetNoiseReductionAsync(!rc.NoiseReduction); UpdateRigBar(); };
            _notchBtn.Click += async (_, _) => { if (_engine.Tci is IRigControls rc) await rc.SetAutoNotchAsync(!rc.AutoNotch); UpdateRigBar(); };
            _attBtn.Click += async (_, _) => { if (_engine.Tci is IRigControls rc) await rc.SetAttenuatorAsync(!rc.Attenuator); UpdateRigBar(); };

            // Vorverstärker: ein Knopf, jeder Klick schaltet weiter IPO → AMP1 → AMP2 → IPO
            _preBtn = BarButton("IPO", true);
            _preBtn.MinWidth = 58;
            _preBtn.HorizontalContentAlignment = HorizontalAlignment.Center;
            ToolTip.SetTip(_preBtn, Lang.T("Preamplificatore, ogni clic passa al successivo: IPO (senza) → AMP1 → AMP2", "Preamp, each click moves on: IPO (none) → AMP1 → AMP2", "Vorverstärker, jeder Klick schaltet weiter: IPO (ohne) → AMP1 → AMP2", "Préamplificateur, chaque clic avance : IPO (sans) → AMP1 → AMP2"));
            _preBtn.Click += async (_, _) => { if (_engine.Tci is IRigControls rc) await rc.SetPreampAsync((rc.Preamp + 1) % 3); UpdateRigBar(); };

            BuildRfButton();

            _pwr = new Slider { Minimum = 5, Maximum = 100, Value = 100, TickFrequency = 5, IsSnapToTickEnabled = true, Width = 84, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, -8) };
            _pwrText = new TextBlock { Text = "— W", FontFamily = Ui.DaMono, FontSize = 13, Width = 46, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 0, 0) };
            _pwrMax = new TextBlock { FontSize = 10, Foreground = WarnFg, VerticalAlignment = VerticalAlignment.Center, IsVisible = false };
            ToolTip.SetTip(_pwr, Lang.T("Potenza di trasmissione (CAT PC), 5–100 W, su 2 m e 70 cm al massimo 50 W. Rotella ±5 W", "Transmit power (CAT PC), 5–100 W, at most 50 W on 2 m and 70 cm. Wheel ±5 W", "Sendeleistung (CAT PC), 5–100 W, auf 2 m und 70 cm höchstens 50 W. Mausrad ±5 W. Gelb: Höchstwert deiner Klasse auf dieser Frequenz", "Puissance d’émission (CAT PC), 5–100 W, au maximum 50 W sur 2 m et 70 cm. Molette ±5 W"));
            _pwr.PropertyChanged += (_, e) =>
            {
                if (e.Property != Slider.ValueProperty || _rigUpdating) return;
                _pwrUserAt = DateTime.UtcNow;
                _pwrText.Text = $"{(int)_pwr.Value} W";
                _pwrTimer ??= new DispatcherTimer(TimeSpan.FromMilliseconds(350), DispatcherPriority.Background, (_, _) => { _pwrTimer!.Stop(); SendPower(); });
                _pwrTimer.Stop(); _pwrTimer.Start();
            };
            _pwr.PointerWheelChanged += (_, e) =>
            {
                e.Handled = true;
                _pwr.Value = Math.Clamp(_pwr.Value + (e.Delta.Y > 0 ? 5 : -5), _pwr.Minimum, _pwr.Maximum);
            };
            var pwrBox = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 0, 0) };
            pwrBox.Children.AddRange(new Control[] { _pwr, _pwrText, _pwrMax });

            _tuneBtn = BarButton("⚡ TUNE", false);
            _tuneBtn.Foreground = TogOnFg; _tuneBtn.BorderBrush = Ui.B(Ui.BtnEdge);
            ToolTip.SetTip(_tuneBtn, Lang.T("Avvia l'accordatore interno (Ctrl + T)", "Start the internal tuner (Ctrl + T)", "Eingebauten Tuner starten (Strg + T)", "Lancer le coupleur interne (Ctrl + T)"));
            _tuneBtn.Click += (_, _) => StartTune();

            _rigStrip = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right };
            BuildFilterButtons();
            _rigStrip.Children.AddRange(new Control[] { _fltBtn, _shiftBtn, _apfBtn, _nbBtn, _dnrBtn, _notchBtn, _agcBtn, _attBtn, _preBtn, _rfBtn, pwrBox, _tuneBtn });
            _rigHead = new Border { HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, IsVisible = false };
            _rigBar = new Border
            {
                Background = Ui.B(Ui.Box), BorderBrush = Ui.B(Ui.Line), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8),
                Padding = new Thickness(8, 4), Margin = new Thickness(8, 0, 8, 6), IsVisible = false, ClipToBounds = true,
            };
            _rigBar.Child = _rigStrip;
            return _rigBar;
        }

        /// <summary>RF GAIN: Knopf mit Prozentwert, Klick öffnet den Regler, Mausrad auf dem Knopf ±5 % (0.9.8).</summary>
        private void BuildRfButton()
        {
            _rfText = new TextBlock { Text = "—", FontFamily = Ui.DaMono, Foreground = RfFg, VerticalAlignment = VerticalAlignment.Center };
            var content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
            content.Children.Add(new TextBlock { Text = "RF", VerticalAlignment = VerticalAlignment.Center });
            content.Children.Add(_rfText);
            content.Children.Add(new TextBlock { Text = "⌄", FontSize = 10, Foreground = Ui.B(Ui.Muted), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, -4, 0, 0) });
            _rfBtn = BarButton("", false);
            _rfBtn.Content = content;
            Ui.SetLed(_rfBtn, true);
            _rfBtn.Foreground = Ui.B(Ui.Text);
            ToolTip.SetTip(_rfBtn, Lang.T("RF GAIN, guadagno del ricevitore (CAT RG): clic per il regolatore, rotella ±5 %. Con molto rumore abbassare un po'",
                "RF GAIN, receiver gain (CAT RG): click for the slider, wheel ±5 %. Turn it down a little when there is a lot of noise",
                "RF GAIN, Eingangsverstärkung des Empfängers (CAT RG): Klick öffnet den Regler, Mausrad ±5 %. Bei starkem Rauschen etwas zurücknehmen", "RF GAIN, gain du récepteur (CAT RG) : clic pour le curseur, molette ±5 %. Le réduire un peu en cas de bruit fort"));

            _rf = new Slider { Minimum = 0, Maximum = 100, Value = 100, TickFrequency = 1, IsSnapToTickEnabled = true, Width = 190, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, -8) };
            _rfValue = new TextBlock { Text = "— %", FontFamily = Ui.DaMono, FontSize = 16, Width = 52, TextAlignment = TextAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            _rf.PropertyChanged += (_, e) =>
            {
                if (e.Property != Slider.ValueProperty || _rigUpdating) return;
                SetRfShown((int)_rf.Value);
                QueueRf();
            };
            var full = new Button { Content = Lang.T("Pieno (100 %)", "Full (100 %)", "Voll (100 %)", "Plein (100 %)"), FontSize = 11, Padding = new Thickness(8, 2), MinHeight = 0 };
            full.Click += (_, _) => { _rf.Value = 100; };
            var head = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
            head.Children.Add(new TextBlock { Text = "RF GAIN", FontWeight = FontWeight.Bold, VerticalAlignment = VerticalAlignment.Center });
            head.Children.Add(new TextBlock { Text = Lang.T("Guadagno del ricevitore", "Receiver gain", "Eingangsverstärkung des Empfängers", "Gain du récepteur"), FontSize = 11, Foreground = Ui.B(Ui.Muted), VerticalAlignment = VerticalAlignment.Center });
            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
            row.Children.Add(new TextBlock { Text = "0", FontFamily = Ui.DaMono, FontSize = 11, Foreground = Ui.B(Ui.Muted), VerticalAlignment = VerticalAlignment.Center });
            row.Children.Add(_rf);
            row.Children.Add(new TextBlock { Text = "100", FontFamily = Ui.DaMono, FontSize = 11, Foreground = Ui.B(Ui.Muted), VerticalAlignment = VerticalAlignment.Center });
            row.Children.Add(_rfValue);
            var panel = new StackPanel { Spacing = 10, Margin = new Thickness(4), Width = 330 };
            panel.Children.AddRange(new Control[] { head, row, full });
            _rfBtn.Flyout = new Flyout { Content = panel, Placement = PlacementMode.BottomEdgeAlignedRight };
            _rfBtn.PointerWheelChanged += (_, e) =>
            {
                e.Handled = true;
                if (_engine.Tci is not IRigControls || _engine.Tci is { Trx: true }) return;
                _rf.Value = Math.Clamp(_rf.Value + (e.Delta.Y > 0 ? 5 : -5), 0, 100);
            };
        }

        private void SetRfShown(int percent)
        {
            _rfText.Text = percent < 0 ? "—" : $"{percent} %";
            _rfValue.Text = percent < 0 ? "— %" : $"{percent} %";
        }

        private void QueueRf()
        {
            _rfUserAt = DateTime.UtcNow;
            _rfTimer ??= new DispatcherTimer(TimeSpan.FromMilliseconds(250), DispatcherPriority.Background, async (_, _) =>
            {
                _rfTimer!.Stop();
                if (_engine.Tci is not IRigControls rc || _engine.Tci is not { Ready: true }) return;
                await rc.SetRfGainAsync(HfSunSdr.Yaesu.YaesuCat.RfRaw((int)_rf.Value));
                _rfUserAt = DateTime.UtcNow;
            });
            _rfTimer.Stop(); _rfTimer.Start();
        }

        /// <summary>Kopfzeile rechts: Platz für die Leiste (Zeile zwischen Kennzeichnung und Knöpfen).</summary>
        private void AttachRigHead(Grid rightCol)
        {
            _rigHeadCol = rightCol;
            Grid.SetRow(_rigHead, 1);
            rightCol.Children.Add(_rigHead);
            rightCol.SizeChanged += (_, _) => PlaceRigBar();
        }

        /// <summary>Leiste in die Kopfzeile, wenn sie dort ganz hineinpasst, sonst in die eigene Zeile darunter.</summary>
        private void PlaceRigBar()
        {
            if (_rigStrip == null || _rigHeadCol == null) return;
            _rigStrip.Measure(Size.Infinity);
            double need = _rigStrip.DesiredSize.Width;
            double have = _rigHeadCol.Bounds.Width - 8;
            bool head = have > 0 && need > 0 && need <= have;
            if (head != _rigInHead || (_rigHead.Child == null && _rigBar.Child == null))
            {
                _rigInHead = head;
                _rigHead.Child = null; _rigBar.Child = null;
                if (head) _rigHead.Child = _rigStrip; else _rigBar.Child = _rigStrip;
            }
            bool show = RigShown();
            _rigHead.IsVisible = show && _rigInHead;
            _rigBar.IsVisible = show && !_rigInHead;
            UpdateUtcMini();
        }

        private bool RigShown() => RigPreview || (_s.RigBarOn && _engine.Tci is IRigControls && _engine.Tci is { Ready: true });

        private static int Nearest(int hz)
        {
            int best = FilterSteps[0];
            foreach (int f in FilterSteps) if (Math.Abs(f - hz) < Math.Abs(best - hz)) best = f;
            return best;
        }

        private async void SendPower()
        {
            if (_engine.Tci is not IRigControls rc || _engine.Tci is not { Ready: true } t) return;
            int w = (int)_pwr.Value;
            var c = License.Check(_s.LicenseClass, t.FreqA);
            if (_s.LicenseLimitPower && !c.Unset && c.Allowed && c.MaxW > 0 && w > c.MaxW)
            {
                w = c.MaxW;
                Flash(Lang.T($"Classe {c.ClassName}: al massimo {c.MaxW} W qui", $"Class {c.ClassName}: at most {c.MaxW} W here", $"Klasse {c.ClassName}: hier höchstens {c.MaxW} W", $"Classe {c.ClassName} : au maximum {c.MaxW} W ici"), 4, error: true);
            }
            await rc.SetPowerAsync(w);
            _pwrUserAt = DateTime.UtcNow;
            UpdateRigBar();
        }

        private async void StartTune()
        {
            if (_engine.Tci is not IRigControls rc || _engine.Tci is not { Ready: true } t || t.Trx || rc.Tuning) return;
            if (!await LicenseGateAsync("TUNE")) return;
            if (await rc.StartTuneAsync()) Flash(Lang.T("Accordatore: accordo…", "Tuner: tuning…", "Tuner: stimmt ab …", "Coupleur : accord en cours…"), 3);
            UpdateRigBar();
        }

        /// <summary>Leiste mit dem Zustand des Geräts abgleichen (alle 200 ms).</summary>
        private void UpdateRigBar()
        {
            if (_rigBar == null) return;
            var t = _engine.Tci;
            var rc = t as IRigControls;
            bool show = RigShown();
            if (_rigHead.IsVisible != (show && _rigInHead) || _rigBar.IsVisible != (show && !_rigInHead)) PlaceRigBar();
            if (!show || rc == null || t == null) { if (RigPreview && _fltText.Text == "—") { _fltText.Text = "3000"; _pwrText.Text = "100 W"; SetRfShown(80); _rigUpdating = true; _rf.Value = 80; _rigUpdating = false; SetTog(_dnrBtn, true); SetTog(_nbBtn, false); SetTog(_notchBtn, false); SetTog(_attBtn, false); _preBtn.Content = "AMP1"; SetTog(_preBtn, true); UpdateFilterButtons(); } return; }
            bool tx = t.Trx;
            int fw = rc.FilterHz;
            _fltText.Text = fw > 0 ? fw.ToString(CultureInfo.InvariantCulture) : "—";
            for (int i = 0; i < FilterSteps.Length; i++)
                _fltItems[i].Header = (fw > 0 && Nearest(fw) == FilterSteps[i] ? "✓ " : "   ") + $"{FilterSteps[i]} Hz";
            _fltBtn.IsEnabled = !tx;
            SetTog(_nbBtn, rc.NoiseBlanker); SetTog(_dnrBtn, rc.NoiseReduction); SetTog(_notchBtn, rc.AutoNotch); SetTog(_attBtn, rc.Attenuator);
            foreach (var b in new[] { _nbBtn, _dnrBtn, _notchBtn, _attBtn, _preBtn, _rfBtn }) b.IsEnabled = !tx;
            int pre = Math.Clamp(rc.Preamp, 0, 2);
            _preBtn.Content = pre == 0 ? "IPO" : pre == 1 ? "AMP1" : "AMP2";
            SetTog(_preBtn, pre > 0);

            // Leistung: nicht überschreiben, solange der Regler gerade bewegt wird
            _rigUpdating = true;
            _pwr.Maximum = rc.MaxPowerW;
            if (rc.PowerW > 0 && (DateTime.UtcNow - _pwrUserAt).TotalSeconds > 2)
            {
                _pwr.Value = Math.Clamp(rc.PowerW, 5, rc.MaxPowerW);
                _pwrText.Text = $"{rc.PowerW} W";
            }
            // RF GAIN: ebenso nicht überschreiben, solange der Regler gerade bewegt wird
            if ((DateTime.UtcNow - _rfUserAt).TotalSeconds > 2)
            {
                int pct = HfSunSdr.Yaesu.YaesuCat.RfPercent(rc.RfGain);
                if (pct >= 0) _rf.Value = pct;
                SetRfShown(pct);
            }
            _rigUpdating = false;
            UpdateFilterButtons();
            var c = License.Check(_s.LicenseClass, t.FreqA);
            _pwrMax.Text = !c.Unset && c.Allowed && c.MaxW > 0 && c.MaxW < rc.MaxPowerW ? Lang.T($"max {c.MaxW}", $"max {c.MaxW}", $"max. {c.MaxW}", $"max {c.MaxW}") : "";
            _pwrMax.IsVisible = _pwrMax.Text.Length > 0;

            // TUNE: bereit → stimmt ab → SWR für 4 s
            if (rc.Tuning)
            {
                _tuneBtn.Content = Lang.T("⚡ Accordo …", "⚡ Tuning …", "⚡ Stimmt ab …", "⚡ Accord …");
                _tuneBtn.Background = TuneBusyBg; _tuneBtn.Foreground = Brushes.White; _tuneBtn.BorderBrush = WarnFg;
                _wasTuning = true;
                if (!double.IsNaN(rc.LastTuneSwr)) _lastTuneSwr = rc.LastTuneSwr;
                return;
            }
            if (_wasTuning)
            {
                _wasTuning = false;
                _tuneDoneUntil = DateTime.UtcNow.AddSeconds(4);
                if (!double.IsNaN(rc.LastTuneSwr)) _lastTuneSwr = rc.LastTuneSwr;
            }
            bool blocked = !c.Unset && !c.Allowed;
            if (DateTime.UtcNow < _tuneDoneUntil)
            {
                _tuneBtn.Content = double.IsNaN(_lastTuneSwr) ? Lang.T("✓ Fatto", "✓ Done", "✓ Fertig", "✓ Terminé") : $"✓ SWR {_lastTuneSwr.ToString("0.0", CultureInfo.CurrentCulture)}";
                _tuneBtn.Background = Ui.BtnFace; _tuneBtn.Foreground = LicOkFg; _tuneBtn.BorderBrush = LicOkFg;
            }
            else
            {
                _lastTuneSwr = double.NaN;
                _tuneBtn.Content = blocked ? "🔒 TUNE" : "⚡ TUNE";
                _tuneBtn.Background = Ui.BtnFace; _tuneBtn.Foreground = TogOnFg; _tuneBtn.BorderBrush = Ui.B(Ui.BtnEdge);
            }
            _tuneBtn.Opacity = blocked || tx ? 0.45 : 1;
            _tuneBtn.IsEnabled = !tx;
        }

        // ================================================================ Knopf „Logbuch“ oben rechts

        private Button _logBtn = null!;
        private Ellipse _logDot = null!;

        private Button BuildLogButton()
        {
            _logDot = new Ellipse { Width = 7, Height = 7, Fill = Ui.B(Ui.Bad), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, -3, -5, 0), IsVisible = false };
            var g = new Grid();
            g.Children.Add(Ui.Icon("notebook", 14));
            g.Children.Add(_logDot);
            _logBtn = new Button { Content = g, Padding = HeadIconPad, FontSize = 11, Classes = { "led" } };
            ToolTip.SetTip(_logBtn, Lang.T("Log: vedere, modificare, controllare ed esportare i QSO (Ctrl + L)", "Logbook: view, edit, check and export QSOs (Ctrl + L)", "Logbuch: QSOs ansehen, bearbeiten, prüfen und exportieren (Strg + L)", "Carnet de trafic : voir, modifier, vérifier et exporter les QSO (Ctrl + L)"));
            _logBtn.Click += (_, _) => OpenLogbook();
            return _logBtn;
        }
    }
}
