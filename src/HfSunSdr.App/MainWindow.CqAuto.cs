// CWKey FT-991A Edition (DA6NEL) — 0.9.3: CQ-Automatik auf F1 (Wunsch von Rien, PA7RA)
// SPDX-License-Identifier: GPL-3.0-or-later
//
// Die Logik steckt in HfSunSdr.Morse.CqRepeat (ohne Oberfläche, Sprache und Funkgerät).
// Hier nur die Anbindung: ↻ im F1-Knopf, Umschalt + F1, grüne Leiste über den Makros, Balken im Knopf,
// und die Stellen, an denen die Automatik aufhört.

using System;
using System.Globalization;
using System.Linq;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Controls.Shapes;
using HfSunSdr.Morse;

namespace HfSunSdr.App
{
    public sealed partial class MainWindow
    {
        private readonly CqRepeat _cq = new();
        private readonly CqListen _cqHeard = new();
        private DateTime _cqDue;
        private int _cqMacro = -1;            // Index des wiederholten Makros (0, 8 oder 16)
        private long _cqFreq;                 // Frequenz beim Start: Abstimmen beendet die Automatik
        private ToggleButton _cqToggle = null!;
        private Border _cqProgress = null!, _cqBar = null!;
        private Grid _cqTrack = null!;
        private TextBlock _cqTitle = null!, _cqText = null!, _cqHelp = null!;
        private Button _cqStop = null!;
        private Path _cqIcon = null!;
        private DateTime _cqBarUntil;

        private static readonly Color CqGreen = Color.FromRgb(0x3F, 0xB9, 0x50);
        private static readonly IBrush CqGreenBrush = new SolidColorBrush(CqGreen);
        private static readonly IBrush CqBg = new SolidColorBrush(Color.FromRgb(0x0F, 0x1F, 0x14));
        private static readonly IBrush CqLine = new SolidColorBrush(Color.FromRgb(0x23, 0x86, 0x36));
        private static readonly IBrush CqAmber = new SolidColorBrush(Color.FromRgb(0xD2, 0x99, 0x22));
        private static readonly IBrush CqAmberBg = new SolidColorBrush(Color.FromRgb(0x21, 0x1A, 0x0B));
        private static readonly IBrush CqAmberLine = new SolidColorBrush(Color.FromRgb(0x9E, 0x6A, 0x03));

        /// <summary>Pfeil im Kreis (↻) als Grafik, damit er in jeder Schrift gleich aussieht.</summary>
        private static Control LoopIcon(IBrush brush, double size = 13, double stroke = 2.2) => new Path
        {
            Data = Geometry.Parse("M21,12 A9,9 0 1 1 18,5.3 M21,3 L21,9 L15,9"),
            Stroke = brush, StrokeThickness = stroke, StrokeLineCap = PenLineCap.Round, StrokeJoin = PenLineJoin.Round,
            Width = size, Height = size, Stretch = Stretch.Uniform,
        };

        /// <summary>Höhe des Wiederholungszeichens: Großbuchstabenhöhe der Makro-Schrift (≈ 0,72 × Schriftgröße).</summary>
        private double CqIconSize => Math.Max(6, Math.Round(Math.Clamp(_s.MacroFontSize, 8, 28) * 0.72));

