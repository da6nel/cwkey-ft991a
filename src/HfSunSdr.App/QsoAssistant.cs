// CWKey FT-991A Edition (DA6NEL) — QSO-Assistent und Liste der letzten QSOs
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;

namespace HfSunSdr.App
{
    /// <summary>
    /// Rechte Spalte neben dem dekodierten Text: oben die Gegenstation (Rufzeichen, Land, Name, QTH, Locator,
    /// Entfernung und Richtung, schon gearbeitet), Rapport, Name und QTH für das Log; darunter die letzten QSOs mit dem
    /// Ergebnis der Uploads.
    /// </summary>
    public sealed class QsoAssistant : Grid
    {
        private static readonly IBrush Muted = Ui.B(Ui.Muted);
        private static readonly IBrush AutoLine = Ui.B(Ui.Good);
        private static readonly IBrush FieldLine = Ui.B(Ui.FieldLine);
        private static readonly IBrush NewBg = new SolidColorBrush(Color.FromRgb(0x3D, 0x2A, 0x14));
        private static readonly IBrush NewFg = new SolidColorBrush(Color.FromRgb(0xFF, 0xA6, 0x57));

        private readonly TextBlock _title = Ui.Engraved(new TextBlock());
        private readonly TextBlock _call = new() { FontFamily = Ui.DaMono, FontSize = 25, FontWeight = FontWeight.Bold, Foreground = Brushes.White, TextTrimming = TextTrimming.CharacterEllipsis };
        private readonly TextBlock _entity = new() { FontSize = 11, Foreground = Ui.B(Ui.Text), VerticalAlignment = VerticalAlignment.Center };
        private readonly Border _entityBox;
        private readonly WrapPanel _badges = new() { Orientation = Orientation.Horizontal };
        // „Schon gearbeitet“: roter Balken über die ganze Breite mit weißer Schrift, damit man es sofort sieht
        private static readonly IBrush WorkedRed = new SolidColorBrush(Color.FromRgb(0xC6, 0x28, 0x28));
        private static readonly IBrush WorkedRedLine = new SolidColorBrush(Color.FromRgb(0xE5, 0x4B, 0x4B));
        private readonly Border _workedBar = new()
        {
            Background = WorkedRed, BorderBrush = WorkedRedLine, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(5),
            Padding = new Thickness(10, 5), Margin = new Thickness(0, 0, 0, 4), IsVisible = false, HorizontalAlignment = HorizontalAlignment.Stretch,
        };
        private readonly TextBlock _name = Value(), _qth = Value(), _grid = Value(), _dist = Value();
        private readonly TextBlock _hint = new() { FontSize = 11, Foreground = Ui.B(Ui.Muted), TextWrapping = TextWrapping.Wrap };
        private readonly StackPanel _details = new() { Spacing = 7 };
        // letzte QSOs in zwei Spalten: links die neueren, rechts die älteren; immer zwei Zeilen (4 QSOs), mehr im Logbuch
        public const int RecentMax = 10;
        private readonly Grid _recentRows = new();
        private Button _recentLink = null!;
        private readonly TextBlock _recentEmpty;
        private bool _rcvdAuto, _nameAuto, _qthAuto;
        // zuletzt automatisch eingetragene Werte: weicht der Text davon ab, hat ihn jemand von Hand geändert
        private string? _autoRcvd = "599", _autoName = "", _autoQth = "";

        /// <summary>Knopf „QRZ.com ↗“ oder Rechtsklick auf das Rufzeichen: Seite des Rufzeichens im Browser öffnen.</summary>
        public event Action<string>? OpenQrz;
        /// <summary>„alle im Logbuch ›“: Logbuch öffnen.</summary>
        public event Action? OpenLog;
        private readonly TextBlock _qrzStatus = new() { FontSize = 11, TextWrapping = TextWrapping.Wrap, IsVisible = false };
        private readonly Button _qrzButton;
        private readonly TextBlock _thirdLabel = new() { FontSize = 10, Foreground = Muted };
        private readonly Border _dupe;
        private readonly Grid _fields = new();
        private readonly List<StackPanel> _fieldPanels = new();
        private bool _contest;

