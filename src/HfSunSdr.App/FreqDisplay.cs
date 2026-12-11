// CWKey FT-991A Edition (DA6NEL) — große Frequenzanzeige mit Abstimmen per Mausrad auf jeder Ziffer
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace HfSunSdr.App
{
    /// <summary>
    /// Frequenz in großen Ziffern («7.025.000»). Das Mausrad über einer Ziffer ändert genau diese Stelle (über der
    /// Tausenderstelle in 1-kHz-Schritten); die Ziffer unter der Maus ist unterstrichen. <see cref="Tune"/> meldet die
    /// gewünschte neue Frequenz.
    /// </summary>
    public sealed class FreqDisplay : StackPanel
    {
        private readonly List<(TextBlock tb, Border line, long step)> _cells = new();
        private string _text = "";
        private IBrush _fg = Brushes.White;
        private long _hz;

        /// <summary>Neue Frequenz in Hz (aktuelle Frequenz ± Schritt der Ziffer).</summary>
        public event Action<long>? Tune;
        /// <summary>Abstimmen erlaubt (Gerät verbunden, nicht beim Senden).</summary>
        public bool CanTune { get; set; }

        public FontFamily DigitFont { get; init; } = FontFamily.Default;
        public double DigitSize { get; init; } = 46;

        public FreqDisplay()
        {
            Orientation = Orientation.Horizontal;
            Background = Brushes.Transparent;
        }

        public IBrush DigitBrush
        {
            get => _fg;
            set { _fg = value; foreach (var c in _cells) c.tb.Foreground = value; }
        }

        /// <summary>Frequenz anzeigen; 0 oder weniger = «-.---.---».</summary>
        public void Show(long hz, string text)
        {
            _hz = hz;
            if (text == _text) return;
            _text = text;
            if (_cells.Count != text.Length) Build(text.Length);
            // Schritt jeder Stelle: von rechts 1, 10, 100 … Hz; Punkte haben keinen
            long step = 1;
            for (int i = text.Length - 1; i >= 0; i--)
            {
                var c = _cells[i];
                c.tb.Text = text[i].ToString();
                bool digit = char.IsDigit(text[i]) || text[i] == '-';
                _cells[i] = (c.tb, c.line, digit ? step : 0);
                if (digit) step *= 10;
            }
        }

        private void Build(int n)
        {
            Children.Clear();
            _cells.Clear();
            for (int i = 0; i < n; i++)
            {
                int idx = i;
                var tb = new TextBlock { FontFamily = DigitFont, FontSize = DigitSize, Foreground = _fg, LineHeight = DigitSize * 1.09 };
                var line = new Border { Height = 2, Background = Ui.B(Ui.Accent), Opacity = 0, Margin = new Thickness(1, -4, 1, 0) };
                var cell = new StackPanel { Background = Brushes.Transparent };
                cell.Children.Add(tb); cell.Children.Add(line);
                cell.PointerEntered += (_, _) => { if (_cells[idx].step > 0 && CanTune) line.Opacity = 1; };
                cell.PointerExited += (_, _) => line.Opacity = 0;
                cell.PointerWheelChanged += (_, e) =>
                {
                    long st = _cells[idx].step;
                    if (st <= 0 || !CanTune || _hz <= 0) return;
                    double d = e.Delta.Y != 0 ? e.Delta.Y : e.Delta.X;
                    if (d == 0) return;
                    long nhz = _hz + (d > 0 ? st : -st);
                    e.Handled = true;
                    if (nhz <= 0) return;
                    _hz = nhz;
                    Tune?.Invoke(nhz);
                };
                _cells.Add((tb, line, 0));
                Children.Add(cell);
            }
        }
    }
}
