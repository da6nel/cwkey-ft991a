// CWKey FT-991A Edition (DA6NEL) — Einstellungen der Seite „Anzeige“ sofort zeigen, Hauptfenster abdunkeln, Update-Leiste
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;

namespace HfSunSdr.App
{
    public sealed partial class MainWindow
    {
        // ================================================================ Anzeige sofort

        private void ApplyHeadLook()
        {
            ApplyFreqLook((FreqLook)Math.Clamp(_s.FreqLook, 0, 3));
            var look = (MeterLook)Math.Clamp(_s.MeterLook, 0, 3);
            if (_sMeter.Look != look) _sMeter.Look = look;
            if ((_settingsHost.Child as SettingsPanel)?.MeterPreview is { } demo && demo.Look != look) demo.Look = look;
        }

        /// <summary>Alles von ⚙ › Anzeige übernehmen, ohne die übrigen Einstellungen anzufassen.</summary>
        private void ApplyView()
        {
            _wf.Intensity = _s.Intensity;
            _wf.White = _s.WaterfallWhite; _white.Value = _s.WaterfallWhite;
            _wf.InvalidateVisual();
            ApplyZoom();
            ApplyHeadLook();
            ApplyLook();
            ToolTip.SetServiceEnabled(this, _s.TooltipsOn);
            FitWidth();
            PostFitHead();
        }

        // ================================================================ Abdunkeln

        private Border _dim = null!;
        private static readonly IBrush DimDark = new SolidColorBrush(Color.FromArgb(0xBF, 0, 0, 0));
        private int _contestLogs;
        /// <summary>Offene Fenster, hinter denen das Hauptfenster dunkel ist (DX-Alarm, WWA-Liste, Aufnahme öffnen).</summary>
        private readonly System.Collections.Generic.List<Window> _dimWindows = new();

        /// <summary>Hauptfenster abdunkeln, solange dieses Fenster offen ist; Esc stoppt auch dort das Senden.</summary>
        private void DimFor(Window w)
        {
            EscStopsTx(w);
            _dimWindows.Add(w); UpdateDim();
            w.Closed += (_, _) => { _dimWindows.Remove(w); UpdateDim(); };
        }

        private Border BuildDim()
        {
            _dim = new Border { Background = DimDark, IsVisible = false };
            _dim.PointerPressed += (_, _) =>
            {
                Window? front = _logbook ?? (_dimWindows.Count > 0 ? _dimWindows[^1] : null);
                if (_settingsHost.IsVisible || front == null) return;
                if (front.WindowState == WindowState.Minimized) front.WindowState = WindowState.Normal;
                front.Activate();
            };
            _settingsHost.PropertyChanged += (_, e) =>
            {
                if (e.Property == IsVisibleProperty) UpdateDim();
                else if (e.Property == Border.ChildProperty)
                {
                    if (e.OldValue is SettingsPanel old && old.Revert()) ApplyView();
                    UpdateDim();
                }
            };
            return _dim;
        }

        /// <summary>
        /// Dunkel bei offenen Einstellungen, Logbuch, Contest-Logbuch, DX-Alarm, WWA-Liste und „Aufnahme öffnen“. Auf der Seite „Anzeige“ bleibt es hell, damit die
        /// Änderungen gleich richtig zu sehen sind; anklicken lässt sich das Hauptfenster auch dann nicht.
        /// </summary>
        private void UpdateDim()
        {
            if (_dim == null) return;
            bool set = _settingsHost.IsVisible;
            _dim.IsVisible = set || _logbook != null || _contestLogs > 0 || _dimWindows.Count > 0;
            _dim.Background = set && (_settingsHost.Child as SettingsPanel)?.CurrentPage == "view" ? Brushes.Transparent : DimDark;
            ToolTip.SetTip(_dim, set
                ? Lang.T("Impostazioni aperte: chiudi con ✕, Annulla o Salva", "Settings are open: close with ✕, Cancel or Save", "Einstellungen offen: schließen mit ✕, Abbrechen oder Speichern", "Les réglages sont ouverts : fermer avec ✕, Annuler ou Enregistrer")
                : _logbook == null && _contestLogs == 0 ? Lang.T("Un'altra finestra è aperta: chiudila per continuare qui", "Another window is open: close it to continue here", "Ein weiteres Fenster ist offen: schließen, um hier weiterzuarbeiten", "Une autre fenêtre est ouverte : la fermer pour continuer ici")
                : Lang.T("Il log è aperto: chiudilo per continuare qui", "The logbook is open: close it to continue here", "Das Logbuch ist offen: schließen, um hier weiterzuarbeiten", "Le carnet est ouvert : le fermer pour continuer ici"));
        }

        private async Task OpenContestLog()
        {
            EnsureContest();
            var w = new ContestLogWindow(_s, _contest!);
            EscStopsTx(w);
            _contestLogs++; UpdateDim();
            try { await w.ShowDialog(this); }
            finally { _contestLogs--; UpdateDim(); }
            EnsureContest();
        }

        /// <summary>Esc hält auch dann das Senden an, wenn ein Logbuch-Fenster vorn ist.</summary>
        private void EscStopsTx(Window w) => w.AddHandler(KeyDownEvent, (_, e) =>
        {
            if (e.Key != Key.Escape || !(_cq.Active || _txSeq != null || _txPlan.Length > 0 || _engine.Tci?.Trx == true)) return;
            StopTx(); e.Handled = true;
        }, RoutingStrategies.Tunnel);

