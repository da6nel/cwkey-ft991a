// CWKey FT-991A Edition (DA6NEL) — Vollbild ohne Titelzeile und Windows-Leiste: F11 oder der Knopf oben rechts.
// Esc bleibt allein für den Sende-Stopp.
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace HfSunSdr.App
{
    public sealed partial class MainWindow
    {
        private Button _fullBtn = null!;
        private TextBlock _fullText = null!;
        private bool _full;
        private WindowState _beforeFull = WindowState.Normal;
        private (double w, double h, PixelPoint pos)? _normalBounds;
        /// <summary>Nur für Bildschirmfotos: Knöpfe wie im Vollbild zeigen.</summary>
        internal bool FullPreview;

        /// <summary>Knopf für beides: im Fenster nur das Symbol, im Vollbild breiter mit „Vollbild beenden“.</summary>
        private Control[] BuildFullButtons()
        {
            _fullText = new TextBlock
            {
                Text = ButtonText.Caps(Lang.T("Esci da schermo intero", "Exit full screen", "Vollbild beenden", "Quitter le plein écran")), FontFamily = Ui.DaMono, FontSize = 11,
                Foreground = Ui.B(Ui.AccentText), Margin = new Thickness(6, 0, 2, 0), VerticalAlignment = VerticalAlignment.Center, IsVisible = false,
            };
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            row.Children.Add(Ui.Icon("maximize", 14)); row.Children.Add(_fullText);
            _fullBtn = new Button { Content = row, Padding = HeadIconPad, FontSize = 11, Classes = { "led" } };
            _fullBtn.Click += (_, _) => ToggleFullScreen();
            PropertyChanged += (_, e) => { if (e.Property == WindowStateProperty) OnWindowState((WindowState)e.OldValue!, (WindowState)e.NewValue!); };
            UpdateFullButtons();
            return new Control[] { _fullBtn };
        }

        private void ToggleFullScreen() => SetFullScreen(!_full);

        private void SetFullScreen(bool on)
        {
            if (on == _full) return;
            if (on)
            {
                // Größe und Platz des Fensters merken: beim Beenden soll es wieder dort stehen
                if (WindowState == WindowState.Normal) _normalBounds = (Width, Height, Position);
                _beforeFull = WindowState == WindowState.Maximized ? WindowState.Maximized : WindowState.Normal;
                // erst „normal“: sonst holt Windows das Vollbild nach dem Minimieren nur in der Größe „maximiert“ zurück
                if (_beforeFull == WindowState.Maximized) WindowState = WindowState.Normal;
                _full = true;
                WindowState = WindowState.FullScreen;
            }
            else
            {
                _full = false;
                WindowState = _beforeFull;
            }
            _s.FullScreen = _full; _dirty = true;
            UpdateFullButtons();
        }

        /// <summary>Beim Start: Vollbild wie beim letzten Mal, auf dem Bildschirm, auf dem CWKey stand.</summary>
        private void RestoreFullScreen()
        {
            if (_s.FullScreen) Dispatcher.UIThread.Post(() => SetFullScreen(true), DispatcherPriority.Background);
        }

        private void OnWindowState(WindowState old, WindowState now)
        {
            if (!_full || now is WindowState.FullScreen or WindowState.Minimized) return;
            // Aus der Windows-Leiste zurückgeholt: wieder Vollbild. Avalonia meldet „normal“ aber auch kurz während des
            // Minimierens. Würde dann auf Vollbild geschaltet, zeichnet das Fenster nach dem Zurückholen nichts mehr neu;
            // deshalb erst nachsehen, ob es wirklich wieder offen ist.
            if (old == WindowState.Minimized) { Dispatcher.UIThread.Post(() => { if (_full && WindowState != WindowState.Minimized) WindowState = WindowState.FullScreen; }); return; }
            // Windows hat das Vollbild selbst beendet (z. B. Win + Pfeil)
            _full = false; _s.FullScreen = false; _dirty = true;
            UpdateFullButtons();
        }

        private void UpdateFullButtons()
        {
            if (_fullBtn == null) return;
            bool f = _full || FullPreview;
            Ui.SetLed(_fullBtn, f);
            bool wide = Bounds.Width / Math.Max(0.5, SafeZoom()) >= 1525;
            _fullText.IsVisible = f && wide;
            // kleiner Bildschirm im Vollbild: Pinnnadel und Deckkraft machen der UTC-Uhr Platz (die Windows-Uhr ist verdeckt)
            _pin.IsVisible = _opacity.IsVisible = !f || wide;
            ToolTip.SetTip(_fullBtn, f
                ? Lang.T("Esci da schermo intero (F11)", "Exit full screen (F11)", "Vollbild beenden (F11)", "Quitter le plein écran (F11)")
                : Lang.T("Schermo intero (F11)", "Full screen (F11)", "Vollbild (F11)", "Plein écran (F11)"));
            Dispatcher.UIThread.Post(FitHeadButtons, DispatcherPriority.Background);
        }

        private double SafeZoom() { try { return Zoom; } catch { return 1; } }

        /// <summary>Fenstergröße für den nächsten Start: im Vollbild die von vorher.</summary>
        private (double w, double h, PixelPoint pos) BoundsToSave()
        {
            if (!_full) return (Width, Height, Position);
            // vorher maximiert oder gleich im Vollbild gestartet: Größe behalten, Platz auf dem Bildschirm von jetzt
            return _normalBounds ?? (_s.WinW, _s.WinH, Position);
        }
    }
}
