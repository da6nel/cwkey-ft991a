// CWKey FT-991A Edition (DA6NEL) — DX-Alarm mit eigener Wunschliste (nur optisch, kein Ton) und Farben für gearbeitete Stationen.
// Quellen wie bei den Aktionen: Reverse Beacon Network, eigener DX-Cluster, eigener Decoder.
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using HfSunSdr.Logging;
using HfSunSdr.Rig;

namespace HfSunSdr.App
{
    public sealed partial class MainWindow
    {
        private sealed class DxSeen
        {
            public string Call = "", Info = "", Source = "";
            public long Hz;
            public DateTime Utc, FirstUtc;
        }

        internal static readonly Color DxBlue = Color.FromRgb(0x5A, 0xD2, 0xFF);
        /// <summary>Farben der Rufzeichen: neu (grün), auf anderem Band gearbeitet (gelb), auf diesem Band gearbeitet (rot).</summary>
        internal static readonly Color WorkedOther = Color.FromRgb(0xF2, 0xCC, 0x60), WorkedHere = Color.FromRgb(0xFF, 0x7B, 0x72);

        private readonly AwardAction _dxList = new() { Name = "DX", Stations = new List<AwardStation>() };
        private string? _dxListText;
        private readonly Dictionary<string, DxSeen> _dxSeen = new(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _dxHidden = new(StringComparer.OrdinalIgnoreCase);
        private readonly StringBuilder _dxHeard = new();
        private Border? _dxBar, _dxTextBox;
        private TextBlock? _dxText;
        private DxSeen? _dxShown;
        private Button? _dxBtn;
        private DxWindow? _dxWin;

        /// <summary>Wunschliste aus den Einstellungen übernehmen, wenn sie sich geändert hat.</summary>
        private bool DxActive
        {
            get
            {
                if (!ReferenceEquals(_dxListText, _s.DxAlertList)) { _dxListText = _s.DxAlertList; _dxList.SetListText(_s.DxAlertList ?? ""); }
                return _s.DxAlertOn && _dxList.Stations.Count > 0;
            }
        }

        private Button BuildDxButton()
        {
            _dxBtn = new Button { Content = "DX", Padding = new Thickness(9, 8, 9, 2), FontSize = 11, Classes = { "led" } };
            ToolTip.SetTip(_dxBtn, Lang.T("Allarme DX: la tua lista dei desideri (solo visivo). Acceso quando la lista è attiva", "DX alert: your own wish list (visual only). Lit when the list is active", "DX-Alarm: eigene Wunschliste (nur optisch). Leuchtet, wenn die Liste aktiv ist", "Alerte DX : votre liste de souhaits (visuelle seulement). Allumé quand la liste est active"));
            _dxBtn.Click += (_, _) => OpenDxWindow();
            return _dxBtn;
        }

        /// <summary>Leiste über dem Wasserfall; nur zu sehen, solange eine gewünschte Station gemeldet ist.</summary>
        private Control BuildDxBar()
        {
            var nameBox = new Border
            {
                Child = new TextBlock { Text = Lang.T("ALLARME DX", "DX ALERT", "DX-ALARM", "ALERTE DX"), FontSize = 11, FontFamily = Ui.DaMono, LetterSpacing = 1, Foreground = Ui.B(Ui.OnAccent), FontWeight = FontWeight.Bold, VerticalAlignment = VerticalAlignment.Center },
                Background = Ui.B(DxBlue), CornerRadius = new CornerRadius(4), Padding = new Thickness(7, 2), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0),
            };
            _dxText = new TextBlock { FontSize = 13, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, Foreground = Ui.B(DxBlue) };
            _dxTextBox = new Border { Child = _dxText, Background = Brushes.Transparent, CornerRadius = new CornerRadius(5), Padding = new Thickness(8, 2), Cursor = new Cursor(StandardCursorType.Hand) };
            ToolTip.SetTip(_dxTextBox, Lang.T("Clic: QSY e nominativo", "Click: QSY and callsign", "Klick: Frequenz einstellen und Rufzeichen übernehmen", "Clic : QSY et indicatif"));
            _dxTextBox.PointerPressed += (_, e) => { if (e.GetCurrentPoint(_dxTextBox).Properties.IsLeftButtonPressed && _dxShown != null) AwardGo(_dxShown.Call, _dxShown.Hz); };
            var list = new Button { Content = Lang.T("Lista ›", "List ›", "Liste ›", "Liste ›"), Padding = new Thickness(10, 8, 10, 3), FontSize = 11, Foreground = Ui.B(DxBlue), VerticalAlignment = VerticalAlignment.Center, Classes = { "led" } };
            list.Click += (_, _) => OpenDxWindow();
            var hide = new Button { Content = "✕", Padding = new Thickness(8, 4), FontSize = 11, Background = Brushes.Transparent, BorderThickness = new Thickness(0), Foreground = Ui.B(Ui.Muted), VerticalAlignment = VerticalAlignment.Center };
            ToolTip.SetTip(hide, Lang.T("Non mostrare più questa stazione su questa banda fino al prossimo avvio", "Do not show this station on this band again until the next start", "Diese Station auf diesem Band bis zum nächsten Start nicht mehr zeigen", "Ne plus afficher cette station sur cette bande jusqu’au prochain démarrage"));
            hide.Click += (_, _) => { if (_dxShown != null) { _dxHidden.Add(DxKey(_dxShown)); DxTick(); } };
            var right = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
            right.Children.Add(list); right.Children.Add(hide);
            var dock = new DockPanel();
            DockPanel.SetDock(nameBox, Dock.Left); DockPanel.SetDock(right, Dock.Right);
            dock.Children.Add(nameBox); dock.Children.Add(right); dock.Children.Add(_dxTextBox);
            return _dxBar = new Border
            {
                Child = dock, Margin = new Thickness(6, 2, 6, 2), Padding = new Thickness(6, 4), CornerRadius = new CornerRadius(7),
                Background = Ui.B(Ui.Box), BorderBrush = Ui.B(Ui.Line), BorderThickness = new Thickness(1), IsVisible = false,
            };
        }

