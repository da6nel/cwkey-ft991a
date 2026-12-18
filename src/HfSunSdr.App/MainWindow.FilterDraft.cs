// CWKey FT-991A Edition (DA6NEL) — ENTWURF: weitere Filter in der Geräteleiste (APF, IF SHIFT, AGC, Stärke für NB/DNR)
// Nur Oberfläche für die Entwurfsbilder; die CAT-Befehle (CO, IS, GT, RL, NL) folgen nach Freigabe.
// SPDX-License-Identifier: GPL-3.0-or-later
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;

namespace HfSunSdr.App
{
    public partial class MainWindow
    {
        private Button _apfBtn = null!, _shiftBtn = null!, _agcBtn = null!;
        private TextBlock _apfVal = null!, _shiftVal = null!, _agcVal = null!, _nbVal = null!, _dnrVal = null!;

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

        /// <summary>Zusätzliche Filter-Tasten für den Entwurf (APF, SHIFT, AGC) und Stärke-Anzeige in NB/DNR.</summary>
        private void BuildFilterDraft()
        {
            (_apfBtn, _apfVal) = ValueButton("APF", "±0", false);
            ToolTip.SetTip(_apfBtn, "Audio-Peak-Filter (CAT CO02/CO03): schmaler Spitzenfilter auf dem CW-Ton. Klick an/aus, Mausrad verschiebt die Mitte −250 … +250 Hz");
            (_shiftBtn, _shiftVal) = ValueButton("SHIFT", "0", true);
            ToolTip.SetTip(_shiftBtn, "IF SHIFT (CAT IS): Durchlassbereich verschieben, −1000 … +1000 Hz in 20-Hz-Schritten. Mausrad schiebt, Klick öffnet den Regler");
            var shiftSlider = new Slider { Minimum = -1000, Maximum = 1000, Value = -120, TickFrequency = 20, IsSnapToTickEnabled = true, Width = 220, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, -8) };
            var shiftNum = new TextBlock { Text = "−120 Hz", FontFamily = Ui.DaMono, FontSize = 16, Width = 80, TextAlignment = TextAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            var head = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
            head.Children.Add(new TextBlock { Text = "IF SHIFT", FontWeight = FontWeight.Bold, VerticalAlignment = VerticalAlignment.Center });
            head.Children.Add(new TextBlock { Text = "Durchlassbereich verschieben", FontSize = 11, Foreground = Ui.B(Ui.Muted), VerticalAlignment = VerticalAlignment.Center });
            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
            row.Children.Add(new TextBlock { Text = "−1000", FontFamily = Ui.DaMono, FontSize = 11, Foreground = Ui.B(Ui.Muted), VerticalAlignment = VerticalAlignment.Center });
            row.Children.Add(shiftSlider);
            row.Children.Add(new TextBlock { Text = "+1000", FontFamily = Ui.DaMono, FontSize = 11, Foreground = Ui.B(Ui.Muted), VerticalAlignment = VerticalAlignment.Center });
            row.Children.Add(shiftNum);
            var mid = new Button { Content = "Mitte (0)", FontSize = 11, Padding = new Thickness(8, 2), MinHeight = 0 };
            var panel = new StackPanel { Spacing = 10, Margin = new Thickness(4), Width = 400 };
            panel.Children.AddRange(new Control[] { head, row, mid });
            _shiftBtn.Flyout = new Flyout { Content = panel, Placement = PlacementMode.BottomEdgeAlignedLeft };
            (_agcBtn, _agcVal) = ValueButton("AGC", "FAST", false);
            ToolTip.SetTip(_agcBtn, "AGC (CAT GT): jeder Klick schaltet weiter FAST → MID → SLOW → AUTO → AUS");

            // Stärke klein in NB und DNR (Mausrad ändert sie: DNR 1–15 per RL, NB 0–10 per NL)
            _nbVal = new TextBlock { Text = "5", FontFamily = Ui.DaMono, FontSize = 11, Foreground = Ui.B(Ui.Muted), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 1, 0, 0) };
            _dnrVal = new TextBlock { Text = "8", FontFamily = Ui.DaMono, FontSize = 11, Foreground = TogOnFg, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 1, 0, 0) };
            var nb = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5 };
            nb.Children.Add(new TextBlock { Text = "NB", VerticalAlignment = VerticalAlignment.Center }); nb.Children.Add(_nbVal);
            var dnr = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5 };
            dnr.Children.Add(new TextBlock { Text = "DNR", VerticalAlignment = VerticalAlignment.Center }); dnr.Children.Add(_dnrVal);
            _nbBtn.Content = nb; _dnrBtn.Content = dnr;
            ToolTip.SetTip(_nbBtn, "Störaustaster (NB): Klick an/aus, Mausrad Stärke 0–10");
            ToolTip.SetTip(_dnrBtn, "Digitale Rauschminderung (DNR): Klick an/aus, Mausrad Stärke 1–15");
            ToolTip.SetTip(_notchBtn, "Notch: Klick schaltet das automatische Notch, Mausrad einen manuellen Notch (10–3200 Hz)");
        }

        private void PreviewFilterDraft()
        {
            Ui.SetLed(_apfBtn, true); _apfVal.Text = "+10";
            Ui.SetLed(_shiftBtn, true); _shiftVal.Text = "−120";
            Ui.SetLed(_agcBtn, true); _agcVal.Text = "FAST";
        }
    }
}
