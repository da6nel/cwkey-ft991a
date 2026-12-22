// CWKey FT-991A Edition (DA6NEL) — weitere Filter in der Geräteleiste (0.9.9):
// IF SHIFT, APF (Audio-Peak-Filter), AGC, Stärke für NB und DNR, manueller Notch per Mausrad auf NOTCH.
// CAT: IS, CO02/CO03, GT, NL, RL, BP00/BP01 (nur FT-991A über CAT, siehe IRigFilters).
// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using HfSunSdr.Rig;
using HfSunSdr.Yaesu;

namespace HfSunSdr.App
{
    public partial class MainWindow
    {
        private Button _apfBtn = null!, _shiftBtn = null!, _agcBtn = null!;
        private TextBlock _apfVal = null!, _shiftVal = null!, _agcVal = null!, _nbVal = null!, _dnrVal = null!, _shiftNum = null!;
        private Slider _shiftSlider = null!;
        private DateTime _filterUserAt = DateTime.MinValue;
        private DispatcherTimer? _shiftTimer;

        private static (Button b, TextBlock val) ValueButton(string label, string value, bool menu)
        {
            var val = new TextBlock { Text = value, FontFamily = Ui.DaMono, Foreground = TogOnFg, VerticalAlignment = VerticalAlignment.Center };
            var p = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
            p.Children.Add(new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center });
            p.Children.Add(val);
            if (menu) p.Children.Add(new TextBlock { Text = "⌄", FontSize = 10, Foreground = Ui.B(Ui.Muted), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, -4, 0, 0) });
            var b = BarButton("", false);
            b.Content = p;
            b.Foreground = Ui.B(Ui.Text);
            return (b, val);
        }

        private IRigFilters? Filters => _engine.Tci is IRigFilters f && _engine.Tci is { Ready: true, Trx: false } ? f : null;
        private void FilterTouched() => _filterUserAt = DateTime.UtcNow;
        private static string Signed(int v) => v == 0 ? "0" : (v > 0 ? "+" : "−") + Math.Abs(v);

        private void BuildFilterButtons()
        {
            // ---- IF SHIFT: Mausrad ±20 Hz, Klick öffnet den Regler
            (_shiftBtn, _shiftVal) = ValueButton("SHIFT", "—", true);
            ToolTip.SetTip(_shiftBtn, Lang.T("IF SHIFT (CAT IS): sposta la banda passante, −1000 … +1000 Hz. Rotella ±20 Hz, clic per il regolatore",
                "IF SHIFT (CAT IS): moves the passband, −1000 … +1000 Hz. Wheel ±20 Hz, click for the slider",
                "IF SHIFT (CAT IS): Durchlassbereich verschieben, −1000 … +1000 Hz. Mausrad ±20 Hz, Klick öffnet den Regler", "IF SHIFT (CAT IS) : décale la bande passante, −1000 … +1000 Hz. Molette ±20 Hz, clic pour le curseur"));
            _shiftSlider = new Slider { Minimum = -1000, Maximum = 1000, Value = 0, TickFrequency = 20, IsSnapToTickEnabled = true, Width = 220, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, -8) };
            _shiftNum = new TextBlock { Text = "0 Hz", FontFamily = Ui.DaMono, FontSize = 16, Width = 80, TextAlignment = TextAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            _shiftSlider.PropertyChanged += (_, e) =>
            {
                if (e.Property != Slider.ValueProperty || _rigUpdating) return;
                int v = (int)_shiftSlider.Value;
                ShowShift(v);
                FilterTouched();
                _shiftTimer ??= new DispatcherTimer(TimeSpan.FromMilliseconds(250), DispatcherPriority.Background, async (_, _) =>
                {
                    _shiftTimer!.Stop();
                    if (Filters is { } f) await f.SetIfShiftAsync((int)_shiftSlider.Value);
                    FilterTouched();
                });
                _shiftTimer.Stop(); _shiftTimer.Start();
            };
            var head = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
            head.Children.Add(new TextBlock { Text = "IF SHIFT", FontWeight = FontWeight.Bold, VerticalAlignment = VerticalAlignment.Center });
            head.Children.Add(new TextBlock { Text = Lang.T("Sposta la banda passante", "Move the passband", "Durchlassbereich verschieben", "Décaler la bande passante"), FontSize = 11, Foreground = Ui.B(Ui.Muted), VerticalAlignment = VerticalAlignment.Center });
            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
            row.Children.Add(new TextBlock { Text = "−1000", FontFamily = Ui.DaMono, FontSize = 11, Foreground = Ui.B(Ui.Muted), VerticalAlignment = VerticalAlignment.Center });
            row.Children.Add(_shiftSlider);
            row.Children.Add(new TextBlock { Text = "+1000", FontFamily = Ui.DaMono, FontSize = 11, Foreground = Ui.B(Ui.Muted), VerticalAlignment = VerticalAlignment.Center });
            row.Children.Add(_shiftNum);
            var mid = new Button { Content = Lang.T("Centro (0)", "Centre (0)", "Mitte (0)", "Centre (0)"), FontSize = 11, Padding = new Thickness(8, 2), MinHeight = 0 };
            mid.Click += (_, _) => { _shiftSlider.Value = 0; };
            var panel = new StackPanel { Spacing = 10, Margin = new Thickness(4), Width = 400 };
            panel.Children.AddRange(new Control[] { head, row, mid });
            _shiftBtn.Flyout = new Flyout { Content = panel, Placement = PlacementMode.BottomEdgeAlignedLeft };
            _shiftBtn.PointerWheelChanged += (_, e) =>
            {
                e.Handled = true;
                if (Filters is null) return;
                _shiftSlider.Value = Math.Clamp(_shiftSlider.Value + (e.Delta.Y > 0 ? 20 : -20), -1000, 1000);
            };

            // ---- APF: Klick an/aus, Mausrad Mitte ±10 Hz
            (_apfBtn, _apfVal) = ValueButton("APF", "—", false);
            ToolTip.SetTip(_apfBtn, Lang.T("Audio Peak Filter (CAT CO): filtro stretto sul tono CW. Clic acceso/spento, rotella sposta il centro −250 … +250 Hz",
                "Audio peak filter (CAT CO): narrow peak on the CW tone. Click on/off, wheel moves the centre −250 … +250 Hz",
                "Audio-Peak-Filter (CAT CO): schmaler Spitzenfilter auf dem CW-Ton. Klick an/aus, Mausrad verschiebt die Mitte −250 … +250 Hz", "Filtre de crête audio (CAT CO) : crête étroite sur la tonalité CW. Clic marche/arrêt, la molette déplace le centre −250 … +250 Hz"));
            _apfBtn.Click += async (_, _) => { if (Filters is { } f) { FilterTouched(); await f.SetApfAsync(!f.Apf); UpdateFilterButtons(); } };
            _apfBtn.PointerWheelChanged += async (_, e) =>
            {
                e.Handled = true;
                if (Filters is not { } f) return;
                int cur = f.ApfOffset == int.MinValue ? 0 : f.ApfOffset;
                FilterTouched();
                await f.SetApfOffsetAsync(Math.Clamp(cur + (e.Delta.Y > 0 ? 10 : -10), -250, 250));
                UpdateFilterButtons();
            };

            // ---- AGC: jeder Klick schaltet weiter
            (_agcBtn, _agcVal) = ValueButton("AGC", "—", false);
            ToolTip.SetTip(_agcBtn, Lang.T("AGC (CAT GT): ogni clic passa a FAST → MID → SLOW → AUTO → OFF",
                "AGC (CAT GT): each click moves on FAST → MID → SLOW → AUTO → OFF",
                "AGC (CAT GT): jeder Klick schaltet weiter FAST → MID → SLOW → AUTO → AUS", "AGC (CAT GT) : chaque clic avance FAST → MID → SLOW → AUTO → OFF"));
            _agcBtn.Click += async (_, _) => { if (Filters is { } f) { FilterTouched(); await f.SetAgcAsync(YaesuCat.NextAgc(f.Agc)); UpdateFilterButtons(); } };

            // ---- Stärke in NB und DNR, Mausrad ändert sie
            _nbVal = new TextBlock { FontFamily = Ui.DaMono, FontSize = 11, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 1, 0, 0) };
            _dnrVal = new TextBlock { FontFamily = Ui.DaMono, FontSize = 11, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 1, 0, 0) };
            var nb = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5 };
            nb.Children.Add(new TextBlock { Text = "NB", VerticalAlignment = VerticalAlignment.Center }); nb.Children.Add(_nbVal);
            var dnr = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5 };
            dnr.Children.Add(new TextBlock { Text = "DNR", VerticalAlignment = VerticalAlignment.Center }); dnr.Children.Add(_dnrVal);
            _nbBtn.Content = nb; _dnrBtn.Content = dnr;
            ToolTip.SetTip(_nbBtn, Lang.T("Noise blanker: clic acceso/spento, rotella livello 0–10", "Noise blanker: click on/off, wheel level 0–10", "Störaustaster (NB): Klick an/aus, Mausrad Stärke 0–10", "Suppresseur de parasites : clic marche/arrêt, molette niveau 0–10"));
            ToolTip.SetTip(_dnrBtn, Lang.T("Riduzione digitale del rumore: clic acceso/spento, rotella livello 1–15", "Digital noise reduction: click on/off, wheel level 1–15", "Digitale Rauschminderung (DNR): Klick an/aus, Mausrad Stärke 1–15", "Réduction numérique du bruit : clic marche/arrêt, molette niveau 1–15"));
            _nbBtn.PointerWheelChanged += async (_, e) =>
            {
                e.Handled = true;
                if (Filters is not { } f) return;
                FilterTouched();
                await f.SetNbLevelAsync(Math.Clamp((f.NbLevel < 0 ? 5 : f.NbLevel) + (e.Delta.Y > 0 ? 1 : -1), 0, 10));
                UpdateFilterButtons();
            };
            _dnrBtn.PointerWheelChanged += async (_, e) =>
            {
                e.Handled = true;
                if (Filters is not { } f) return;
                FilterTouched();
                await f.SetDnrLevelAsync(Math.Clamp((f.DnrLevel < 1 ? 8 : f.DnrLevel) + (e.Delta.Y > 0 ? 1 : -1), 1, 15));
                UpdateFilterButtons();
            };

            // ---- NOTCH: Klick wie bisher automatisch, Mausrad manueller Notch (schaltet ihn ein und verschiebt ±10 Hz)
            ToolTip.SetTip(_notchBtn, Lang.T("Notch: clic notch automatico (DNF), rotella notch manuale 10–3200 Hz",
                "Notch: click automatic notch (DNF), wheel manual notch 10–3200 Hz",
                "Notch: Klick schaltet das automatische Notch (DNF), Mausrad einen manuellen Notch 10–3200 Hz. Vorsicht: in CW kann es das Signal wegfiltern", "Notch : clic notch automatique (DNF), molette notch manuel 10–3200 Hz"));
            _notchBtn.PointerWheelChanged += async (_, e) =>
            {
                e.Handled = true;
                if (Filters is not { } f) return;
                FilterTouched();
                int cur = f.NotchHz > 0 ? f.NotchHz : 700;
                if (!f.ManualNotch) await f.SetManualNotchAsync(true);
                await f.SetNotchHzAsync(Math.Clamp(cur + (e.Delta.Y > 0 ? 10 : -10), 10, 3200));
                UpdateFilterButtons();
            };
        }

        private void ShowShift(int v)
        {
            _shiftVal.Text = Signed(v);
            _shiftNum.Text = (v == 0 ? "0" : Signed(v)) + " Hz";
            Ui.SetLed(_shiftBtn, v != 0);
        }

        /// <summary>Werte aus dem Gerät in die Tasten übernehmen (nicht während der Bedienung).</summary>
        private void UpdateFilterButtons()
        {
            bool has = _engine.Tci is IRigFilters && !RigPreview;
            foreach (var b in new[] { _shiftBtn, _apfBtn, _agcBtn }) b.IsVisible = has || RigPreview;
            if (RigPreview) { PreviewFilters(); return; }
            if (!has || _engine.Tci is not IRigFilters f) { _nbVal.Text = ""; _dnrVal.Text = ""; return; }
            bool tx = _engine.Tci is { Trx: true };
            foreach (var b in new[] { _shiftBtn, _apfBtn, _agcBtn }) b.IsEnabled = !tx;
            if ((DateTime.UtcNow - _filterUserAt).TotalSeconds < 1.5) return;
            _rigUpdating = true;
            if (f.IfShift != int.MinValue) { _shiftSlider.Value = f.IfShift; ShowShift(f.IfShift); } else _shiftVal.Text = "—";
            _apfVal.Text = f.ApfOffset == int.MinValue ? "—" : (f.ApfOffset == 0 ? "±0" : Signed(f.ApfOffset));
            Ui.SetLed(_apfBtn, f.Apf);
            _agcVal.Text = YaesuCat.AgcName(f.Agc);
            Ui.SetLed(_agcBtn, f.Agc > 0);
            _nbVal.Text = f.NbLevel < 0 ? "" : f.NbLevel.ToString(System.Globalization.CultureInfo.InvariantCulture);
            _nbVal.Foreground = _nbBtn.Classes.Contains("on") ? TogOnFg : Ui.B(Ui.Muted);
            _dnrVal.Text = f.DnrLevel < 0 ? "" : f.DnrLevel.ToString(System.Globalization.CultureInfo.InvariantCulture);
            _dnrVal.Foreground = _dnrBtn.Classes.Contains("on") ? TogOnFg : Ui.B(Ui.Muted);
            string notchTip = f.ManualNotch && f.NotchHz > 0 ? $" · {f.NotchHz} Hz" : "";
            _notchBtn.Content = "NOTCH" + notchTip;
            if (f.ManualNotch) Ui.SetLed(_notchBtn, true);
            _rigUpdating = false;
        }

        private void PreviewFilters()
        {
            ShowShift(-120); _rigUpdating = true; _shiftSlider.Value = -120; _rigUpdating = false;
            Ui.SetLed(_apfBtn, true); _apfVal.Text = "+10";
            Ui.SetLed(_agcBtn, true); _agcVal.Text = "FAST";
            _nbVal.Text = "5"; _nbVal.Foreground = Ui.B(Ui.Muted);
            _dnrVal.Text = "8"; _dnrVal.Foreground = TogOnFg;
        }
    }
}