        private static string DxKey(DxSeen s) => s.Call + "|" + Adif.Band(s.Hz);

        private void DxHeardText(string t)
        {
            if (!DxActive) return;
            _dxHeard.Append(t);
            if (_dxHeard.Length > 400) _dxHeard.Remove(0, _dxHeard.Length - 200);
        }

        private void DxSpot(string call, long hz, DateTime utc, string comment, string source)
        {
            if (hz <= 0 || _dxList.Match(call) is not { } st || !IsCwSpot(hz, comment)) return;
            string key = call.ToUpperInvariant();
            if (_dxSeen.TryGetValue(key, out var old))
            {
                if (utc < old.Utc) return;
                if (Adif.Band(old.Hz) != Adif.Band(hz)) old.FirstUtc = DateTime.UtcNow;
                old.Hz = hz; old.Utc = utc; old.Source = source;
                return;
            }
            string info = st.Country.Length > 0 ? st.Country : _engine.Cty?.Check(key).Entity?.Name ?? "";
            _dxSeen[key] = new DxSeen { Call = key, Info = info, Hz = hz, Utc = utc, FirstUtc = DateTime.UtcNow, Source = source };
        }

        /// <summary>Etwa alle 2 s: Meldungen sammeln, Leiste und Fenster aktualisieren.</summary>
        private void DxTick()
        {
            if (_dxBar == null) return;
            bool on = DxActive;
            if (_dxBtn != null) Ui.SetLed(_dxBtn, on);
            if (!on) { _dxSeen.Clear(); _dxHeard.Clear(); _dxShown = null; _dxBar.IsVisible = false; _dxWin?.Show(new List<AwardRow>()); return; }
            var now = DateTime.UtcNow;
            if (_s.DxAlertRbn && _engine.Rbn is { } rbn) foreach (var sp in rbn.Spots(1_000_000, 60_000_000)) DxSpot(sp.Call, sp.FrequencyHz, sp.Utc, sp.Comment, "RBN");
            if (_engine.Cluster is { } cl) foreach (var sp in cl.Spots(1_000_000, 450_000_000)) DxSpot(sp.Call, sp.FrequencyHz, sp.Utc, sp.Comment, "Cluster");
            if (_dxHeard.Length > 0 && _engine.Tci?.Ready == true)
            {
                string txt = _dxHeard.ToString().ToUpperInvariant();
                _dxHeard.Clear();
                foreach (Match m in AwardToken.Matches(txt))
                    if (_engine.Cty?.Check(m.Value).Valid != false) DxSpot(m.Value, _engine.Tci.FreqA, now, "CW", Lang.T("sentito", "heard", "gehört", "entendu"));
            }
            foreach (var k in _dxSeen.Where(p => now - p.Value.Utc > AwardMaxAge || _dxList.Match(p.Key) == null).Select(p => p.Key).ToList()) _dxSeen.Remove(k);

            var rows = new List<AwardRow>();
            DxSeen? best = null;
            foreach (var s in _dxSeen.Values.OrderByDescending(x => x.FirstUtc).ThenByDescending(x => x.Utc))
            {
                string band = Adif.Band(s.Hz);
                var lc = License.Check(_s.LicenseClass, s.Hz);
                var state = WorkedInfo.Of(_adif, s.Call, band, out var bands);
                int st = !lc.Unset && !lc.Allowed ? 2 : state == WorkedState.ThisBand ? 1 : 0;
                if (st == 0 && best == null && !_dxHidden.Contains(DxKey(s))) best = s;
                rows.Add(new AwardRow
                {
                    Call = s.Call, Country = s.Info, Hz = s.Hz, Freq = AwardKhz(s.Hz), Band = PrettyBand(band), Age = AwardAge(now - s.Utc), Source = s.Source, State = st,
                    Today = st == 2 ? Lang.T($"non per classe {lc.ClassName}", $"not for class {lc.ClassName}", $"nicht für Klasse {lc.ClassName}", $"pas pour la classe {lc.ClassName}")
                        : bands.Count == 0 ? Lang.T("nuova", "new", "neu", "nouvelle") : string.Join(", ", bands.Select(PrettyBand)),
                });
            }
            _dxShown = best;
            _dxBar.IsVisible = best != null;
            if (best != null)
            {
                string band = PrettyBand(Adif.Band(best.Hz));
                bool fresh = (now - best.FirstUtc).TotalSeconds < 60;
                _dxText!.Text = $"●  {best.Call}" + (best.Info.Length > 0 ? $"  ·  {best.Info}" : "") + $"  ·  {AwardKhz(best.Hz)} kHz  ·  {band}  ·  "
                    + ((now - best.Utc).TotalSeconds < 60 ? Lang.T("ora", "now", "gerade", "0 min") : Lang.T("da ", "", "vor ", "") + AwardAge(now - best.Utc)) + $"  ·  {best.Source}  —  "
                    + Lang.T($"non ancora collegata su {band}", $"not worked on {band} yet", $"auf {band} noch nicht gearbeitet", $"pas encore contactée sur {band}");
                _dxTextBox!.Background = new SolidColorBrush(Color.FromArgb(fresh ? (byte)0x40 : (byte)0x1C, DxBlue.R, DxBlue.G, DxBlue.B));
                _dxBar.BorderBrush = fresh ? Ui.B(DxBlue) : Ui.B(Ui.Line);
            }
            _dxWin?.Show(rows);
        }

