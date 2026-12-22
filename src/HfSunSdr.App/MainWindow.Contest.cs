// CWKey FT-991A Edition (DA6NEL) — 0.8: Makro-Ebenen 1 · 2 · 3, Contest-Leiste, Contest-Log mit laufender Nummer
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Globalization;
using System.IO;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using HfSunSdr.Logging;
using HfSunSdr.Settings;

namespace HfSunSdr.App
{
    public sealed partial class MainWindow
    {
        private readonly Button[] _bankButtons = new Button[AppSettings.BankCount];
        private Border _contestBar = null!;
        private TextBlock _cTitle = null!, _cExch = null!, _cCount = null!;
        private NumericUpDown _cNr = null!;
        private ContestLog? _contest;
        private bool _cNrUpdating;

        private static Color BankColor(int bank) => bank switch
        {
            1 => Color.FromRgb(0x3F, 0xB9, 0x50),
            2 => Color.FromRgb(0xA3, 0x71, 0xF7),
            _ => Ui.Accent,
        };

        private static string BankName(int bank) => bank switch
        {
            1 => Lang.T("Livello 2 · Ragchew", "Level 2 · Ragchew", "Ebene 2 · Ragchew", "Niveau 2 · Bavardage"),
            2 => Lang.T("Livello 3 · Contest", "Level 3 · Contest", "Ebene 3 · Contest", "Niveau 3 · Contest"),
            _ => Lang.T("Livello 1 · Standard", "Level 1 · Standard", "Ebene 1 · Standard", "Niveau 1 · Standard"),
        };

        // ================================================================ Ebenen-Wahl

        /// <summary>Drei kleine Ziffern übereinander links neben F1: wechseln die Makro-Ebene (auch Strg + 1/2/3).</summary>
        private Control BuildBankSelector()
        {
            var p = new StackPanel { Spacing = 1, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 6, 4, 0) };
            for (int i = 0; i < AppSettings.BankCount; i++)
            {
                int bank = i;
                var b = new Button
                {
                    Content = (i + 1).ToString(CultureInfo.InvariantCulture), FontSize = 9, FontWeight = FontWeight.SemiBold, Width = 20, Height = 13, MinHeight = 0, MinWidth = 0,
                    Padding = new Thickness(0), HorizontalContentAlignment = HorizontalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center,
                    CornerRadius = new CornerRadius(3), BorderThickness = new Thickness(1),
                };
                b.Click += (_, _) => SetBank(bank);
                Hint(b, BankName(bank) + " · " + Lang.T($"Ctrl + {i + 1}", $"Ctrl + {i + 1}", $"Strg + {i + 1}", $"Ctrl + {i + 1}"));
                _bankButtons[i] = b;
                p.Children.Add(b);
            }
            return p;
        }

        private void UpdateBankSelector()
        {
            for (int i = 0; i < _bankButtons.Length; i++)
            {
                var b = _bankButtons[i];
                if (b == null) continue;
                bool on = i == _s.MacroBank;
                b.Background = on ? Ui.B(Ui.Btn) : Brushes.Transparent;
                b.BorderBrush = on ? new SolidColorBrush(BankColor(i)) : Brushes.Transparent;
                b.Foreground = on ? Ui.B(Ui.Text) : new SolidColorBrush(Color.FromRgb(0x6E, 0x76, 0x81));
            }
            if (_macroTitle != null) _macroTitle.Text = Lang.T("MACRO · LIVELLO ", "MACROS · LEVEL ", "MAKROS · EBENE ", "MACROS · NIVEAU ") + (_s.MacroBank + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);
            if (_contestBar != null) { _contestBar.IsVisible = _s.ContestMode; UpdateContestBar(); }
            if (_contestKeys != null) _contestKeys.IsVisible = _s.ContestMode;
            _assist?.SetContestMode(_s.ContestMode);
        }

        private void SetBank(int bank)
        {
            bank = Math.Clamp(bank, 0, AppSettings.BankCount - 1);
            if (bank == _s.MacroBank) return;
            _s.MacroBank = bank;
            _dirty = true;
            RefreshMacros();
            if (_s.ContestMode) EnsureContest();
            _assistCall = "";   // Assistent neu füllen (Contest: Austausch, doppelt)
            _callLookupAt = DateTime.UtcNow;
            Flash(BankName(bank), 2);
        }

