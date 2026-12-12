// HF-Sun-SDR — decodificatore e keyer CW per SunSDR2 DX via TCI
// Copyright (C) 2026 IZ0JNY
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

namespace HfSunSdr.App
{
    /// <summary>
    /// Striscia della banda dello skimmer: spettro del flusso IQ, stazioni trovate e le frecce dei rapporti 599
    /// (rossa = l'ultimo, arancione = il penultimo), che nei pile-up in split mostrano dove ascolta il DX.
    /// Rotella: zoom attorno al mouse. Clic sinistro: VFO A (ascolto). Clic destro: VFO B (trasmissione in split).
    /// </summary>
    public sealed class BandStrip : Control
    {
        private float[]? _row;
        private long _center;
        private int _rate;
        private double _spanHz = 0, _viewCenter;   // 0 = tutta la banda

        public long VfoA { get; set; }
        public long VfoB { get; set; }
        public bool Split { get; set; }
        public List<(long hz, string call)> Stations { get; } = new();
        /// <summary>Spot del DX cluster (scritti in azzurro, sotto i segnali decodificati).</summary>
        public List<(long hz, string call)> ClusterSpots { get; } = new();
        /// <summary>Ultimi rapporti 599: [0] l'ultimo, [1] il penultimo.</summary>
        public List<(long hz, string call, DateTime utc)> Reports { get; } = new();
        public event Action<long>? LeftClicked;
        public event Action<long>? RightClicked;

        public static readonly IBrush LastBrush = new SolidColorBrush(Color.FromRgb(255, 64, 64));
        public static readonly IBrush PrevBrush = new SolidColorBrush(Color.FromRgb(255, 170, 40));

        public BandStrip() { ClipToBounds = true; Cursor = new Cursor(StandardCursorType.Cross); }

        public void SetSpectrum(float[] row, long centerHz, int rate)
        {
            _row = row; _center = centerHz; _rate = rate;
            if (_viewCenter == 0) _viewCenter = centerHz;
        }

        private double Span => _spanHz <= 0 || _rate == 0 ? Math.Max(1, _rate * 0.96) : Math.Min(_spanHz, _rate * 0.96);
        private double ViewCenter => _spanHz <= 0 ? _center : _viewCenter;
        private double X(double hz) => (hz - (ViewCenter - Span / 2)) / Span * Bounds.Width;
        private long Hz(double x) => (long)Math.Round(ViewCenter - Span / 2 + x / Bounds.Width * Span);