        public TextBox RstSent { get; }
        public TextBox RstRcvd { get; }
        public TextBox OpName { get; }
        /// <summary>QTH der Gegenstation fürs Log (ADIF-Feld QTH).</summary>
        public TextBox OpQth { get; }

        /// <summary>Die Felder Rapport empfangen, Name oder QTH wurden von Hand geändert (dann nicht mehr automatisch füllen).</summary>
        public bool RcvdManual { get; private set; }
        public bool NameManual { get; private set; }
        public bool QthManual { get; private set; }

        public QsoAssistant()
        {
            // oben der Assistent mit dem Platz, der übrig bleibt (bei Bedarf zum Rollen), darunter immer die letzten QSOs
            // in fester Höhe: so verschwindet die Liste nie, auch nicht bei niedrigen Fenstern
            RowDefinitions = new RowDefinitions("*,Auto");
            Width = 300;

            _entityBox = new Border { Child = _entity, Background = Ui.B(Ui.Btn), BorderBrush = FieldLine, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(6, 1), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0), IsVisible = false };
            _qrzButton = new Button
            {
                Content = "QRZ.com ↗", FontSize = 11, Padding = new Thickness(7, 1), MinHeight = 0, Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center,
                Foreground = Ui.B(Ui.AccentText), Background = Brushes.Transparent, BorderBrush = Ui.B(Ui.Accent), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(5), IsVisible = false,
            };
            ToolTip.SetTip(_qrzButton, Lang.T("Apre la pagina del nominativo su qrz.com nel browser", "Opens the callsign page on qrz.com in the browser", "Öffnet die Seite des Rufzeichens auf qrz.com im Browser", "Ouvre la page de l’indicatif sur qrz.com dans le navigateur"));
            _qrzButton.Click += (_, _) => { if (CurrentCall.Length > 0) OpenQrz?.Invoke(CurrentCall); };
            _call.PointerPressed += (_, e) =>
            {
                if (CurrentCall.Length > 0 && e.GetCurrentPoint(_call).Properties.IsRightButtonPressed) { OpenQrz?.Invoke(CurrentCall); e.Handled = true; }
            };
            ToolTip.SetTip(_call, Lang.T("Clic destro: apre qrz.com", "Right-click: opens qrz.com", "Rechtsklick: öffnet qrz.com", "Clic droit : ouvre qrz.com"));
            _dupe = new Border
            {
                Child = new TextBlock { Text = Lang.T("DOPPIO", "DUPE", "DOPPELT", "DOUBLON"), FontSize = 11, FontWeight = FontWeight.Bold, Foreground = Brushes.White },
                Background = Ui.B(Ui.BadFill), CornerRadius = new CornerRadius(10), Padding = new Thickness(9, 2), Margin = new Thickness(0, 0, 6, 4), IsVisible = false,
            };
            var callRow = new DockPanel();
            DockPanel.SetDock(_entityBox, Dock.Right);
            DockPanel.SetDock(_qrzButton, Dock.Right);
            callRow.Children.Add(_entityBox); callRow.Children.Add(_qrzButton); callRow.Children.Add(_call);

            var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*"), RowDefinitions = new RowDefinitions("Auto,Auto") };
            void Cell(string label, TextBlock v, int r, int c)
            {
                var p = new StackPanel { Spacing = 1, Margin = new Thickness(0, 0, 8, 5) };
                p.Children.Add(new TextBlock { Text = label, FontSize = 10, Foreground = Muted });
                p.Children.Add(v);
                Grid.SetRow(p, r); Grid.SetColumn(p, c);
                grid.Children.Add(p);
            }
            Cell(Lang.T("Nome", "Name", "Name", "Prénom"), _name, 0, 0);
            Cell("QTH", _qth, 0, 1);
            Cell("Locator", _grid, 1, 0);
            Cell(Lang.T("Distanza · direzione", "Distance · bearing", "Entfernung · Richtung", "Distance · azimut"), _dist, 1, 1);
            _grid.FontFamily = Ui.DaMono; _dist.FontFamily = Ui.DaMono;