        // ================================================================ Update

        private Border _updateBar = null!;
        private TextBlock _updateText = null!, _updateHint = null!;

        private Button BuildUpdateButton()
        {
            var b = new Button { Content = Ui.Icon("download", 14), Padding = HeadIconPad, FontSize = 11, Classes = { "led" }, IsVisible = false };
            Ui.SetLed(b, true);
            b.Click += (_, _) => ShowUpdateBar(true);
            return b;
        }

        /// <summary>Leiste ganz oben: neue Version, Herunterladen mit einem Klick, Neuerungen, Später.</summary>
        private Control BuildUpdateBar()
        {
            var name = new Border
            {
                Child = new TextBlock { Text = "UPDATE", FontSize = 11, FontFamily = Ui.DaMono, LetterSpacing = 1, Foreground = Brushes.White, FontWeight = FontWeight.Bold, VerticalAlignment = VerticalAlignment.Center },
                Background = Ui.B(Ui.GoodFill), CornerRadius = new CornerRadius(4), Padding = new Thickness(7, 2), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0),
            };
            _updateText = new TextBlock { FontSize = 13, FontWeight = FontWeight.SemiBold, Foreground = Ui.B(Ui.Good), VerticalAlignment = VerticalAlignment.Center };
            _updateHint = new TextBlock { FontSize = 12, Foreground = Ui.B(Ui.Muted), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 10, 0), TextTrimming = TextTrimming.CharacterEllipsis };
            var get = new Button { Content = Lang.T("Scarica", "Download", "Herunterladen", "Télécharger"), Padding = new Thickness(14, 5), FontSize = 12, FontWeight = FontWeight.SemiBold, Background = Ui.B(Ui.GoodFill), Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center };
            get.Click += (_, _) =>
            {
                if (_updateInfo == null) return;
                CreditsWindow.Open(this, _updateInfo.DownloadUrl);
                _updateHint.Text = _updateInfo.FileName.Length > 0
                    ? Lang.T("Il download parte nel browser. Poi chiudi CWKey e apri il file", "The download starts in your browser. Then close CWKey and open the file", "Der Download startet im Browser. Danach CWKey schließen und die Datei öffnen", "Le téléchargement démarre dans le navigateur. Ensuite, fermer CWKey et ouvrir le fichier")
                    : Lang.T("La pagina di download si apre nel browser", "The download page opens in your browser", "Die Download-Seite öffnet sich im Browser", "La page de téléchargement s’ouvre dans le navigateur");
            };
            var news = new Button { Content = Lang.T("Novità ›", "What's new ›", "Was ist neu? ›", "Nouveautés ›"), Padding = new Thickness(10, 8, 10, 3), FontSize = 11, VerticalAlignment = VerticalAlignment.Center, Classes = { "led" } };
            news.Click += (_, _) => { if (_updateInfo != null) CreditsWindow.Open(this, _updateInfo.PageUrl); };
            var later = new Button { Content = "✕", Padding = new Thickness(8, 4), FontSize = 11, Background = Brushes.Transparent, BorderThickness = new Thickness(0), Foreground = Ui.B(Ui.Muted), VerticalAlignment = VerticalAlignment.Center };
            ToolTip.SetTip(later, Lang.T("Più tardi: resta il tasto acceso in alto a destra", "Later: the lit button at the top right remains", "Später: oben rechts bleibt der leuchtende Knopf", "Plus tard : le bouton allumé reste en haut à droite"));
            later.Click += (_, _) => ShowUpdateBar(false);
            var right = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
            right.Children.Add(get); right.Children.Add(news); right.Children.Add(later);
            var dock = new DockPanel();
            DockPanel.SetDock(name, Dock.Left); DockPanel.SetDock(right, Dock.Right); DockPanel.SetDock(_updateText, Dock.Left);
            dock.Children.Add(name); dock.Children.Add(right); dock.Children.Add(_updateText); dock.Children.Add(_updateHint);
            return _updateBar = new Border
            {
                Child = dock, Margin = new Thickness(6, 2, 6, 2), Padding = new Thickness(6, 4), CornerRadius = new CornerRadius(7),
                Background = Ui.B(Ui.Box), BorderBrush = Ui.B(Ui.Good), BorderThickness = new Thickness(1), IsVisible = false,
            };
        }

        /// <summary>Leiste zeigen; nach „Später“ bleibt der Knopf oben rechts, der sie wieder öffnet.</summary>
        private void ShowUpdateBar(bool open)
        {
            if (_updateInfo is not { } u) return;
            string v = u.Version.ToString(3), mine = CreditsWindow.AppVersion.ToString(3);
            _updateText.Text = Lang.T($"{HfSunSdr.Brand.Name} {v} è disponibile", $"{HfSunSdr.Brand.Name} {v} is available", $"{HfSunSdr.Brand.Name} {v} ist da", $"{HfSunSdr.Brand.Name} {v} est disponible");
            _updateHint.Text = Lang.T($"Hai la {mine}. Impostazioni e log restano", $"You have {mine}. Settings and logbook are kept", $"Du hast {mine}. Einstellungen und Logbuch bleiben erhalten", $"Vous avez la {mine}. Réglages et carnet sont conservés");
            ToolTip.SetTip(_update, _updateText.Text);
            _updateBar.IsVisible = open;
            _update.IsVisible = !open;
            PostFitHead();
        }
    }
}
