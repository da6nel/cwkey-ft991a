// CWKey FT-991A Edition (DA6NEL) — Fenster „Aktion“ (z. B. WWA 01/2027): aktive Sonderstationen, vorläufige Punkte, Liste bearbeiten
// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using HfSunSdr.Logging;

namespace HfSunSdr.App
{
    /// <summary>Eine Zeile der Stationsliste, berechnet im Hauptfenster.</summary>
    public sealed class AwardRow
    {
        public string Call = "", Country = "", Freq = "", Band = "", Age = "", Source = "", Today = "";
        public long Hz;
        /// <summary>0 = heute auf diesem Band noch offen, 1 = heute schon gearbeitet (Dupe), 2 = für die eigene Klasse nicht erlaubt, 3 = nicht gemeldet</summary>
        public int State;
    }

    public sealed class AwardWindow : Window
    {
        public event Action<AwardRow>? RowChosen;
        /// <summary>Einstellungen oder Liste geändert und gespeichert.</summary>
        public event Action? Saved;
        /// <summary>Andere Aktion gewählt (Dateiname).</summary>
        public event Action<string>? ActionChosen;
        /// <summary>Neue Aktion als Kopie der aktuellen anlegen.</summary>
        public event Action? NewAction;
        private readonly List<(string file, string name)> _actions;
        private readonly string _file;
        private TabControl? _tabs;
        public void ShowSettings() { if (_tabs != null) _tabs.SelectedIndex = 1; }

        private readonly AwardAction _a;
        private readonly HfSunSdr.Settings.AppSettings _s;
        private readonly TextBlock _title = new() { FontSize = 17, FontWeight = FontWeight.SemiBold, Foreground = Brushes.White };
        private readonly TextBlock _period = new() { FontSize = 11, Foreground = Ui.B(Ui.Muted) };
        private readonly TextBlock _points = new() { FontSize = 13, FontWeight = FontWeight.SemiBold, Foreground = Ui.B(Ui.Text), TextWrapping = TextWrapping.Wrap };
        private readonly ProgressBar _progress = new() { Height = 6, Minimum = 0, Maximum = 1, Margin = new Thickness(0, 4, 0, 0) };
        private readonly StackPanel _rows = new() { Spacing = 1 };
        private readonly TextBlock _empty = new() { FontSize = 12, Foreground = Ui.B(Ui.Muted), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(4, 8) };
        private readonly CheckBox _onlyActive = new() { Content = Lang.T("Solo stazioni segnalate", "Only reported stations", "Nur gemeldete Stationen", "Seulement les stations signalées"), IsChecked = true, FontSize = 11 };
        private static readonly string Cols = "92,*,92,52,62,70,120";