            RstSent = Box("599"); RstRcvd = Box("599"); OpName = Box(""); OpQth = Box("");
            // TextChanged kommt in Avalonia erst nach dem Setzen: von Hand ist nur, was vom automatischen Wert abweicht
            RstRcvd.TextChanged += (_, _) => { if (RstRcvd.Text != _autoRcvd) { RcvdManual = true; _rcvdAuto = false; Mark(); } };
            OpName.TextChanged += (_, _) => { if (OpName.Text != _autoName) { NameManual = true; _nameAuto = false; Mark(); } };
            OpQth.TextChanged += (_, _) => { if (OpQth.Text != _autoQth) { QthManual = true; _qthAuto = false; Mark(); } };
            // normal zwei Zeilen: oben die Rapporte, darunter Name und QTH nebeneinander;
            // im Contest eine Zeile wie bisher: RST gesendet · RST erhalten · Austausch, kein QTH
            Field(Lang.T("RST dato", "RST sent", "RST gesendet", "RST envoyé"), RstSent);
            Field(Lang.T("RST ricevuto", "RST rcvd", "RST erhalten", "RST reçu"), RstRcvd);
            Field(Lang.T("Nome", "Name", "Name", "Prénom"), OpName);
            Field("QTH", OpQth);
            LayoutFields();
            ToolTip.SetTip(OpQth, Lang.T("QTH della stazione, va nel log (campo ADIF QTH)", "Station's QTH, goes into the log (ADIF field QTH)", "QTH der Gegenstation, geht ins Log (ADIF-Feld QTH)", "QTH de la station, va dans le carnet (champ ADIF QTH)"));
            ToolTip.SetTip(RstSent, Lang.T("Il rapporto che dai ({RST} nelle macro)", "The report you give ({RST} in the macros)", "Der Rapport, den du gibst ({RST} in den Makros)", "Le report que vous donnez ({RST} dans les macros)"));

            _details.Children.AddRange(new Control[] { callRow, _badges, _workedBar, grid, _fields, _hint, _qrzStatus });
            var top = new StackPanel { Spacing = 7 };
            top.Children.Add(_title);
            top.Children.Add(_details);
            // Letzte QSOs: keine eigene Kachel mehr, sondern ein Textlink unten im Assistenten, der ein Popup öffnet
            // (der Assistent bekommt die ganze Höhe)
            _recentLink = new Button
            {
                FontSize = 11, Padding = new Thickness(0, 4, 0, 0), MinHeight = 0, HorizontalAlignment = HorizontalAlignment.Left,
                Background = Brushes.Transparent, BorderThickness = new Thickness(0), Foreground = Ui.B(Ui.AccentText),
            };
            foreach (var k in new[] { "ButtonBackgroundPointerOver", "ButtonBackgroundPressed" }) _recentLink.Resources[k] = Brushes.Transparent;
            _recentLink.Resources["ButtonForegroundPointerOver"] = Ui.B(Ui.AccentHover);
            ToolTip.SetTip(_recentLink, Lang.T("Mostra gli ultimi QSO", "Shows the recent QSOs", "Zeigt die letzten QSOs", "Affiche les derniers QSO"));
            var linkRow = new Border { Child = _recentLink, BorderBrush = Ui.B(Ui.Line), BorderThickness = new Thickness(0, 1, 0, 0), Margin = new Thickness(0, 6, 0, 0) };
            var topDock = new DockPanel();
            DockPanel.SetDock(linkRow, Dock.Bottom);
            topDock.Children.Add(linkRow);
            topDock.Children.Add(new ScrollViewer { Content = top, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled });
            var topCard = Card(topDock);
            topCard.Padding = new Thickness(14, 10, 14, 8);
            Grid.SetRowSpan(topCard, 2);
            Children.Add(topCard);