        public override void Render(DrawingContext ctx)
        {
            double w = Bounds.Width, h = Bounds.Height;
            if (w < 20 || h < 10) return;
            ctx.FillRectangle(new SolidColorBrush(Color.FromArgb(70, 0, 0, 0)), new Rect(0, 0, w, h));
            var tf = new Typeface(Ui.DaMono);
            if (_row != null && _rate > 0)
            {
                // spettro: massimo delle righe che cadono in ogni pixel, scala automatica sul rumore
                int n = _row.Length;
                var copy = (float[])_row.Clone();
                Array.Sort(copy);
                float floor = copy[n / 2], top = Math.Max(floor + 25, copy[n - 1]);
                var geo = new StreamGeometry();
                using (var g = geo.Open())
                {
                    g.BeginFigure(new Point(0, h), true);
                    for (int x = 0; x < (int)w; x++)
                    {
                        double f0 = Hz(x) - _center, f1 = Hz(x + 1) - _center;
                        int k0 = (int)((f0 / _rate + 0.5) * n), k1 = Math.Max(k0 + 1, (int)((f1 / _rate + 0.5) * n));
                        float v = float.MinValue;
                        for (int k = Math.Max(0, k0); k < Math.Min(n, k1); k++) v = Math.Max(v, _row[k]);
                        if (v == float.MinValue) v = floor;
                        double y = h - 4 - Math.Clamp((v - floor) / (top - floor), 0, 1) * (h - 18);
                        g.LineTo(new Point(x, y));
                    }
                    g.LineTo(new Point(w, h));
                    g.EndFigure(true);
                }
                ctx.DrawGeometry(new SolidColorBrush(Color.FromArgb(90, 80, 170, 220)), new Pen(new SolidColorBrush(Color.FromArgb(200, 120, 200, 240)), 1), geo);
            }
            // stazioni
            var stPen = new Pen(new SolidColorBrush(Color.FromArgb(160, 140, 230, 255)), 1);
            foreach (var (hz, _) in Stations)
            {
                double x = X(hz);
                if (x >= 0 && x <= w) ctx.DrawLine(stPen, new Point(x, h - 6), new Point(x, h));
            }
            // VFO
            void Vfo(long hz, IBrush b, string label)
            {
                if (hz <= 0) return;
                double x = X(hz);
                if (x < 0 || x > w) return;
                ctx.DrawLine(new Pen(b, 1, new DashStyle(new double[] { 2, 2 }, 0)), new Point(x, 0), new Point(x, h));
                ctx.DrawText(new FormattedText(label, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, tf, 9, b), new Point(x + 2, h - 12));
            }
            Vfo(VfoA, Brushes.LimeGreen, "A");
            if (Split) Vfo(VfoB, Brushes.OrangeRed, "B TX");
            // frecce dei 599
            for (int i = Math.Min(1, Reports.Count - 1); i >= 0; i--)
            {
                var (hz, call, utc) = Reports[i];
                double x = X(hz);
                if (x < -10 || x > w + 10) continue;
                var b = i == 0 ? LastBrush : PrevBrush;
                double age = (DateTime.UtcNow - utc).TotalSeconds;
                using (ctx.PushOpacity(Math.Clamp(1.2 - age / 180.0, 0.35, 1)))
                {
                    var arrow = new StreamGeometry();
                    using (var g = arrow.Open())
                    {
                        g.BeginFigure(new Point(x, 16), true);
                        g.LineTo(new Point(x - 6, 4));
                        g.LineTo(new Point(x + 6, 4));
                        g.EndFigure(true);
                    }
                    ctx.DrawGeometry(b, null, arrow);
                    ctx.DrawLine(new Pen(b, 1.5), new Point(x, 16), new Point(x, h));
                    string label = $"{(i == 0 ? "1" : "2")} {call}".Trim();
                    var ft = new FormattedText(label, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, tf, 10, b);
                    ctx.DrawText(ft, new Point(Math.Min(x + 8, w - ft.Width), 3));
                }
            }
            // spot del cluster: rombo azzurro e nominativo
            if (ClusterSpots.Count > 0)
            {
                var cb = new SolidColorBrush(Color.FromRgb(90, 210, 255));
                double lastX = double.NegativeInfinity;
                foreach (var (hz, call) in ClusterSpots.OrderBy(c => c.hz))
                {
                    double x = X(hz);
                    if (x < 0 || x > w) continue;
                    ctx.DrawLine(new Pen(cb, 1), new Point(x, 14), new Point(x, 22));
                    if (x - lastX < 46) continue;
                    var ft = new FormattedText(call, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, tf, 9, cb);
                    ctx.DrawText(ft, new Point(Math.Clamp(x - ft.Width / 2, 0, w - ft.Width), 22));
                    lastX = x;
                }
            }
            // scala
            var mut = new SolidColorBrush(Color.FromArgb(150, 255, 255, 255));
            double span = Span;
            double step = span > 60000 ? 10000 : span > 25000 ? 5000 : span > 10000 ? 2000 : span > 4000 ? 1000 : 500;
            double first = Math.Ceiling((ViewCenter - span / 2) / step) * step;
            for (double f = first; f < ViewCenter + span / 2; f += step)
            {
                var ft = new FormattedText((f / 1000).ToString(step >= 1000 ? "0" : "0.0", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture, FlowDirection.LeftToRight, tf, 9, mut);
                ctx.DrawText(ft, new Point(X(f) - ft.Width / 2, h - ft.Height - 6));
            }
        }

        protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
        {
            base.OnPointerWheelChanged(e);
            if (_rate == 0) return;
            long at = Hz(e.GetPosition(this).X);
            double full = _rate * 0.96;
            double span = Span * (e.Delta.Y > 0 ? 0.7 : 1 / 0.7);
            if (span >= full) { _spanHz = 0; _viewCenter = _center; }
            else
            {
                span = Math.Max(3000, span);
                // il punto sotto il mouse resta fermo
                double frac = e.GetPosition(this).X / Bounds.Width;
                _viewCenter = at - (frac - 0.5) * span;
                _spanHz = span;
            }
            e.Handled = true;
            InvalidateVisual();
        }

        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            base.OnPointerPressed(e);
            if (_rate == 0) return;
            var p = e.GetCurrentPoint(this);
            long hz = (long)Math.Round(Hz(p.Position.X) / 10.0) * 10;
            if (p.Properties.IsRightButtonPressed) RightClicked?.Invoke(hz);
            else LeftClicked?.Invoke(hz);
        }
    }
}