        public AwardWindow(AwardAction a, HfSunSdr.Settings.AppSettings s, List<(string file, string name)> actions, string file)
        {
            _a = a; _s = s; _actions = actions; _file = file;
            Title = a.Name + " – CWKey";
            Width = s.AwardWinW; Height = s.AwardWinH; MinWidth = 600; MinHeight = 360;
            Background = Ui.B(Ui.Panel);
            FontSize = 12;
            Closing += (_, _) => { _s.AwardWinW = Width; _s.AwardWinH = Height; };

            var open = new Button { Content = Lang.T("Apri hamaward.cloud", "Open hamaward.cloud", "hamaward.cloud öffnen", "Ouvrir hamaward.cloud"), Padding = new Thickness(10, 3), VerticalAlignment = VerticalAlignment.Top };
            open.Click += (_, _) => { try { _ = Launcher.LaunchUriAsync(new Uri(_a.Url)); } catch { } };
            var headText = new StackPanel { Spacing = 1 };
            headText.Children.Add(_title); headText.Children.Add(_period);
            var head = new DockPanel();
            DockPanel.SetDock(open, Dock.Right);
            head.Children.Add(open); head.Children.Add(headText);

            var note = new TextBlock
            {
                Text = Lang.T("Provvisorio dal proprio log. Vale solo ciò che compare su hamaward.cloud sotto il proprio nominativo.",
                    "Provisional, from your own log. Only what appears on hamaward.cloud under your callsign counts.",
                    "Vorläufig aus dem eigenen Log. Gewertet wird nur, was auf hamaward.cloud unter deinem Rufzeichen erscheint.", "Provisoire, d’après votre propre carnet. Seul compte ce qui figure sur hamaward.cloud sous votre indicatif."),
                FontSize = 11, Foreground = Ui.B(Ui.Muted), TextWrapping = TextWrapping.Wrap,
            };
            var pointsBox = new StackPanel { Spacing = 2 };
            pointsBox.Children.Add(_points); pointsBox.Children.Add(_progress); pointsBox.Children.Add(note);
            var pointsCard = new Border { Child = pointsBox, Background = Ui.B(Ui.Card), BorderBrush = Ui.B(Ui.Line), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(7), Padding = new Thickness(12, 8), Margin = new Thickness(0, 8) };

            var header = new Grid { ColumnDefinitions = new ColumnDefinitions(Cols), Margin = new Thickness(8, 0, 8, 2) };
            string[] hs = { Lang.T("Nominativo", "Callsign", "Rufzeichen", "Indicatif"), Lang.T("Paese", "Country", "Land", "Pays"), Lang.T("Frequenza", "Frequency", "Frequenz", "Fréquence"), "Band", Lang.T("da", "ago", "vor", "il y a"), Lang.T("Fonte", "Source", "Quelle", "Source"), Lang.T("Oggi", "Today", "Heute gearbeitet", "Aujourd’hui") };
            for (int i = 0; i < hs.Length; i++)
            {
                var t = new TextBlock { Text = hs[i].ToUpperInvariant(), FontSize = 10, LetterSpacing = 1, Foreground = Ui.B(Ui.Muted), FontFamily = Ui.DaMono };
                Grid.SetColumn(t, i); header.Children.Add(t);
            }
            var listBody = new StackPanel();
            listBody.Children.Add(_rows); listBody.Children.Add(_empty);
            var scroll = new ScrollViewer { Content = listBody };
            var legend = new TextBlock
            {
                Text = Lang.T("Verde = oggi ancora aperta su questa banda · grigio = già collegata oggi (dupe) · doppio clic: QSY e nominativo",
                    "Green = still open today on this band · grey = already worked today (dupe) · double-click: QSY and callsign",
                    "Grün = heute auf diesem Band noch offen · grau = heute schon gearbeitet (Dupe) oder für die eigene Klasse nicht erlaubt · Doppelklick: QSY und Rufzeichen übernehmen", "Vert = encore à contacter aujourd’hui sur cette bande · gris = déjà contactée aujourd’hui (doublon) · double-clic : QSY et indicatif"),
                FontSize = 11, Foreground = Ui.B(Ui.Muted), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0),
            };
            var listTop = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
            DockPanel.SetDock(_onlyActive, Dock.Right);
            listTop.Children.Add(_onlyActive);
            listTop.Children.Add(new TextBlock { Text = Lang.T("STAZIONI", "STATIONS", "STATIONEN", "STATIONS"), FontSize = 11, LetterSpacing = 1.5, Foreground = Ui.B(Ui.Muted), FontFamily = Ui.DaMono, VerticalAlignment = VerticalAlignment.Center });
            _onlyActive.Click += (_, _) => LastRows();

            var tabs = _tabs = new TabControl { Padding = new Thickness(0) };
            var listPanel = new DockPanel();
            DockPanel.SetDock(listTop, Dock.Top); DockPanel.SetDock(header, Dock.Top); DockPanel.SetDock(legend, Dock.Bottom);
            listPanel.Children.Add(listTop); listPanel.Children.Add(header); listPanel.Children.Add(legend); listPanel.Children.Add(scroll);
            tabs.Items.Add(new TabItem { Header = Lang.T("Stazioni", "Stations", "Stationen", "Stations"), Content = listPanel, FontSize = 13 });
            tabs.Items.Add(new TabItem { Header = Lang.T("Impostazioni e lista", "Settings and list", "Einstellungen und Liste", "Réglages et liste"), Content = BuildSettings(), FontSize = 13 });

            var root = new DockPanel { Margin = new Thickness(14, 10, 14, 12) };
            DockPanel.SetDock(head, Dock.Top); DockPanel.SetDock(pointsCard, Dock.Top);
            root.Children.Add(head); root.Children.Add(pointsCard); root.Children.Add(tabs);
            Content = root;
            UpdateHead();
        }