            _recentEmpty = new TextBlock { Text = Lang.T("Nessun QSO registrato", "No QSOs logged yet", "Noch keine QSOs geloggt", "Aucun QSO enregistré"), FontSize = 11, Foreground = Muted };
            var recentTitle = Ui.Engraved(new TextBlock { Text = Lang.T("ULTIMI QSO", "RECENT QSOS", "LETZTE QSOs", "DERNIERS QSO"), VerticalAlignment = VerticalAlignment.Center });
            var allLink = new Button
            {
                Content = Ui.AsIs(Lang.T("tutti nel log ›", "all in the logbook ›", "alle im Logbuch ›", "tous dans le carnet ›")), FontSize = 11, Padding = new Thickness(4, 0), MinHeight = 0,
                Background = Brushes.Transparent, BorderThickness = new Thickness(0), Foreground = Ui.B(Ui.AccentText), VerticalAlignment = VerticalAlignment.Center,
            };
            ToolTip.SetTip(allLink, Lang.T("Apre il log: tutti i QSO, modificare, controllare, esportare (Ctrl + L)", "Opens the logbook: all QSOs, edit, check, export (Ctrl + L)", "Öffnet das Logbuch: alle QSOs, bearbeiten, prüfen, exportieren (Strg + L)", "Ouvre le carnet de trafic : tous les QSO, modifier, vérifier, exporter (Ctrl + L)"));
            var recentHead = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
            DockPanel.SetDock(allLink, Dock.Right);
            recentHead.Children.Add(allLink); recentHead.Children.Add(recentTitle);
            var pop = new StackPanel { Width = 300 };
            pop.Children.Add(recentHead);
            pop.Children.Add(_recentRows);
            pop.Children.Add(_recentEmpty);
            var flyout = new Flyout { Content = new Border { Child = pop, Padding = new Thickness(4, 2) }, Placement = PlacementMode.TopEdgeAlignedLeft };
            _recentLink.Flyout = flyout;
            allLink.Click += (_, _) => { flyout.Hide(); OpenLog?.Invoke(); };
            SetRecent(Array.Empty<(DateTime, string, string, string, bool)>());

            Clear(qrzActive: false);
        }

        private string CurrentCall => _call.Text is { Length: > 2 } c && c != "—" ? c : "";

        /// <summary>Contest-Ebene: drittes Feld = erhaltener Austausch statt Name.</summary>
        public void SetContestMode(bool on)
        {
            if (_contest == on) return;
            _contest = on;
            _thirdLabel.Text = on ? Lang.T("Ricevuto", "Received", "Erhalten", "Reçu") : Lang.T("Nome", "Name", "Name", "Prénom");
            ToolTip.SetTip(OpName, on ? Lang.T("Scambio ricevuto (numero, DOK …), preso dal testo", "Received exchange (number, DOK …), taken from the text", "Erhaltener Austausch (Nummer, DOK …), aus dem Text übernommen", "Échange reçu (numéro, DOK …), relevé dans le texte") : null);
            LayoutFields();
        }

        private void Field(string label, TextBox tb)
        {
            var p = new StackPanel { Spacing = 3 };
            if (tb == OpName) { _thirdLabel.Text = label; p.Children.Add(_thirdLabel); }
            else p.Children.Add(new TextBlock { Text = label, FontSize = 10, Foreground = Muted });
            p.Children.Add(tb);
            _fieldPanels.Add(p);
            _fields.Children.Add(p);
        }

