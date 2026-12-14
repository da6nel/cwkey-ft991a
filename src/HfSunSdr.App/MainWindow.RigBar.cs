// CWKey FT-991A Edition (DA6NEL) — Geräteleiste unter den Kopffeldern: Filter, NB, DNR, Notch, ATT, IPO/AMP,
// Sendeleistung und TUNE; dazu der Knopf „Logbuch“ oben rechts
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
        private Border _rigBar = null!;
        private static readonly int[] FilterSteps = { 3000, 1200, 500, 300, 200 };
        private Button[] _fltBtns = Array.Empty<Button>(), _preBtns = Array.Empty<Button>();
        private Button _nbBtn = null!, _dnrBtn = null!, _notchBtn = null!, _attBtn = null!, _tuneBtn = null!;
        private Slider _pwr = null!;
        private TextBlock _pwrText = null!, _pwrMax = null!;
        private Control _fltGroup = null!, _preGroup = null!;
        private DateTime _pwrUserAt = DateTime.MinValue, _tuneDoneUntil = DateTime.MinValue;
        private bool _rigUpdating, _wasTuning;
        private double _lastTuneSwr = double.NaN;
        private DispatcherTimer? _pwrTimer;

        private static readonly IBrush SegOnBg = Ui.B(Ui.Accent);
        private static readonly IBrush TogOnBg = new SolidColorBrush(Color.FromArgb(0x2E, 0x2F, 0x81, 0xF7));
        private static readonly IBrush TogOnLine = new SolidColorBrush(Color.FromRgb(0x2F, 0x81, 0xF7));
        private static readonly IBrush TogOnFg = new SolidColorBrush(Color.FromRgb(0x79, 0xC0, 0xFF));
        private static readonly IBrush TuneBusyBg = new SolidColorBrush(Color.FromRgb(0x9E, 0x6A, 0x03));

        private static TextBlock BarLabel(string t) => new() { Text = t, FontSize = 10, Foreground = Ui.B(Ui.Muted), LetterSpacing = 0.8, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(2, 0, 4, 0) };

        private static Border BarSep() => new() { Width = 1, Height = 22, Background = Ui.B(Ui.Line), Margin = new Thickness(6, 0), VerticalAlignment = VerticalAlignment.Center };

        private static Button BarButton(string text, bool mono) => new()
        {
            Content = text, FontSize = 12, FontWeight = FontWeight.SemiBold, FontFamily = mono ? Ui.DaMono : FontFamily.Default,
            Padding = new Thickness(9, 3), MinHeight = 0, VerticalAlignment = VerticalAlignment.Center,
            Background = Ui.B(Ui.Btn), BorderBrush = Ui.B(Ui.FieldLine), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6),
        };

        /// <summary>Gruppe aneinanderliegender Knöpfe mit gemeinsamer Einfassung.</summary>
        private static Border SegGroup(Button[] items)
        {
            var p = new StackPanel { Orientation = Orientation.Horizontal };
            for (int i = 0; i < items.Length; i++)
            {
                items[i].CornerRadius = new CornerRadius(0);
                items[i].BorderThickness = new Thickness(0, 0, i < items.Length - 1 ? 1 : 0, 0);
                p.Children.Add(items[i]);
            }
            return new Border { Child = p, BorderBrush = Ui.B(Ui.FieldLine), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6), ClipToBounds = true, VerticalAlignment = VerticalAlignment.Center };
        }

        private static void SetSeg(Button b, bool on)
        {
            b.Background = on ? SegOnBg : Ui.B(Ui.Btn);
            b.Foreground = on ? Brushes.White : Ui.B(Ui.Muted);
        }

        private static void SetTog(Button b, bool on)
        {
            b.Background = on ? TogOnBg : Ui.B(Ui.Btn);
            b.BorderBrush = on ? TogOnLine : Ui.B(Ui.FieldLine);
            b.Foreground = on ? TogOnFg : Ui.B(Ui.Muted);
        }

        private Control BuildRigBar()
        {
            _fltBtns = new Button[FilterSteps.Length];
            for (int i = 0; i < FilterSteps.Length; i++)
            {
                int hz = FilterSteps[i];
                var b = BarButton(hz.ToString(CultureInfo.InvariantCulture), true);
                b.Click += async (_, _) => { if (_engine.Tci is IRigControls rc) await rc.SetFilterAsync(hz); UpdateRigBar(); };
                _fltBtns[i] = b;
            }
            var flt = SegGroup(_fltBtns);
            _fltGroup = flt;
            ToolTip.SetTip(flt, Lang.T("Filtro di ricezione (CAT SH/NA). Rotella: più stretto/largo. Lo skimmer lavora sull'audio: con 500 Hz vede solo quei 500 Hz",
                "Receive filter (CAT SH/NA). Wheel: narrower/wider. The skimmer works on the audio: with 500 Hz it only sees those 500 Hz",
                "Empfangsfilter (CAT SH/NA). Mausrad: schmaler/breiter. Der Skimmer arbeitet auf dem Empfangsaudio: bei 500 Hz sieht er nur diese 500 Hz"));
            flt.PointerWheelChanged += async (_, e) =>
            {
                if (_engine.Tci is not IRigControls rc) return;
                int cur = Array.IndexOf(FilterSteps, Nearest(rc.FilterHz));
                int next = Math.Clamp(cur + (e.Delta.Y < 0 ? 1 : -1), 0, FilterSteps.Length - 1);
                e.Handled = true;
                if (next != cur) { await rc.SetFilterAsync(FilterSteps[next]); UpdateRigBar(); }
            };

            _nbBtn = BarButton("NB", false);
            _dnrBtn = BarButton("DNR", false);
            _notchBtn = BarButton("NOTCH", false);
            _attBtn = BarButton("ATT", false);
            ToolTip.SetTip(_nbBtn, Lang.T("Noise blanker", "Noise blanker", "Störaustaster (NB)"));
            ToolTip.SetTip(_dnrBtn, Lang.T("Riduzione digitale del rumore (DNR)", "Digital noise reduction (DNR)", "Digitale Rauschminderung (DNR)"));
            ToolTip.SetTip(_notchBtn, Lang.T("Notch automatico (DNF): attenzione, in CW può togliere il segnale", "Automatic notch (DNF): careful, in CW it can remove the signal", "Automatisches Notch (DNF): Vorsicht, in CW kann es das Signal wegfiltern"));
            ToolTip.SetTip(_attBtn, Lang.T("Attenuatore 12 dB", "12 dB attenuator", "Abschwächer 12 dB"));
            _nbBtn.Click += async (_, _) => { if (_engine.Tci is IRigControls rc) await rc.SetNoiseBlankerAsync(!rc.NoiseBlanker); UpdateRigBar(); };
            _dnrBtn.Click += async (_, _) => { if (_engine.Tci is IRigControls rc) await rc.SetNoiseReductionAsync(!rc.NoiseReduction); UpdateRigBar(); };
            _notchBtn.Click += async (_, _) => { if (_engine.Tci is IRigControls rc) await rc.SetAutoNotchAsync(!rc.AutoNotch); UpdateRigBar(); };
            _attBtn.Click += async (_, _) => { if (_engine.Tci is IRigControls rc) await rc.SetAttenuatorAsync(!rc.Attenuator); UpdateRigBar(); };

            string[] pre = { "IPO", "AMP1", "AMP2" };
            _preBtns = new Button[3];
            for (int i = 0; i < 3; i++)
            {
                int lvl = i;
                var b = BarButton(pre[i], true);
                b.Click += async (_, _) => { if (_engine.Tci is IRigControls rc) await rc.SetPreampAsync(lvl); UpdateRigBar(); };
                _preBtns[i] = b;
            }
            _preGroup = SegGroup(_preBtns);
            ToolTip.SetTip(_preGroup, Lang.T("IPO = senza preamplificatore, AMP1/AMP2 = preamplificatore", "IPO = no preamp, AMP1/AMP2 = preamp", "IPO = ohne Vorverstärker, AMP1/AMP2 = Vorverstärker"));

            _pwr = new Slider { Minimum = 5, Maximum = 100, TickFrequency = 5, IsSnapToTickEnabled = true, Width = 120, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, -6) };
            _pwrText = new TextBlock { Text = "— W", FontFamily = Ui.DaMono, FontSize = 13, Width = 46, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 0, 0) };
            _pwrMax = new TextBlock { FontSize = 10, Foreground = WarnFg, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(2, 0, 0, 0) };
            ToolTip.SetTip(_pwr, Lang.T("Potenza di trasmissione (CAT PC), 5–100 W, su 2 m e 70 cm al massimo 50 W", "Transmit power (CAT PC), 5–100 W, at most 50 W on 2 m and 70 cm", "Sendeleistung (CAT PC), 5–100 W, auf 2 m und 70 cm höchstens 50 W. Gelb: Höchstwert deiner Klasse auf dieser Frequenz"));
            _pwr.PropertyChanged += (_, e) =>
            {
                if (e.Property != Slider.ValueProperty || _rigUpdating) return;
                _pwrUserAt = DateTime.UtcNow;
                _pwrText.Text = $"{(int)_pwr.Value} W";
                _pwrTimer ??= new DispatcherTimer(TimeSpan.FromMilliseconds(350), DispatcherPriority.Background, (_, _) => { _pwrTimer!.Stop(); SendPower(); });
                _pwrTimer.Stop(); _pwrTimer.Start();
            };

            _tuneBtn = BarButton("⚡ TUNE", false);
            _tuneBtn.Foreground = TogOnFg; _tuneBtn.BorderBrush = TogOnLine;
            ToolTip.SetTip(_tuneBtn, Lang.T("Avvia l'accordatore interno (Ctrl + T)", "Start the internal tuner (Ctrl + T)", "Eingebauten Tuner starten (Strg + T)"));
            _tuneBtn.Click += (_, _) => StartTune();

            var left = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, VerticalAlignment = VerticalAlignment.Center };
            left.Children.AddRange(new Control[] { BarLabel(Lang.T("FILTRO", "FILTER", "FILTER")), flt, BarSep(), _nbBtn, _dnrBtn, _notchBtn, _attBtn, _preGroup });
            var right = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right };
            right.Children.AddRange(new Control[] { BarLabel(Lang.T("POTENZA", "POWER", "LEISTUNG")), _pwr, _pwrText, _pwrMax, BarSep(), _tuneBtn });
            var dock = new DockPanel { LastChildFill = false };
            DockPanel.SetDock(right, Dock.Right);
            DockPanel.SetDock(left, Dock.Left);
            dock.Children.Add(right); dock.Children.Add(left);
            _rigBar = new Border
            {
                Child = dock, Background = Ui.B(Ui.Box), BorderBrush = Ui.B(Ui.Line), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8),
                Padding = new Thickness(8, 4), Margin = new Thickness(8, 0, 8, 6), IsVisible = false, ClipToBounds = true,
            };
            return _rigBar;
        }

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
                Flash(Lang.T($"Classe {c.ClassName}: al massimo {c.MaxW} W qui", $"Class {c.ClassName}: at most {c.MaxW} W here", $"Klasse {c.ClassName}: hier höchstens {c.MaxW} W"), 4, error: true);
            }
            await rc.SetPowerAsync(w);
            _pwrUserAt = DateTime.UtcNow;
            UpdateRigBar();
        }

        private async void StartTune()
        {
            if (_engine.Tci is not IRigControls rc || _engine.Tci is not { Ready: true } t || t.Trx || rc.Tuning) return;
            if (!await LicenseGateAsync("TUNE")) return;
            if (await rc.StartTuneAsync()) Flash(Lang.T("Accordatore: accordo…", "Tuner: tuning…", "Tuner: stimmt ab …"), 3);
            UpdateRigBar();
        }

        /// <summary>Leiste mit dem Zustand des Geräts abgleichen (alle 200 ms).</summary>
        private void UpdateRigBar()
        {
            if (_rigBar == null) return;
            var t = _engine.Tci;
            var rc = t as IRigControls;
            bool show = _s.RigBarOn && rc != null && t != null && t.Ready;
            if (_rigBar.IsVisible != show) _rigBar.IsVisible = show;
            if (!show) return;
            bool tx = t!.Trx;
            int fw = rc!.FilterHz;
            for (int i = 0; i < FilterSteps.Length; i++) { SetSeg(_fltBtns[i], fw > 0 && Nearest(fw) == FilterSteps[i] && Math.Abs(fw - FilterSteps[i]) <= FilterSteps[i] / 4); _fltBtns[i].IsEnabled = !tx; }
            SetTog(_nbBtn, rc.NoiseBlanker); SetTog(_dnrBtn, rc.NoiseReduction); SetTog(_notchBtn, rc.AutoNotch); SetTog(_attBtn, rc.Attenuator);
            foreach (var b in new[] { _nbBtn, _dnrBtn, _notchBtn, _attBtn }) b.IsEnabled = !tx;
            for (int i = 0; i < 3; i++) { SetSeg(_preBtns[i], rc.Preamp == i); _preBtns[i].IsEnabled = !tx; }

            // Leistung: nicht überschreiben, solange der Regler gerade bewegt wird
            _rigUpdating = true;
            _pwr.Maximum = rc.MaxPowerW;
            if (rc.PowerW > 0 && (DateTime.UtcNow - _pwrUserAt).TotalSeconds > 2)
            {
                _pwr.Value = Math.Clamp(rc.PowerW, 5, rc.MaxPowerW);
                _pwrText.Text = $"{rc.PowerW} W";
            }
            _rigUpdating = false;
            var c = License.Check(_s.LicenseClass, t.FreqA);
            _pwrMax.Text = !c.Unset && c.Allowed && c.MaxW > 0 && c.MaxW < rc.MaxPowerW ? Lang.T($"max {c.MaxW}", $"max {c.MaxW}", $"max. {c.MaxW}") : "";

            // TUNE: bereit → stimmt ab → SWR für 4 s
            if (rc.Tuning)
            {
                _tuneBtn.Content = Lang.T("⚡ Accordo …", "⚡ Tuning …", "⚡ Stimmt ab …");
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
                _tuneBtn.Content = double.IsNaN(_lastTuneSwr) ? Lang.T("✓ Fatto", "✓ Done", "✓ Fertig") : $"✓ SWR {_lastTuneSwr.ToString("0.0", CultureInfo.CurrentCulture)}";
                _tuneBtn.Background = Ui.B(Ui.Btn); _tuneBtn.Foreground = LicOkFg; _tuneBtn.BorderBrush = LicOkFg;
            }
            else
            {
                _lastTuneSwr = double.NaN;
                _tuneBtn.Content = blocked ? "🔒 TUNE" : "⚡ TUNE";
                _tuneBtn.Background = Ui.B(Ui.Btn); _tuneBtn.Foreground = TogOnFg; _tuneBtn.BorderBrush = TogOnLine;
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
            _logBtn = new Button { Content = g, Padding = new Thickness(7, 4), FontSize = 12 };
            ToolTip.SetTip(_logBtn, Lang.T("Log: vedere, modificare, controllare ed esportare i QSO (Ctrl + L)", "Logbook: view, edit, check and export QSOs (Ctrl + L)", "Logbuch: QSOs ansehen, bearbeiten, prüfen und exportieren (Strg + L)"));
            _logBtn.Click += (_, _) => OpenLogbook();
            return _logBtn;
        }
    }
}
