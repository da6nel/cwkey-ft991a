// CWKey FT-991A Edition (DA6NEL) — Fenster Contest-Logbuch: Liste zum Bearbeiten und Löschen, Contest-Zeitraum,
// Cabrillo-Vorschau, Export
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using HfSunSdr.Logging;
using HfSunSdr.Settings;

namespace HfSunSdr.App
{
    /// <summary>
    /// Contest-Logbuch: alle QSOs mit gesendeter und erhaltener Nummer bzw. DOK; jede Zeile lässt sich bearbeiten (Stift oder
    /// Doppelklick) und löschen (Papierkorb, mit Rückfrage). QSOs außerhalb des Contest-Zeitraums erscheinen grau
    /// durchgestrichen und lassen sich auf einmal löschen. Rechts die Cabrillo-Datei; Export als Cabrillo (.log) oder ADIF.
    /// </summary>
    public sealed class ContestLogWindow : Window
    {
        private const string Cols = "56,60,78,116,48,116,48,*,64";
        private readonly AppSettings _s;
        private readonly ContestLog _log;
        private readonly StackPanel _rows = new();
        private readonly TextBox _preview;
        private readonly TextBlock _stats = new() { FontSize = 12, Foreground = Ui.B(Ui.Muted), VerticalAlignment = VerticalAlignment.Center };
        private readonly TextBlock _head = new() { FontSize = 16, FontWeight = FontWeight.SemiBold, Foreground = Brushes.White };
        private readonly TextBlock _path = new() { FontSize = 11, Foreground = Ui.B(Ui.Muted), TextTrimming = TextTrimming.CharacterEllipsis };
        private readonly TextBox _from, _to;
        private readonly Button _delOutside;
        private ContestQso? _editing, _confirmDelete;
        private bool _confirmOutside;

        public ContestLogWindow(AppSettings s, ContestLog log)
        {
            _s = s; _log = log;
            Title = Lang.T("Log contest", "Contest log", "Contest-Logbuch", "Carnet de contest");
            Width = 1260; Height = 660; MinWidth = 760; MinHeight = 420;
            FontSize = 12;
            Background = Ui.B(Ui.Bg);
            WindowStartupLocation = WindowStartupLocation.CenterOwner;

            var cab = new Button { Content = Lang.T("Esporta Cabrillo (.log)", "Export Cabrillo (.log)", "Export Cabrillo (.log)", "Exporter Cabrillo (.log)"), Background = Ui.B(Ui.Accent), Foreground = Ui.B(Ui.OnAccent), Padding = new Thickness(12, 5) };
            var adi = new Button { Content = Lang.T("Esporta ADIF (.adi)", "Export ADIF (.adi)", "Export ADIF (.adi)", "Exporter ADIF (.adi)"), Padding = new Thickness(12, 5) };
            var fresh = new Button { Content = Lang.T("Nuovo contest", "New contest", "Neuen Contest beginnen", "Nouveau contest"), Padding = new Thickness(12, 5) };
            ToolTip.SetTip(fresh, Lang.T("Nuovo file di log e numero da capo (impostazioni in ⚙ › Contest)", "New log file and the number starts over (settings in ⚙ › Contest)", "Neue Logdatei, die Nummer beginnt von vorn (Einstellungen in ⚙ › Contest)", "Nouveau fichier de carnet, le numéro repart au début (réglages sous ⚙ › Contest)"));
            cab.Click += async (_, _) => await ExportAsync(true);
            adi.Click += async (_, _) => await ExportAsync(false);
            fresh.Click += (_, _) =>
            {
                _s.ContestFile = "";
                _s.ContestNr = 1;
                _s.Save();
                Close();
            };
            var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top };
            buttons.Children.AddRange(new Control[] { fresh, adi, cab });