        /// <summary>Felder anordnen: normal 2 × 2 (Rapporte; Name und QTH), im Contest 3 in einer Zeile ohne QTH.</summary>
        private void LayoutFields()
        {
            if (_fieldPanels.Count < 4) return;
            int cols = _contest ? 3 : 2;
            _fields.ColumnDefinitions = new ColumnDefinitions(_contest ? "*,*,*" : "*,*");
            _fields.RowDefinitions = new RowDefinitions(_contest ? "Auto" : "Auto,Auto");
            for (int i = 0; i < 4; i++)
            {
                var p = _fieldPanels[i];
                int r = _contest ? 0 : i / 2, c = _contest ? i : i % 2;
                p.IsVisible = !(_contest && i == 3);
                Grid.SetRow(p, r); Grid.SetColumn(p, Math.Min(c, cols - 1));
                p.Margin = new Thickness(c == 0 ? 0 : 4, r == 0 ? 0 : 6, c == cols - 1 ? 0 : 4, 0);
            }
        }

        /// <summary>Warnung „doppelt“ (Station schon im Contest-Log auf diesem Band).</summary>
        public void SetDupe(bool on) => _dupe.IsVisible = on;

        /// <summary>Statuszeile für QRZ.com: grün, wenn Daten geladen; gelb mit Grund, wenn nicht; null = ausblenden.</summary>
        public void SetQrzStatus(string? text, bool ok)
        {
            _qrzStatus.IsVisible = !string.IsNullOrEmpty(text);
            _qrzStatus.Text = text ?? "";
            _qrzStatus.Foreground = ok ? Ui.B(Ui.Good) : new SolidColorBrush(Color.FromRgb(0xE3, 0xB3, 0x41));
        }

        private static TextBlock Value() => new() { FontSize = 12, Foreground = Ui.B(Ui.Text), TextTrimming = TextTrimming.CharacterEllipsis, Text = "—" };

        private static TextBox Box(string text) => new()
        { VerticalContentAlignment = VerticalAlignment.Center,
            Text = text, FontFamily = Ui.DaMono, Padding = new Thickness(6, 3), MinHeight = 26, HorizontalAlignment = HorizontalAlignment.Stretch,
        };

        private static Border Card(Control child) => new()
        {
            Child = child, Background = Ui.B(Ui.Card), BorderBrush = Ui.B(Ui.Line), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(14, 12),
        };

        /// <summary>Grüner Rahmen um Felder, die aus dem dekodierten Text kommen.</summary>
        private void Mark()
        {
            RstRcvd.BorderBrush = _rcvdAuto ? AutoLine : FieldLine;
            OpName.BorderBrush = _nameAuto ? AutoLine : FieldLine;
            OpQth.BorderBrush = _qthAuto ? AutoLine : FieldLine;
            _hint.IsVisible = _rcvdAuto || _nameAuto || _qthAuto;
            _hint.Text = Lang.T("Bordo verde: preso dal testo decodificato", "Green border: taken from the decoded text", "Grün umrandet: aus dem dekodierten Text übernommen", "Bordure verte : repris du texte décodé");
            ToolTip.SetTip(_hint, null);
        }