        private void OpenDxWindow()
        {
            if (_dxWin != null) { _dxWin.Activate(); return; }
            var w = new DxWindow(_s);
            w.RowChosen += r => { w.Close(); AwardGo(r.Call, r.Hz); };
            DimFor(w);
            w.Saved += () => { _dxHidden.Clear(); _dirty = true; _chipsDirty = true; AwardTick(); DxTick(); };
            w.Closed += (_, _) => _dxWin = null;
            _dxWin = w;
            w.Show(this);
            DxTick();
        }

        // ================================================================ Farben für gearbeitete Stationen

        /// <summary>Stand eines Rufzeichens auf dem Band von <paramref name="hz"/>; im Contest zählt nur das Contest-Log.</summary>
        private WorkedState StateOf(string call, long hz, out List<string> bands)
        {
            if (!_s.WorkedColors || call.Length == 0) { bands = new List<string>(); return WorkedState.New; }
            if (_s.ContestMode)
            {
                bands = new List<string>();
                EnsureContest();
                if (hz <= 0 || !_contest!.IsDupe(call, hz)) return WorkedState.New;
                bands.Add(Adif.Band(hz));
                return WorkedState.ThisBand;
            }
            return WorkedInfo.Of(_adif, call, hz > 0 ? Adif.Band(hz) : null, out bands);
        }

        private string _chipBand = "";

        /// <summary>Anderes Band: die Farben der erkannten Rufzeichen neu bestimmen.</summary>
        private void WatchChipBand()
        {
            string b = (_engine.Tci?.Ready == true ? Adif.Band(_engine.Tci.FreqA) : "") + (_s.ContestMode ? "|c" : "");
            if (b == _chipBand) return;
            _chipBand = b; _chipsDirty = true;
        }
    }

    /// <summary>Fenster „DX-Alarm“: gemeldete Stationen der Wunschliste und die Liste zum Bearbeiten.</summary>
    public sealed class DxWindow : Window
    {
        public event Action<AwardRow>? RowChosen;
        public event Action? Saved;
        private readonly StackPanel _rows = new() { Spacing = 1 };
        private readonly TextBlock _empty = new() { FontSize = 12, Foreground = Ui.B(Ui.Muted), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(4, 6) };
        private const string Cols = "100,*,88,58,62,76,150";
        private readonly HfSunSdr.Settings.AppSettings _s;