        /// <summary>F1-Platz: der Makro-Knopf, rechts darin ↻, unten der Balken der Pause.</summary>
        private Control BuildCqSlot(Button f1)
        {
            f1.Padding = new Thickness(12, 11, 26, 7);
            // nur ein kleines Zeichen ohne Kasten: grau = aus, grün = an
            _cqToggle = new ToggleButton
            {
                Width = CqIconSize + 6, Height = CqIconSize + 6, MinWidth = 0, MinHeight = 0, Padding = new Thickness(0), CornerRadius = new CornerRadius(3),
                Background = Brushes.Transparent, BorderThickness = new Thickness(0),
                HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 4, 11, 0),
                HorizontalContentAlignment = HorizontalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center,
                Content = LoopIcon(Ui.B(Ui.Muted), CqIconSize, 1.3),
            };
            // die Standardfarben des Umschalters (blau gefüllt) abschalten
            foreach (var k in new[] { "ToggleButtonBackgroundChecked", "ToggleButtonBackgroundCheckedPointerOver", "ToggleButtonBackgroundCheckedPressed", "ToggleButtonBackgroundPointerOver", "ToggleButtonBackgroundPressed" })
                _cqToggle.Resources[k] = Brushes.Transparent;
            foreach (var k in new[] { "ToggleButtonBorderBrushChecked", "ToggleButtonBorderBrushCheckedPointerOver", "ToggleButtonBorderBrushPointerOver" })
                _cqToggle.Resources[k] = Brushes.Transparent;
            Hint(_cqToggle, Lang.T("CQ automatico: ripete F1 con una pausa d'ascolto (Maiusc + F1). Esc ferma", "CQ automatic: repeats F1 with a listening pause (Shift + F1). Esc stops", "CQ-Automatik: wiederholt F1 mit Hörpause (Umschalt + F1). Esc stoppt", "CQ automatique : répète F1 avec une pause d’écoute (Maj + F1). Échap arrête"));
            _cqToggle.Click += (_, _) => ToggleCq();
            _cqProgress = new Border { Height = 3, Width = 0, HorizontalAlignment = HorizontalAlignment.Left, Background = CqGreenBrush, CornerRadius = new CornerRadius(0, 0, 0, 3) };
            _cqTrack = new Grid { Height = 3, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(12, 0, 12, 3), IsVisible = false, ClipToBounds = true };
            _cqTrack.Children.Add(_cqProgress);
            var slot = new Grid();
            slot.Children.Add(f1);
            slot.Children.Add(_cqToggle);
            slot.Children.Add(_cqTrack);
            _cq.SendRequested += CqSend;
            _cq.Stopped += CqStopped;
            _cq.Changed += UpdateCqLook;
            return slot;
        }