        /// <summary>Kein Rufzeichen: leere Karte mit Hinweis.</summary>
        public void Clear(bool qrzActive)
        {
            _title.Text = qrzActive ? Lang.T("ASSISTENTE QSO · QRZ.COM", "QSO ASSISTANT · QRZ.COM", "QSO-ASSISTENT · QRZ.COM", "ASSISTANT QSO · QRZ.COM") : Lang.T("ASSISTENTE QSO", "QSO ASSISTANT", "QSO-ASSISTENT", "ASSISTANT QSO");
            _call.Text = "—";
            _call.Foreground = Muted;
            _qrzButton.IsVisible = false;
            _dupe.IsVisible = false;
            _qrzStatus.IsVisible = false;
            _entityBox.IsVisible = false;
            _badges.Children.Clear();
            _workedBar.IsVisible = false;
            _name.Text = _qth.Text = _grid.Text = _dist.Text = "—";
            _autoRcvd = "599"; _autoName = ""; _autoQth = "";
            RstRcvd.Text = "599"; OpName.Text = ""; OpQth.Text = "";
            RcvdManual = NameManual = QthManual = false;
            _rcvdAuto = _nameAuto = _qthAuto = false;
            Mark();
            _hint.IsVisible = true;
            _hint.Text = Lang.T("Nominativo → nome, QTH, QSO precedenti", "Callsign → name, QTH, earlier QSOs", "Rufzeichen eingeben → Name, QTH, frühere QSOs", "Indicatif → prénom, QTH, QSO précédents");
            ToolTip.SetTip(_hint, Lang.T("Scrivi o scegli un nominativo: qui compaiono nome, QTH, distanza e i QSO già fatti", "Type or pick a callsign: name, QTH, distance and earlier QSOs appear here", "Rufzeichen eingeben oder übernehmen: hier erscheinen Name, QTH, Entfernung und frühere QSOs", "Saisir ou choisir un indicatif : prénom, QTH, distance et QSO précédents s’affichent ici"));
        }

        /// <summary>Neues Rufzeichen: Land aus cty.dat, frühere QSOs; die QRZ-Daten kommen mit <see cref="SetDetails"/>.</summary>
        public void SetCall(string call, string? entity, bool qrzActive, IReadOnlyList<string> workedBands, string? band)
        {
            Clear(qrzActive);
            _call.Text = call;
            _call.Foreground = Brushes.White;
            _qrzButton.IsVisible = true;
            _entityBox.IsVisible = entity != null;
            _entity.Text = entity ?? "";
            _hint.IsVisible = false;
            _badges.Children.Clear();
            _badges.Children.Add(_dupe);
            bool onBand = band != null && workedBands.Contains(band);
            if (band != null && !onBand)
                _badges.Children.Add(Badge(Lang.T($"Nuovo su {band}", $"New on {band}", $"Neu auf {band}", $"Nouveau sur {band}"), NewBg, NewFg, null));
            if (workedBands.Count > 0)
            {
                var bands = new List<string>();
                foreach (var b in workedBands) if (!bands.Contains(b)) bands.Add(b);
                string txt = Lang.T($"Già collegato: {workedBands.Count}× ({string.Join(", ", bands)})", $"Worked before: {workedBands.Count}× ({string.Join(", ", bands)})", $"Schon gearbeitet: {workedBands.Count}× ({string.Join(", ", bands)})", $"Déjà contacté : {workedBands.Count}× ({string.Join(", ", bands)})");
                _workedBar.Child = new TextBlock { Text = "⚠  " + txt, FontSize = 12, FontWeight = FontWeight.Bold, Foreground = Brushes.White, LetterSpacing = 0.3, TextTrimming = TextTrimming.CharacterEllipsis };
                _workedBar.IsVisible = true;
            }
            else
                _badges.Children.Add(Badge(Lang.T("Primo QSO", "First QSO", "Erstes QSO", "Premier QSO"), Ui.B(Ui.Btn), Ui.B(Ui.Text), FieldLine));
        }

        private static Border Badge(string text, IBrush bg, IBrush fg, IBrush? line) => new()
        {
            Child = new TextBlock { Text = text, FontSize = 11, FontWeight = FontWeight.SemiBold, Foreground = fg },
            Background = bg, BorderBrush = line, BorderThickness = new Thickness(line == null ? 0 : 1), CornerRadius = new CornerRadius(10),
            Padding = new Thickness(9, 2), Margin = new Thickness(0, 0, 6, 4),
        };

        /// <summary>Name, QTH, Locator, Entfernung · Richtung (leere Werte = «—»).</summary>
        public void SetDetails(string? name, string? qth, string? grid, string? dist)
        {
            _name.Text = string.IsNullOrWhiteSpace(name) ? "—" : name;
            _qth.Text = string.IsNullOrWhiteSpace(qth) ? "—" : qth;
            _grid.Text = string.IsNullOrWhiteSpace(grid) ? "—" : grid;
            _dist.Text = string.IsNullOrWhiteSpace(dist) ? "—" : dist;
        }

