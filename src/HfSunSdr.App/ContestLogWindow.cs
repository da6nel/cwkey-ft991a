// CWKey FT-991A Edition (DA6NEL) — Fenster Contest-Logbuch: Liste, Zahlen, Cabrillo-Vorschau, Export
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using HfSunSdr.Logging;
using HfSunSdr.Settings;

namespace HfSunSdr.App
{
    /// <summary>
    /// Contest-Logbuch: alle QSOs mit gesendeter und erhaltener Nummer bzw. DOK, QSOs, Rate, Doppelte; rechts die
    /// Cabrillo-Datei, wie sie exportiert wird. Export als Cabrillo (.log, zum Hochladen auf dem DARC Contest Hub) oder ADIF.
    /// </summary>
    public sealed class ContestLogWindow : Window
    {
        private readonly AppSettings _s;
        private ContestLog _log;
        private readonly StackPanel _rows = new();
        private readonly TextBox _preview;
        private readonly TextBlock _stats = new() { FontSize = 12, Foreground = Ui.B(Ui.Muted), VerticalAlignment = VerticalAlignment.Center };
        private readonly TextBlock _title = new() { FontSize = 16, FontWeight = FontWeight.SemiBold, Foreground = Brushes.White };
        private readonly TextBlock _path = new() { FontSize = 11, Foreground = Ui.B(Ui.Muted), TextTrimming = TextTrimming.CharacterEllipsis };

        public ContestLogWindow(AppSettings s, ContestLog log)
        {
            _s = s; _log = log;
            Title = Lang.T("Log contest", "Contest log", "Contest-Logbuch");
            Width = 1200; Height = 640; MinWidth = 700; MinHeight = 400;
            FontSize = 12;
            Background = Ui.B(Ui.Bg);
            WindowStartupLocation = WindowStartupLocation.CenterOwner;

            var cab = new Button { Content = Lang.T("Esporta Cabrillo (.log)", "Export Cabrillo (.log)", "Export Cabrillo (.log)"), Background = Ui.B(Ui.Accent), Foreground = Brushes.White, Padding = new Thickness(12, 5) };
            var adi = new Button { Content = Lang.T("Esporta ADIF (.adi)", "Export ADIF (.adi)", "Export ADIF (.adi)"), Padding = new Thickness(12, 5) };
            var fresh = new Button { Content = Lang.T("Nuovo contest", "New contest", "Neuen Contest beginnen"), Padding = new Thickness(12, 5) };
            ToolTip.SetTip(fresh, Lang.T("Nuovo file di log e numero da capo (impostazioni in ⚙ › Contest)", "New log file and the number starts over (settings in ⚙ › Contest)", "Neue Logdatei, die Nummer beginnt von vorn (Einstellungen in ⚙ › Contest)"));
            cab.Click += async (_, _) => await ExportAsync(true);
            adi.Click += async (_, _) => await ExportAsync(false);
            fresh.Click += (_, _) =>
            {
                _s.ContestFile = "";
                _s.ContestNr = 1;
                _s.Save();
                Close();
            };
            var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right };
            buttons.Children.AddRange(new Control[] { fresh, adi, cab });
            var head = new DockPanel { Margin = new Thickness(16, 12, 16, 8) };
            DockPanel.SetDock(buttons, Dock.Right);
            var titles = new StackPanel { Spacing = 2 };
            titles.Children.AddRange(new Control[] { _title, _stats, _path });
            head.Children.Add(buttons); head.Children.Add(titles);

            var header = Row(Lang.T("N.", "No.", "NR"), "UTC", "kHz", Lang.T("NOMINATIVO", "CALLSIGN", "RUFZEICHEN"), "RST S", Lang.T("INVIATO", "SENT", "GESENDET"), "RST E", Lang.T("RICEVUTO", "RCVD", "ERHALTEN"), true, false);
            var list = new ScrollViewer { Content = _rows, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto };
            var tableGrid = new Grid { RowDefinitions = new RowDefinitions("Auto,*") };
            Grid.SetRow(list, 1);
            tableGrid.Children.Add(header); tableGrid.Children.Add(list);
            var table = new Border { Child = tableGrid, Background = Ui.B(Ui.Card), BorderBrush = Ui.B(Ui.Line), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), ClipToBounds = true };