        /// <summary>Grüne Leiste über den Makros: Zähler, Restzeit, Stopp.</summary>
        private Control BuildCqBar()
        {
            _cqTitle = new TextBlock { FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 10, 0) };
            _cqText = new TextBlock { FontFamily = Ui.DaMono, FontSize = 12, Foreground = Ui.B(Ui.Text), VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
            _cqHelp = new TextBlock { FontSize = 11, Foreground = Ui.B(Ui.Muted), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 10, 0), TextTrimming = TextTrimming.CharacterEllipsis };
            _cqStop = new Button { Content = Lang.T("Stop", "Stop", "Stopp", "Stop"), FontSize = 12, FontWeight = FontWeight.SemiBold, Padding = new Thickness(10, 2), Background = Ui.B(Ui.BadFill), Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center };
            _cqStop.Click += (_, _) => { if (_cq.Active) _cq.Stop(CqRepeat.StopReason.User); else HideCqBar(); };
            var icon = _cqIcon = (Path)LoopIcon(CqGreenBrush, 14);
            var dock = new DockPanel { LastChildFill = true };
            DockPanel.SetDock(icon, Dock.Left); DockPanel.SetDock(_cqTitle, Dock.Left);
            DockPanel.SetDock(_cqStop, Dock.Right); DockPanel.SetDock(_cqHelp, Dock.Right);
            dock.Children.AddRange(new Control[] { icon, _cqTitle, _cqStop, _cqHelp, _cqText });
            _cqBar = new Border { Child = dock, CornerRadius = new CornerRadius(6), BorderThickness = new Thickness(1), Padding = new Thickness(10, 4, 6, 4), Margin = new Thickness(0, 6, 0, 0), IsVisible = false };
            return _cqBar;
        }

        /// <summary>Darf F1 der aktuellen Ebene wiederholen?</summary>
        private bool CqAllowedHere => _s.MacroBank == 0 || _s.CqAllBanks;

        private void ToggleCq()
        {
            if (_cq.Active) { _cq.Stop(CqRepeat.StopReason.User); return; }
            StartCq();
        }

        private void StartCq()
        {
            var t = _engine.Tci;
            int idx = _s.MacroBank * 8;
            if (!CqAllowedHere) { Flash(Lang.T("CQ automatico solo al livello 1 (⚙ › Macro)", "CQ automatic only on level 1 (⚙ › Macros)", "CQ-Automatik nur auf Ebene 1 (⚙ › Makros)", "CQ automatique seulement au niveau 1 (⚙ › Macros)"), 5); UpdateCqLook(); return; }
            if (string.IsNullOrWhiteSpace(_s.Macros[idx].Text)) { UpdateCqLook(); return; }
            if (t == null || !t.Ready) { Flash(Lang.T("Radio non collegata", "Radio not connected", "Funkgerät nicht verbunden", "Transceiver non connecté"), 5, error: true); UpdateCqLook(); return; }
            if (_s.AudioOnly) { Flash(Lang.T("Solo audio: CWKey non trasmette", "Audio only: CWKey does not transmit", "Nur Audio: CWKey sendet nicht", "Audio seul : CWKey n’émet pas"), 5); UpdateCqLook(); return; }
            _cqMacro = idx;
            _cqFreq = t.FreqA;
            _cqHeard.Clear();
            _cq.Pause = TimeSpan.FromSeconds(Math.Clamp(_s.CqPauseS, 2, 60));
            _cq.MaxCalls = Math.Clamp(_s.CqMaxCalls, 1, 99);
            _cq.MaxTime = TimeSpan.FromMinutes(Math.Clamp(_s.CqMaxMin, 1, 60));
            _cq.StopOnAnswer = _s.CqStopOnAnswer;
            _cq.Start(DateTime.UtcNow);
        }

        /// <summary>Vom Baustein: jetzt den Ruf senden.</summary>
        private void CqSend()
        {
            var t = _engine.Tci;
            if (t == null || !t.Ready) { _cq.Stop(CqRepeat.StopReason.TxFailed); return; }
            _cqSending = true;
            try { SendMacro(_cqMacro); } finally { _cqSending = false; }
        }
        private bool _cqSending;

        /// <summary>Ein anderes Makro oder Text: Automatik beenden (nicht beim eigenen Ruf).</summary>
        private void CqOtherSend(int macro)
        {
            if (_cq.Active && !_cqSending && macro != _cqMacro) _cq.Stop(CqRepeat.StopReason.OtherMacro);
        }

        /// <summary>Senden ist zu Ende (aus EndTx).</summary>
        private void CqTxEnded()
        {
            if (!_cq.Active) return;
            _cqHeard.Clear();
            _cqDue = DateTime.UtcNow;
            _cq.TxFinished(DateTime.UtcNow);
        }

        /// <summary>Neuer dekodierter Text (aus Tick).</summary>
        private void CqHeardText(string text)
        {
            if (_cq.Current == CqRepeat.Phase.Waiting) _cqHeard.Add(text, DateTime.UtcNow);
        }

        private string CqWithoutOwn(string text) => _s.MyCall.Length < 3 ? text
            : string.Join(" ", text.Split(new[] { ' ', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries).Where(w => !Near(w, _s.MyCall))) + " ";

        /// <summary>Alle 120 ms: nächster Ruf, Antwort, Abstimmen, Anzeige.</summary>
        private void CqTick()
        {
            var now = DateTime.UtcNow;
            if (_cq.Active)
            {
                var t = _engine.Tci;
                if (t?.Ready == true && _cqFreq > 0 && Math.Abs(t.FreqA - _cqFreq) > 100) { _cq.Stop(CqRepeat.StopReason.Tuned); return; }
                if (_cq.Current == CqRepeat.Phase.Waiting)
                {
                    // Ivans Regeln (CqListen): nur fertige Wörter zählen, das letzte erst nach 2,5 s Ruhe und leerer grauer Vorschau
                    var cty = _engine.Cty;
                    bool pending = _engine.DeepActive && !string.IsNullOrWhiteSpace(_rxPending.Text);
                    bool finished = _cqHeard.Finished(now, pending);
                    // das eigene, beim Senden mitgelesene Rufzeichen (auch verlesen, z. B. DA6NED) ist keine Antwort
                    void Check(bool done) => _cq.Heard(_cqHeard.Complete(now, pending), now, text => cty == null ? null : CqListen.Answer(CqWithoutOwn(text), _engine.Calls, done,
                        c => !Near(c, _s.MyCall) && cty.Check(c).Valid, _s.Expand(_s.Macros[_cqMacro].Text).Replace("|", "").Replace(">", "").Replace("<", "")));
                    Check(finished);
                    if (!_cq.Active) return;
                    // es kommt noch Text an: der nächste Ruf wartet, höchstens 10 s über die Pause hinaus
                    if (_cq.PauseLeft(now) > TimeSpan.Zero) _cqDue = now;
                    if (_cq.StopOnAnswer && _cqHeard.Hold(now, pending, now - _cqDue)) { UpdateCqLook(); return; }
                    // Letzte Prüfung vor dem nächsten Ruf: Ein fertig gelesenes Rufzeichen genügt jetzt, auch wenn die Station noch sendet
                    if (_cq.PauseLeft(now) == TimeSpan.Zero) { Check(true); if (!_cq.Active) return; }
                }
                _cq.Tick(now);
                UpdateCqLook();
            }
            else if (_cqBar.IsVisible && now > _cqBarUntil) HideCqBar();
        }

        private void CqStopped(CqRepeat.StopReason r)
        {
            // laufenden Ruf nur bei Esc/Stopp, Abstimmen oder SWR abbrechen; bei anderem Makro oder Tippen geht das Neue hinaus
            bool cut = r is CqRepeat.StopReason.User or CqRepeat.StopReason.Tuned or CqRepeat.StopReason.Swr;
            if (cut && _txPlan.Length > 0) StopTxOnly();
            if (r == CqRepeat.StopReason.Answer)
            {
                _call.Text = _cq.AnswerCall;
                _chipsDirty = true;
                ShowCqBar(Lang.T("CQ automatico finito", "CQ automatic ended", "CQ-Automatik beendet", "CQ automatique terminé"),
                    Lang.T($"dopo la {_cq.Calls}ª chiamata: risposta di {_cq.AnswerCall}", $"after call {_cq.Calls}: answer from {_cq.AnswerCall}", $"nach dem {_cq.Calls}. Ruf: Antwort von {_cq.AnswerCall}", $"après l’appel {_cq.Calls} : réponse de {_cq.AnswerCall}"),
                    Lang.T("il nominativo è nella casella", "the callsign is in the box", "Rufzeichen steht im Feld", "l’indicatif est dans le champ"), amber: true, seconds: 20);
            }
            else
            {
                string why = r switch
                {
                    CqRepeat.StopReason.MaxCalls => Lang.T($"{_cq.Calls} chiamate fatte", $"{_cq.Calls} calls made", $"{_cq.Calls} Rufe gesendet", $"{_cq.Calls} appels effectués"),
                    CqRepeat.StopReason.MaxTime => Lang.T("tempo massimo raggiunto", "maximum time reached", "Höchstdauer erreicht", "durée maximale atteinte"),
                    CqRepeat.StopReason.Typing => Lang.T("testo digitato", "text typed", "Text getippt", "texte saisi"),
                    CqRepeat.StopReason.OtherMacro => Lang.T("altra macro", "other macro", "anderes Makro", "autre macro"),
                    CqRepeat.StopReason.Logged => Lang.T("QSO registrato", "QSO logged", "QSO geloggt", "QSO enregistré"),
                    CqRepeat.StopReason.Tuned => Lang.T("frequenza cambiata", "frequency changed", "Frequenz verstellt", "fréquence changée"),
                    CqRepeat.StopReason.BandChanged => Lang.T("banda cambiata", "band changed", "Band gewechselt", "bande changée"),
                    CqRepeat.StopReason.Swr => "SWR",
                    CqRepeat.StopReason.TxFailed => Lang.T("radio non collegata", "radio not connected", "Funkgerät nicht verbunden", "transceiver non connecté"),
                    _ => Lang.T("fermato", "stopped", "gestoppt", "arrêté"),
                };
                HideCqBar();
                Flash(Lang.T($"CQ automatico finito: {why}", $"CQ automatic ended: {why}", $"CQ-Automatik beendet: {why}", $"CQ automatique terminé : {why}"), 6);
            }
            UpdateCqLook();
        }

        /// <summary>Nur den Sender anhalten (ohne die Automatik erneut zu stoppen).</summary>
        private void StopTxOnly() { _txSeq?.Cancel(); _ = _engine.Tci?.StopCwAsync(); EndTx(); }

        private void ShowCqBar(string title, string text, string help, bool amber, double seconds)
        {
            _cqTitle.Text = title;
            _cqTitle.Foreground = amber ? CqAmber : CqGreenBrush;
            _cqIcon.Stroke = amber ? CqAmber : CqGreenBrush;
            _cqText.Text = text;
            _cqHelp.Text = help;
            _cqBar.Background = amber ? CqAmberBg : CqBg;
            _cqBar.BorderBrush = amber ? CqAmberLine : CqLine;
            _cqStop.Content = amber ? "✕" : Lang.T("Stop", "Stop", "Stopp", "Stop");
            _cqStop.Background = amber ? Ui.B(Ui.Btn) : Ui.B(Ui.BadFill);
            _cqBar.IsVisible = true;
            _cqBarUntil = seconds > 0 ? DateTime.UtcNow.AddSeconds(seconds) : DateTime.MaxValue;
        }

        private void HideCqBar() { if (_cqBar != null) _cqBar.IsVisible = false; }

        /// <summary>Knopf, Balken und Leiste dem Zustand anpassen.</summary>
        private void UpdateCqLook()
        {
            if (_cqToggle == null) return;
            var now = DateTime.UtcNow;
            bool on = _cq.Active;
            _cqToggle.IsChecked = on;
            _cqToggle.IsVisible = CqAllowedHere;
            UpdatePenLook();   // Platz für Stift und ↻ in F1 anpassen
            // so hoch wie die Großbuchstaben der Makro-Schrift (wächst mit Schrift und Zoom), dünner Strich
            _cqToggle.Width = _cqToggle.Height = CqIconSize + 6;
            _cqToggle.Content = LoopIcon(on ? CqGreenBrush : Ui.B(Ui.Muted), CqIconSize, 1.3);
            var f1 = _macroButtons[0];
            if (on)
            {
                f1.BorderBrush = CqGreenBrush; f1.BorderThickness = new Thickness(1.5);
                f1.Background = CqBg;
            }
            else if (_activeMacro != 0) { f1.BorderBrush = Ui.B(Ui.BtnEdge); f1.ClearValue(Button.BorderThicknessProperty); f1.Background = MacroBg; }
            else f1.Background = MacroBg;
            Ui.SetLed(f1, on || _activeMacro == 0);
            _cqTrack.IsVisible = on && _cq.Current == CqRepeat.Phase.Waiting;
            if (_cqTrack.IsVisible) _cqProgress.Width = Math.Max(0, _cqTrack.Bounds.Width) * _cq.PauseProgress(now);
            if (!on) return;
            int left = _cq.CallsLeft;
            int min = (int)Math.Ceiling(_cq.TimeLeft(now).TotalMinutes);
            string rest = Lang.T($"ancora {left} chiamate / {min} min", $"{left} calls / {min} min left", $"noch {left} Rufe / {min} min", $"encore {left} appels / {min} min");
            string text = _cq.Current == CqRepeat.Phase.Waiting
                ? Lang.T($"{_cq.Calls}ª chiamata · prossima tra {Math.Ceiling(_cq.PauseLeft(now).TotalSeconds):0} s · {rest}", $"call {_cq.Calls} · next in {Math.Ceiling(_cq.PauseLeft(now).TotalSeconds):0} s · {rest}", $"{_cq.Calls}. Ruf · nächster in {Math.Ceiling(_cq.PauseLeft(now).TotalSeconds):0} s · {rest}", $"appel {_cq.Calls} · prochain dans {Math.Ceiling(_cq.PauseLeft(now).TotalSeconds):0} s · {rest}")
                : Lang.T($"{_cq.Calls}ª chiamata in trasmissione · {rest}", $"sending call {_cq.Calls} · {rest}", $"{_cq.Calls}. Ruf wird gesendet · {rest}", $"appel {_cq.Calls} en cours · {rest}");
            ShowCqBar(Lang.T("CQ automatico", "CQ automatic", "CQ-Automatik", "CQ automatique"), text,
                Lang.T("Esc, testo, altra macro o sintonia ferma", "Esc, typing, other macro or tuning stops", "Esc, Tippen, anderes Makro oder Abstimmen stoppt", "Échap, saisie, autre macro ou accord arrête"), amber: false, seconds: 0);
        }
    }
}