            // Contest-Zeitraum
            TextBox TimeBox(string v) => new() { Text = v, Watermark = "yyyy-mm-dd hh:mm", FontFamily = Ui.DaMono, Width = 140, MinHeight = 24, Padding = new Thickness(5, 2) };
            _from = TimeBox(s.ContestFrom); _to = TimeBox(s.ContestTo);
            _from.TextChanged += (_, _) => { _s.ContestFrom = (_from.Text ?? "").Trim(); _confirmOutside = false; Fill(); };
            _to.TextChanged += (_, _) => { _s.ContestTo = (_to.Text ?? "").Trim(); _confirmOutside = false; Fill(); };
            _delOutside = new Button { Padding = new Thickness(10, 3), Background = new SolidColorBrush(Color.FromRgb(0x3D, 0x2A, 0x14)), Foreground = new SolidColorBrush(Color.FromRgb(0xF0, 0xC3, 0x5A)), BorderBrush = new SolidColorBrush(Color.FromRgb(0xD2, 0x99, 0x22)), BorderThickness = new Thickness(1) };
            _delOutside.Click += (_, _) =>
            {
                var outside = Outside();
                if (outside.Count == 0) return;
                if (!_confirmOutside) { _confirmOutside = true; Fill(); return; }
                _confirmOutside = false;
                Save(() => _log.Remove(outside, _s.MyCall, _s.ContestId));
            };
            TextBlock L(string t) => new() { Text = t, FontSize = 12, Foreground = Ui.B(Ui.Muted), VerticalAlignment = VerticalAlignment.Center };
            var period = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 8, 0, 0) };
            period.Children.AddRange(new Control[] { L(Lang.T("Periodo del contest (UTC)", "Contest period (UTC)", "Contest-Zeitraum (UTC)", "Période du contest (UTC)")), _from, L(Lang.T("fino a", "to", "bis", "à")), _to, _delOutside });

            var head = new DockPanel { Margin = new Thickness(16, 12, 16, 8) };
            DockPanel.SetDock(buttons, Dock.Right);
            var titles = new StackPanel { Spacing = 2 };
            titles.Children.AddRange(new Control[] { _head, _stats, _path, period });
            head.Children.Add(buttons); head.Children.Add(titles);

            var header = HeaderRow();
            var list = new ScrollViewer { Content = _rows, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto };
            var tableGrid = new Grid { RowDefinitions = new RowDefinitions("Auto,*") };
            Grid.SetRow(list, 1);
            tableGrid.Children.Add(header); tableGrid.Children.Add(list);
            var table = new Border { Child = tableGrid, Background = Ui.B(Ui.Card), BorderBrush = Ui.B(Ui.Line), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), ClipToBounds = true };

            _preview = new TextBox { IsReadOnly = true, FontFamily = Ui.DaMono, FontSize = 11, AcceptsReturn = true, TextWrapping = TextWrapping.NoWrap, Background = Ui.B(Ui.Panel), BorderBrush = Ui.B(Ui.Line) };
            var prevBox = new DockPanel { Width = 420, Margin = new Thickness(12, 0, 0, 0) };
            var prevLabel = new TextBlock { Text = Lang.T("ANTEPRIMA CABRILLO 3.0", "CABRILLO 3.0 PREVIEW", "VORSCHAU CABRILLO 3.0", "APERÇU CABRILLO 3.0"), FontSize = 10, Foreground = Ui.B(Ui.Muted), LetterSpacing = 0.8, Margin = new Thickness(0, 0, 0, 6) };
            DockPanel.SetDock(prevLabel, Dock.Top);
            prevBox.Children.Add(prevLabel); prevBox.Children.Add(_preview);

            var hint = new TextBlock
            {
                Text = Lang.T("Doppio clic o matita: modifica la riga. Cestino: cancella (con conferma). Grigio barrato = fuori dal periodo del contest. Le modifiche vanno subito nel file (copia .bak).",
                    "Double-click or pencil: edit the row. Bin: delete (with confirmation). Grey struck-through = outside the contest period. Changes go to the file at once (.bak copy).",
                    "Doppelklick oder Stift: Zeile bearbeiten. Papierkorb: löschen (mit Rückfrage). Grau durchgestrichen = außerhalb des Contest-Zeitraums. Änderungen gehen sofort in die Datei (Sicherung .bak).", "Double-clic ou crayon : modifier la ligne. Corbeille : supprimer (avec confirmation). Gris barré = hors de la période du contest. Les changements vont aussitôt dans le fichier (copie .bak)."),
                FontSize = 11, Foreground = Ui.B(Ui.Muted), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(16, 0, 16, 12),
            };
            var body = new DockPanel { Margin = new Thickness(16, 0, 16, 8) };
            DockPanel.SetDock(prevBox, Dock.Right);
            body.Children.Add(prevBox); body.Children.Add(table);
            var root = new DockPanel();
            DockPanel.SetDock(head, Dock.Top);
            DockPanel.SetDock(hint, Dock.Bottom);
            root.Children.Add(head); root.Children.Add(hint); root.Children.Add(body);
            Content = root;
            KeyDown += (_, e) => { if (e.Key == Key.Escape && _editing != null) { _editing = null; Fill(); e.Handled = true; } };
            Fill();
        }

        private static DateTime? ParseUtc(string? t) =>
            DateTime.TryParseExact((t ?? "").Trim(), new[] { "yyyy-MM-dd HH:mm", "yyyy-MM-dd H:mm", "yyyy-MM-dd" }, CultureInfo.InvariantCulture,
                DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var d) ? d : null;

        private List<ContestQso> Outside() => _log.Outside(ParseUtc(_s.ContestFrom), ParseUtc(_s.ContestTo) is { } to ? to.AddSeconds(59) : null);

        private Grid HeaderRow()
        {
            var g = new Grid { ColumnDefinitions = new ColumnDefinitions(Cols), Margin = new Thickness(12, 8, 12, 6) };
            string[] v = { Lang.T("N.", "No.", "NR", "N°"), "UTC", "kHz", Lang.T("NOMINATIVO", "CALLSIGN", "RUFZEICHEN", "INDICATIF"), Lang.T("RST I", "RST S", "RST S", "RST É"), Lang.T("INVIATO", "SENT", "GESENDET", "ENVOYÉ"), Lang.T("RST R", "RST R", "RST E", "RST R"), Lang.T("RICEVUTO", "RCVD", "ERHALTEN", "REÇU") };
            for (int i = 0; i < v.Length; i++)
            {
                var tb = new TextBlock { Text = v[i], FontSize = 10, Foreground = Ui.B(Ui.Muted) };
                Grid.SetColumn(tb, i);
                g.Children.Add(tb);
            }
            return g;
        }

        private static Button IconButton(string path, IBrush color, string tip)
        {
            var b = new Button
            {
                Content = new Avalonia.Controls.Shapes.Path { Data = Geometry.Parse(path), Stroke = color, StrokeThickness = 2, Width = 12, Height = 12, Stretch = Stretch.Uniform },
                Padding = new Thickness(5, 3), MinHeight = 0, Background = Brushes.Transparent, BorderBrush = Ui.B(Ui.FieldLine), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4),
            };
            ToolTip.SetTip(b, tip);
            return b;
        }

        /// <summary>Normale Zeile: Werte, rechts Stift und Papierkorb (bzw. Rückfrage „Löschen?“).</summary>
        private Control ViewRow(ContestQso x, bool dupe, bool outside)
        {
            var g = new Grid { ColumnDefinitions = new ColumnDefinitions(Cols), Margin = new Thickness(12, 4, 12, 4), Background = Brushes.Transparent };
            string[] v =
            {
                x.Nr > 0 ? x.Nr.ToString(CultureInfo.InvariantCulture).PadLeft(3, '0') : "", x.Utc.ToString("HH:mm", CultureInfo.InvariantCulture),
                (x.FreqHz / 1000.0).ToString("0.0", CultureInfo.InvariantCulture), x.Call, x.RstSent, x.ExchSent, x.RstRcvd, x.ExchRcvd,
            };
            for (int i = 0; i < v.Length; i++)
            {
                var tb = new TextBlock
                {
                    Text = v[i], FontFamily = Ui.DaMono, FontSize = 12, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center,
                    Foreground = outside ? new SolidColorBrush(Color.FromRgb(0x6E, 0x76, 0x81)) : i == 3 ? (dupe ? Ui.B(Ui.Bad) : Brushes.White) : i == 1 ? Ui.B(Ui.Muted) : Ui.B(Ui.Text),
                    FontWeight = i == 3 ? FontWeight.Bold : FontWeight.Normal,
                    TextDecorations = outside ? TextDecorations.Strikethrough : null,
                };
                Grid.SetColumn(tb, i);
                g.Children.Add(tb);
            }
            var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, HorizontalAlignment = HorizontalAlignment.Right };
            if (ReferenceEquals(_confirmDelete, x) || Equals(_confirmDelete, x))
            {
                var yes = new Button { Content = Lang.T("Cancella", "Delete", "Löschen", "Supprimer"), FontSize = 11, Padding = new Thickness(6, 1), MinHeight = 0, Background = Ui.B(Ui.BadFill), Foreground = Brushes.White };
                var no = new Button { Content = "✕", FontSize = 11, Padding = new Thickness(6, 1), MinHeight = 0 };
                yes.Click += (_, _) => { _confirmDelete = null; Save(() => _log.Remove(new[] { x }, _s.MyCall, _s.ContestId)); };
                no.Click += (_, _) => { _confirmDelete = null; Fill(); };
                actions.Children.AddRange(new Control[] { yes, no });
            }
            else
            {
                var edit = IconButton("M4 20h4L19 9l-4-4L4 16z", Ui.B(Ui.Muted), Lang.T("Modifica", "Edit", "Bearbeiten", "Modifier"));
                var del = IconButton("M4 7h16M10 11v6M14 11v6M5 7l1 13h12l1-13M9 7V4h6v3", Ui.B(Ui.Bad), Lang.T("Cancella", "Delete", "Löschen", "Supprimer"));
                edit.Click += (_, _) => { _editing = x; _confirmDelete = null; Fill(); };
                del.Click += (_, _) => { _confirmDelete = x; _editing = null; Fill(); };
                actions.Children.AddRange(new Control[] { edit, del });
            }
            Grid.SetColumn(actions, 8);
            g.Children.Add(actions);
            g.DoubleTapped += (_, _) => { _editing = x; _confirmDelete = null; Fill(); };
            return new Border { Child = g, BorderBrush = Ui.B(Ui.Line), BorderThickness = new Thickness(0, 0, 0, 1) };
        }

        /// <summary>Zeile zum Bearbeiten: Felder für alle Werte, ✓ übernimmt (Enter), ✕ verwirft (Esc).</summary>
        private Control EditRow(ContestQso x)
        {
            var g = new Grid { ColumnDefinitions = new ColumnDefinitions(Cols), Margin = new Thickness(8, 3, 12, 3) };
            TextBox Box(string v, int col)
            {
                var t = new TextBox { Text = v, FontFamily = Ui.DaMono, FontSize = 12, MinHeight = 24, Padding = new Thickness(4, 1), Margin = new Thickness(0, 0, 4, 0) };
                Grid.SetColumn(t, col);
                g.Children.Add(t);
                return t;
            }
            var nr = Box(x.Nr > 0 ? x.Nr.ToString(CultureInfo.InvariantCulture).PadLeft(3, '0') : "", 0);
            var time = Box(x.Utc.ToString("HH:mm", CultureInfo.InvariantCulture), 1);
            var khz = Box((x.FreqHz / 1000.0).ToString("0.0", CultureInfo.InvariantCulture), 2);
            var call = Box(x.Call, 3);
            var rs = Box(x.RstSent, 4);
            var sent = Box(x.ExchSent, 5);
            var rr = Box(x.RstRcvd, 6);
            var rcvd = Box(x.ExchRcvd, 7);
            var ok = new Button { Content = "✓", FontSize = 11, Padding = new Thickness(7, 1), MinHeight = 0, Background = Ui.B(Ui.GoodFill), Foreground = Brushes.White };
            var cancel = new Button { Content = "✕", FontSize = 11, Padding = new Thickness(7, 1), MinHeight = 0 };
            void Apply()
            {
                var utc = x.Utc;
                if (TimeSpan.TryParseExact((time.Text ?? "").Trim(), new[] { @"hh\:mm", @"h\:mm", "hhmm" }, CultureInfo.InvariantCulture, out var ts)) utc = x.Utc.Date + ts;
                long hz = double.TryParse((khz.Text ?? "").Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double k) && k > 0 ? (long)Math.Round(k * 1000) : x.FreqHz;
                int n = int.TryParse((nr.Text ?? "").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int nn) ? nn : x.Nr;
                string sentText = (sent.Text ?? "").Trim().ToUpperInvariant();
                // neue Nummer auch im gesendeten Austausch (erstes Wort, wenn es die alte Nummer war)
                var sw = sentText.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();
                if (n != x.Nr && sw.Count > 0 && int.TryParse(sw[0], out int old) && old == x.Nr) { sw[0] = n.ToString(CultureInfo.InvariantCulture).PadLeft(sw[0].Length, '0'); sentText = string.Join(' ', sw); }
                var now = x with
                {
                    Utc = utc, FreqHz = hz, Nr = n, Call = (call.Text ?? "").Trim().ToUpperInvariant(), RstSent = (rs.Text ?? "").Trim().ToUpperInvariant(),
                    ExchSent = sentText, RstRcvd = (rr.Text ?? "").Trim().ToUpperInvariant(), ExchRcvd = (rcvd.Text ?? "").Trim().ToUpperInvariant(),
                };
                _editing = null;
                Save(() => _log.Replace(x, now, _s.MyCall, _s.ContestId));
            }
            ok.Click += (_, _) => Apply();
            cancel.Click += (_, _) => { _editing = null; Fill(); };
            foreach (var t in new[] { nr, time, khz, call, rs, sent, rr, rcvd })
                t.KeyDown += (_, e) => { if (e.Key == Key.Enter) { Apply(); e.Handled = true; } };
            var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            actions.Children.AddRange(new Control[] { ok, cancel });
            Grid.SetColumn(actions, 8);
            g.Children.Add(actions);
            return new Border { Child = g, Background = new SolidColorBrush(Color.FromRgb(0x0D, 0x22, 0x40)), BorderBrush = Ui.B(Ui.Line), BorderThickness = new Thickness(0, 0, 0, 1) };
        }

        private void Save(Action change)
        {
            try { change(); }
            catch (Exception ex) { _path.Text = Lang.T("Errore: ", "Error: ", "Fehler: ", "Erreur : ") + ex.Message; }
            Fill();
        }

        private CabrilloHeader Header() => new()
        {
            Contest = _s.ContestId, Callsign = _s.MyCall.ToUpperInvariant(), Band = _s.ContestBand, Power = _s.ContestPower,
            Specific = _s.ExchDok ? (string.IsNullOrWhiteSpace(_s.MyDok) ? "NM" : _s.MyDok.Trim().ToUpperInvariant()) : "",
            Grid = (_s.MyLocator ?? "").Trim().ToUpperInvariant(), Name = _s.ContestFullName, Email = _s.ContestEmail,
            CreatedBy = $"{HfSunSdr.Brand.Name} {CreditsWindow.AppVersion.ToString(3)} {HfSunSdr.Brand.Edition}",
        };

        private int SentFields => Math.Max(1, _s.ExchangeParts(false).Count);
        private int RcvdFields => ContestPreset.Find(_s.ContestPreset).RcvdFields;
        private bool TxId => ContestPreset.Find(_s.ContestPreset).TxId;

        private string Cabrillo() => ContestLog.ToCabrillo(Header(), _log.Qsos, SentFields, RcvdFields, TxId);

        private void Fill()
        {
            _head.Text = Lang.T("Log contest · ", "Contest log · ", "Contest-Logbuch · ", "Carnet de contest · ") + (string.IsNullOrWhiteSpace(_s.ContestTitle) ? _s.ContestId : _s.ContestTitle);
            var q = _log.Qsos;
            var outside = Outside();
            var keyCount = q.GroupBy(y => AdifLog.Base(y.Call) + "|" + y.Band).ToDictionary(gr => gr.Key, gr => gr.Count());
            int dupes = keyCount.Count(kv => kv.Value > 1);
            _rows.Children.Clear();
            foreach (var x in q.Reverse())
            {
                bool dupe = keyCount[AdifLog.Base(x.Call) + "|" + x.Band] > 1;
                _rows.Children.Add(_editing != null && Equals(_editing, x) ? EditRow(x) : ViewRow(x, dupe, outside.Contains(x)));
            }
            _stats.Text = Lang.T($"{q.Count} QSO · prossimo n. {_s.ContestNr:000} · {_log.RatePerHour(DateTime.UtcNow)}/h · doppi {dupes} · fuori periodo {outside.Count}",
                $"{q.Count} QSOs · next no. {_s.ContestNr:000} · {_log.RatePerHour(DateTime.UtcNow)}/h · dupes {dupes} · outside period {outside.Count}",
                $"{q.Count} QSOs · nächste Nr. {_s.ContestNr:000} · {_log.RatePerHour(DateTime.UtcNow)}/h · doppelt {dupes} · außerhalb {outside.Count}", $"{q.Count} QSO · prochain n° {_s.ContestNr:000} · {_log.RatePerHour(DateTime.UtcNow)}/h · doublons {dupes} · hors période {outside.Count}");
            _path.Text = _log.Path;
            _delOutside.IsEnabled = outside.Count > 0;
            _delOutside.Content = _confirmOutside
                ? Lang.T($"Confermi? Cancella {outside.Count}", $"Sure? Delete {outside.Count}", $"Wirklich {outside.Count} löschen?", $"Supprimer vraiment {outside.Count} ?")
                : Lang.T($"Cancella fuori periodo ({outside.Count})", $"Delete outside ({outside.Count})", $"Außerhalb löschen ({outside.Count})", $"Supprimer hors période ({outside.Count})");
            _preview.Text = Cabrillo();
        }

        private bool _checked;

        /// <summary>Prüfung vor dem Export: unsichere Rufzeichen, Doppelte, fehlender Austausch. Erst nach Bestätigung wird exportiert.</summary>
        private List<string> CheckContest()
        {
            var notes = new List<string>();
            var q = _log.Qsos;
            foreach (var x in q)
            {
                if (x.Call.Contains('?') || !LogCheck.CallLooksValid(x.Call)) notes.Add(Lang.T($"{x.Call}: nominativo incerto", $"{x.Call}: uncertain callsign", $"{x.Call}: Rufzeichen unsicher", $"{x.Call} : indicatif incertain"));
                if (string.IsNullOrWhiteSpace(x.ExchRcvd)) notes.Add(Lang.T($"{x.Call}: scambio ricevuto mancante", $"{x.Call}: received exchange missing", $"{x.Call}: erhaltener Austausch fehlt", $"{x.Call} : échange reçu manquant"));
            }
            foreach (var d in q.GroupBy(y => AdifLog.Base(y.Call) + "|" + y.Band).Where(gr => gr.Count() > 1))
                notes.Add(Lang.T($"{d.First().Call}: doppio su {d.First().Band}", $"{d.First().Call}: duplicate on {d.First().Band}", $"{d.First().Call}: doppelt auf {d.First().Band}", $"{d.First().Call} : doublon sur {d.First().Band}"));
            int outside = Outside().Count;
            if (outside > 0) notes.Add(Lang.T($"{outside} QSO fuori periodo", $"{outside} QSOs outside the period", $"{outside} QSOs außerhalb des Zeitraums", $"{outside} QSO hors période"));
            return notes;
        }

        private async System.Threading.Tasks.Task ExportAsync(bool cabrillo)
        {
            if (!_checked)
            {
                var notes = CheckContest();
                if (notes.Count > 0)
                {
                    _checked = true;
                    _path.Text = Lang.T($"Controllo: {notes.Count} avvisi – ", $"Check: {notes.Count} notes – ", $"Prüfung: {notes.Count} Hinweise – ", $"À vérifier : {notes.Count} remarques – ") + string.Join(" · ", notes.Take(6)) + (notes.Count > 6 ? " …" : "")
                        + Lang.T(" · Clicca di nuovo per esportare comunque", " · Click again to export anyway", " · Nochmal klicken zum Exportieren", " · Cliquer encore pour exporter quand même");
                    return;
                }
            }
            _checked = false;
            try
            {
                string id = string.IsNullOrWhiteSpace(_s.ContestId) ? "contest" : _s.ContestId;
                var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
                {
                    Title = cabrillo ? "Cabrillo" : "ADIF",
                    SuggestedFileName = $"{_s.MyCall.ToUpperInvariant().Replace('/', '_')}_{id}.{(cabrillo ? "log" : "adi")}",
                    DefaultExtension = cabrillo ? "log" : "adi",
                    FileTypeChoices = new[] { new FilePickerFileType(cabrillo ? "Cabrillo" : "ADIF") { Patterns = new[] { cabrillo ? "*.log" : "*.adi" } } },
                });
                if (file == null) return;
                await using var st = await file.OpenWriteAsync();
                if (st.CanSeek) st.SetLength(0);
                byte[] data = new UTF8Encoding(false).GetBytes(cabrillo ? Cabrillo() : _log.ToAdif(_s.MyCall, _s.ContestId));
                await st.WriteAsync(data);
                _path.Text = Lang.T("Salvato: ", "Saved: ", "Gespeichert: ", "Enregistré : ") + file.Name + (cabrillo ? Lang.T(" – da caricare sul DARC Contest Hub", " – upload it on the DARC Contest Hub", " – zum Hochladen auf dem DARC Contest Hub", " – à envoyer sur le DARC Contest Hub") : "");
            }
            catch (Exception ex) { _path.Text = Lang.T("Errore: ", "Error: ", "Fehler: ", "Erreur : ") + ex.Message; }
        }
    }
}
