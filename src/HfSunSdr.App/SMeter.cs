// CWKey FT-991A Edition (DA6NEL) — S-Meter mit Zeiger im Kopfbereich (Nachtthema, Dez. 2026)
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace HfSunSdr.App
{
    /// <summary>
    /// Zeigerinstrument für die Empfangsstärke: Skala S1 … S9 hell, +20 … +60 dB in Bernstein.
    /// Wert in dBm (S9 = −73 dBm, 6 dB je S-Stufe), wie das Gerät ihn per CAT (SM0;) meldet.
    /// Beim Senden zeigt es die Ausgangsleistung (PO) mit SWR und ALC.
    /// Der Zeiger steigt schnell und fällt langsam, wie bei einem echten Instrument.
    /// </summary>
    public sealed class SMeter : Control
    {
        private const double S9Dbm = -73, S0Dbm = S9Dbm - 9 * 6, TopDbm = S9Dbm + 60;
        /// <summary>Anteil der Skala bis S9; der Rest gehört +10 … +60 dB.</summary>
        private const double S9Pos = 0.62;
        private const double Sweep = 104;   // Grad, symmetrisch um die Senkrechte

        private double _pos;          // 0 … 1, geglättet
        // Senden: Zeiger zeigt die Leistung (PO), unten SWR und ALC wie bisher in der Sendeanzeige
        private bool _tx;
        private double _maxW = 100, _swrLimit = 3;
        private string _swr = "—", _alc = "—";
        private bool _swrHigh;
        private double _target;
        private bool _valid;
        private string _read = "—";

        private static readonly IBrush ScaleBrush = new SolidColorBrush(Color.FromRgb(0xC9, 0xCF, 0xD8));
        private static readonly IBrush OverBrush = Ui.B(Ui.Accent);
        private static readonly IBrush NeedleBrush = new SolidColorBrush(Color.FromRgb(0xF2, 0xF4, 0xF7));
        private static readonly IBrush Faint = Ui.B(Ui.Muted);
        private static readonly IBrush Face = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative), EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
            GradientStops = { new GradientStop(Color.FromRgb(0x16, 0x1B, 0x24), 0), new GradientStop(Color.FromRgb(0x0C, 0x0F, 0x15), 1) },
        };

        public SMeter()
        {
            Width = 210; Height = 92;
            ClipToBounds = true;
        }

        /// <summary>Neuer Messwert beim Empfang; NaN = keiner (nicht verbunden).</summary>
        public void Set(double dbm)
        {
            if (_tx) { _tx = false; InvalidateVisual(); }
            _valid = !double.IsNaN(dbm);
            _target = _valid ? Pos(dbm) : 0;
            _read = !_valid ? "—" : Reading(dbm);
            Move();
        }

        /// <summary>
        /// Beim Senden: Zeiger = Ausgangsleistung (0 … <paramref name="maxW"/>), dazu SWR und ALC
        /// (dieselben Werte wie in der Sendeanzeige; SWR rot über der Grenze aus ⚙).
        /// </summary>
        public void SetTx(double powerW, double swr, double alc, double maxW, double swrLimit)
        {
            if (!_tx) { _tx = true; InvalidateVisual(); }
            _maxW = maxW > 0 ? maxW : 100; _swrLimit = swrLimit > 1 ? swrLimit : 3;
            _valid = !double.IsNaN(powerW);
            _target = _valid ? Math.Clamp(powerW / _maxW, 0, 1) : 0;
            _read = _valid ? $"{powerW:0} W" : "— W";
            string swrNew = double.IsNaN(swr) ? "—" : swr.ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ',');
            string alcNew = double.IsNaN(alc) ? "—" : alc < 0.5 ? "OK" : $"{alc * 100:0} %";
            bool high = !double.IsNaN(swr) && swr >= _swrLimit;
            if (swrNew != _swr || alcNew != _alc || high != _swrHigh) { _swr = swrNew; _alc = alcNew; _swrHigh = high; InvalidateVisual(); }
            Move();
        }

        private void Move()
        {
            // schnell hoch, langsam herunter
            double k = _target > _pos ? 0.55 : 0.18;
            double next = _pos + (_target - _pos) * k;
            if (Math.Abs(next - _pos) > 0.001 || Math.Abs(_target - _pos) > 0.001) { _pos = next; InvalidateVisual(); }
        }

        private static double Pos(double dbm)
        {
            dbm = Math.Clamp(dbm, S0Dbm, TopDbm);
            return dbm <= S9Dbm ? (dbm - S0Dbm) / (S9Dbm - S0Dbm) * S9Pos : S9Pos + (dbm - S9Dbm) / (TopDbm - S9Dbm) * (1 - S9Pos);
        }

        private static string Reading(double dbm)
        {
            if (dbm <= S9Dbm + 2) return "S" + Math.Clamp((int)Math.Round((dbm - S0Dbm) / 6), 0, 9).ToString(CultureInfo.InvariantCulture);
            return "S9+" + ((int)Math.Round((dbm - S9Dbm) / 10) * 10).ToString(CultureInfo.InvariantCulture);
        }

        public override void Render(DrawingContext ctx)
        {
            double w = Bounds.Width, h = Bounds.Height;
            ctx.DrawRectangle(Face, null, new RoundedRect(new Rect(6, 4, w - 12, h - 8), 5));
            var c = new Point(w / 2, h + 4);   // Drehpunkt knapp unter dem Rand
            double r = h - 4;
            Point At(double p, double rr)
            {
                double a = (-Sweep / 2 + p * Sweep) * Math.PI / 180;
                return new Point(c.X + rr * Math.Sin(a), c.Y - rr * Math.Cos(a));
            }
            var tf = new Typeface(Ui.DaMono);
            // Skalenbogen
            var arcLow = new Pen(ScaleBrush, 1.4); var arcHigh = new Pen(OverBrush, 2.2);
            for (int i = 0; i < 60; i++)
            {
                double p0 = i / 60.0, p1 = (i + 1) / 60.0;
                ctx.DrawLine(p1 <= S9Pos + 1e-6 ? arcLow : arcHigh, At(p0, r - 16), At(p1, r - 16));
            }
            if (_tx) { DrawTxScale(); goto Needle; }
            // Striche und Zahlen: S1, 3, 5, 7, 9 und +20, +40, +60
            for (int s = 1; s <= 9; s++)
            {
                double p = s / 9.0 * S9Pos;
                bool big = s % 2 == 1;
                ctx.DrawLine(new Pen(ScaleBrush, big ? 1.6 : 1), At(p, r - 16), At(p, r - (big ? 24 : 21)));
                if (big) Label(s.ToString(CultureInfo.InvariantCulture), p, ScaleBrush);
            }
            for (int db = 10; db <= 60; db += 10)
            {
                double p = S9Pos + db / 60.0 * (1 - S9Pos);
                bool big = db % 20 == 0;
                ctx.DrawLine(new Pen(OverBrush, big ? 1.8 : 1.2), At(p, r - 16), At(p, r - (big ? 24 : 21)));
                if (big) Label("+" + db.ToString(CultureInfo.InvariantCulture), p, OverBrush);
            }
            void Label(string text, double p, IBrush b)
            {
                var ft = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, tf, 9.5, b);
                var at = At(p, r - 5);
                ctx.DrawText(ft, new Point(at.X - ft.Width / 2, at.Y - ft.Height / 2));
            }
            void DrawTxScale()
            {
                // Leistung: 0 … max in fünf Schritten, alles in Bernstein; über 90 % kräftiger
                for (int i = 0; i <= 10; i++)
                {
                    double p = i / 10.0;
                    bool big = i % 2 == 0;
                    ctx.DrawLine(new Pen(OverBrush, big ? 1.8 : 1.2), At(p, r - 16), At(p, r - (big ? 24 : 21)));
                    if (i % 5 == 0 || i == 2 || i == 8 ) Label((_maxW * p).ToString("0", CultureInfo.InvariantCulture), p, OverBrush);
                }
            }
            Needle:
            // Zeiger mit leichtem Schatten
            var tip = At(_pos, r - 12);
            var foot = At(_pos, 22);
            ctx.DrawLine(new Pen(new SolidColorBrush(Color.FromArgb(0x70, 0, 0, 0)), 3, lineCap: PenLineCap.Round), foot + new Point(1.5, 1.5), tip + new Point(1.5, 1.5));
            ctx.DrawLine(new Pen(_valid ? NeedleBrush : Faint, 1.6, lineCap: PenLineCap.Round), foot, tip);
            // Ecken: Einheit (oder beim Senden SWR und ALC) links, Ablesung rechts
            if (_tx)
            {
                var bold = new Typeface(Ui.DaMono, FontStyle.Normal, FontWeight.Bold);
                var swrT = new FormattedText("SWR " + _swr, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, bold, 11, _swrHigh ? Ui.B(Ui.Bad) : ScaleBrush);
                var alcT = new FormattedText("ALC " + _alc, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, tf, 9, Faint);
                ctx.DrawText(alcT, new Point(13, h - swrT.Height - alcT.Height - 6));
                ctx.DrawText(swrT, new Point(13, h - swrT.Height - 6));
            }
            else
            {
                var sL = new FormattedText("S", CultureInfo.InvariantCulture, FlowDirection.LeftToRight, tf, 9, Faint);
                ctx.DrawText(sL, new Point(13, h - sL.Height - 7));
            }
            var rd = new FormattedText(_read, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(Ui.DaMono, FontStyle.Normal, FontWeight.Bold), 12,
                _tx ? OverBrush : _valid && _pos > S9Pos ? OverBrush : _valid ? ScaleBrush : Faint);
            ctx.DrawText(rd, new Point(w - rd.Width - 13, h - rd.Height - 6));
        }
    }
}