        public DxWindow(HfSunSdr.Settings.AppSettings s)
        {
            Title = Lang.T("Allarme DX – CWKey", "DX alert – CWKey", "DX-Alarm – CWKey", "Alerte DX – CWKey");
            Width = 760; Height = 600; MinWidth = 660; MinHeight = 420;
            Background = Ui.B(Ui.Panel); FontSize = 12;

            TextBlock Cap(string t) => new() { Text = t, FontSize = 11, LetterSpacing = 1.5, Foreground = Ui.B(Ui.Muted), FontFamily = Ui.DaMono, Margin = new Thickness(0, 10, 0, 4) };
            var head = new Grid { ColumnDefinitions = new ColumnDefinitions(Cols), Margin = new Thickness(8, 0, 8, 2) };
            string[] hs = { Lang.T("Nominativo", "Callsign", "Rufzeichen", "Indicatif"), Lang.T("Nota", "Note", "Notiz", "Note"), Lang.T("Frequenza", "Frequency", "Frequenz", "Fréquence"), Lang.T("Banda", "Band", "Band", "Bande"), Lang.T("da", "ago", "vor", "il y a"), Lang.T("Fonte", "Source", "Quelle", "Source"), Lang.T("Collegata", "Worked", "Gearbeitet", "Contactée") };
            for (int i = 0; i < hs.Length; i++)
            {
                var t = new TextBlock { Text = hs[i].ToUpperInvariant(), FontSize = 10, LetterSpacing = 1, Foreground = Ui.B(Ui.Muted), FontFamily = Ui.DaMono, TextTrimming = TextTrimming.CharacterEllipsis };
                Grid.SetColumn(t, i); head.Children.Add(t);
            }
            var body = new StackPanel(); body.Children.Add(_rows); body.Children.Add(_empty);
            var scroll = new ScrollViewer { Content = body };

            var on = new CheckBox { Content = Lang.T("Allarme DX acceso (barra sopra la cascata, nessun suono)", "DX alert on (bar above the waterfall, no sound)", "DX-Alarm an (Leiste über dem Wasserfall, kein Ton)", "Alerte DX activée (barre au-dessus de la cascade, sans son)"), IsChecked = s.DxAlertOn };
            var rbn = new CheckBox { Content = Lang.T("Fonte: Reverse Beacon Network (skimmer CW nel mondo)", "Source: Reverse Beacon Network (CW skimmers worldwide)", "Quelle: Reverse Beacon Network (CW-Skimmer weltweit)", "Source : Reverse Beacon Network (skimmers CW du monde entier)"), IsChecked = s.DxAlertRbn };
            var list = new TextBox { Text = s.DxAlertList, AcceptsReturn = true, TextWrapping = TextWrapping.NoWrap, FontFamily = Ui.DaMono, FontSize = 12, Height = 150, Watermark = Lang.T("Lista ancora vuota. Esempio:\n   3Y0K  Bouvet\n   VP8*  Falkland\n   DL0ABC  club", "List is still empty. Example:\n   3Y0K  Bouvet\n   VP8*  Falklands\n   DL0ABC  club", "Noch keine Einträge. Beispiel:\n   3Y0K  Bouvet\n   VP8*  Falkland\n   DL0ABC  Clubstation", "Liste encore vide. Exemple :\n   3Y0K  Bouvet\n   VP8*  Malouines\n   DL0ABC  club") };
            _s = s;
            var hint = new TextBlock
            {
                Text = Lang.T("Una stazione per riga: nominativo, poi una nota. Segnaposto: ? = un carattere, * = qualsiasi (VP8*). L'allarme compare finché la stazione non è nel log su quella banda.",
                    "One station per line: callsign, then a note. Wildcards: ? = one character, * = any (VP8*). The alert shows until the station is in your log on that band.",
                    "Eine Station je Zeile: Rufzeichen, dahinter eine Notiz. Platzhalter: ? = ein Zeichen, * = beliebig viele (VP8*). Der Alarm erscheint, bis die Station auf diesem Band in deinem Log steht.",
                    "Une station par ligne : indicatif, puis une note. Jokers : ? = un caractère, * = n’importe quoi (VP8*). L’alerte s’affiche tant que la station n’est pas dans votre carnet sur cette bande."),
                FontSize = 11, Foreground = Ui.B(Ui.Muted), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4),
            };
            var save = new Button { Content = Lang.T("Salva", "Save", "Speichern", "Enregistrer"), Padding = new Thickness(14, 4), Background = Ui.B(Ui.Accent), Foreground = Ui.B(Ui.OnAccent), FontWeight = FontWeight.SemiBold };
            var status = new TextBlock { FontSize = 11, Foreground = Ui.B(Ui.Good), VerticalAlignment = VerticalAlignment.Center };
            save.Click += (_, _) =>
            {
                // aufgeräumt speichern: Großbuchstaben, keine doppelten Zeilen
                var a = new AwardAction { Stations = new List<AwardStation>() };
                a.SetListText(list.Text ?? "");
                list.Text = a.ListText();
                s.DxAlertList = list.Text; s.DxAlertOn = on.IsChecked == true; s.DxAlertRbn = rbn.IsChecked == true;
                int n = a.Stations.Count;
                status.Text = Lang.T($"Salvato: {n}", $"Saved: {n}", n == 1 ? "Gespeichert: 1 Eintrag" : $"Gespeichert: {n} Einträge", $"Enregistré : {n}");
                Saved?.Invoke();
            };
            var saveRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, Margin = new Thickness(0, 8, 0, 0) };
            saveRow.Children.Add(save); saveRow.Children.Add(status);