        private static string Utc(DateTime d) => d.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture) + " UTC";

        private void UpdateHead()
        {
            _title.Text = _a.Name;
            _period.Text = $"{Utc(_a.FromUtc)} – {Utc(_a.ToUtc)} · {string.Join(", ", _a.Modes)} · {string.Join(" ", _a.Bands)}";
            Title = _a.Name + " – CWKey";
        }

        private Control BuildSettings()
        {
            var on = new CheckBox { Content = Lang.T("Azione attiva (barra di allarme sopra la cascata)", "Action on (alert bar above the waterfall)", "Aktion an (Alarmleiste über dem Wasserfall)", "Action activée (barre d’alerte au-dessus de la cascade)"), IsChecked = _s.AwardOn };
            var rbn = new CheckBox { Content = Lang.T("Fonte: Reverse Beacon Network (skimmer CW nel mondo)", "Source: Reverse Beacon Network (CW skimmers worldwide)", "Quelle: Reverse Beacon Network (CW-Skimmer weltweit)", "Source : Reverse Beacon Network (skimmers CW du monde entier)"), IsChecked = _s.AwardRbn };
            var prev = new CheckBox { Content = Lang.T("Provare già prima dell'inizio", "Try before the start", "Schon vor dem Beginn ausprobieren (Alarm aktiv, Punkte zählen erst ab Beginn)", "Essayer avant le début"), IsChecked = _s.AwardPreview };
            var name = new TextBox { Text = _a.Name, Width = 220 };
            var from = new TextBox { Text = _a.FromUtc.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture), Width = 150, FontFamily = Ui.DaMono };
            var to = new TextBox { Text = _a.ToUtc.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture), Width = 150, FontFamily = Ui.DaMono };
            var list = new TextBox { Text = _a.ListText(), AcceptsReturn = true, TextWrapping = TextWrapping.NoWrap, FontFamily = Ui.DaMono, FontSize = 12, Height = 220 };
            var paste = new TextBox { AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, Height = 90, IsVisible = false, Watermark = Lang.T("Incolla qui il testo della pagina Teams …", "Paste the text of the Teams page here …", "Hier den kopierten Text der Teamseite einfügen …", "Coller ici le texte de la page Teams …") };
            var status = new TextBlock { FontSize = 11, Foreground = Ui.B(Ui.Good), TextWrapping = TextWrapping.Wrap };
            var pasteBtn = new Button { Content = Lang.T("Aggiungi dalla pagina Teams …", "Add from the Teams page …", "Liste einfügen …", "Ajouter depuis la page Teams …"), Padding = new Thickness(10, 3) };
            var takeBtn = new Button { Content = Lang.T("Aggiungi nuovi", "Add new ones", "Neue übernehmen", "Ajouter les nouvelles"), Padding = new Thickness(10, 3), IsVisible = false };
            var resetBtn = new Button { Content = Lang.T("Lista standard", "Default list", "Standardliste", "Liste par défaut"), Padding = new Thickness(10, 3) };
            var save = new Button { Content = Lang.T("Salva", "Save", "Speichern", "Enregistrer"), Padding = new Thickness(14, 4), Background = Ui.B(Ui.Accent), Foreground = Ui.B(Ui.OnAccent), FontWeight = FontWeight.SemiBold };
            pasteBtn.Click += (_, _) => { paste.IsVisible = takeBtn.IsVisible = true; paste.Focus(); };
            takeBtn.Click += (_, _) =>
            {
                _a.SetListText(list.Text ?? "");
                int n = _a.MergePasted(paste.Text ?? "");
                list.Text = _a.ListText();
                paste.Text = ""; paste.IsVisible = takeBtn.IsVisible = false;
                status.Text = Lang.T($"{n} nuove stazioni aggiunte – controlla e salva", $"{n} new stations added – check and save", n == 1 ? "1 neue Station ergänzt – prüfen und speichern" : $"{n} neue Stationen ergänzt – prüfen und speichern", $"{n} nouvelles stations ajoutées – vérifier et enregistrer");
            };
            resetBtn.Click += (_, _) => { list.Text = AwardAction.WwaJan2027().ListText(); status.Text = Lang.T("Lista standard caricata – salva per usarla", "Default list loaded – save to use it", "Standardliste geladen – zum Übernehmen speichern", "Liste par défaut chargée – enregistrer pour l’utiliser"); };
            save.Click += (_, _) =>
            {
                bool okF = DateTime.TryParseExact((from.Text ?? "").Trim(), "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var f);
                bool okT = DateTime.TryParseExact((to.Text ?? "").Trim(), "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var t);
                if (!okF || !okT || t <= f)
                {
                    status.Foreground = Ui.B(Ui.Bad);
                    status.Text = Lang.T("Periodo non valido (formato 2027-01-01 00:00)", "Invalid period (format 2027-01-01 00:00)", "Zeitraum ungültig (Schreibweise 2027-01-01 00:00)", "Période non valable (format 2027-01-01 00:00)");
                    return;
                }
                _a.Name = string.IsNullOrWhiteSpace(name.Text) ? _a.Name : name.Text.Trim();
                _a.FromUtc = DateTime.SpecifyKind(f, DateTimeKind.Utc);
                _a.ToUtc = DateTime.SpecifyKind(t.AddSeconds(59), DateTimeKind.Utc);
                _a.SetListText(list.Text ?? "");
                _s.AwardOn = on.IsChecked == true; _s.AwardRbn = rbn.IsChecked == true; _s.AwardPreview = prev.IsChecked == true;
                status.Foreground = Ui.B(Ui.Good);
                status.Text = Lang.T($"Salvato: {_a.Stations.Count} stazioni", $"Saved: {_a.Stations.Count} stations", $"Gespeichert: {_a.Stations.Count} Einträge in der Liste", $"Enregistré : {_a.Stations.Count} stations");
                UpdateHead();
                Saved?.Invoke();
            };

            Control Row(string label, Control c)
            {
                var g = new DockPanel { Margin = new Thickness(0, 2) };
                var l = new TextBlock { Text = label, Width = 120, VerticalAlignment = VerticalAlignment.Center, Foreground = Ui.B(Ui.Muted) };
                DockPanel.SetDock(l, Dock.Left);
                c.HorizontalAlignment = HorizontalAlignment.Left;
                g.Children.Add(l); g.Children.Add(c);
                return g;
            }
            var period = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
            period.Children.Add(from); period.Children.Add(new TextBlock { Text = "–", VerticalAlignment = VerticalAlignment.Center }); period.Children.Add(to);
            period.Children.Add(new TextBlock { Text = "UTC", VerticalAlignment = VerticalAlignment.Center, Foreground = Ui.B(Ui.Muted) });
            var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Margin = new Thickness(0, 4) };
            buttons.Children.Add(pasteBtn); buttons.Children.Add(takeBtn); buttons.Children.Add(resetBtn);
            var listHint = new TextBlock
            {
                Text = Lang.T("Una stazione per riga: nominativo, poi paese. Segnaposto: ? = un carattere (SN?WWA), * = qualsiasi.",
                    "One station per line: callsign, then country. Wildcards: ? = one character (SN?WWA), * = any.",
                    "Eine Station je Zeile: Rufzeichen, dann Land. Platzhalter möglich (? = ein Zeichen, * = beliebig viele), besser aber jedes Rufzeichen einzeln wie auf der Teamseite.", "Une station par ligne : indicatif, puis pays. Jokers : ? = un caractère (SN?WWA), * = n’importe quoi."),
                FontSize = 11, Foreground = Ui.B(Ui.Muted), TextWrapping = TextWrapping.Wrap,
            };
            // Aktion wählen oder neue anlegen (z. B. WWA im Juni als Kopie von WWA 01)
            var pick = new ComboBox { MinWidth = 220 };
            foreach (var (f, n) in _actions) pick.Items.Add(new ComboBoxItem { Content = n, Tag = f });
            pick.SelectedIndex = Math.Max(0, _actions.FindIndex(x => string.Equals(x.file, _file, StringComparison.OrdinalIgnoreCase)));
            pick.SelectionChanged += (_, _) => { if (pick.SelectedItem is ComboBoxItem { Tag: string f } && !string.Equals(f, _file, StringComparison.OrdinalIgnoreCase)) ActionChosen?.Invoke(f); };
            var newBtn = new Button { Content = Lang.T("Nuova azione (copia) …", "New action (copy) …", "Neue Aktion (Kopie) …", "Nouvelle action (copie) …"), Padding = new Thickness(10, 3) };
            ToolTip.SetTip(newBtn, Lang.T("Copia lista e regole di questa azione; poi cambia nome e periodo", "Copies list and rules of this action; then change name and period", "Kopiert Liste und Regeln dieser Aktion, z. B. für WWA im Juni – danach Name und Zeitraum anpassen und speichern", "Copie la liste et les règles de cette action ; modifier ensuite le nom et la période"));
            newBtn.Click += (_, _) => NewAction?.Invoke();
            var pickRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
            pickRow.Children.Add(pick); pickRow.Children.Add(newBtn);
            var autoHint = new TextBlock
            {
                Text = Lang.T("La barra mostra da sola l'azione in corso (o quella che inizia entro 14 giorni).",
                    "The bar picks the running action by itself (or the one starting within 14 days).",
                    "Beim Start wählt CWKey selbst die laufende Aktion (oder die, die in den nächsten 14 Tagen beginnt). Dateien: Dokumente › CWKey › Aktionen.", "La barre choisit d’elle-même l’action en cours (ou celle qui commence dans les 14 jours)."),
                FontSize = 11, Foreground = Ui.B(Ui.Muted), TextWrapping = TextWrapping.Wrap,
            };
            var p = new StackPanel { Spacing = 4, Margin = new Thickness(2, 8) };
            p.Children.Add(Row(Lang.T("Azione", "Action", "Aktion", "Action"), pickRow));
            p.Children.Add(autoHint);
            p.Children.Add(new Border { Height = 1, Background = Ui.B(Ui.Line), Margin = new Thickness(0, 6) });
            p.Children.Add(on); p.Children.Add(rbn); p.Children.Add(prev);
            p.Children.Add(Row(Lang.T("Nome", "Name", "Name", "Nom"), name));
            p.Children.Add(Row(Lang.T("Periodo", "Period", "Zeitraum", "Période"), period));
            p.Children.Add(new TextBlock { Text = Lang.T("LISTA DELLE STAZIONI", "STATION LIST", "RUFZEICHENLISTE", "LISTE DES STATIONS"), FontSize = 11, LetterSpacing = 1.5, Foreground = Ui.B(Ui.Muted), FontFamily = Ui.DaMono, Margin = new Thickness(0, 8, 0, 0) });
            p.Children.Add(listHint); p.Children.Add(list); p.Children.Add(buttons); p.Children.Add(paste);
            var saveRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, Margin = new Thickness(0, 6) };
            saveRow.Children.Add(save); saveRow.Children.Add(status);
            p.Children.Add(saveRow);
            return new ScrollViewer { Content = p };
        }

        private List<AwardRow> _last = new();

        /// <summary>Punkte und Zeilen anzeigen (vom Hauptfenster alle 2 s).</summary>
        public void Show(string points, double progress, List<AwardRow> rows)
        {
            _points.Text = points;
            _progress.Value = Math.Clamp(progress, 0, 1);
            _last = rows;
            LastRows();
        }

        private void LastRows()
        {
            _rows.Children.Clear();
            int shown = 0;
            foreach (var r in _last)
            {
                if (_onlyActive.IsChecked == true && r.State == 3) continue;
                _rows.Children.Add(RowView(r));
                shown++;
            }
            _empty.IsVisible = shown == 0;
            _empty.Text = Lang.T("Nessuna stazione della lista segnalata in CW negli ultimi 15 minuti.",
                "No station from the list reported in CW in the last 15 minutes.",
                "In den letzten 15 Minuten wurde keine Station der Liste in CW gemeldet (RBN, Cluster oder selbst gehört).", "Aucune station de la liste signalée en CW au cours des 15 dernières minutes.");
        }

        private Control RowView(AwardRow r)
        {
            IBrush callB = r.State switch
            {
                0 => Ui.B(Ui.Good),
                1 => Ui.B(Ui.Muted),
                2 => new SolidColorBrush(Color.FromRgb(0x6A, 0x72, 0x80)),
                _ => Ui.B(Ui.Muted),
            };
            IBrush textB = r.State == 0 ? Ui.B(Ui.Text) : Ui.B(Ui.Muted);
            var g = new Grid { ColumnDefinitions = new ColumnDefinitions(Cols) };
            string[] v = { r.Call, r.Country, r.Freq, r.Band, r.Age, r.Source, r.Today };
            for (int i = 0; i < v.Length; i++)
            {
                var t = new TextBlock
                {
                    Text = v[i], FontSize = 12, Foreground = i == 0 ? callB : textB, TextTrimming = TextTrimming.CharacterEllipsis,
                    FontFamily = i is 0 or 2 or 3 or 4 ? Ui.DaMono : FontFamily.Default, FontWeight = i == 0 && r.State == 0 ? FontWeight.Bold : FontWeight.Normal,
                    VerticalAlignment = VerticalAlignment.Center,
                };
                Grid.SetColumn(t, i); g.Children.Add(t);
            }
            var b = new Border
            {
                Child = g, Padding = new Thickness(8, 5), CornerRadius = new CornerRadius(5),
                Background = r.State == 0 ? new SolidColorBrush(Color.FromArgb(0x22, Ui.Good.R, Ui.Good.G, Ui.Good.B)) : Ui.B(Ui.Card),
                Cursor = r.Hz > 0 ? new Cursor(StandardCursorType.Hand) : Cursor.Default,
            };
            if (r.Hz > 0)
            {
                ToolTip.SetTip(b, Lang.T("Doppio clic: QSY e nominativo", "Double-click: QSY and callsign", "Doppelklick: Frequenz einstellen und Rufzeichen übernehmen", "Double-clic : QSY et indicatif"));
                b.DoubleTapped += (_, _) => RowChosen?.Invoke(r);
            }
            return b;
        }
    }
}