        /// <summary>Rapport, Name bzw. QTH aus dem Text übernehmen, solange das Feld nicht von Hand geändert wurde.</summary>
        public void AutoFill(string? rst, string? name, string? qth = null)
        {
            if (rst != null && !RcvdManual && RstRcvd.Text != rst) { _autoRcvd = rst; RstRcvd.Text = rst; _rcvdAuto = true; }
            if (name != null && !NameManual && OpName.Text != name) { _autoName = name; OpName.Text = name; _nameAuto = true; }
            if (qth != null && !_contest && !QthManual && OpQth.Text != qth) { _autoQth = qth; OpQth.Text = qth; _qthAuto = true; }
            Mark();
        }

        /// <summary>Letzte QSOs (im Popup hinter dem Textlink): Uhrzeit, Rufzeichen, Band; ein Punkt zeigt das Ergebnis
        /// der Uploads (grün alles gut, orange etwas fehlgeschlagen; Einzelheiten als Hinweis beim Überfahren).</summary>
        public void SetRecent(IEnumerable<(DateTime utc, string call, string band, string status, bool ok)> rows)
        {
            _recentRows.Children.Clear();
            _recentRows.RowDefinitions.Clear();
            var list = rows.Take(RecentMax).ToList();
            for (int r = 0; r < list.Count; r++) _recentRows.RowDefinitions.Add(new RowDefinition(new GridLength(22)));
            _recentLink.Content = Ui.AsIs(list.Count == 0 ? Lang.T("Ultimi QSO ›", "Recent QSOs ›", "Letzte QSOs ›", "Derniers QSO ›")
                : Lang.T($"Ultimi QSO ({list.Count}) · {list[0].call} ›", $"Recent QSOs ({list.Count}) · {list[0].call} ›", $"Letzte QSOs ({list.Count}) · zuletzt {list[0].call} ›", $"Derniers QSO ({list.Count}) · {list[0].call} ›"));
            for (int i = 0; i < list.Count; i++)
            {
                var (utc, call, band, status, ok) = list[i];
                var g = new Grid { ColumnDefinitions = new ColumnDefinitions("32,*,Auto,Auto"), VerticalAlignment = VerticalAlignment.Center };
                var t = new TextBlock { Text = utc == DateTime.MinValue ? "" : utc.ToString("HH:mm", CultureInfo.InvariantCulture), FontFamily = Ui.DaMono, FontSize = 11, Foreground = Muted, VerticalAlignment = VerticalAlignment.Center };
                var c = new TextBlock { Text = call, FontFamily = Ui.DaMono, FontSize = 11, FontWeight = FontWeight.Bold, Foreground = Brushes.White, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 4, 0) };
                var b = new TextBlock { Text = band.Replace(" ", ""), FontFamily = Ui.DaMono, FontSize = 11, Foreground = Muted, VerticalAlignment = VerticalAlignment.Center };
                Grid.SetColumn(c, 1); Grid.SetColumn(b, 2);
                g.Children.AddRange(new Control[] { t, c, b });
                if (status.Length > 0)
                {
                    var dot = new TextBlock { Text = "●", FontSize = 8, Foreground = ok ? Ui.B(Ui.Good) : NewFg, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 0, 0) };
                    ToolTip.SetTip(dot, status);
                    Grid.SetColumn(dot, 3);
                    g.Children.Add(dot);
                }
                var cell = new Border { Child = g, BorderBrush = Ui.B(Ui.Line), BorderThickness = new Thickness(0, 0, 0, 1) };
                Grid.SetRow(cell, i);
                _recentRows.Children.Add(cell);
            }
            _recentEmpty.IsVisible = list.Count == 0;
        }
    }
}