            var edit = new StackPanel { Spacing = 2 };
            edit.Children.Add(Cap(Lang.T("LISTA DEI DESIDERI", "WISH LIST", "WUNSCHLISTE", "LISTE DE SOUHAITS")));
            edit.Children.Add(hint); edit.Children.Add(list); edit.Children.Add(on); edit.Children.Add(rbn); edit.Children.Add(saveRow);
            var top = new StackPanel();
            top.Children.Add(Cap(Lang.T("SEGNALATE ORA", "REPORTED NOW", "GERADE GEMELDET", "SIGNALÉES EN CE MOMENT"))); top.Children.Add(head);
            var root = new DockPanel { Margin = new Thickness(14, 4, 14, 12) };
            DockPanel.SetDock(top, Dock.Top); DockPanel.SetDock(edit, Dock.Bottom);
            root.Children.Add(top); root.Children.Add(edit); root.Children.Add(scroll);
            Content = root;
            Show(new List<AwardRow>());
        }

        public void Show(List<AwardRow> rows)
        {
            _rows.Children.Clear();
            foreach (var r in rows) _rows.Children.Add(RowView(r));
            _empty.IsVisible = rows.Count == 0;
            _empty.Text = string.IsNullOrWhiteSpace(_s.DxAlertList) ? Lang.T("La lista dei desideri è ancora vuota: inserisci qui sotto le stazioni e salva.", "Your wish list is still empty: enter stations below and save.", "Deine Wunschliste ist noch leer: unten Stationen eintragen und speichern.", "Votre liste de souhaits est encore vide : saisir des stations ci-dessous et enregistrer.")
                : Lang.T("Nessuna stazione della lista segnalata in CW negli ultimi 15 minuti.", "No station from the list reported in CW in the last 15 minutes.", "In den letzten 15 Minuten wurde keine Station der Wunschliste in CW gemeldet.", "Aucune station de la liste signalée en CW au cours des 15 dernières minutes.");
        }

        private Control RowView(AwardRow r)
        {
            var g = new Grid { ColumnDefinitions = new ColumnDefinitions(Cols) };
            string[] v = { r.Call, r.Country, r.Freq, r.Band, r.Age, r.Source, r.Today };
            for (int i = 0; i < v.Length; i++)
            {
                var t = new TextBlock
                {
                    Text = v[i], FontSize = 12, Foreground = r.State != 0 ? Ui.B(Ui.Muted) : i == 0 ? Ui.B(MainWindow.DxBlue) : Ui.B(Ui.Text), TextTrimming = TextTrimming.CharacterEllipsis,
                    FontFamily = i is 0 or 2 or 3 or 4 ? Ui.DaMono : FontFamily.Default, FontWeight = i == 0 && r.State == 0 ? FontWeight.Bold : FontWeight.Normal, VerticalAlignment = VerticalAlignment.Center,
                };
                Grid.SetColumn(t, i); g.Children.Add(t);
            }
            var c = MainWindow.DxBlue;
            var b = new Border { Child = g, Padding = new Thickness(8, 5), CornerRadius = new CornerRadius(5), Background = r.State == 0 ? new SolidColorBrush(Color.FromArgb(0x22, c.R, c.G, c.B)) : Ui.B(Ui.Card), Cursor = new Cursor(StandardCursorType.Hand) };
            ToolTip.SetTip(b, Lang.T("Doppio clic: QSY e nominativo", "Double-click: QSY and callsign", "Doppelklick: Frequenz einstellen und Rufzeichen übernehmen", "Double-clic : QSY et indicatif"));
            b.DoubleTapped += (_, _) => RowChosen?.Invoke(r);
            return b;
        }
    }
}