            _preview = new TextBox { IsReadOnly = true, FontFamily = Ui.DaMono, FontSize = 11, AcceptsReturn = true, TextWrapping = TextWrapping.NoWrap, Background = Ui.B(Ui.Panel), BorderBrush = Ui.B(Ui.Line) };
            var prevBox = new DockPanel { Width = 470, Margin = new Thickness(12, 0, 0, 0) };
            var prevLabel = new TextBlock { Text = Lang.T("ANTEPRIMA CABRILLO 3.0", "CABRILLO 3.0 PREVIEW", "VORSCHAU CABRILLO 3.0"), FontSize = 10, Foreground = Ui.B(Ui.Muted), LetterSpacing = 0.8, Margin = new Thickness(0, 0, 0, 6) };
            DockPanel.SetDock(prevLabel, Dock.Top);
            prevBox.Children.Add(prevLabel); prevBox.Children.Add(_preview);

            var body = new DockPanel { Margin = new Thickness(16, 0, 16, 16) };
            DockPanel.SetDock(prevBox, Dock.Right);
            body.Children.Add(prevBox); body.Children.Add(table);
            var root = new DockPanel();
            DockPanel.SetDock(head, Dock.Top);
            root.Children.Add(head); root.Children.Add(body);
            Content = root;
            Fill();
        }

        private static Grid Row(string nr, string t, string f, string call, string rs, string sent, string rr, string rcvd, bool header, bool mark)
        {
            var g = new Grid { ColumnDefinitions = new ColumnDefinitions("56,56,72,110,50,110,50,*"), Margin = new Thickness(12, header ? 8 : 4, 12, header ? 6 : 4) };
            string[] v = { nr, t, f, call, rs, sent, rr, rcvd };
            for (int i = 0; i < v.Length; i++)
            {
                var tb = new TextBlock
                {
                    Text = v[i], FontFamily = header ? FontFamily.Default : Ui.DaMono, FontSize = header ? 10 : 12, TextTrimming = TextTrimming.CharacterEllipsis,
                    Foreground = header ? Ui.B(Ui.Muted) : i == 3 ? Brushes.White : i == 1 ? Ui.B(Ui.Muted) : Ui.B(Ui.Text), FontWeight = !header && i == 3 ? FontWeight.Bold : FontWeight.Normal,
                };
                if (mark && i == 3) tb.Foreground = Ui.B(Ui.Bad);
                Grid.SetColumn(tb, i);
                g.Children.Add(tb);
            }
            return g;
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
            _title.Text = Lang.T("Log contest · ", "Contest log · ", "Contest-Logbuch · ") + (string.IsNullOrWhiteSpace(_s.ContestTitle) ? _s.ContestId : _s.ContestTitle);
            var q = _log.Qsos;
            int dupes = 0;
            var seen = new System.Collections.Generic.HashSet<string>();
            _rows.Children.Clear();
            foreach (var x in q.Reverse())
            {
                string key = AdifLog.Base(x.Call) + "|" + x.Band;
                bool dupe = q.Count(y => AdifLog.Base(y.Call) + "|" + y.Band == key) > 1;
                if (dupe && seen.Add(key)) dupes++;
                _rows.Children.Add(new Border
                {
                    Child = Row(x.Nr > 0 ? x.Nr.ToString(CultureInfo.InvariantCulture).PadLeft(3, '0') : "", x.Utc.ToString("HH:mm", CultureInfo.InvariantCulture),
                        (x.FreqHz / 1000.0).ToString("0.0", CultureInfo.InvariantCulture), x.Call, x.RstSent, x.ExchSent, x.RstRcvd, x.ExchRcvd, false, dupe),
                    BorderBrush = Ui.B(Ui.Line), BorderThickness = new Thickness(0, 0, 0, 1),
                });
            }
            _stats.Text = Lang.T($"{q.Count} QSO · prossimo n. {_s.ContestNr:000} · {_log.RatePerHour(DateTime.UtcNow)}/h · doppi {dupes}",
                $"{q.Count} QSOs · next no. {_s.ContestNr:000} · {_log.RatePerHour(DateTime.UtcNow)}/h · dupes {dupes}",
                $"{q.Count} QSOs · nächste Nr. {_s.ContestNr:000} · {_log.RatePerHour(DateTime.UtcNow)}/h · doppelt {dupes}");
            _path.Text = _log.Path;
            _preview.Text = Cabrillo();
        }

        private async System.Threading.Tasks.Task ExportAsync(bool cabrillo)
        {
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
                byte[] data = new UTF8Encoding(false).GetBytes(cabrillo ? Cabrillo() : _log.ToAdif(_s.MyCall, _s.ContestId));
                await st.WriteAsync(data);
                _path.Text = Lang.T("Salvato: ", "Saved: ", "Gespeichert: ") + file.Name + (cabrillo ? Lang.T(" – da caricare sul DARC Contest Hub", " – upload it on the DARC Contest Hub", " – zum Hochladen auf dem DARC Contest Hub") : "");
            }
            catch (Exception ex) { _path.Text = Lang.T("Errore: ", "Error: ", "Fehler: ") + ex.Message; }
        }
    }
}
