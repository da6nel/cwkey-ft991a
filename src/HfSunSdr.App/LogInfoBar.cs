// HF-Sun-SDR — decodificatore e keyer CW per SunSDR2 DX via TCI
// Copyright (C) 2026 IZ0JNY
// Infoleiste nach dem Loggen (Ergebnis der Uploads), 2026
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace HfSunSdr.App
{
    /// <summary>
    /// Schmale Leiste über der Eingabezeile: zeigt nach dem Loggen das QSO und für jedes eingeschaltete Ziel
    /// (Log4OM, QRZ.com, HRDLog; die ADIF-Datei nur bei einem Fehler), ob es geklappt hat. Klappt alles, verschwindet
    /// sie nach 8 Sekunden; bei einem Fehler bleibt sie mit „Erneut senden“ stehen. Kein eigenes Fenster: nichts überlappt.
    /// </summary>
    public sealed class LogInfoBar : Border
    {
        private static readonly IBrush Bg = new SolidColorBrush(Color.FromRgb(0x14, 0x19, 0x22));
        private static readonly IBrush Line = new SolidColorBrush(Color.FromRgb(0x26, 0x2C, 0x38));
        private static readonly IBrush Muted = new SolidColorBrush(Color.FromRgb(0x8A, 0x93, 0xA3));
        private static readonly IBrush Good = new SolidColorBrush(Color.FromRgb(0x4C, 0xC7, 0x6A));
        private static readonly IBrush Bad = new SolidColorBrush(Color.FromRgb(0xFF, 0x6B, 0x6B));
        private static readonly IBrush CallBrush = new SolidColorBrush(Color.FromRgb(0xFF, 0xB7, 0x4D));

        private sealed class Entry
        {
            public string Name = "";
            public Func<Task<(bool ok, string msg)>>? Job;
            public TextBlock Icon = null!, Text = null!;
            public bool Ok, Done;
        }

        private readonly TextBlock _call = new() { FontWeight = FontWeight.SemiBold, Foreground = CallBrush, VerticalAlignment = VerticalAlignment.Center };
        private readonly TextBlock _meta = new() { Foreground = Muted, FontSize = 11, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 14, 0) };
        private readonly WrapPanel _items = new() { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        private readonly TextBlock _countdown = new() { Foreground = Muted, FontSize = 11, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0) };
        private readonly Button _retry;
        private readonly List<Entry> _entries = new();
        private DispatcherTimer? _timer;
        private int _left;

        public LogInfoBar()
        {
            IsVisible = false;
            Background = Bg; BorderBrush = Line; BorderThickness = new Thickness(1); CornerRadius = new CornerRadius(6);
            Padding = new Thickness(10, 3); Margin = new Thickness(0, 3, 0, 0);
            _retry = new Button { Content = "⟳ " + Lang.T("Reinvia", "Retry", "Erneut senden", "Réessayer"), FontSize = 11, Padding = new Thickness(8, 1), IsVisible = false, Margin = new Thickness(0, 0, 4, 0) };
            ToolTip.SetTip(_retry, Lang.T("Ripete gli invii non riusciti", "Repeats the failed uploads", "Wiederholt die fehlgeschlagenen Uploads", "Répète les envois en échec"));
            _retry.Click += async (_, _) => await RetryAsync();
            var close = new Button { Content = "✕", FontSize = 11, Padding = new Thickness(6, 1), Background = Brushes.Transparent, BorderThickness = new Thickness(0) };
            ToolTip.SetTip(close, Lang.T("Chiudi", "Close", "Schließen", "Fermer"));
            close.Click += (_, _) => Hide();
            var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            right.Children.Add(_countdown); right.Children.Add(_retry); right.Children.Add(close);
            var left = new StackPanel { Orientation = Orientation.Horizontal };
            left.Children.Add(new TextBlock { Text = "✓", Foreground = Good, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) });
            left.Children.Add(_call); left.Children.Add(_meta); left.Children.Add(_items);
            var dock = new DockPanel();
            DockPanel.SetDock(right, Dock.Right);
            dock.Children.Add(right); dock.Children.Add(left);
            Child = dock;
        }

        /// <summary>Neues QSO: Leiste leeren und zeigen.</summary>
        public void Start(string call, string meta)
        {
            StopTimer();
            _entries.Clear(); _items.Children.Clear();
            _call.Text = call; _meta.Text = meta;
            _retry.IsVisible = false; _countdown.Text = "";
            IsVisible = true;
        }

        private Entry AddEntry(string name)
        {
            var e = new Entry { Name = name };
            e.Icon = new TextBlock { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 4, 0) };
            e.Text = new TextBlock { FontSize = 11, Foreground = Muted, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 0, 0) };
            var p = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 16, 0) };
            p.Children.Add(e.Icon);
            p.Children.Add(new TextBlock { Text = name, VerticalAlignment = VerticalAlignment.Center });
            p.Children.Add(e.Text);
            _items.Children.Add(p);
            _entries.Add(e);
            return e;
        }

        private static void Show(Entry e, bool ok, string msg)
        {
            e.Ok = ok; e.Done = true;
            e.Icon.Text = ok ? "✓" : "⚠";
            e.Icon.Foreground = ok ? Good : Bad;
            e.Text.Text = msg;
            e.Text.Foreground = ok ? Muted : Bad;
        }

        /// <summary>Ein Ziel ausführen und anzeigen; true, wenn es geklappt hat.</summary>
        public async Task<bool> RunAsync(string name, Func<Task<(bool ok, string msg)>> job)
        {
            var e = AddEntry(name);
            e.Job = job;
            await ExecAsync(e);
            Update();
            return e.Ok;
        }

        /// <summary>Ein Ziel, das ohne Wiederholung schon fertig ist (z. B. Fehler der ADIF-Datei).</summary>
        public void Report(string name, bool ok, string msg)
        {
            Show(AddEntry(name), ok, msg);
            Update();
        }

        private static async Task ExecAsync(Entry e)
        {
            e.Done = false;
            e.Icon.Text = "…"; e.Icon.Foreground = Muted;
            e.Text.Text = Lang.T("invio…", "sending…", "sende…", "envoi…"); e.Text.Foreground = Muted;
            bool ok; string msg;
            try { (ok, msg) = await e.Job!(); }
            catch (Exception ex) { ok = false; msg = ex.Message.Length > 80 ? ex.Message[..80] : ex.Message; }
            Show(e, ok, msg);
        }

        private async Task RetryAsync()
        {
            StopTimer();
            _retry.IsVisible = false;
            foreach (var e in _entries.Where(x => !x.Ok && x.Job != null).ToList()) await ExecAsync(e);
            Update();
        }

        /// <summary>Alles fertig: alles gut → nach 8 s ausblenden; sonst „Erneut senden“ zeigen und stehen lassen.</summary>
        private void Update()
        {
            if (_entries.Any(e => !e.Done)) return;
            bool allOk = _entries.All(e => e.Ok);
            _retry.IsVisible = _entries.Any(e => !e.Ok && e.Job != null);
            if (!allOk) { _countdown.Text = ""; return; }
            StopTimer();
            _left = 8;
            _countdown.Text = Lang.T($"si chiude tra {_left} s", $"closes in {_left} s", $"schließt in {_left} s", $"se ferme dans {_left} s");
            _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _timer.Tick += (_, _) =>
            {
                if (--_left <= 0) { Hide(); return; }
                _countdown.Text = Lang.T($"si chiude tra {_left} s", $"closes in {_left} s", $"schließt in {_left} s", $"se ferme dans {_left} s");
            };
            _timer.Start();
        }

        /// <summary>Alle Ziele gestartet: Leiste auswerten (auch wenn es keine Ziele gibt).</summary>
        public void Finish() => Update();

        private void StopTimer() { _timer?.Stop(); _timer = null; }

        public void Hide() { StopTimer(); IsVisible = false; }
    }
}