        // ================================================================ Contest-Leiste

        private Control BuildContestBar()
        {
            _cTitle = new TextBlock { FontSize = 12, Foreground = Ui.B(Ui.Text), VerticalAlignment = VerticalAlignment.Center };
            _cExch = new TextBlock { FontFamily = Ui.DaMono, FontSize = 13, Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center };
            _cCount = new TextBlock { FontSize = 12, Foreground = Ui.B(Ui.Muted), VerticalAlignment = VerticalAlignment.Center };
            _cNr = new NumericUpDown { Minimum = 1, Maximum = 99999, Increment = 1, FormatString = "0", Width = 64, MinWidth = 64, MinHeight = 24, Padding = new Thickness(4, 0), ShowButtonSpinner = false, FontFamily = Ui.DaMono, HorizontalContentAlignment = HorizontalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            _cNr.ValueChanged += (_, _) =>
            {
                if (_cNrUpdating) return;
                _s.ContestNr = (int)(_cNr.Value ?? 1); _dirty = true; UpdateContestBar();
            };
            Hint(_cNr, Lang.T("Prossimo numero progressivo: si cambia a mano (rotella, frecce) e sale da solo a ogni QSO registrato", "Next serial number: change it by hand (wheel, arrows); it goes up by itself with every logged QSO", "Nächste laufende Nummer: von Hand änderbar (Mausrad, Pfeiltasten), steigt mit jedem geloggten QSO von selbst", "Prochain numéro de série : modifiable à la main (molette, flèches) ; il augmente de lui-même à chaque QSO enregistré"));
            var log = new Button { Content = Lang.T("Log del contest", "Contest logbook", "Contest-Logbuch", "Carnet de contest"), FontSize = 11, Padding = new Thickness(9, 2), MinHeight = 0 };
            log.Click += async (_, _) => { EnsureContest(); await new ContestLogWindow(_s, _contest!).ShowDialog(this); EnsureContest(); };
            var label = new TextBlock { Text = "CONTEST", FontWeight = FontWeight.Bold, FontSize = 11, LetterSpacing = 1, Foreground = new SolidColorBrush(Color.FromRgb(0xD2, 0xA8, 0xFF)), VerticalAlignment = VerticalAlignment.Center };
            TextBlock L(string t) => new() { Text = t, FontSize = 12, Foreground = Ui.B(Ui.Muted), VerticalAlignment = VerticalAlignment.Center };
            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
            row.Children.AddRange(new Control[] { label, _cTitle, L(Lang.T("Prossimo n.", "Next no.", "Nächste Nr.", "Prochain n°")), _cNr, L(Lang.T("Scambio", "Exchange", "Austausch", "Échange")), _cExch, _cCount });
            var dock = new DockPanel();
            DockPanel.SetDock(log, Dock.Right);
            dock.Children.Add(log); dock.Children.Add(row);
            _contestBar = new Border
            {
                Child = dock, Background = new SolidColorBrush(Color.FromRgb(0x1C, 0x15, 0x30)), BorderBrush = new SolidColorBrush(Color.FromRgb(0x89, 0x57, 0xE5)),
                BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(7), Padding = new Thickness(12, 4), Margin = new Thickness(0, 6, 0, 0), IsVisible = _s.ContestMode,
            };
            if (_s.ContestMode) EnsureContest();
            return _contestBar;
        }

        private void UpdateContestBar()
        {
            if (_contestBar == null || !_contestBar.IsVisible) return;
            _cTitle.Text = string.IsNullOrWhiteSpace(_s.ContestTitle) ? _s.ContestId : _s.ContestTitle;
            _cNrUpdating = true;
            if ((int)(_cNr.Value ?? 0) != _s.ContestNr) _cNr.Value = _s.ContestNr;
            _cNrUpdating = false;
            _cNr.IsEnabled = _s.ExchNr;
            _cExch.Text = "5NN " + string.Join(' ', _s.ExchangeParts(cut: true));
            int n = _contest?.Qsos.Count ?? 0;
            _cCount.Text = Lang.T($"Log: {n} QSO", $"Log: {n} QSOs", $"Log: {n} QSOs", $"Carnet : {n} QSO") + (_contest != null && n > 0 ? Lang.T($" · {_contest.RatePerHour(DateTime.UtcNow)}/h", $" · {_contest.RatePerHour(DateTime.UtcNow)}/h", $" · {_contest.RatePerHour(DateTime.UtcNow)}/h", $" · {_contest.RatePerHour(DateTime.UtcNow)}/h") : "");
        }

        /// <summary>Contest-Datei öffnen oder neu anlegen (Dokumente › CWKey › Contest › KENNUNG_Datum.adi).</summary>
        private void EnsureContest()
        {
            if (string.IsNullOrWhiteSpace(_s.ContestFile))
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), HfSunSdr.Brand.DocsFolder, "Contest");
                string id = string.IsNullOrWhiteSpace(_s.ContestId) ? "CONTEST" : _s.ContestId;
                foreach (char c in Path.GetInvalidFileNameChars()) id = id.Replace(c, '_');
                _s.ContestFile = Path.Combine(dir, $"{id}_{DateTime.UtcNow:yyyy-MM-dd_HHmm}.adi");
                _dirty = true;
            }
            if (_contest == null || _contest.Path != _s.ContestFile) _contest = ContestLog.Load(_s.ContestFile);
            UpdateContestBar();
        }

        /// <summary>Contest-QSO speichern, Nummer weiterzählen; fürs normale Log Nummer und Austausch in q eintragen.</summary>
        private void LogContest(Qso q)
        {
            EnsureContest();
            int nr = _s.ContestNr;
            string sent = string.Join(' ', _s.ExchangeParts(cut: false));
            string rcvd = (_assist.OpName.Text ?? "").Trim().ToUpperInvariant();
            long hz = q.TxFrequencyHz > 0 ? q.TxFrequencyHz : q.FrequencyHz;
            var cq = new ContestQso(q.EndUtc, hz, q.Call, q.RstSent, sent, q.RstRcvd, rcvd, _s.ExchNr ? nr : 0);
            bool dupe = _contest!.IsDupe(q.Call, hz);
            try { _contest.Add(cq, _s.MyCall, _s.ContestId); }
            catch (Exception ex) { Flash(Lang.T("Log contest: ", "Contest log: ", "Contest-Log: ", "Carnet de contest : ") + ex.Message, 8, error: true); return; }
            if (_s.ExchNr) _s.ContestNr = nr + 1;
            _dirty = true;
            q.SerialSent = _s.ExchNr ? nr.ToString(CultureInfo.InvariantCulture) : "";
            q.Name = "";
            q.Qth = "";
            q.Comment = $"{_s.ContestId} {sent} / {rcvd}".Trim();
            AddRecent(q, new[] { (Lang.T("Contest", "Contest", "Contest", "Contest"), true) });
            Flash(Lang.T($"Contest: {q.Call} registrato con n. {nr}", $"Contest: {q.Call} logged with no. {nr}", $"Contest: {q.Call} geloggt mit Nr. {nr}", $"Contest : {q.Call} enregistré avec le n° {nr}") + (dupe ? Lang.T(" (doppio)", " (dupe)", " (doppelt)", " (doublon)") : ""), 5, error: dupe);
            UpdateContestBar();
        }

        // ================================================================ F9 / F10 in Ebene 3

        private Control BuildContestKeys()
        {
            // gleicher Frontplatten-Stil wie F1–F8 (erhaben, LED-Strich oben, F-Kürzel in der Farbe der Ebene, DA6NEL Mono fett)
            Button Key(string key, string text, IBrush textBrush, string? ledClass)
            {
                var accent = BankColor(2);
                var fk = new Border
                {
                    Child = new TextBlock { Text = key, FontFamily = Ui.DaMono, FontSize = 11, Foreground = new SolidColorBrush(accent) },
                    BorderBrush = new SolidColorBrush(Color.FromArgb(0x90, accent.R, accent.G, accent.B)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(3),
                    Background = Brushes.Transparent, Padding = new Thickness(4, 0), Margin = new Thickness(0, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center,
                };
                var row = new DockPanel();
                DockPanel.SetDock(fk, Dock.Left);
                row.Children.Add(fk);
                row.Children.Add(new TextBlock { Text = text, FontFamily = Ui.DaMono, FontWeight = FontWeight.Bold, LetterSpacing = 0.3, Foreground = textBrush, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center });
                var b = new Button
                {
                    Content = row, Width = 168, Padding = new Thickness(12, 11, 12, 7), FontSize = 12, Margin = new Thickness(4, 0), HorizontalContentAlignment = HorizontalAlignment.Left,
                    Background = MacroBg, BorderBrush = Ui.B(Ui.BtnEdge), CornerRadius = new CornerRadius(6), Classes = { "led" },
                };
                if (ledClass != null) b.Classes.Add(ledClass);
                return b;
            }
            var plus = _contestPlus = Key("F9", "LOG QSO +", Ui.B(Ui.LogText), "green");
            var del = Key("F10", Lang.T("SCARTA", "DISCARD", "VERWERFEN", "REJETER"), Brushes.White, null);
            plus.Click += (_, _) => ContestLogNext();
            del.Click += (_, _) => ContestDiscard();
            Hint(plus, Lang.T("F9: registra il QSO nel log del contest, il numero sale e i campi si svuotano per il prossimo QSO", "F9: logs the QSO in the contest log, the number goes up and the fields are cleared for the next QSO", "F9: QSO ins Contest-Logbuch, Nummer zählt weiter, Felder werden fürs nächste QSO geleert", "F9 : enregistre le QSO dans le carnet de contest, le numéro augmente et les champs se vident pour le QSO suivant"));
            Hint(del, Lang.T("F10: QSO non riuscito – niente nel log, campi vuoti, il numero resta per la prossima stazione", "F10: QSO not completed – nothing logged, fields cleared, the number stays for the next station", "F10: QSO nicht zustande gekommen – nichts geloggt, Felder geleert, die Nummer bleibt für die nächste Station", "F10 : QSO non abouti – rien n’est enregistré, les champs se vident, le numéro reste pour la station suivante"));
            _contestKeys = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 6, -4, 0), IsVisible = _s.ContestMode };
            _contestKeys.Children.AddRange(new Control[] { plus, del });
            return _contestKeys;
        }
        private StackPanel? _contestKeys;
        private Button? _contestPlus;

        /// <summary>F9 · Log QSO +: ins Contest-Logbuch, Nummer +1, Felder leeren.</summary>
        private void ContestLogNext()
        {
            if (!_s.ContestMode) return;
            if ((_s.Call ?? "").Trim().Length < 3) { Flash(Lang.T("Manca il nominativo", "Callsign missing", "Rufzeichen fehlt", "Indicatif manquant"), 3, error: true); return; }
            LogQso();
            ClearQsoFields();
        }

        /// <summary>F10 · Verwerfen: nichts loggen, Felder leeren, die Nummer bleibt.</summary>
        private void ContestDiscard()
        {
            if (!_s.ContestMode) return;
            string c = (_s.Call ?? "").Trim();
            ClearQsoFields();
            Flash(Lang.T($"{c} scartato – il n. {_s.ContestNr:000} resta libero", $"{c} discarded – no. {_s.ContestNr:000} stays free", $"{c} verworfen – Nr. {_s.ContestNr:000} bleibt frei", $"{c} rejeté – le n° {_s.ContestNr:000} reste libre").Trim(), 4);
        }

        private void ClearQsoFields()
        {
            _call.Text = "";
            _qsoText.Clear();
            _assistCall = "";
            _assist.Clear(QrzActive);
            _chipsDirty = true;
        }

        /// <summary>Seite des Rufzeichens auf qrz.com im Browser öffnen.</summary>
        private void OpenQrzPage(string call)
        {
            string c = (call ?? "").Trim().ToUpperInvariant();
            if (c.Length < 3) return;
            CreditsWindow.Open(this, "https://www.qrz.com/db/" + Uri.EscapeDataString(c));
        }
    }
}
