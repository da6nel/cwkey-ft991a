// HF-Sun-SDR — decodificatore e keyer CW per SunSDR2 DX via TCI
// Copyright (C) 2026 IZ0JNY
// Scheda delle macro ispirata a IP-TRX-CTRL (UI/KeyerWindows.cs), Copyright (C) 2026 Costantino Cerrotta IC8TEM
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using HfSunSdr.Settings;

namespace HfSunSdr.App
{
    /// <summary>
    /// Scheda MACRO: i messaggi dei tasti F1–F8 e Maiusc + F1–F8 (nome sul tasto e testo) e i dati che le macro usano
    /// ({MYCALL}, {NAME}, {RST}). Si salva da sola mentre si scrive.
    /// </summary>
    public sealed class MacroEditor : UserControl
    {
        public event Action? Changed;
        private readonly AppSettings _s;
        private readonly TextBox _my, _name, _rst;

        /// <summary>Rilegge nominativo, nome e rapporto dalle impostazioni (cambiati in ⚙ mentre la scheda era già pronta).</summary>
        public void Reload()
        {
            if (_my.Text != _s.MyCall) _my.Text = _s.MyCall;
            if (_name.Text != _s.Name) _name.Text = _s.Name;
            if (_rst.Text != _s.Rst) _rst.Text = _s.Rst;
        }

        public MacroEditor(AppSettings s)
        {
            _s = s;
            var mono = Ui.DaMono;
            TextBox Box(string? text, double width = double.NaN, string watermark = "")
            {
                var t = new TextBox { Text = text, Watermark = watermark, FontFamily = mono, Padding = new Thickness(4, 1), MinHeight = 22, FontSize = 12, Margin = new Thickness(0, 1, 4, 1) };
                if (!double.IsNaN(width)) t.Width = width;
                return t;
            }
            var my = Box(s.MyCall, 90, "IZ0JNY");
            var name = Box(s.Name, 80, Lang.T("nome", "name", "Name"));
            var rst = Box(s.Rst, 50, "599");
            _my = my; _name = name; _rst = rst;
            my.TextChanged += (_, _) => { s.MyCall = (my.Text ?? "").Trim().ToUpperInvariant(); Changed?.Invoke(); };
            name.TextChanged += (_, _) => { s.Name = (name.Text ?? "").Trim().ToUpperInvariant(); Changed?.Invoke(); };
            rst.TextChanged += (_, _) => { s.Rst = (rst.Text ?? "").Trim().ToUpperInvariant(); Changed?.Invoke(); };
            var head = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 4) };
            TextBlock L(string t) => new() { Text = t, VerticalAlignment = VerticalAlignment.Center, FontSize = 11, Foreground = Brushes.Gray, Margin = new Thickness(0, 0, 4, 0) };
            head.Children.AddRange(new Control[] { L("{MYCALL}"), my, L("{NAME}"), name, L("{RST}"), rst });

            var g = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,82,*") };
            for (int i = 0; i < AppSettings.MacroCount; i++)
            {
                int idx = i;
                g.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
                var l = new TextBlock { Text = $"{i / 8 + 1}·F{i % 8 + 1}", VerticalAlignment = VerticalAlignment.Center, FontSize = 11, Margin = new Thickness(0, i > 0 && i % 8 == 0 ? 8 : 0, 4, 0), Foreground = i < 8 ? Brushes.White : Brushes.LightSkyBlue };
                var n = Box(s.Macros[i].Name);
                var t = Box(s.Macros[i].Text);
                n.TextChanged += (_, _) => { s.Macros[idx].Name = (n.Text ?? "").Trim(); Changed?.Invoke(); };
                t.TextChanged += (_, _) => { s.Macros[idx].Text = (t.Text ?? "").ToUpperInvariant(); Changed?.Invoke(); };
                Grid.SetRow(l, i); Grid.SetRow(n, i); Grid.SetRow(t, i);
                Grid.SetColumn(n, 1); Grid.SetColumn(t, 2);
                g.Children.Add(l); g.Children.Add(n); g.Children.Add(t);
            }
            var help = new TextBlock
            {
                TextWrapping = TextWrapping.Wrap, FontSize = 10, Foreground = Brushes.Gray, Margin = new Thickness(0, 4, 0, 0),
                Text = Lang.T("{MYCALL} il mio nominativo · {CALL} il corrispondente (casella in basso) · {RST} rapporto · {NR} numero progressivo · {NAME} il mio nome. ", "{MYCALL} my callsign · {CALL} the other station (box at the bottom) · {RST} report · {NR} serial number · {NAME} my name. ", "{MYCALL} mein Rufzeichen · {CALL} die Gegenstation (Feld unten) · {RST} Rapport · {NR} laufende Nummer · {NAME} mein Name. ") +
                       Lang.T("⇧F1–⇧F8: secondo banco, con Maiusc + F1…F8 o Maiusc + clic sul tasto (tenendo premuto Maiusc i tasti mostrano il secondo banco). ", "⇧F1–⇧F8: second bank, with Shift + F1…F8 or Shift + click on the key (holding Shift shows the second bank on the keys). ", "⇧F1–⇧F8: zweite Ebene, mit Umschalt + F1…F8 oder Umschalt + Klick auf die Taste (bei gedrückter Umschalttaste zeigen die Tasten die zweite Ebene). ") +
                       Lang.T("|SK| |KN| |AR| |BT| abbreviazioni unite; > alza e < abbassa la velocità di 2 WPM da quel punto (5NN >TU<), alla fine della macro si torna alla velocità di base.", "|SK| |KN| |AR| |BT| joined prosigns; > raises and < lowers the speed by 2 WPM from that point (5NN >TU<); at the end of the macro the base speed comes back.", "|SK| |KN| |AR| |BT| zusammengezogene Betriebszeichen; > erhöht und < senkt das Tempo ab dieser Stelle um 2 WPM (5NN >TU<); am Ende des Makros gilt wieder das Grundtempo.")
            };
            var root = new StackPanel();
            root.Children.AddRange(new Control[] { head, g, help });
            Content = new ScrollViewer { Content = root };
        }
    }

    /// <summary>Log QSO: dati del collegamento da mandare al programma di log (Log4OM) in ADIF.</summary>
    /// <summary>Autori, licenza e componenti di terzi.</summary>
    public sealed class CreditsWindow : Window
    {
        public static Version AppVersion => typeof(CreditsWindow).Assembly.GetName().Version ?? new Version(0, 0, 0);

        /// <summary>Apre un indirizzo nel browser del sistema.</summary>
        public static void Open(Visual from, string url)
        {
            try { _ = TopLevel.GetTopLevel(from)?.Launcher.LaunchUriAsync(new Uri(url)); } catch { }
        }

        public CreditsWindow()
        {
            Title = "Credits";
            Width = 460; SizeToContent = SizeToContent.Height;
            FontSize = 12;
            CanResize = false;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Content = BuildInfo(this, Close);
        }

        /// <summary>Inhalt der Info (Autoren, Lizenz, Update-Prüfung) – als Fenster oder als Seite „Info“ in den Einstellungen.</summary>
        public static StackPanel BuildInfo(Visual owner, Action? close, bool page = false)
        {
            string ver = AppVersion.ToString(3);
            var p = new StackPanel { Margin = page ? new Thickness(0) : new Thickness(16), Spacing = 6 };
            TextBlock T(string s, double size = 12, FontWeight w = FontWeight.Normal, IBrush? fg = null) =>
                new() { Text = s, FontSize = size, FontWeight = w, TextWrapping = TextWrapping.Wrap, Foreground = fg ?? Brushes.White };
            var grey = new SolidColorBrush(Color.FromRgb(170, 180, 190));
            p.Children.Add(T($"{HfSunSdr.Brand.Name} {ver} · {HfSunSdr.Brand.Edition}", 18, FontWeight.Bold));
            p.Children.Add(T(Lang.T("Decodificatore, skimmer e keyer CW per SunSDR (TCI) e FlexRadio serie 6000 e 8000 (API SmartSDR)", "CW decoder, skimmer and keyer for SunSDR (TCI) and FlexRadio 6000 and 8000 series (SmartSDR API)", "CW-Decoder, Skimmer und Keyer für SunSDR (TCI), FlexRadio Serie 6000 und 8000 (SmartSDR-API) und Yaesu FT-991A (CAT / rigctld)")));
            p.Children.Add(T(Lang.T("Sviluppato da IZ0JNY, con IC8TEM (Costantino Cerrotta) come co-sviluppatore: collegamento TCI, decodificatore, cascata e macro vengono dal suo IP-TRX-CTRL.", "Developed by IZ0JNY, with IC8TEM (Costantino Cerrotta) as co-developer: TCI link, decoder, waterfall and macros come from his IP-TRX-CTRL.", "Entwickelt von IZ0JNY, mit IC8TEM (Costantino Cerrotta) als Mitentwickler: TCI-Anbindung, Decoder, Wasserfall und Makros stammen aus seinem IP-TRX-CTRL."), 12, FontWeight.SemiBold));
            p.Children.Add(new TextBlock { Text = $"{HfSunSdr.Brand.Edition} – " + Lang.T("sviluppata da", "developed by", "weiterentwickelt von") + $" {HfSunSdr.Brand.Editor}, 2026", FontWeight = FontWeight.SemiBold, Foreground = Ui.B(Ui.AccentText), TextWrapping = TextWrapping.Wrap });
            p.Children.Add(new TextBlock { Text = Lang.T("Yaesu FT-991A (CAT, rigctld, CW come tono), QRZ.com, HRDLog, interfaccia tedesca, nuove impostazioni. Basata su CWKey di IZ0JNY.", "Yaesu FT-991A (CAT, rigctld, tone CW), QRZ.com, HRDLog, German interface, new settings. Based on CWKey by IZ0JNY.", "Yaesu FT-991A (CAT, rigctld, Ton-CW), QRZ.com, HRDLog, deutsche Oberfläche, neue Einstellungen. Basiert auf CWKey von IZ0JNY."), FontSize = 11, Foreground = Ui.B(Ui.Muted), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) });
            p.Children.Add(T(Lang.T("Software libero sotto licenza GNU General Public License 3.0 o successiva (GPL 3.0). Senza alcuna garanzia.\nCodice sorgente: https://github.com/IZ0JNY/HF-Sun-SDR", "Free software under the GNU General Public License 3.0 or later (GPL 3.0). No warranty.\nSource code: https://github.com/IZ0JNY/HF-Sun-SDR", "Freie Software unter der GNU General Public License 3.0 oder neuer (GPL 3.0). Keine Gewährleistung.\nQuellcode: https://github.com/IZ0JNY/HF-Sun-SDR")));
            p.Children.Add(T(Lang.T("Componenti di terzi", "Third-party components", "Komponenten Dritter"), 13, FontWeight.Bold));
            p.Children.Add(T("• IP-TRX-CTRL — IC8TEM: github.com/ic8tem/IP-TRX-CTRL\n" +
                             Lang.T("• DeepCW, rete neurale per il CW — e04, licenza MIT: github.com/e04/web-deep-cw-decoder e github.com/e04/deepcw-engine (modello model_narrow.onnx)\n", "• DeepCW, neural network for CW — e04, MIT license: github.com/e04/web-deep-cw-decoder and github.com/e04/deepcw-engine (model model_narrow.onnx)\n", "• DeepCW, neuronales Netz für CW — e04, MIT-Lizenz: github.com/e04/web-deep-cw-decoder und github.com/e04/deepcw-engine (Modell model_narrow.onnx)\n") +
                             Lang.T("• cty.dat (prefissi DXCC) — AD1C, country-files.com\n", "• cty.dat (DXCC prefixes) — AD1C, country-files.com\n", "• cty.dat (DXCC-Präfixe) — AD1C, country-files.com\n") +
                             Lang.T("• Specifica TCI — Expert Electronics, MIT\n", "• TCI specification — Expert Electronics, MIT\n", "• TCI-Spezifikation — Expert Electronics, MIT\n") +
                             Lang.T("• Avalonia UI, .NET, ONNX Runtime, Microsoft.Data.Sqlite — MIT; SQLite — pubblico dominio", "• Avalonia UI, .NET, ONNX Runtime, Microsoft.Data.Sqlite — MIT; SQLite — public domain", "• Avalonia UI, .NET, ONNX Runtime, Microsoft.Data.Sqlite, PortAudio — MIT; SQLite — gemeinfrei"), 11, FontWeight.Normal, grey));
            var result = T("", 11, FontWeight.Normal, grey);
            var check = new Button { Content = Lang.T("Controlla aggiornamenti", "Check for updates", "Nach Updates suchen") };
            var get = new Button { Content = Lang.T("Vai alla release", "Go to the release", "Zur Version"), IsVisible = false, Background = new SolidColorBrush(Color.FromRgb(40, 110, 60)) };
            var proj = new Button { Content = Lang.T("Pagina del progetto", "Project page", "Projektseite") };
            proj.Click += (_, _) => Open(owner, "https://github.com/IZ0JNY/HF-Sun-SDR");
            string? url = null;
            get.Click += (_, _) => { if (url != null) Open(owner, url); };
            check.Click += async (_, _) =>
            {
                result.Text = Lang.T("Controllo su GitHub…", "Checking GitHub…", "Frage GitHub…"); check.IsEnabled = false;
                try
                {
                    var u = await HfSunSdr.Update.UpdateCheck.CheckAsync(AppVersion);
                    if (u == null) result.Text = Lang.T($"Hai già l'ultima versione ({ver}).", $"You already have the latest version ({ver}).", $"Du hast bereits die neueste Version ({ver}).");
                    else { url = u.PageUrl; get.IsVisible = true; result.Text = Lang.T($"È uscita la versione {u.Version.ToString(3)}", $"Version {u.Version.ToString(3)} is out", $"Version {u.Version.ToString(3)} ist erschienen"); }
                }
                catch (Exception ex) { result.Text = Lang.T("GitHub non risponde: ", "GitHub is not answering: ", "GitHub antwortet nicht: ") + ex.Message; }
                check.IsEnabled = true;
            };
            var ok = new Button { Content = Lang.T("Chiudi", "Close", "Schließen"), IsDefault = true, IsCancel = true };
            ok.Click += (_, _) => close?.Invoke();
            ok.IsVisible = close != null;
            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Margin = new Thickness(0, 8, 0, 0) };
            row.Children.AddRange(new Control[] { check, get, proj, ok });
            p.Children.Add(row);
            p.Children.Add(result);
            return p;
        }
    }

    public sealed class QsoWindow : Window
    {
        public QsoWindow(HfSunSdr.Logging.Qso q)
        {
            Title = "Log QSO";
            Width = 340; SizeToContent = SizeToContent.Height;
            FontSize = 12;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            var mono = Ui.DaMono;
            var g = new Grid { ColumnDefinitions = new ColumnDefinitions("110,*"), Margin = new Thickness(12) };
            int row = 0;
            TextBox Add(string label, string value)
            {
                g.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
                var l = new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 3, 8, 3) };
                var t = new TextBox { Text = value, FontFamily = mono, Margin = new Thickness(0, 2) };
                Grid.SetRow(l, row); Grid.SetRow(t, row); Grid.SetColumn(t, 1);
                g.Children.Add(l); g.Children.Add(t);
                row++;
                return t;
            }
            var call = Add(Lang.T("Nominativo", "Callsign", "Rufzeichen"), q.Call);
            var sent = Add(Lang.T("RST dato", "RST sent", "RST gesendet"), q.RstSent);
            var rcvd = Add(Lang.T("RST ricevuto", "RST received", "RST empfangen"), q.RstRcvd);
            var name = Add(Lang.T("Nome", "Name", "Name"), q.Name);
            var qth = Add("QTH", q.Qth);
            var comment = Add(Lang.T("Note", "Notes", "Notizen"), q.Comment);
            string qrg = (q.FrequencyHz / 1000.0).ToString("0.00", CultureInfo.InvariantCulture);
            string split = q.TxFrequencyHz > 0 && q.TxFrequencyHz != q.FrequencyHz ? $" (TX {(q.TxFrequencyHz / 1000.0).ToString("0.00", CultureInfo.InvariantCulture)})" : "";
            var info = new TextBlock
            {
                Text = Lang.T($"{qrg} kHz{split} {HfSunSdr.Logging.Adif.Band(q.TxFrequencyHz > 0 ? q.TxFrequencyHz : q.FrequencyHz)} {q.Mode} · inizio {q.StartUtc:HH:mm} UTC, fine {q.EndUtc:HH:mm} UTC", $"{qrg} kHz{split} {HfSunSdr.Logging.Adif.Band(q.TxFrequencyHz > 0 ? q.TxFrequencyHz : q.FrequencyHz)} {q.Mode} · start {q.StartUtc:HH:mm} UTC, end {q.EndUtc:HH:mm} UTC", $"{qrg} kHz{split} {HfSunSdr.Logging.Adif.Band(q.TxFrequencyHz > 0 ? q.TxFrequencyHz : q.FrequencyHz)} {q.Mode} · Beginn {q.StartUtc:HH:mm} UTC, Ende {q.EndUtc:HH:mm} UTC"),
                Foreground = Brushes.Gray, FontSize = 11, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(12, 0, 12, 8)
            };
            var ok = new Button { Content = "Log", IsDefault = true, Margin = new Thickness(0, 0, 6, 0) };
            var cancel = new Button { Content = Lang.T("Annulla", "Cancel", "Abbrechen"), IsCancel = true };
            ok.Click += (_, _) =>
            {
                q.Call = (call.Text ?? "").Trim().ToUpperInvariant();
                q.RstSent = (sent.Text ?? "").Trim().ToUpperInvariant();
                q.RstRcvd = (rcvd.Text ?? "").Trim().ToUpperInvariant();
                q.Name = (name.Text ?? "").Trim();
                q.Qth = (qth.Text ?? "").Trim();
                q.Comment = (comment.Text ?? "").Trim();
                if (q.Call.Length == 0) { call.Focus(); return; }
                Close(true);
            };
            cancel.Click += (_, _) => Close(false);
            var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(12, 0, 12, 12) };
            buttons.Children.AddRange(new Control[] { ok, cancel });
            var root = new StackPanel();
            root.Children.AddRange(new Control[] { g, info, buttons });
            Content = root;
            Opened += (_, _) => { (call.Text?.Length > 0 ? rcvd : call).Focus(); };
        }
    }

    /// <summary>
    /// Einstellungen als Seitenleiste im Hauptfenster: Bereiche links (Funkgerät, Operator, Logbuch, Decoder, Anzeige,
    /// Skimmer, System), rechts Karten mit je einer Zeile pro Einstellung und einer kurzen Erklärung darunter.
    /// <see cref="Done"/> meldet Speichern (true) oder Abbrechen (false).
    /// </summary>
    public sealed class SettingsPanel : UserControl
    {
        public event Action<bool>? Done;
        /// <summary>Makros wurden geändert (gilt sofort, ohne Speichern).</summary>
        public event Action? MacrosChanged;
        /// <summary>Knopf „Einrichtung prüfen“ (⚙ › Funkgerät): das Hauptfenster zeigt die Prüfseite.</summary>
        public event Action? SetupCheckRequested;
        private static readonly IBrush PanelBg = Ui.B(Ui.Panel);
        private static readonly IBrush NavBg = Ui.B(Ui.Nav);
        private static readonly IBrush CardBg = Ui.B(Ui.Card);
        private static readonly IBrush Line = Ui.B(Ui.Line);
        private static readonly IBrush Muted = Ui.B(Ui.Muted);
        private static readonly IBrush OkText = Ui.B(Ui.Good);
        private static readonly IBrush BadText = new SolidColorBrush(Color.FromRgb(0xF8, 0x51, 0x49));
        private static readonly IBrush WarnText = new SolidColorBrush(Color.FromRgb(0xE3, 0xB3, 0x41));
        private static readonly IBrush Accent = Ui.B(Ui.Accent);
        private static readonly IBrush AccentText = Ui.B(Ui.AccentText);
        private Action<string>? _show;

        /// <summary>Einen Bereich zeigen: radio, op, macro, log, dec, view, sk, sys.</summary>
        public void SelectPage(string key) => _show?.Invoke(key);

        /// <summary>Colori proposti in ⚙ (testo e spot).</summary>
        private static readonly (string name, uint argb)[] Palette =
        {
            (Lang.T("Bianco", "White", "Weiß"), 0xFFFFFFFF), (Lang.T("Grigio chiaro", "Light grey", "Hellgrau"), 0xFFC8C8C8),
            (Lang.T("Verde", "Green", "Grün"), 0xFF22A447), (Lang.T("Verde chiaro", "Light green", "Hellgrün"), 0xFF7CFC00),
            (Lang.T("Giallo", "Yellow", "Gelb"), 0xFFFFE135), (Lang.T("Oro", "Gold", "Gold"), 0xFFFFD700),
            (Lang.T("Arancione", "Orange", "Orange"), 0xFFFFAA28), (Lang.T("Rosso", "Red", "Rot"), 0xFFFF4040),
            (Lang.T("Rosa", "Pink", "Rosa"), 0xFFFF77C8), (Lang.T("Viola", "Purple", "Violett"), 0xFFB070FF),
            (Lang.T("Blu", "Blue", "Blau"), 0xFF3C8CFF), (Lang.T("Azzurro", "Light blue", "Hellblau"), 0xFF87CEFA),
            (Lang.T("Ciano", "Cyan", "Cyan"), 0xFF00E5FF), (Lang.T("Ambra", "Amber", "Bernstein"), 0xFFFFBF00),
        };

        public SettingsPanel(AppSettings s)
        {
            FontSize = 12;
            // ---- Bereiche
            var defs = new (string key, string icon, string title, string sub)[]
            {
                ("radio", "radio", Lang.T("Radio", "Radio", "Funkgerät"), Lang.T("Collegamento, audio e trasmissione CW", "Connection, audio and CW sending", "Verbindung, Audio und CW senden")),
                ("op", "user", Lang.T("Operatore", "Operator", "Operator"), Lang.T("Nominativo e dati per le macro", "Callsign and macro data", "Rufzeichen und Angaben für Makros")),
                ("macro", "keyboard", Lang.T("Macro", "Macros", "Makros"), Lang.T("Tasti F1–F8 nei livelli 1 · 2 · 3", "Keys F1–F8 in levels 1 · 2 · 3", "Tasten F1–F8 in den Ebenen 1 · 2 · 3")),
                ("contest", "trophy", "Contest", Lang.T("Livello 3: scambio, numero progressivo, log e Cabrillo", "Level 3: exchange, serial number, log and Cabrillo", "Ebene 3: Austausch, laufende Nummer, Logbuch und Cabrillo")),
                ("log", "notebook", Lang.T("Log", "Log", "Logbuch"), Lang.T("ADIF, Log4OM, QRZ.com, HRDLog", "ADIF, Log4OM, QRZ.com, HRDLog", "ADIF, Log4OM, QRZ.com, HRDLog")),
                ("dec", "wave-sine", Lang.T("Decodificatore", "Decoder", "Decoder"), Lang.T("Riconoscimento e sintonia", "Recognition and tuning", "Erkennung und Abstimmung")),
                ("view", "palette", Lang.T("Aspetto", "Appearance", "Anzeige"), Lang.T("Lingua, testo e cascata", "Language, text and waterfall", "Sprache, Schrift und Wasserfall")),
                ("sk", "radar-2", "Skimmer", Lang.T("Skimmer, spot e cluster", "Skimmer, spots and cluster", "Skimmer, Spots und Cluster")),
                ("sys", "tool", Lang.T("Sistema", "System", "System"), Lang.T("Aggiornamenti, registro, backup", "Updates, log, backup", "Updates, Protokoll, Sicherung")),
                ("info", "info-circle", "Info", Lang.T("Autori, licenza e controllo degli aggiornamenti", "Authors, license and update check", "Autoren, Lizenz und Update-Prüfung")),
            };
            var pages = new Dictionary<string, StackPanel>();
            var navButtons = new Dictionary<string, Button>();
            var navIcons = new Dictionary<string, Avalonia.Controls.Shapes.Path>();
            var nav = new StackPanel { Spacing = 2, Margin = new Thickness(6, 4, 6, 8) };
            var title = new TextBlock { FontSize = 17, FontWeight = FontWeight.SemiBold, Foreground = Brushes.White };
            var subtitle = new TextBlock { FontSize = 11, Foreground = Muted, TextWrapping = TextWrapping.Wrap };
            var scroll = new ScrollViewer { HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled };
            void ShowPage(string k)
            {
                scroll.Content = pages[k];
                scroll.Offset = default;
                foreach (var d in defs) if (d.key == k) { title.Text = d.title; subtitle.Text = d.sub; }
                foreach (var (key, b) in navButtons)
                {
                    b.Background = key == k ? Accent : Brushes.Transparent;
                    b.Foreground = key == k ? Ui.B(Ui.OnAccent) : Muted;
                    navIcons[key].Stroke = key == k ? Ui.B(Ui.OnAccent) : Muted;
                }
            }
            _show = ShowPage;
            foreach (var d in defs)
            {
                pages[d.key] = new StackPanel { Margin = new Thickness(16, 12, 16, 16), Spacing = 4 };
                var content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
                content.Children.Add(Ui.Icon(d.icon, 16, Muted, out var ip));
                navIcons[d.key] = ip;
                content.Children.Add(new TextBlock { Text = d.title, VerticalAlignment = VerticalAlignment.Center });
                var b = new Button { Content = content, HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left, Background = Brushes.Transparent, BorderThickness = new Thickness(0), Padding = new Thickness(10, 7), CornerRadius = new CornerRadius(6), Foreground = Muted, FontSize = 13 };
                string key = d.key;
                b.Click += (_, _) => ShowPage(key);
                navButtons[key] = b;
                nav.Children.Add(b);
            }

            // ---- Karten und Zeilen
            StackPanel cur = pages["radio"];
            StackPanel? card = null;
            void Page(string k) { cur = pages[k]; card = null; }
            Control Head(string text)
            {
                var wrap = new StackPanel { Spacing = 6, Margin = new Thickness(0, cur.Children.Count == 0 ? 0 : 12, 0, 0) };
                wrap.Children.Add(new TextBlock { Text = text, FontSize = 11, Foreground = Muted, Margin = new Thickness(2, 0, 0, 0) });
                var g2 = new StackPanel();
                wrap.Children.Add(new Border { Background = CardBg, BorderBrush = Line, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(14, 2), Child = g2 });
                cur.Children.Add(wrap);
                card = g2;
                return wrap;
            }
            var rows = new Dictionary<Control, Control>();
            var descs = new Dictionary<Control, TextBlock>();
            T Add<T>(string label, T c) where T : Control
            {
                if (card == null) Head("");
                // Bezeichnung links, Bedienelement rechts, Erklärung darunter über die ganze Breite
                var line = new Grid { ColumnDefinitions = new ColumnDefinitions("*,220"), RowDefinitions = new RowDefinitions("Auto,Auto"), Margin = new Thickness(0, 9) };
                var lab = new TextBlock { Text = label, TextWrapping = TextWrapping.Wrap, Foreground = Brushes.White, FontSize = 13, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) };
                var dsc = new TextBlock { FontSize = 11, Foreground = Muted, TextWrapping = TextWrapping.Wrap, IsVisible = false, Margin = new Thickness(0, 4, 0, 0) };
                Grid.SetRow(dsc, 1); Grid.SetColumnSpan(dsc, 2);
                c.VerticalAlignment = VerticalAlignment.Center;
                if (c is ToggleSwitch) { c.HorizontalAlignment = HorizontalAlignment.Right; c.MinWidth = 0; }
                else if (c is not CheckBox) c.HorizontalAlignment = HorizontalAlignment.Stretch;
                Grid.SetColumn(c, 1);
                line.Children.Add(lab); line.Children.Add(c); line.Children.Add(dsc);
                var holder = new Border { Child = line, BorderBrush = Line, BorderThickness = new Thickness(0, card!.Children.Count == 0 ? 0 : 1, 0, 0) };
                card.Children.Add(holder);
                rows[c] = holder; descs[c] = dsc;
                return c;
            }
            // kurze Erklärung unter der Bezeichnung einer Einstellung
            void Desc(Control c, string text)
            {
                if (!descs.TryGetValue(c, out var d)) return;
                d.Text = text; d.IsVisible = text.Length > 0;
            }
            // Knopf „Verbindung prüfen“: prüft die Daten, wie sie gerade in den Feldern stehen, ohne ein QSO hochzuladen;
            // das Ergebnis steht farbig unter dem Knopf
            Button CheckRow(Func<System.Threading.Tasks.Task<IReadOnlyList<(HfSunSdr.Logging.CheckState state, string message)>>> run)
            {
                var b = new Button { Content = Lang.T("Verifica connessione", "Check connection", "Verbindung prüfen"), HorizontalAlignment = HorizontalAlignment.Left };
                Add("", b);
                b.HorizontalAlignment = HorizontalAlignment.Left;
                var d = descs[b];
                d.FontSize = 12;
                b.Click += async (_, _) =>
                {
                    b.IsEnabled = false;
                    b.Content = Lang.T("Verifica …", "Checking …", "Prüft …");
                    d.IsVisible = true; d.Foreground = WarnText; d.Text = "● " + Lang.T("Verifica in corso …", "Checking …", "Verbindung wird geprüft …");
                    try
                    {
                        var res = await run();
                        var ic = new Avalonia.Controls.Documents.InlineCollection();
                        for (int i = 0; i < res.Count; i++)
                        {
                            var (st, msg) = res[i];
                            if (i > 0) ic.Add(new Avalonia.Controls.Documents.LineBreak());
                            ic.Add(new Avalonia.Controls.Documents.Run((st == HfSunSdr.Logging.CheckState.Ok ? "✓ " : st == HfSunSdr.Logging.CheckState.Failed ? "✕ " : "● ") + msg)
                            {
                                Foreground = st == HfSunSdr.Logging.CheckState.Ok ? OkText : st == HfSunSdr.Logging.CheckState.Failed ? BadText : WarnText,
                            });
                        }
                        d.Text = null;
                        d.Inlines = ic;
                    }
                    catch (Exception ex) { d.Text = "✕ " + ex.Message; d.Foreground = BadText; }
                    finally { b.IsEnabled = true; b.Content = Lang.T("Verifica connessione", "Check connection", "Verbindung prüfen"); }
                };
                return b;
            }
            // Zeilen, die nur bei einem Funkgerätetyp oder einer Sendeart gelten
            void SetRowVisible(Control c, bool v)
            {
                if (rows.TryGetValue(c, out var r)) r.IsVisible = v; else c.IsVisible = v;
            }
            // Zahlenfelder ohne Pfeiltasten, wie im Entwurf (Mausrad und Tastatur ändern den Wert weiterhin)
            NumericUpDown Num(double v, double min, double max, double inc, string fmt = "0") =>
                new() { Value = (decimal)v, Minimum = (decimal)min, Maximum = (decimal)max, Increment = (decimal)inc, FormatString = fmt, ShowButtonSpinner = false };
            ToggleSwitch Sw(bool v) => new() { IsChecked = v, OnContent = Lang.T("acceso", "on", "an"), OffContent = Lang.T("spento", "off", "aus") };

            Page("view");
            Head(Lang.T("Generale", "General", "Allgemein"));
            var lang = Add("Lingua / Language / Sprache", new ComboBox { ItemsSource = new[] { "Automatica / Automatic / Automatisch", "Italiano", "English", "Deutsch" }, SelectedIndex = s.Language switch { "it" => 1, "en" => 2, "de" => 3, _ => 0 } });
            var tips = Add(Lang.T("Suggerimenti al passaggio del mouse", "Hover hints", "Hinweise beim Überfahren"), Sw(s.TooltipsOn));
            var rigBar = Add(Lang.T("Barra dell'apparato", "Radio bar", "Geräteleiste"), Sw(s.RigBarOn));
            var freqLook = Add(Lang.T("Display della frequenza", "Frequency display", "Frequenzanzeige"), new ComboBox { ItemsSource = new[] { Lang.T("Vetro notte (come finora)", "Night glass (as before)", "Nacht-Glas (wie bisher)"), Lang.T("LCD ambra", "Amber LCD", "Bernstein-LCD"), Lang.T("VFD ambra (luminoso)", "Amber VFD (glowing)", "Bernstein-VFD (glühend)"), Lang.T("LCD chiaro", "Light LCD", "Hell-LCD") }, SelectedIndex = Math.Clamp(s.FreqLook, 0, 3) });
            Desc(freqLook, Lang.T($"Vale dal prossimo avvio di {HfSunSdr.Brand.Name}", $"Takes effect after restarting {HfSunSdr.Brand.Name}", $"Wird nach einem Neustart von {HfSunSdr.Brand.Name} wirksam"));
            var meterLook = Add(Lang.T("Aspetto dello S-meter", "S-meter look", "Aussehen S-Meter"), new ComboBox { ItemsSource = new[] { Lang.T("Standard (come finora)", "Standard (as before)", "Standard (wie bisher)"), Lang.T("Lancetta (strumento illuminato)", "Needle (backlit meter)", "Zeiger (hinterleuchtetes Instrument)"), Lang.T("LCD (segmenti)", "LCD (segments)", "LCD (Segmente)") }, SelectedIndex = Math.Clamp(s.MeterLook, 0, 2) });
            Desc(meterLook, Lang.T($"Vale dal prossimo avvio di {HfSunSdr.Brand.Name}", $"Takes effect after restarting {HfSunSdr.Brand.Name}", $"Wird nach einem Neustart von {HfSunSdr.Brand.Name} wirksam"));
            Desc(rigBar, Lang.T("Sotto i campi in alto: filtro, NB, DNR, notch, ATT, IPO, potenza e TUNE (FT-991A via CAT o rigctld)", "Below the top fields: filter, NB, DNR, notch, ATT, IPO, power and TUNE (FT-991A via CAT or rigctld)", "Unter den Kopffeldern: Filter, NB, DNR, Notch, ATT, IPO, Leistung und TUNE (FT-991A über CAT oder rigctld)"));
            Desc(tips, Lang.T("Spiegazioni sotto il mouse; la riga in basso (macro, Log QSO, Stop) le mostra sempre nella riga di stato", "Explanations under the mouse; the bottom row (macros, Log QSO, Stop) always shows them in the status line", "Erklärungen unter der Maus; die untere Leiste (Makros, Log QSO, Stop) zeigt sie immer in der Statuszeile"));
            ToolTip.SetTip(lang, Lang.T($"La nuova lingua vale dal prossimo avvio di {HfSunSdr.Brand.Name}", $"The new language applies from the next start of {HfSunSdr.Brand.Name}", $"Die neue Sprache gilt ab dem nächsten Start von {HfSunSdr.Brand.Name}"));

            Page("radio");
            Head(Lang.T("Apparato", "Device", "Gerät"));
            var radio = Add(Lang.T("Tipo di radio", "Radio type", "Funkgerätetyp"), new ComboBox { ItemsSource = new[] { Lang.T("SunSDR (ExpertSDR3, TCI)", "SunSDR (ExpertSDR3, TCI)", "SunSDR (ExpertSDR3, TCI)"), "FlexRadio (SmartSDR)", "Yaesu FT-991A (CAT / rigctld)" }, SelectedIndex = s.IsYaesu ? 2 : s.IsFlex ? 1 : 0 });
            ToolTip.SetTip(radio, Lang.T("SunSDR2 DX/PRO/QRP e MB1 con ExpertSDR3 (collegamento TCI), oppure FLEX-6400/6500/6600/6700, FLEX-8400/8600 e Aurora con SmartSDR v3 o v4 (API in rete)", "SunSDR2 DX/PRO/QRP and MB1 with ExpertSDR3 (TCI link), or FLEX-6400/6500/6600/6700, FLEX-8400/8600 and Aurora with SmartSDR v3 or v4 (network API)", "SunSDR2 DX/PRO/QRP und MB1 mit ExpertSDR3 (TCI), FLEX-6400/6500/6600/6700, FLEX-8400/8600 und Aurora mit SmartSDR v3 oder v4 (Netzwerk-API) oder Yaesu FT-991A (CAT über USB oder rigctld)"));

            var tciHead = Head(Lang.T("Collegamento TCI (ExpertSDR3 › Opzioni › TCI)", "TCI connection (ExpertSDR3 › Options › TCI)", "TCI-Verbindung (ExpertSDR3 › Optionen › TCI)"));
            var host = Add(Lang.T("Indirizzo", "Address", "Adresse"), new TextBox { Text = s.TciHost });
            var port = Add(Lang.T("Porta", "Port", "Port"), Num(s.TciPort, 1, 65535, 1));
            var rx = Add(Lang.T("Ricevitore (TRX)", "Receiver (TRX)", "Empfänger (TRX)"), Num(s.Receiver, 0, 3, 1));

            var flexHead = Head(Lang.T("Collegamento SmartSDR (FlexRadio)", "SmartSDR connection (FlexRadio)", "SmartSDR-Verbindung (FlexRadio)"));
            var flexHost = Add(Lang.T("Indirizzo della radio", "Radio address", "Adresse des Funkgeräts"), new TextBox { Text = s.FlexHost, Watermark = Lang.T("vuoto = la trovo in rete", "empty = find it on the network", "leer = im Netzwerk suchen") });
            ToolTip.SetTip(flexHost, Lang.T($"Indirizzo IP del FlexRadio (lo vedi in SmartSDR nella finestra di scelta della radio). Vuoto: {HfSunSdr.Brand.Name} cerca la radio sulla rete locale", $"IP address of the FlexRadio (shown in SmartSDR's radio chooser). Empty: {HfSunSdr.Brand.Name} looks for the radio on the local network", $"IP-Adresse des FlexRadio (steht in SmartSDR in der Geräteauswahl). Leer: {HfSunSdr.Brand.Name} sucht das Gerät im lokalen Netzwerk"));
            var flexPort = Add(Lang.T("Porta", "Port", "Port"), Num(s.FlexPort, 1, 65535, 1));
            var sliceNames = new[] { Lang.T("Automatica (slice TX)", "Automatic (TX slice)", "Automatisch (TX-Slice)"), "A", "B", "C", "D", "E", "F", "G", "H" };
            var slice = Add("Slice", new ComboBox { ItemsSource = sliceNames, SelectedIndex = Math.Clamp(s.FlexSlice, 0, 8) });
            ToolTip.SetTip(slice, Lang.T($"La slice che {HfSunSdr.Brand.Name} ascolta e accorda. Automatica: quella con la trasmissione (TX) in SmartSDR", $"The slice {HfSunSdr.Brand.Name} listens to and tunes. Automatic: the one with transmit (TX) in SmartSDR", $"Die Slice, die {HfSunSdr.Brand.Name} hört und abstimmt. Automatisch: die mit Senden (TX) in SmartSDR"));
            var dax = Add(Lang.T("Canale DAX", "DAX channel", "DAX-Kanal"), Num(Math.Clamp(s.DaxChannel, 1, 8), 1, 8, 1));
            ToolTip.SetTip(dax, Lang.T("Canale DAX per l'audio del decodificatore, se la slice non ne ha già uno (l'audio arriva in rete, non serve il programma DAX). Lo skimmer usa il DAX IQ con lo stesso numero (1–4)", "DAX channel for the decoder audio, if the slice has none yet (the audio comes over the network, the DAX program is not needed). The skimmer uses DAX IQ with the same number (1–4)", "DAX-Kanal für das Decoder-Audio, falls die Slice noch keinen hat (das Audio kommt übers Netzwerk, das DAX-Programm ist nicht nötig). Der Skimmer nutzt DAX IQ mit derselben Nummer (1–4)"));

            // ---- Yaesu FT-991A: CAT direkt (COM, z. B. COM5 mit 38400 Baud) oder über Hamlib rigctld
            var ftHead = Head(Lang.T("Yaesu FT-991A – collegamento", "Yaesu FT-991A – connection", "Yaesu FT-991A – Verbindung"));
            var ftLink = Add(Lang.T("Collegamento", "Connection", "Verbindung"), new ComboBox { ItemsSource = new[] { Lang.T("CAT diretto (porta COM)", "Direct CAT (COM port)", "CAT direkt (COM-Schnittstelle)"), "Hamlib rigctld (TCP)", Lang.T("Solo audio (senza CAT, non trasmette)", "Audio only (no CAT, never transmits)", "Nur Audio (ohne CAT, sendet nicht)") }, SelectedIndex = Math.Clamp(s.YaesuLink, 0, 2) });
            ToolTip.SetTip(ftLink, Lang.T("Diretto: la porta COM è solo di questo programma. rigctld: la radio si condivide con WSJT-X, Log4OM ecc. (rigctld -m 1035 -r COM5 -s 38400)",
                "Direct: the COM port belongs to this program alone. rigctld: the radio is shared with WSJT-X, Log4OM etc. (rigctld -m 1035 -r COM5 -s 38400)", "Direkt: die COM-Schnittstelle gehört nur diesem Programm. rigctld: das Gerät wird mit WSJT-X, Log4OM usw. geteilt (rigctld -m 1035 -r COM5 -s 38400)"));
            var comPorts = new System.Collections.Generic.List<string>();
            try { foreach (var pn in System.IO.Ports.SerialPort.GetPortNames()) if (!comPorts.Contains(pn)) comPorts.Add(pn); } catch { }
            foreach (var pn in new[] { s.YaesuCatPort, s.YaesuKeyPort }) if (!string.IsNullOrWhiteSpace(pn) && !comPorts.Contains(pn)) comPorts.Add(pn);
            comPorts.Sort(StringComparer.OrdinalIgnoreCase);
            var ftPort = Add(Lang.T("Porta COM del CAT", "CAT COM port", "CAT-Schnittstelle"), new ComboBox { ItemsSource = comPorts.ToArray(), SelectedItem = comPorts.Contains(s.YaesuCatPort) ? s.YaesuCatPort : null });
            ToolTip.SetTip(ftPort, Lang.T("La «Enhanced COM Port» del driver Silicon Labs CP210x (Gestione dispositivi)", "The \"Enhanced COM Port\" of the Silicon Labs CP210x driver (Device Manager)", "Der „Enhanced COM Port“ des Silicon-Labs-CP210x-Treibers (Geräte-Manager)"));
            int[] ftBauds = { 4800, 9600, 19200, 38400 };
            var ftBaud = Add(Lang.T("Velocità (baud)", "Speed (baud)", "Geschwindigkeit (Baud)"), new ComboBox { ItemsSource = ftBauds, SelectedIndex = Math.Max(0, Array.IndexOf(ftBauds, s.YaesuBaud)) });
            if (Array.IndexOf(ftBauds, s.YaesuBaud) < 0) ftBaud.SelectedIndex = 3;
            ToolTip.SetTip(ftBaud, Lang.T("Uguale al menu 031 CAT RATE della radio (8N2)", "Same as radio menu 031 CAT RATE (8N2)", "Wie Menü 031 CAT RATE am Gerät (8N2)"));
            var rigHost = Add(Lang.T("Indirizzo rigctld", "rigctld address", "rigctld-Adresse"), new TextBox { Text = s.RigctldHost });
            var rigPort = Add(Lang.T("Porta rigctld", "rigctld port", "rigctld-Port"), Num(s.RigctldPort, 1, 65535, 1));
            var audioNames = new System.Collections.Generic.List<string>();
            try { audioNames.AddRange(HfSunSdr.Audio.AudioInput.InputDevices()); } catch { }
            if (!string.IsNullOrWhiteSpace(s.YaesuAudio) && !audioNames.Exists(a => a.Contains(s.YaesuAudio, StringComparison.OrdinalIgnoreCase))) audioNames.Insert(0, s.YaesuAudio);
            var ftAudio = Add(Lang.T("Ingresso audio", "Audio input", "Audio-Eingang"), new ComboBox { ItemsSource = audioNames.ToArray(), SelectedItem = audioNames.Find(a => a.Contains(s.YaesuAudio ?? "", StringComparison.OrdinalIgnoreCase)) ?? (audioNames.Count > 0 ? audioNames[0] : null) });
            ToolTip.SetTip(ftAudio, Lang.T("L'audio di ricezione della radio: «USB Audio CODEC»", "The radio's receive audio: \"USB Audio CODEC\"", "Das Empfangsaudio des Geräts: „USB Audio CODEC“"));
            var ftCheck = Add(Lang.T("Verifica configurazione", "Check setup", "Einrichtung prüfen"), new Button
            {
                Content = Lang.T("🩺  Verifica …", "🩺  Check …", "🩺  Prüfen …"), HorizontalContentAlignment = HorizontalAlignment.Center,
                Background = Ui.B(Ui.GoodFill), Foreground = Brushes.White, FontWeight = FontWeight.SemiBold,
            });
            ((Button)ftCheck).Click += (_, _) => SetupCheckRequested?.Invoke();
            var n1mmOn = Add(Lang.T("Frequenza da N1MM", "Frequency from N1MM", "Frequenz von N1MM übernehmen"), Sw(s.N1mmUdp));
            ToolTip.SetTip(n1mmOn, Lang.T("N1MM Logger+ › Config › Configure Ports… › Broadcast Data › «Radio» acceso, indirizzo 127.0.0.1:12060. CWKey legge solo frequenza, modo e TX",
                "N1MM Logger+ › Config › Configure Ports… › Broadcast Data › \"Radio\" on, address 127.0.0.1:12060. CWKey only reads frequency, mode and TX",
                "N1MM Logger+ › Config › Configure Ports… › Broadcast Data › „Radio“ an, Adresse 127.0.0.1:12060. CWKey liest nur Frequenz, Mode und Senden mit"));
            var n1mmPort = Add(Lang.T("Porta UDP N1MM", "N1MM UDP port", "UDP-Port N1MM"), Num(Math.Clamp(s.N1mmPort, 1, 65535), 1, 65535, 1));
            var ftCwHead = Head(Lang.T("Trasmissione CW", "CW sending", "CW senden"));
            var ftKeying = Add(Lang.T("Trasmissione CW", "CW sending", "CW senden"), new ComboBox
            {
                ItemsSource = new[] { Lang.T("keyer della radio (CAT)", "radio keyer (CAT)", "Keyer des Geräts (CAT)"), Lang.T("DTR (2ª porta COM)", "DTR (2nd COM port)", "DTR (2. COM)"), Lang.T("RTS (2ª porta COM)", "RTS (2nd COM port)", "RTS (2. COM)"), Lang.T("tono audio (DATA)", "audio tone (DATA)", "Ton über Soundkarte") },
                SelectedIndex = Math.Clamp(s.YaesuKeying, 0, 3),
            });
            ToolTip.SetTip(ftKeying, Lang.T("Keyer della radio: il testo va in una memoria TEXT (KM) e parte con KY; con rigctld usa send_morse (memoria 1). DTR/RTS: menu 060 PC KEYING, porta «Standard COM Port»",
                "Radio keyer: the text goes into a TEXT memory (KM) and is played with KY; with rigctld it uses send_morse (memory 1). DTR/RTS: menu 060 PC KEYING, \"Standard COM Port\"", "Keyer des Geräts: der Text kommt in einen TEXT-Speicher (KM) und wird mit KY gesendet; bei rigctld über send_morse (Speicher 1). DTR/RTS: Menü 060 PC KEYING, „Standard COM Port“"));
            var ftKeyPort = Add(Lang.T("Porta COM DTR/RTS", "DTR/RTS COM port", "COM-Schnittstelle DTR/RTS"), new ComboBox { ItemsSource = comPorts.ToArray(), SelectedItem = comPorts.Contains(s.YaesuKeyPort) ? s.YaesuKeyPort : null });
            var outNames = new System.Collections.Generic.List<string>();
            try { outNames.AddRange(HfSunSdr.Audio.AudioInput.OutputDevices()); } catch { }
            if (!string.IsNullOrWhiteSpace(s.YaesuAudioOut) && !outNames.Exists(a => a.Contains(s.YaesuAudioOut, StringComparison.OrdinalIgnoreCase))) outNames.Insert(0, s.YaesuAudioOut);
            var ftOut = Add(Lang.T("Uscita audio (tono CW)", "Audio output (CW tone)", "Audio-Ausgang (CW-Ton)"), new ComboBox { ItemsSource = outNames.ToArray(), SelectedItem = outNames.Find(a => a.Contains(s.YaesuAudioOut ?? "", StringComparison.OrdinalIgnoreCase)) ?? (outNames.Count > 0 ? outNames[0] : null) });
            ToolTip.SetTip(ftOut, Lang.T("Dove va il tono CW: «USB Audio CODEC». Radio: menu 070 = REAR, 071 = DAKY, 072 = USB", "Where the CW tone goes: \"USB Audio CODEC\". Radio: menu 070 = REAR, 071 = DAKY, 072 = USB", "Wohin der CW-Ton geht: „USB Audio CODEC“. Am Gerät: Menü 070 = REAR, 071 = DAKY, 072 = USB"));
            var ftLevel = Add(Lang.T("Livello del tono (%)", "Tone level (%)", "Tonpegel (%)"), Num(Math.Clamp(s.YaesuToneLevel, 1, 100), 1, 100, 5));
            ToolTip.SetTip(ftLevel, Lang.T("Regolalo finché l'ALC della radio quasi non si muove: un tono troppo forte allarga il segnale", "Set it so the radio's ALC barely moves: too strong a tone widens the signal", "So einstellen, dass die ALC-Anzeige des Geräts kaum ausschlägt: zu viel Pegel macht das Signal breit"));
            var ftEdge = Add(Lang.T("Fronti (ms)", "Edges (ms)", "Flanken (ms)"), Num(Math.Clamp(s.YaesuEdgeMs, 1, 20), 1, 20, 1));
            ToolTip.SetTip(ftEdge, Lang.T("Salita e discesa di ogni segno: 4–6 ms suona morbido e senza click", "Rise and fall of each element: 4–6 ms sounds soft and click-free", "An- und Abstieg jedes Elements: 4–6 ms klingt weich und ohne Klicks"));
            var ftMem = Add(Lang.T("Memoria TEXT usata", "TEXT memory used", "Benutzter TEXT-Speicher"), Num(Math.Clamp(s.YaesuMemory, 1, 5), 1, 5, 1));
            ToolTip.SetTip(ftMem, Lang.T("Questa memoria (1–5) viene sovrascritta; nel menu 017–021 va impostata su TEXT", "This memory (1–5) gets overwritten; set it to TEXT in menu 017–021", "Dieser Speicher (1–5) wird überschrieben; im Menü 017–021 auf TEXT stellen"));
            var ftAutoCw = Add(Lang.T("Modo CW automatico", "Automatic CW mode", "Automatisch auf CW"), new ComboBox
            {
                ItemsSource = new[] { Lang.T("no", "no", "nein"), Lang.T("CW-U (tono: DATA-U)", "CW-U (tone: DATA-U)", "CW-U (bei Ton: DATA-U)"), Lang.T("CW-L (tono: DATA-L)", "CW-L (tone: DATA-L)", "CW-L (bei Ton: DATA-L)") },
                SelectedIndex = Math.Clamp(s.YaesuAutoCw, 0, 2),
            });
            ToolTip.SetTip(ftAutoCw, Lang.T("Alla connessione e prima di trasmettere la radio passa a questo modo", "On connecting and before sending, the radio is switched to this mode", "Beim Verbinden und vor dem Senden wird das Funkgerät auf diese Betriebsart gestellt"));
            var ftDirect = Add(Lang.T("Menu 059 DIRECT FREQ", "Menu 059 DIRECT FREQ", "Menü 059 DIRECT FREQ"), Sw(s.YaesuCwDirectFreq));

            var tciRows = new Control[] { tciHead, host, port, rx };
            var flexRows = new Control[] { flexHead, flexHost, flexPort, slice, dax };
            var ftRows = new Control[] { ftHead, ftCwHead, ftLink, ftAudio, ftKeying, ftAutoCw, ftDirect };
            void ShowRadio()
            {
                int r = radio.SelectedIndex;
                foreach (var c in tciRows) SetRowVisible(c, r == 0);
                foreach (var c in flexRows) SetRowVisible(c, r == 1);
                foreach (var c in ftRows) SetRowVisible(c, r == 2);
                bool rig = ftLink.SelectedIndex == 1;
                bool audio = ftLink.SelectedIndex == 2;
                bool cat = !rig && !audio;
                SetRowVisible(ftPort, r == 2 && cat);
                SetRowVisible(ftBaud, r == 2 && cat);
                SetRowVisible(ftCheck, r == 2 && cat);
                SetRowVisible(ftMem, r == 2 && cat && ftKeying.SelectedIndex == 0);
                SetRowVisible(rigHost, r == 2 && rig);
                SetRowVisible(rigPort, r == 2 && rig);
                SetRowVisible(n1mmOn, r == 2 && audio);
                SetRowVisible(n1mmPort, r == 2 && audio && n1mmOn.IsChecked == true);
                // „Nur Audio“: CWKey sendet nicht – alles zum Senden und Umschalten ausblenden
                SetRowVisible(ftCwHead, r == 2 && !audio);
                SetRowVisible(ftKeying, r == 2 && !audio);
                SetRowVisible(ftAutoCw, r == 2 && !audio);
                SetRowVisible(ftKeyPort, r == 2 && !audio && ftKeying.SelectedIndex is 1 or 2);
                SetRowVisible(ftOut, r == 2 && !audio && ftKeying.SelectedIndex == 3);
                SetRowVisible(ftLevel, r == 2 && !audio && ftKeying.SelectedIndex == 3);
                SetRowVisible(ftEdge, r == 2 && !audio && ftKeying.SelectedIndex == 3);
            }
            radio.SelectionChanged += (_, _) => ShowRadio();
            ftLink.SelectionChanged += (_, _) => ShowRadio();
            ftKeying.SelectionChanged += (_, _) => ShowRadio();
            n1mmOn.IsCheckedChanged += (_, _) => ShowRadio();
            ShowRadio();

#if MB1
            Head(Lang.T("CAT Kenwood su porta COM (amplificatore)", "Kenwood CAT on COM port (amplifier)", "Kenwood-CAT an COM-Schnittstelle (Endstufe)"));
            var catOn = Add(Lang.T("Porta CAT", "CAT port", "CAT-Schnittstelle"), new CheckBox { IsChecked = s.CatEnabled, Content = Lang.T("accesa (emula una radio Kenwood)", "on (emulates a Kenwood radio)", "an (bildet ein Kenwood-Gerät nach)") });
            ToolTip.SetTip(catOn, Lang.T("Per amplificatori come SPE Expert 1K / 1.5K: sull'ampli scegli CAT KENWOOD e la stessa velocità. La frequenza arriva da ExpertSDR3 via TCI", "For amplifiers such as SPE Expert 1K / 1.5K: on the amp choose CAT KENWOOD and the same speed. The frequency comes from ExpertSDR3 via TCI", "Für Endstufen wie SPE Expert 1K / 1.5K: an der Endstufe CAT KENWOOD und dieselbe Geschwindigkeit wählen. Die Frequenz kommt per TCI von ExpertSDR3"));
            var ports = new System.Collections.Generic.List<string> { "COM1", "COM2", "COM3", "COM4" };
            foreach (var pn in CatSerial.Ports()) if (!System.Linq.Enumerable.Contains(ports, pn, StringComparer.OrdinalIgnoreCase)) ports.Add(pn);
            if (!string.IsNullOrWhiteSpace(s.CatPort) && !System.Linq.Enumerable.Contains(ports, s.CatPort, StringComparer.OrdinalIgnoreCase)) ports.Add(s.CatPort);
            var catPort = Add(Lang.T("Porta COM", "COM port", "COM-Schnittstelle"), new ComboBox { ItemsSource = ports, SelectedIndex = Math.Max(0, ports.FindIndex(x => string.Equals(x, s.CatPort, StringComparison.OrdinalIgnoreCase))) });
            int[] bauds = { 1200, 2400, 4800, 9600, 19200, 38400, 57600, 115200 };
            var catBaud = Add(Lang.T("Velocità (baud)", "Speed (baud)", "Geschwindigkeit (Baud)"), new ComboBox { ItemsSource = bauds, SelectedIndex = Math.Max(0, Array.IndexOf(bauds, s.CatBaud)) });
            if (catBaud.SelectedIndex == 0 && s.CatBaud != 1200) catBaud.SelectedIndex = 2;
            ToolTip.SetTip(catBaud, Lang.T("8 bit, nessuna parità, 1 bit di stop, senza controllo di flusso", "8 bits, no parity, 1 stop bit, no flow control", "8 Bit, keine Parität, 1 Stoppbit, keine Flusskontrolle"));
            string[] ids = { "TS-2000 (ID019)", "TS-480 (ID020)", "TS-590S (ID021)", "TS-590SG (ID023)" };
            string[] idVals = { "019", "020", "021", "023" };
            var catId = Add(Lang.T("Radio emulata", "Emulated radio", "Nachgebildetes Gerät"), new ComboBox { ItemsSource = ids, SelectedIndex = Math.Max(0, Array.IndexOf(idVals, s.CatId)) });
            var catAuto = Add(Lang.T("Invio automatico", "Automatic send", "Automatisch senden"), new CheckBox { IsChecked = s.CatAutoSend, Content = Lang.T("manda la frequenza a ogni cambio", "send the frequency on every change", "Frequenz bei jeder Änderung senden") });
            ToolTip.SetTip(catAuto, Lang.T("Oltre a rispondere quando l'ampli chiede (FA; IF;), manda IF; da solo quando cambi frequenza, modo o banda: serve agli apparati che ascoltano senza chiedere", "Besides answering when the amp asks (FA; IF;), sends IF; by itself when you change frequency, mode or band: needed by devices that listen without asking", "Antwortet nicht nur auf Anfragen der Endstufe (FA; IF;), sondern sendet IF; von selbst, wenn Frequenz, Betriebsart oder Band wechseln: nötig für Geräte, die nur mithören"));
#endif

            Page("op");
            Head(Lang.T("Stazione", "Station", "Station"));
            var my = Add(Lang.T("Il mio nominativo", "My callsign", "Mein Rufzeichen"), new TextBox { Text = s.MyCall });
            var name = Add(Lang.T("Il mio nome", "My name", "Mein Name"), new TextBox { Text = s.Name });
            var qth = Add(Lang.T("Il mio QTH {QTH}", "My QTH {QTH}", "Mein QTH {QTH}"), new TextBox { Text = s.MyQth, Watermark = "BRAND-ERBISDORF NR FREIBERG" });
            var rst = Add(Lang.T("Rapporto {RST}", "Report {RST}", "Rapport {RST}"), new TextBox { Text = s.Rst });
            var nr = Add(Lang.T("Numero {NR}", "Serial {NR}", "Nummer {NR}"), Num(s.Nr, 1, 99999, 1));
            Head(Lang.T("Trasmissione", "Transmit", "Senden"));
            var ptt = Add(Lang.T("Ritardo PTT → CW (ms)", "PTT → CW delay (ms)", "Verzögerung PTT → CW (ms)"), Num(s.PttDelayMs, 0, 1000, 5));
            var swrLim = Add(Lang.T("Limite SWR", "SWR limit", "SWR-Grenze"), Num(s.SwrLimit, 0, 5, 0.1, "0.0"));
            Desc(swrLim, Lang.T("Sopra questo valore la trasmissione si ferma (0 = mai). Serve una radio che dia l'SWR (FT-991A via CAT, ExpertSDR3 via TCI)", "Above this value transmitting stops (0 = never). Needs a radio that reports SWR (FT-991A via CAT, ExpertSDR3 via TCI)", "Darüber bricht CWKey das Senden ab (0 = nie). Braucht ein Gerät, das das SWR meldet (FT-991A über CAT, ExpertSDR3 über TCI)"));
            Head(Lang.T("Licenza", "Licence", "Lizenz"));
            var licClass = Add(Lang.T("Classe della licenza", "Licence class", "Zeugnisklasse"), new ComboBox { ItemsSource = new[] { Lang.T("— non scelta —", "— not chosen —", "— nicht gewählt —"), "A", "E", "N" }, SelectedIndex = Math.Max(0, Array.IndexOf(new[] { "", "A", "E", "N" }, HfSunSdr.Rig.License.Normalize(s.LicenseClass))) });
            Desc(licClass, Lang.T("Bande e potenze secondo AFuV allegato 1 (2024): la classe E ha 160, 80, 15, 10 m, 2 m e 70 cm", "Bands and power per AFuV annex 1 (2024): class E has 160, 80, 15, 10 m, 2 m and 70 cm", "Bänder und Leistungen nach AFuV Anlage 1 (Stand 2024): Klasse E darf 160 m, 80 m, 15 m, 10 m, 2 m und 70 cm"));
            var licMode = Add(Lang.T("Fuori dalle frequenze consentite", "Outside the permitted frequencies", "Außerhalb der Freigabe"), new ComboBox { ItemsSource = new[] { Lang.T("Solo mostrare", "Only show", "Nur anzeigen"), Lang.T("Avvisare, trasmettere su conferma", "Warn, send on confirmation", "Warnen, Senden auf Nachfrage"), Lang.T("Bloccare la trasmissione (consigliato)", "Block sending (recommended)", "Senden sperren (empfohlen)") }, SelectedIndex = Math.Clamp(s.LicenseMode, 0, 2) });
            Desc(licMode, Lang.T("Vale per macro, testo, CQ automatico e TUNE; conta la frequenza di trasmissione (anche in split)", "Applies to macros, text, automatic CQ and TUNE; the transmit frequency counts (split too)", "Gilt für Makros, Texteingabe, CQ-Automatik und TUNE; entscheidend ist die Sendefrequenz (auch bei Split)"));
            var licPower = Add(Lang.T("Potenza", "Power", "Leistung"), Sw(s.LicenseLimitPower));
            Desc(licPower, Lang.T("Al cambio di banda limita la potenza a quella consentita (FT-991A via CAT)", "On band change limit the power to what is permitted (FT-991A via CAT)", "Beim Bandwechsel auf das Erlaubte begrenzen (FT-991A über CAT)"));
            Head(Lang.T("Assistente QSO", "QSO assistant", "QSO-Assistent"));
            var assistOn = Add(Lang.T("Assistente QSO", "QSO assistant", "QSO-Assistent"), Sw(s.QsoAssistOn));
            Desc(assistOn, Lang.T("Accanto al testo: dati della stazione, QSO già fatti, rapporto e nome per il log, ultimi QSO", "Next to the text: station details, earlier QSOs, report and name for the log, recent QSOs", "Neben dem Text: Daten der Gegenstation, frühere QSOs, Rapport und Name fürs Log, letzte QSOs"));
            var myLoc = Add(Lang.T("Il mio locator", "My locator", "Mein Locator"), new TextBox { Text = s.MyLocator, Watermark = "JO60PU" });
            Desc(myLoc, Lang.T("Per distanza e direzione verso la stazione", "For distance and bearing to the station", "Für Entfernung und Richtung zur Gegenstation"));

            Page("log");
            Head(Lang.T("Locale", "Local", "Lokal"));
            var logFile = Add(Lang.T("File ADIF", "ADIF file", "ADIF-Datei"), new TextBox { Text = s.LogFile, Watermark = Lang.T($"Documenti › {HfSunSdr.Brand.Name} › {HfSunSdr.Brand.AdiFile}", $"Documents › {HfSunSdr.Brand.Name} › {HfSunSdr.Brand.AdiFile}", $"Dokumente › {HfSunSdr.Brand.Name} › {HfSunSdr.Brand.AdiFile}") });
            var logUdp = Add(Lang.T("Invio UDP", "UDP send", "UDP senden"), Sw(s.LogUdpOn));
            var logFmt = Add(Lang.T("Formato", "Format", "Format"), new ComboBox { ItemsSource = new[] { Lang.T("come WSJT-X/JTDX (Logged ADIF)", "like WSJT-X/JTDX (Logged ADIF)", "wie WSJT-X/JTDX (Logged ADIF)"), Lang.T("come WSJT-X (QSO Logged)", "like WSJT-X (QSO Logged)", "wie WSJT-X (QSO Logged)"), Lang.T("ADIF in testo", "plain ADIF text", "ADIF als Text") }, SelectedIndex = s.LogFormat });
            ToolTip.SetTip(logFmt, Lang.T("Come WSJT-X/JTDX: va bene la connessione UDP in ingresso di Log4OM che già usi per JTDX (tipo JT_MESSAGE, di solito porta 2237). ", "Like WSJT-X/JTDX: works with the Log4OM inbound UDP connection you already use for JTDX (type JT_MESSAGE, usually port 2237). ", "Wie WSJT-X/JTDX: passt zur eingehenden UDP-Verbindung von Log4OM, die du schon für JTDX nutzt (Typ JT_MESSAGE, meist Port 2237). ") +
                Lang.T("ADIF in testo: serve una connessione di tipo ADIF_MESSAGE (per esempio sulla porta 2333)", "Plain ADIF text: needs a connection of type ADIF_MESSAGE (for example on port 2333)", "ADIF als Text: braucht eine Verbindung vom Typ ADIF_MESSAGE (z. B. auf Port 2333)"));
            var logHost = Add(Lang.T("Indirizzo", "Address", "Adresse"), new TextBox { Text = s.LogUdpHost });
            var logPort = Add(Lang.T("Porta UDP", "UDP port", "UDP-Port"), Num(s.LogUdpPort, 1, 65535, 1));
            Head("QRZ.com");
            var qrzOn = Add(Lang.T("Carica", "Upload", "Hochladen"), Sw(s.QrzOn));
            ToolTip.SetTip(qrzOn, Lang.T("Con la Logbook API di QRZ.com (serve un abbonamento QRZ di livello XML o superiore)", "Via the QRZ.com Logbook API (needs a QRZ subscription at XML level or higher)", "Über die Logbook-API von QRZ.com (braucht ein QRZ-Abo ab Stufe XML)"));
            var qrzKey = Add(Lang.T("Chiave API QRZ", "QRZ API key", "QRZ-API-Schlüssel"), new TextBox { Text = s.QrzApiKey, PasswordChar = '•', Watermark = "XXXX-XXXX-XXXX-XXXX" });
            var qrzLook = Add(Lang.T("Cerca nominativi (XML)", "Look up callsigns (XML)", "Rufzeichen nachschlagen (XML)"), Sw(s.QrzLookupOn));
            Desc(qrzLook, Lang.T("Nome, QTH e locator nell'assistente QSO; serve un abbonamento QRZ XML", "Name, QTH and locator in the QSO assistant; needs a QRZ XML subscription", "Name, QTH und Locator im QSO-Assistenten; braucht ein QRZ-XML-Abo"));
            var qrzUser = Add(Lang.T("Utente QRZ", "QRZ user", "QRZ-Benutzername"), new TextBox { Text = s.QrzUser, Watermark = s.MyCall });
            var qrzPass = Add(Lang.T("Password QRZ", "QRZ password", "QRZ-Passwort"), new TextBox { Text = s.QrzPassword, PasswordChar = '•' });
            CheckRow(async () =>
            {
                var list = new List<(HfSunSdr.Logging.CheckState, string)>();
                string key = (qrzKey.Text ?? "").Trim(), user = (qrzUser.Text ?? "").Trim(), pw = qrzPass.Text ?? "";
                if (key.Length == 0 && (user.Length == 0 || pw.Length == 0))
                    return new[] { (HfSunSdr.Logging.CheckState.Failed, Lang.T("Inserisci la chiave API o utente e password", "Enter the API key or user and password", "API-Schlüssel oder Benutzername und Passwort eintragen")) };
                if (key.Length > 0) { var r = await HfSunSdr.Logging.ConnectionCheck.QrzLogbookAsync(key); list.Add((r.state, Lang.T("Upload: ", "Upload: ", "Hochladen: ") + r.message)); }
                if (user.Length > 0 && pw.Length > 0) { var r = await HfSunSdr.Logging.ConnectionCheck.QrzXmlAsync(user, pw); list.Add((r.state, Lang.T("Ricerca: ", "Lookup: ", "Nachschlagen: ") + r.message)); }
                return list;
            });
            Head("HRDLog.net");
            var hrdOn = Add(Lang.T("Carica", "Upload", "Hochladen"), Sw(s.HrdLogOn));
            Desc(hrdOn, Lang.T("Carica ogni QSO subito nel log di HRDLog.net", "Uploads every QSO right away to the HRDLog.net logbook", "Lädt jedes QSO sofort ins HRDLog-Logbuch"));
            var hrdCall = Add(Lang.T("Nominativo", "Callsign", "Rufzeichen"), new TextBox { Text = s.HrdLogCall, Watermark = s.MyCall });
            Desc(hrdCall, Lang.T("Il log su HRDLog.net in cui caricare", "The HRDLog.net logbook to upload to", "Das Logbuch auf HRDLog.net, in das hochgeladen wird"));
            var hrdCode = Add(Lang.T("Codice di upload", "Upload code", "Upload-Code"), new TextBox { Text = s.HrdLogCode, PasswordChar = '•' });
            Desc(hrdCode, Lang.T("HRDLog.net › accesso › profilo (Upload Code), non la password", "HRDLog.net › log in › profile (Upload Code), not the password", "HRDLog.net › Anmelden › Profil (Upload Code), nicht das Passwort"));
            CheckRow(async () => new[] { await HfSunSdr.Logging.ConnectionCheck.HrdLogAsync(string.IsNullOrWhiteSpace(hrdCall.Text) ? s.MyCall : hrdCall.Text!, hrdCode.Text ?? "") });
            Head(Lang.T("Conferma", "Feedback", "Rückmeldung"));
            var infoOn = Add(Lang.T("Riepilogo dopo il log", "Summary after logging", "Infoleiste nach dem Loggen"), Sw(s.LogInfoOn));
            ToolTip.SetTip(logFile, Lang.T("Ogni QSO si aggiunge anche a questo file: si importa in qualunque log se l'invio UDP non è arrivato", "Every QSO is also appended to this file: any logger can import it if the UDP send did not arrive", "Jedes QSO wird auch an diese Datei angehängt: jedes Logprogramm kann sie importieren, falls das UDP-Senden nicht ankam"));
            ToolTip.SetTip(ptt, Lang.T("Attesa tra il passaggio in trasmissione e il primo segno CW, per dare tempo ai relè di amplificatore e antenna (" + (s.IsYaesu ? "FT-991A: solo con DTR/RTS; col keyer della radio vale il menu 057" : s.IsFlex ? "su un Flex si regola in SmartSDR: Settings › Radio Setup › TX › TX Delay" : "CW_MACROS_DELAY di ExpertSDR3") + ")", "Wait between switching to transmit and the first CW element, to give amplifier and antenna relays time (" + (s.IsYaesu ? "FT-991A: only with DTR/RTS; with the radio keyer menu 057 applies" : s.IsFlex ? "on a Flex it is set in SmartSDR: Settings › Radio Setup › TX › TX Delay" : "ExpertSDR3 CW_MACROS_DELAY") + ")", "Wartezeit zwischen dem Umschalten auf Senden und dem ersten CW-Element, damit die Relais von Endstufe und Antenne Zeit haben (" + (s.IsYaesu ? "FT-991A: nur bei DTR/RTS; beim Keyer des Geräts gilt Menü 057" : s.IsFlex ? "beim Flex in SmartSDR einstellen: Settings › Radio Setup › TX › TX Delay" : "ExpertSDR3 CW_MACROS_DELAY") + ")"));

            Page("contest");
            var cMono = Ui.DaMono;
            Head(Lang.T("Gara", "Contest", "Wettbewerb"));
            var presets = HfSunSdr.Logging.ContestPreset.All;
            var cPreset = Add(Lang.T("Contest", "Contest", "Contest"), new ComboBox { ItemsSource = presets.Select(p => p.Title).ToArray(), SelectedIndex = Math.Max(0, presets.ToList().FindIndex(p => p.Key == s.ContestPreset)) });
            Desc(cPreset, Lang.T("Imposta nome, sigla Cabrillo e scambio come da regolamento DARC; poi tutto resta modificabile", "Sets name, Cabrillo ID and exchange per the DARC rules; everything stays editable", "Setzt Name, Cabrillo-Kennung und Austausch nach DARC-Ausschreibung; danach bleibt alles änderbar"));
            var cTitle = Add(Lang.T("Nome", "Name", "Name"), new TextBox { Text = s.ContestTitle });
            var cId = Add("Cabrillo CONTEST:", new TextBox { Text = s.ContestId, FontFamily = cMono });
            Desc(cId, Lang.T("Sigla nella riga CONTEST: del file Cabrillo (A–Z, 0–9, trattino)", "ID in the CONTEST: line of the Cabrillo file (A–Z, 0–9, hyphen)", "Kennung in der Zeile CONTEST: der Cabrillo-Datei (A–Z, 0–9, Bindestrich)"));
            string[] powers = { "LOW", "HIGH", "QRP" };
            var cPower = Add(Lang.T("Potenza", "Power", "Leistung"), new ComboBox { ItemsSource = powers, SelectedIndex = Math.Max(0, Array.IndexOf(powers, s.ContestPower)) });
            string[] cbands = { "ALL", "160M", "80M", "40M", "20M", "15M", "10M" };
            var cBand = Add(Lang.T("Banda", "Band", "Band"), new ComboBox { ItemsSource = cbands, SelectedIndex = Math.Max(0, Array.IndexOf(cbands, s.ContestBand)) });
            Desc(cBand, Lang.T("CATEGORY-BAND; il DARC 10m-Contest vuole 10M", "CATEGORY-BAND; the DARC 10m contest wants 10M", "CATEGORY-BAND; der DARC 10m-Contest verlangt 10M"));
            Head(Lang.T("Scambio ({EXCH} nelle macro)", "Exchange ({EXCH} in the macros)", "Austausch ({EXCH} in den Makros)"));
            var xNr = Add(Lang.T("Numero progressivo", "Serial number", "Laufende Nummer"), Sw(s.ExchNr));
            var xDok = Add("DOK", Sw(s.ExchDok));
            var myDok = Add(Lang.T("Il mio DOK", "My DOK", "Mein DOK"), new TextBox { Text = s.MyDok, Watermark = "S55", FontFamily = cMono });
            Desc(myDok, Lang.T("Vuoto: «NM» (non socio DARC)", "Empty: \"NM\" (not a DARC member)", "Leer: „NM“ (kein DARC-Mitglied)"));
            var xLoc = Add(Lang.T("Locator (4 caratteri)", "Locator (4 characters)", "Locator (4 Stellen)"), Sw(s.ExchLoc));
            var xCty = Add(Lang.T("Prefisso del paese", "Country prefix", "Landeskenner"), Sw(s.ExchCountry));
            var myCty = Add(Lang.T("Il mio prefisso", "My prefix", "Mein Landeskenner"), new TextBox { Text = s.MyCountry, FontFamily = cMono });
            var xText = Add(Lang.T("Testo libero", "Free text", "Freier Text"), new TextBox { Text = s.ExchText, FontFamily = cMono });
            var cNr = Add(Lang.T("Prossimo numero", "Next number", "Nächste Nummer"), Num(s.ContestNr, 1, 99999, 1));
            Desc(cNr, Lang.T("Inizio libero (per esempio 1 = 001); sale da solo a ogni QSO registrato", "Free start (for example 1 = 001); goes up by itself with every logged QSO", "Frei wählbarer Start (z. B. 1 = 001); steigt mit jedem geloggten QSO von selbst"));
            var cDig = Add(Lang.T("Cifre", "Digits", "Stellen"), new ComboBox { ItemsSource = new[] { "3 (001)", "4 (0001)", Lang.T("senza zeri (1)", "no leading zeros (1)", "ohne führende Nullen (1)") }, SelectedIndex = s.ContestDigits switch { 4 => 1, 0 => 2, _ => 0 } });
            var cCut = Add(Lang.T("Numeri abbreviati (9 → N, 0 → T)", "Cut numbers (9 → N, 0 → T)", "Kurzzahlen (9 → N, 0 → T)"), Sw(s.ContestCut));
            var cPrev = new TextBlock { FontFamily = cMono, FontSize = 12, Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center };
            Add(Lang.T("Anteprima", "Preview", "Vorschau"), cPrev);
            Head(Lang.T("Log", "Log", "Logbuch"));
            var cNormal = Add(Lang.T("Anche nel log normale", "Also in the normal log", "Auch ins normale Log"), Sw(s.ContestAlsoNormal));
            Desc(cNormal, Lang.T("Oltre al log del contest: file .adi, Log4OM, QRZ, HRDLog come sempre", "Besides the contest log: .adi file, Log4OM, QRZ, HRDLog as usual", "Zusätzlich zum Contest-Log: .adi-Datei, Log4OM, QRZ, HRDLog wie sonst"));
            var cDupe = Add(Lang.T("Segnala i doppi", "Warn about dupes", "Doppelte melden"), Sw(s.ContestDupeWarn));
            var cFull = Add(Lang.T("Nome e cognome (Cabrillo)", "Full name (Cabrillo)", "Vor- und Nachname (Cabrillo)"), new TextBox { Text = s.ContestFullName });
            var cMail = Add("E-Mail (Cabrillo)", new TextBox { Text = s.ContestEmail });
            cur.Children.Add(new TextBlock { Text = Lang.T("Il log del contest è un file ADIF proprio in Documenti › CWKey › Contest; l'export Cabrillo si fa dalla finestra «Log contest» (barra viola nel livello 3).", "The contest log is its own ADIF file in Documents › CWKey › Contest; export to Cabrillo from the \"Contest log\" window (purple bar in level 3).", "Das Contest-Log ist eine eigene ADIF-Datei in Dokumente › CWKey › Contest; den Cabrillo-Export gibt es im Fenster „Contest-Log“ (lila Leiste in Ebene 3)."), FontSize = 11, Foreground = Muted, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(2, 8, 0, 0) });
            void ContestPreview()
            {
                var t = new AppSettings
                {
                    ExchNr = xNr.IsChecked == true, ExchDok = xDok.IsChecked == true, ExchLoc = xLoc.IsChecked == true, ExchCountry = xCty.IsChecked == true,
                    MyDok = myDok.Text ?? "", MyCountry = myCty.Text ?? "", ExchText = xText.Text ?? "", MyLocator = s.MyLocator, ContestNr = (int)(cNr.Value ?? 1),
                    ContestDigits = cDig.SelectedIndex switch { 1 => 4, 2 => 0, _ => 3 }, ContestCut = cCut.IsChecked == true,
                };
                cPrev.Text = "5NN " + string.Join(' ', t.ExchangeParts(cut: true));
                SetRowVisible(myDok, xDok.IsChecked == true);
                SetRowVisible(myCty, xCty.IsChecked == true);
            }
            cPreset.SelectionChanged += (_, _) =>
            {
                var p = HfSunSdr.Logging.ContestPreset.All[Math.Max(0, cPreset.SelectedIndex)];
                if (p.Key == "custom") { ContestPreview(); return; }
                cTitle.Text = p.Title;
                if (p.CabrilloId.Length > 0) cId.Text = p.CabrilloId;
                xNr.IsChecked = p.Nr; xDok.IsChecked = p.Dok; xLoc.IsChecked = p.Loc; xCty.IsChecked = false;
                if (p.Key == "darc10") cBand.SelectedIndex = Array.IndexOf(cbands, "10M");
                ContestPreview();
            };
            foreach (var t in new[] { xNr, xDok, xLoc, xCty, cCut }) t.IsCheckedChanged += (_, _) => ContestPreview();
            foreach (var t in new[] { myDok, myCty, xText }) t.TextChanged += (_, _) => ContestPreview();
            cNr.ValueChanged += (_, _) => ContestPreview();
            cDig.SelectionChanged += (_, _) => ContestPreview();
            ContestPreview();

            Page("dec");
            Head(Lang.T("Riconoscimento", "Recognition", "Erkennung"));
            var deep = Add(Lang.T("DeepCW (rete neurale)", "DeepCW (neural network)", "DeepCW (neuronales Netz)"), Sw(s.UseDeep));
            ToolTip.SetTip(deep, Lang.T("DeepCW sbaglia molto meno con rumore, QSB e stazioni vicine; il testo arriva con circa 2 secondi di ritardo", "DeepCW makes far fewer errors with noise, QSB and nearby stations; the text arrives about 2 seconds late", "DeepCW macht bei Rauschen, QSB und Nachbarstationen viel weniger Fehler; der Text kommt etwa 2 Sekunden später"));
            var autoPitch = Add(Lang.T("Pitch dalla radio", "Pitch from the radio", "Pitch vom Funkgerät"), Sw(s.AutoPitch));
            var pitch = Add("Pitch CW (Hz)", Num(s.PitchHz, 200, 1500, 10));
            var track = Add(Lang.T("Aggancio automatico", "Automatic lock", "Automatisch einrasten"), Sw(s.AutoTrack));
            var thr = Add(Lang.T("Soglia (classico, 0,25–0,75)", "Threshold (classic, 0.25–0.75)", "Schwelle (klassisch, 0,25–0,75)"), Num(s.Threshold, 0.25, 0.75, 0.05, "0.00"));
            var afc = Add(Lang.T("Autocentratura (AFC)", "Auto-centering (AFC)", "Automatische Mitte (AFC)"), Sw(s.AutoCenter));
            var wpm = Add(Lang.T("Velocità RX fissa (classico)", "Fixed RX speed (classic)", "Feste Empfangsgeschwindigkeit (klassisch)"), Num(s.FixedRxWpm, 0, 60, 1));
            ToolTip.SetTip(wpm, Lang.T("Solo per il decodificatore classico; 0 = automatica. DeepCW trova la velocità da solo", "Classic decoder only; 0 = automatic. DeepCW finds the speed by itself", "Nur klassischer Decoder; 0 = automatisch. DeepCW findet das Tempo selbst"));
            Page("view");
            Head(Lang.T("Cascata e interfaccia", "Waterfall and interface", "Wasserfall und Oberfläche"));
            var inten = Add(Lang.T("Intensità cascata", "Waterfall intensity", "Helligkeit des Wasserfalls"), new Slider { Minimum = 0, Maximum = 100, Value = s.Intensity });
            ToolTip.SetTip(inten, Lang.T("Anche con Ctrl + rotella sulla cascata; la rotella da sola cambia la velocità", "Also with Ctrl + wheel on the waterfall; the wheel alone changes the speed", "Auch mit Strg + Mausrad auf dem Wasserfall; das Mausrad allein ändert die Geschwindigkeit"));
            var white = Add(Lang.T("Bianco dei segnali forti", "White of strong signals", "Weiß starker Signale"), new Slider { Minimum = 0, Maximum = 100, Value = s.WaterfallWhite });
            ToolTip.SetTip(white, Lang.T("A sinistra i segnali fortissimi restano verdi e non abbagliano; anche con Maiusc + rotella sulla cascata", "To the left very strong signals stay green and do not dazzle; also with Shift + wheel on the waterfall", "Ganz links bleiben sehr starke Signale grün und blenden nicht; auch mit Umschalt + Mausrad auf dem Wasserfall"));
            var zoom = Add(Lang.T("Zoom interfaccia", "Interface zoom", "Zoom der Oberfläche"), new ComboBox { ItemsSource = new[] { Lang.T("Automatico", "Automatic", "Automatisch"), "100 %", "125 %", "150 %", "175 %", "200 %", "250 %" }, SelectedIndex = s.UiScale switch { <= 0 => 0, < 1.13 => 1, < 1.38 => 2, < 1.63 => 3, < 1.88 => 4, < 2.25 => 5, _ => 6 } });
            ToolTip.SetTip(zoom, Lang.T("Per gli schermi grandi ad alta risoluzione; anche con Ctrl + «+», Ctrl + «−» e Ctrl + 0", "For large high-resolution screens; also with Ctrl + \"+\", Ctrl + \"−\" and Ctrl + 0", "Für große, hochauflösende Bildschirme; auch mit Strg + „+“, Strg + „−“ und Strg + 0"));

            // colori a scelta: un quadratino del colore e il nome; un colore fuori elenco resta come «attuale»
            ComboBox ColorBox(uint current)
            {
                var list = new List<(string name, uint argb)>(Palette);
                int idx = list.FindIndex(x => (x.argb | 0xFF000000u) == (current | 0xFF000000u));
                if (idx < 0) { list.Add((Lang.T("attuale", "current", "aktuell"), current)); idx = list.Count - 1; }
                var items = new List<Control>();
                foreach (var (name, argb) in list)
                {
                    var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Tag = argb };
                    row.Children.Add(new Border { Width = 14, Height = 14, CornerRadius = new CornerRadius(2), Background = new SolidColorBrush(Color.FromUInt32(argb | 0xFF000000u)), BorderBrush = Brushes.Gray, BorderThickness = new Thickness(1) });
                    row.Children.Add(new TextBlock { Text = name, VerticalAlignment = VerticalAlignment.Center });
                    items.Add(row);
                }
                return new ComboBox { ItemsSource = items, SelectedIndex = idx, MinWidth = 170 };
            }
            static uint ColorOf(ComboBox c, uint fallback) => c.SelectedItem is Control { Tag: uint v } ? v : fallback;

            Head(Lang.T("Testo", "Text", "Text"));
            var fonts = new List<string> { Lang.T("Predefinito (monospazio)", "Default (monospace)", "Standard (nichtproportional)") };
            try { foreach (var ff in Avalonia.Media.FontManager.Current.SystemFonts) fonts.Add(ff.Name); } catch { }
            fonts = fonts.Take(1).Concat(fonts.Skip(1).Distinct().OrderBy(x => x, StringComparer.OrdinalIgnoreCase)).ToList();
            int fi = string.IsNullOrWhiteSpace(s.TextFont) ? 0 : fonts.FindIndex(x => string.Equals(x, s.TextFont, StringComparison.OrdinalIgnoreCase));
            if (fi < 0) { fonts.Add(s.TextFont); fi = fonts.Count - 1; }
            var font = Add(Lang.T("Carattere", "Font", "Schriftart"), new ComboBox { ItemsSource = fonts, SelectedIndex = fi, MaxDropDownHeight = 400 });
            ToolTip.SetTip(font, Lang.T("Per il testo decodificato, l'elenco dello skimmer, i tasti delle macro e la casella di trasmissione. Un carattere monospazio tiene allineate le colonne", "For the decoded text, the skimmer list, the macro buttons and the transmit box. A monospaced font keeps the columns aligned", "Für den dekodierten Text, die Skimmer-Liste, die Makrotasten und das Sendefeld. Eine nichtproportionale Schrift hält die Spalten bündig"));
            var decSize = Add(Lang.T("Dimensione decodifica", "Decode size", "Größe Dekodierung"), Num(s.DecodeFontSize, 8, 48, 1));
            var skimSize = Add(Lang.T("Dimensione skimmer", "Skimmer size", "Größe Skimmer"), Num(s.SkimFontSize, 8, 36, 1));
            var macroSize = Add(Lang.T("Dimensione tasti macro", "Macro button size", "Größe Makrotasten"), Num(s.MacroFontSize, 8, 28, 1));
            var textColor = Add(Lang.T("Colore del testo", "Text colour", "Textfarbe"), ColorBox(s.TextColor));
            var txColor = Add(Lang.T("Colore del testo inviato", "Sent text colour", "Farbe gesendeter Text"), ColorBox(s.TxColor));
            var txSize = Add(Lang.T("Dimensione testo inviato", "Sent text size", "Größe gesendeter Text"), Num(s.TxFontSize, 8, 36, 1));
            ToolTip.SetTip(textColor, Lang.T("Testo decodificato e testo dell'elenco dello skimmer", "Decoded text and the text in the skimmer list", "Dekodierter Text und Text in der Skimmer-Liste"));

            Page("sk");
            Head(Lang.T("Skimmer", "Skimmer", "Skimmer"));
            var iq = Add(Lang.T("Larghezza di banda", "Bandwidth", "Bandbreite"), new ComboBox { ItemsSource = new[] { "48 kHz", "96 kHz", "192 kHz" }, SelectedIndex = s.IqRate switch { 48000 => 0, 192000 => 2, _ => 1 } });
            var det = Add(Lang.T("Soglia di rilevamento (dB)", "Detection threshold (dB)", "Erkennungsschwelle (dB)"), Num(s.SkimmerDetectDb, 4, 20, 1));
            var deepN = Add(Lang.T("Segnali con DeepCW", "Signals with DeepCW", "Signale mit DeepCW"), Num(s.SkimmerDeepChannels, 0, 200, 4));
            ToolTip.SetTip(deepN, Lang.T("I segnali più forti dello skimmer decodificati con la rete neurale; ognuno costa circa lo 0,6 % di un core (i calcoli si dividono sui core del PC)", "The strongest skimmer signals decoded with the neural network; each costs about 0.6 % of one core (the work is spread over the PC cores)", "Die stärksten Skimmer-Signale werden mit dem neuronalen Netz dekodiert; jedes kostet etwa 0,6 % eines Kerns (die Arbeit wird auf die Kerne verteilt)"));
            var mir = Add(Lang.T("Spettro rovesciato", "Inverted spectrum", "Spektrum gespiegelt"), Sw(s.SkimmerMirror));
            string[] where = { Lang.T($"solo su {HfSunSdr.Brand.Name}", $"on {HfSunSdr.Brand.Name} only", $"nur in {HfSunSdr.Brand.Name}"), Lang.T($"solo su {HfSunSdr.Brand.RadioApp}", $"on {HfSunSdr.Brand.RadioApp} only", $"nur in {HfSunSdr.Brand.RadioApp}"), Lang.T($"su {HfSunSdr.Brand.Name} ed {HfSunSdr.Brand.RadioApp}", $"on {HfSunSdr.Brand.Name} and {HfSunSdr.Brand.RadioApp}", $"in {HfSunSdr.Brand.Name} und {HfSunSdr.Brand.RadioApp}") };
            Head(Lang.T("Spot", "Spots", "Spots"));
            var spotsWhere = Add(Lang.T("Nominativi decodificati", "Decoded callsigns", "Dekodierte Rufzeichen"), new ComboBox { ItemsSource = where, SelectedIndex = s.SpotsWhere });
            ToolTip.SetTip(spotsWhere, Lang.T($"{HfSunSdr.Brand.Name}: in verde sulla cascata. {HfSunSdr.Brand.RadioApp}: spot verdi sul panorama della radio (via {HfSunSdr.Brand.Link})", $"{HfSunSdr.Brand.Name}: in green on the waterfall. {HfSunSdr.Brand.RadioApp}: green spots on the radio panorama (via {HfSunSdr.Brand.Link})", $"{HfSunSdr.Brand.Name}: grün auf dem Wasserfall. {HfSunSdr.Brand.RadioApp}: grüne Spots auf dem Panorama des Geräts (über {HfSunSdr.Brand.Link})"));
            var where599 = Add(Lang.T("Ultimo e penultimo 599", "Last and previous 599", "Letzter und vorletzter 599"), new ComboBox { ItemsSource = where, SelectedIndex = s.Where599 });
            ToolTip.SetTip(where599, Lang.T($"{HfSunSdr.Brand.Name}: frecce rossa e arancione nello skimmer. {HfSunSdr.Brand.RadioApp}: spot «599-NOMINATIVO» rosso e arancione sul panorama", $"{HfSunSdr.Brand.Name}: red and orange arrows in the skimmer. {HfSunSdr.Brand.RadioApp}: red and orange \"599-CALL\" spots on the panorama", $"{HfSunSdr.Brand.Name}: rote und orange Pfeile im Skimmer. {HfSunSdr.Brand.RadioApp}: rote und orange „599-CALL“-Spots auf dem Panorama"));
            var spotColor = Add(Lang.T($"Colore spot su {HfSunSdr.Brand.RadioApp}", $"Spot colour on {HfSunSdr.Brand.RadioApp}", $"Spot-Farbe in {HfSunSdr.Brand.RadioApp}"), ColorBox(s.SpotColor));
            ToolTip.SetTip(spotColor, Lang.T($"Colore dei nominativi decodificati sul panorama di {HfSunSdr.Brand.RadioApp}. Carattere e dimensione li decide {HfSunSdr.Brand.RadioApp}", $"Colour of the decoded callsigns on the {HfSunSdr.Brand.RadioApp} panorama. Font and size are set by {HfSunSdr.Brand.RadioApp}", $"Farbe der dekodierten Rufzeichen auf dem Panorama von {HfSunSdr.Brand.RadioApp}. Schrift und Größe legt {HfSunSdr.Brand.RadioApp} fest"));
            var last599Color = Add(Lang.T("Colore ultimo 599", "Last 599 colour", "Farbe letzter 599"), ColorBox(s.Spot599LastColor));
            var prev599Color = Add(Lang.T("Colore penultimo 599", "Previous 599 colour", "Farbe vorletzter 599"), ColorBox(s.Spot599PrevColor));
            var spotOn = Add(Lang.T("Spot ai programmi di log", "Spots to logging programs", "Spots an Logprogramme"), Sw(s.SpotServerOn));
            var spotPort = Add(Lang.T("Porta Telnet", "Telnet port", "Telnet-Port"), Num(s.SpotServerPort, 1, 65535, 1));
            Head(Lang.T("DX cluster (nominativi sulla cascata)", "DX cluster (callsigns on the waterfall)", "DX-Cluster (Rufzeichen auf dem Wasserfall)"));
            var clOn = Add("Cluster", Sw(s.ClusterOn));
            var clHost = Add(Lang.T("Indirizzo", "Address", "Adresse"), new TextBox { Text = s.ClusterHost, Watermark = Lang.T("127.0.0.1 = Log4OM su questo PC", "127.0.0.1 = Log4OM on this PC", "127.0.0.1 = Log4OM auf diesem PC") });
            var clPort = Add(Lang.T("Porta Telnet", "Telnet port", "Telnet-Port"), Num(s.ClusterPort, 1, 65535, 1));
            ToolTip.SetTip(clHost, Lang.T("In Log4OM: Impostazioni › Cluster › attiva il «Cluster server» interno (rimanda gli spot che Log4OM riceve) e scrivi qui la sua porta. Va bene anche un DX cluster qualunque (host e porta telnet): il login è il tuo nominativo", "In Log4OM: Settings › Cluster › enable the internal \"Cluster server\" (it forwards the spots Log4OM receives) and enter its port here. Any DX cluster works too (telnet host and port): the login is your callsign", "In Log4OM: Settings › Cluster › den internen „Cluster server“ einschalten (er reicht die Spots weiter, die Log4OM empfängt) und dessen Port hier eintragen. Jeder DX-Cluster geht auch (Telnet-Adresse und Port): Login ist dein Rufzeichen"));
            Page("dec");
            Head(Lang.T("Schermo", "Screen", "Anzeige"));
            var qsyClear = Add(Lang.T("Cambio di frequenza", "Frequency change", "Frequenzwechsel"), Sw(s.ClearOnQsy));
            ToolTip.SetTip(qsyClear, Lang.T("Quando giri la manopola o cambi banda (spostamenti da 300 Hz in su, a manopola ferma) il testo decodificato si cancella. Non vale per i clic sulla cascata e per il doppio clic nello skimmer", "When you turn the knob or change band (moves of 300 Hz or more, once the knob stops) the decoded text is cleared. Clicks on the waterfall and skimmer double-clicks do not count", "Wenn du am Knopf drehst oder das Band wechselst (ab 300 Hz, sobald der Knopf stillsteht), wird der dekodierte Text gelöscht. Klicks auf den Wasserfall und Doppelklicks im Skimmer zählen nicht"));
            Page("sys");
            Head(Lang.T("Aggiornamenti e aiuto", "Updates and help", "Updates und Hilfe"));
            var upd = Add(Lang.T("Aggiornamenti", "Updates", "Updates"), Sw(s.CheckUpdates));
            var logBtn = new Button { Content = Lang.T("Apri la cartella del registro", "Open the log folder", "Protokollordner öffnen"), Padding = new Thickness(8, 2) };
            ToolTip.SetTip(logBtn, Lang.T($"Se qualcosa non va, manda allo sviluppatore il file {System.IO.Path.GetFileName(Engine.LogPath)} che trovi in questa cartella ({Engine.LogFolder})", $"If something goes wrong, send the developer the file {System.IO.Path.GetFileName(Engine.LogPath)} found in this folder ({Engine.LogFolder})", $"Wenn etwas nicht klappt, schicke dem Entwickler die Datei {System.IO.Path.GetFileName(Engine.LogPath)} aus diesem Ordner ({Engine.LogFolder})"));
            logBtn.Click += (_, _) =>
            {
                try
                {
                    System.IO.Directory.CreateDirectory(Engine.LogFolder);
                    _ = Avalonia.Platform.Storage.LauncherExtensions.LaunchDirectoryInfoAsync(TopLevel.GetTopLevel(this)!.Launcher, new System.IO.DirectoryInfo(Engine.LogFolder));
                }
                catch { }
            };
            Add(Lang.T("Registro per lo sviluppatore", "Log for the developer", "Protokoll für den Entwickler"), logBtn);
            Head(Lang.T("Salvare e trasferire", "Back up and transfer", "Sichern und übertragen"));
            string logPath = string.IsNullOrWhiteSpace(s.LogFile) ? MainWindow.DefaultLogFile() : s.LogFile;
            var bkSet = new CheckBox { Content = Lang.T("Impostazioni e macro", "Settings and macros", "Einstellungen und Makros"), IsChecked = true };
            var bkLog = new CheckBox { Content = Lang.T("Log (ADIF) e stato degli upload", "Logbook (ADIF) and upload status", "Logbuch (ADIF) und Upload-Status"), IsChecked = true };
            var bkCon = new CheckBox { Content = Lang.T("Log dei contest", "Contest logs", "Contest-Logbücher"), IsChecked = true };
            var bkCred = new CheckBox { Content = Lang.T("Dati di accesso (QRZ, HRDLog)", "Login details (QRZ, HRDLog)", "Zugangsdaten (QRZ, HRDLog)"), IsChecked = false };
            ToolTip.SetTip(bkCred, Lang.T("Solo se vuoi portarli con te: allora il file va trattato come una password", "Only if you want to take them along: then treat the file like a password", "Nur wenn du sie bewusst mitnehmen willst: die Datei ist dann wie ein Passwort zu behandeln"));
            var bkParts = new StackPanel { Spacing = 2 };
            bkParts.Children.AddRange(new Control[] { bkSet, bkLog, bkCon, bkCred });
            Add(Lang.T("Nel file di backup", "In the backup file", "In die Sicherungsdatei"), bkParts);
            var bkStatus = new TextBlock { FontSize = 11, Foreground = Muted, TextWrapping = TextWrapping.Wrap };
            var bkSave = new Button { Content = Lang.T("💾 Salva …", "💾 Back up …", "💾 Sichern …"), Padding = new Thickness(10, 3), Background = Ui.B(Ui.Accent), Foreground = Ui.B(Ui.OnAccent) };
            var bkLoad = new Button { Content = Lang.T("📂 Ripristina …", "📂 Restore …", "📂 Wiederherstellen …"), Padding = new Thickness(10, 3) };
            bkSave.HorizontalAlignment = HorizontalAlignment.Stretch; bkLoad.HorizontalAlignment = HorizontalAlignment.Stretch;
            var bkBtns = new StackPanel { Spacing = 6 };
            bkBtns.Children.AddRange(new Control[] { bkSave, bkLoad });
            Add(Lang.T("File di backup", "Backup file", "Sicherungsdatei"), bkBtns);
            var bkConfirm = new StackPanel { Spacing = 6 };
            Add("", bkConfirm);
            Grid.SetColumn(bkConfirm, 0); Grid.SetColumnSpan(bkConfirm, 2);
            SetRowVisible(bkConfirm, false);
            Add("", bkStatus);
            Grid.SetColumn(bkStatus, 0); Grid.SetColumnSpan(bkStatus, 2);
            SetRowVisible(bkStatus, false);
            bkStatus.PropertyChanged += (_, e) => { if (e.Property == TextBlock.TextProperty) SetRowVisible(bkStatus, !string.IsNullOrEmpty(bkStatus.Text)); };
            HfSunSdr.Settings.BackupParts Parts() => new() { Settings = bkSet.IsChecked == true, Log = bkLog.IsChecked == true, Contest = bkCon.IsChecked == true, Credentials = bkCred.IsChecked == true };
            bkSave.Click += async (_, _) =>
            {
                try
                {
                    var top = TopLevel.GetTopLevel(this);
                    if (top == null) return;
                    var f = await top.StorageProvider.SaveFilePickerAsync(new Avalonia.Platform.Storage.FilePickerSaveOptions
                    {
                        Title = Lang.T("Salva il backup", "Save backup", "Sicherung speichern"),
                        SuggestedFileName = HfSunSdr.Settings.Backup.SuggestedName(DateTime.Now),
                        DefaultExtension = HfSunSdr.Settings.Backup.Extension,
                        FileTypeChoices = new[] { new Avalonia.Platform.Storage.FilePickerFileType(Lang.T("Backup CWKey", "CWKey backup", "CWKey-Sicherung")) { Patterns = new[] { "*." + HfSunSdr.Settings.Backup.Extension } } },
                    });
                    string? path = f?.TryGetLocalPath();
                    if (path == null) return;
                    s.Save();
                    HfSunSdr.Settings.Backup.Create(path, s, logPath, Parts(), CreditsWindow.AppVersion.ToString(3));
                    bkStatus.Text = Lang.T($"Salvato: {path}", $"Saved: {path}", $"Gespeichert: {path}");
                }
                catch (Exception ex) { bkStatus.Text = Lang.T("Errore: ", "Error: ", "Fehler: ") + ex.Message; }
            };
            bkLoad.Click += async (_, _) =>
            {
                try
                {
                    var top = TopLevel.GetTopLevel(this);
                    if (top == null) return;
                    var files = await top.StorageProvider.OpenFilePickerAsync(new Avalonia.Platform.Storage.FilePickerOpenOptions
                    {
                        Title = Lang.T("Scegli il backup", "Choose the backup", "Sicherung auswählen"), AllowMultiple = false,
                        FileTypeFilter = new[] { new Avalonia.Platform.Storage.FilePickerFileType(Lang.T("Backup CWKey", "CWKey backup", "CWKey-Sicherung")) { Patterns = new[] { "*." + HfSunSdr.Settings.Backup.Extension, "*.zip" } } },
                    });
                    string? path = files.Count > 0 ? files[0].TryGetLocalPath() : null;
                    if (path == null) return;
                    var info = HfSunSdr.Settings.Backup.ReadInfo(path);
                    bkConfirm.Children.Clear();
                    bkConfirm.Children.Add(new TextBlock { Text = Lang.T($"Backup del {info.CreatedUtc.ToLocalTime():dd.MM.yyyy HH:mm}", $"Backup of {info.CreatedUtc.ToLocalTime():yyyy-MM-dd HH:mm}", $"Sicherung vom {info.CreatedUtc.ToLocalTime():dd.MM.yyyy · HH:mm}") + $" · CWKey {info.Version}", FontWeight = FontWeight.SemiBold, Foreground = Brushes.White });
                    bkConfirm.Children.Add(new TextBlock
                    {
                        Text = (info.HasSettings ? Lang.T($"Impostazioni · {info.Macros} macro", $"Settings · {info.Macros} macros", $"Einstellungen · {info.Macros} Makros") : Lang.T("nessuna impostazione", "no settings", "keine Einstellungen"))
                            + Lang.T($" · log {info.LogQsos} QSO · contest {info.ContestFiles} file", $" · log {info.LogQsos} QSOs · contest {info.ContestFiles} files", $" · Logbuch {info.LogQsos} QSOs · Contest {info.ContestFiles} Dateien")
                            + (info.HasCredentials ? Lang.T(" · con dati di accesso", " · with login details", " · mit Zugangsdaten") : Lang.T(" · senza dati di accesso", " · without login details", " · ohne Zugangsdaten")),
                        FontSize = 11, Foreground = Muted, TextWrapping = TextWrapping.Wrap,
                    });
                    var merge = new ComboBox { ItemsSource = new[] { Lang.T("Log: unire (senza doppioni)", "Log: merge (no duplicates)", "Logbuch: zusammenführen (Doppelte fallen weg)"), Lang.T("Log: sostituire", "Log: replace", "Logbuch: ersetzen") }, SelectedIndex = 0 };
                    var go = new Button { Content = Lang.T("Ripristina", "Restore", "Wiederherstellen"), Background = Ui.B(Ui.GoodFill), Foreground = Brushes.White, Padding = new Thickness(10, 3) };
                    var no = new Button { Content = Lang.T("Annulla", "Cancel", "Abbrechen"), Padding = new Thickness(10, 3) };
                    var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
                    row.Children.AddRange(new Control[] { merge, no, go });
                    bkConfirm.Children.Add(row);
                    SetRowVisible(bkConfirm, true);
                    no.Click += (_, _) => SetRowVisible(bkConfirm, false);
                    go.Click += (_, _) =>
                    {
                        try
                        {
                            s.Save();
                            var restored = HfSunSdr.Settings.Backup.Restore(path, s, logPath, Parts(), merge.SelectedIndex == 0, CreditsWindow.AppVersion.ToString(3));
                            if (restored != null) { restored.Save(); s.Frozen = true; }
                            bkConfirm.Children.Clear();
                            var quit = new Button { Content = Lang.T("Chiudi CWKey ora", "Close CWKey now", "CWKey jetzt beenden"), Background = Ui.B(Ui.Accent), Foreground = Ui.B(Ui.OnAccent), Padding = new Thickness(10, 3) };
                            quit.Click += (_, _) => (TopLevel.GetTopLevel(this) as Window)?.Close();
                            bkConfirm.Children.Add(new TextBlock { Text = restored != null ? Lang.T("Ripristinato. Riavvia CWKey per usare le impostazioni ripristinate.", "Restored. Restart CWKey to use the restored settings.", "Wiederhergestellt. Bitte CWKey neu starten, damit die Einstellungen gelten. Der vorige Stand liegt in Dokumente › CWKey › Sicherungen.") : Lang.T("Ripristinato.", "Restored.", "Wiederhergestellt. Der vorige Stand liegt in Dokumente › CWKey › Sicherungen."), Foreground = new SolidColorBrush(Color.FromRgb(0x3F, 0xB9, 0x50)), TextWrapping = TextWrapping.Wrap });
                            if (restored != null) bkConfirm.Children.Add(quit);
                        }
                        catch (Exception ex) { bkStatus.Text = Lang.T("Errore: ", "Error: ", "Fehler: ") + ex.Message; }
                    };
                }
                catch (Exception ex) { bkStatus.Text = Lang.T("Errore: ", "Error: ", "Fehler: ") + ex.Message; }
            };
            var autoBk = Add(Lang.T("Backup alla chiusura", "Back up on exit", "Beim Beenden sichern"), Sw(s.AutoBackup));
            Desc(autoBk, Lang.T("Documenti › CWKey › Sicherungen, restano gli ultimi 10 (senza dati di accesso)", "Documents › CWKey › Sicherungen, the last 10 are kept (without login details)", "Dokumente › CWKey › Sicherungen, die letzten 10 bleiben (ohne Zugangsdaten)"));
            Page("sk");
            Head(Lang.T("Database nominativi", "Callsign database", "Rufzeichen-Datenbank"));
            var scp = Add(Lang.T("Database nominativi", "Callsign database", "Rufzeichen-Datenbank"), new TextBox { Text = s.ScpPath, Watermark = Lang.T("SCP.DB o MASTER.SCP (vuoto: accanto al programma)", "SCP.DB or MASTER.SCP (empty: next to the program)", "SCP.DB oder MASTER.SCP (leer: neben dem Programm)") });
            ToolTip.SetTip(scp, Lang.T("Percorso del file SCP.DB (SQLite) o MASTER.SCP: lo skimmer preferisce i nominativi noti e corregge quelli quasi giusti", "Path of the SCP.DB (SQLite) or MASTER.SCP file: the skimmer prefers known callsigns and fixes nearly-right ones", "Pfad zur Datei SCP.DB (SQLite) oder MASTER.SCP: der Skimmer bevorzugt bekannte Rufzeichen und korrigiert fast richtige"));

            // ---- Makros (gelten sofort, wie bisher im Reiter „Macro“)
            Page("macro");
            Head(Lang.T("Segnaposto", "Placeholders", "Platzhalter"));
            {
                var wrapP = new WrapPanel { Margin = new Thickness(0, 10, 0, 4) };
                foreach (var ph in new[] { "{MYCALL}", "{CALL}", "{RST}", "{NAME}", "{OPNAME}", "{QTH}", "{LOC}", "{GM}", "{EXCH}", "{NR}", "|SK|", "|KN|", ">", "<" })
                    wrapP.Children.Add(new Border { Background = Ui.B(Ui.Field), BorderBrush = Ui.B(Ui.FieldLine), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(5), Padding = new Thickness(7, 2), Margin = new Thickness(0, 0, 6, 6), Child = new TextBlock { Text = ph, FontFamily = Ui.DaMono, Foreground = AccentText, FontSize = 12 } });
                card!.Children.Add(wrapP);
                card.Children.Add(new TextBlock
                {
                    FontSize = 11, Foreground = Muted, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 10),
                    Text = Lang.T("Sostituiti all'invio: il mio nominativo, il corrispondente, rapporto, il mio nome, nome del corrispondente (assistente QSO, altrimenti OM), il mio QTH e locator, GM/GA/GE secondo l'ora UTC, scambio del contest (⚙ › Contest), {NR} vecchio contatore. |SK| |KN| |AR| |BT| abbreviazioni unite; > alza e < abbassa la velocità di 2 WPM. Ctrl + 1/2/3 cambia livello.",
                        "Replaced when sending: my callsign, the other station, report, my name, the other operator's name (QSO assistant, otherwise OM), my QTH and locator, GM/GA/GE by UTC time, contest exchange (⚙ › Contest), {NR} old counter. |SK| |KN| |AR| |BT| joined prosigns; > raises and < lowers the speed by 2 WPM. Ctrl + 1/2/3 switches level.",
                        "Werden beim Senden ersetzt: eigenes Rufzeichen, Gegenstation, Rapport, eigener Name, Name der Gegenstation (QSO-Assistent, sonst OM), eigenes QTH und Locator, GM/GA/GE nach UTC-Zeit, Contest-Austausch (⚙ › Contest), {NR} alter Zähler. |SK| |KN| |AR| |BT| zusammengezogene Betriebszeichen; > und < ändern das Tempo um 2 WPM. Strg + 1/2/3 wechselt die Ebene."),
                });
            }
            Head(Lang.T("CQ automatico (F1)", "CQ automatic (F1)", "CQ-Automatik (F1)"));
            var cqPause = Add(Lang.T("Pausa tra le chiamate (s)", "Pause between calls (s)", "Pause zwischen den Rufen (s)"), Num(s.CqPauseS, 2, 60, 1));
            Desc(cqPause, Lang.T("Si attiva con ↻ nel tasto F1 o con Maiusc + F1. La pausa comincia quando la chiamata è finita.", "Switch on with ↻ in the F1 key or Shift + F1. The pause starts when the call has been sent.", "Einschalten mit ↻ im F1-Knopf oder Umschalt + F1. Die Pause beginnt, wenn der Ruf zu Ende gesendet ist."));
            var cqCalls = Add(Lang.T("Al massimo chiamate", "At most calls", "Höchstens Rufe"), Num(s.CqMaxCalls, 1, 99, 1));
            var cqMin = Add(Lang.T("Al massimo minuti", "At most minutes", "Höchstens Minuten"), Num(s.CqMaxMin, 1, 60, 1));
            Desc(cqMin, Lang.T("È un aiuto per chiamare CQ, non un funzionamento senza operatore: resta alla stazione. Per questo finisce sempre dopo le chiamate o i minuti impostati.", "It helps when calling CQ, it is not unattended operation: stay at the station. That is why it always ends after the set calls or minutes.", "Die Automatik hilft beim CQ-Rufen, sie ist kein unbeaufsichtigter Betrieb: Bleib an der Station. Deshalb endet sie immer nach der eingestellten Zahl an Rufen oder Minuten."));
            var cqAnswer = Add(Lang.T("Fermati quando qualcuno risponde", "Stop when someone answers", "Stoppen, sobald jemand antwortet"), Sw(s.CqStopOnAnswer));
            Desc(cqAnswer, Lang.T("Un nominativo decodificato nella pausa ferma l'automatico e va nella casella del nominativo.", "A callsign decoded in the pause stops the automatic and goes to the callsign box.", "Ein in der Pause dekodiertes Rufzeichen stoppt die Automatik und kommt ins Rufzeichenfeld."));
            var cqBanks = Add(Lang.T("Anche F1 dei livelli 2 e 3", "Also F1 of levels 2 and 3", "Auch F1 der Ebenen 2 und 3"), Sw(s.CqAllBanks));
            Desc(cqBanks, Lang.T("Per esempio CQ TEST nel contest.", "For example CQ TEST in a contest.", "Zum Beispiel CQ TEST im Contest."));

            var mono = Ui.DaMono;
            void MacroRows(int from, int to)
            {
                for (int i = from; i < to; i++)
                {
                    int idx = i;
                    var mg = new Grid { ColumnDefinitions = new ColumnDefinitions("44,110,*"), Margin = new Thickness(0, 6) };
                    var key = new TextBlock { Text = $"F{i % 8 + 1}", FontFamily = mono, Foreground = AccentText, VerticalAlignment = VerticalAlignment.Center };
                    var n = new TextBox { Text = s.Macros[i].Name, FontFamily = mono, Margin = new Thickness(0, 0, 8, 0) };
                    var t = new TextBox { Text = s.Macros[i].Text, FontFamily = mono };
                    n.TextChanged += (_, _) => { s.Macros[idx].Name = (n.Text ?? "").Trim(); MacrosChanged?.Invoke(); };
                    t.TextChanged += (_, _) => { s.Macros[idx].Text = (t.Text ?? "").ToUpperInvariant(); MacrosChanged?.Invoke(); };
                    Grid.SetColumn(n, 1); Grid.SetColumn(t, 2);
                    mg.Children.Add(key); mg.Children.Add(n); mg.Children.Add(t);
                    card!.Children.Add(new Border { Child = mg, BorderBrush = Line, BorderThickness = new Thickness(0, card.Children.Count == 0 ? 0 : 1, 0, 0) });
                }
            }
            Head(Lang.T("Livello 1 · Standard", "Level 1 · Standard", "Ebene 1 · Standard"));
            MacroRows(0, 8);
            Head(Lang.T("Livello 2 · Ragchew", "Level 2 · Ragchew", "Ebene 2 · Ragchew"));
            MacroRows(8, 16);
            Head(Lang.T("Livello 3 · Contest", "Level 3 · Contest", "Ebene 3 · Contest"));
            MacroRows(16, 24);
            if (s.LegacyShiftMacros.Count > 0)
            {
                Head(Lang.T("Testi propri del vecchio secondo banco (Maiusc + F1–F8)", "Own texts of the old second bank (Shift + F1–F8)", "Eigene Texte der alten zweiten Ebene (Umschalt + F1–F8)"));
                foreach (var m in s.LegacyShiftMacros)
                    card!.Children.Add(new SelectableTextBlock { Text = $"{m.Name}: {m.Text}", FontFamily = mono, Foreground = Muted, Margin = new Thickness(0, 6), TextWrapping = TextWrapping.Wrap });
            }
            cur.Children.Add(new TextBlock { Text = Lang.T("A sinistra il nome sul tasto, a destra il testo inviato. Le modifiche valgono subito.", "Left: the name on the key, right: the text sent. Changes apply at once.", "Links der Name auf der Taste, rechts der gesendete Text. Änderungen gelten sofort."), FontSize = 11, Foreground = Muted, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(2, 8, 0, 0) });

            Desc(lang, Lang.T("Lingua dell'interfaccia; vale dal prossimo avvio", "Interface language; applies from the next start", "Sprache der Oberfläche; gilt ab dem nächsten Start"));
            Desc(radio, Lang.T("Con quale radio lavora il programma", "Which radio the program works with", "Mit welchem Funkgerät das Programm arbeitet"));
            Desc(host, Lang.T("Indirizzo del PC con ExpertSDR3", "Address of the PC running ExpertSDR3", "Adresse des PCs mit ExpertSDR3"));
            Desc(port, Lang.T("Porta del server TCI (di solito 40001)", "TCI server port (usually 40001)", "Port des TCI-Servers (meist 40001)"));
            Desc(rx, Lang.T("Quale ricevitore di ExpertSDR3 si usa", "Which ExpertSDR3 receiver is used", "Welcher Empfänger in ExpertSDR3 benutzt wird"));
            Desc(flexHost, Lang.T("Vuoto: la radio si trova da sola in rete", "Empty: the radio is found on the network", "Leer: das Gerät wird im Netzwerk gesucht"));
            Desc(flexPort, Lang.T("Porta dell'API di SmartSDR (4992)", "SmartSDR API port (4992)", "Port der SmartSDR-API (4992)"));
            Desc(slice, Lang.T("La slice che si ascolta e accorda", "The slice that is heard and tuned", "Die Slice, die gehört und abgestimmt wird"));
            Desc(dax, Lang.T("Canale per audio e IQ dello skimmer", "Channel for audio and skimmer IQ", "Kanal für Audio und Skimmer-IQ"));
            Desc(ftLink, Lang.T("Diretto: porta solo per noi. rigctld: radio condivisa con altri programmi. Solo audio: decodifica accanto a N1MM & co., senza porta COM", "Direct: port for us only. rigctld: radio shared with other programs. Audio only: decodes next to N1MM & co., no COM port", "Direkt: Schnittstelle nur für CWKey. rigctld: Gerät mit anderen Programmen teilen. Nur Audio: dekodiert neben N1MM & Co. mit, ohne COM-Schnittstelle"));
            Desc(n1mmOn, Lang.T("N1MM › Config › Broadcast Data › Radio (127.0.0.1:12060)", "N1MM › Config › Broadcast Data › Radio (127.0.0.1:12060)", "N1MM › Config › Broadcast Data › Radio (127.0.0.1:12060). Ohne: Frequenz von Hand über Band und Mausrad"));
            Desc(ftPort, Lang.T("«Enhanced COM Port» della radio", "The radio's \"Enhanced COM Port\"", "„Enhanced COM Port“ des Geräts für die Steuerung"));
            Desc(ftBaud, Lang.T("Deve essere uguale al menu 031 CAT RATE", "Must match menu 031 CAT RATE", "Muss zu Menü 031 CAT RATE passen"));
            Desc(rigHost, Lang.T("PC su cui gira rigctld", "PC running rigctld", "PC, auf dem rigctld läuft"));
            Desc(rigPort, Lang.T("Porta di rigctld (di solito 4532)", "rigctld port (usually 4532)", "Port von rigctld (meist 4532)"));
            Desc(ftAudio, Lang.T("Audio di ricezione per decoder e cascata", "Receive audio for decoder and waterfall", "Empfangsaudio für Decoder und Wasserfall"));
            Desc(ftCheck, Lang.T("Driver, CAT, menu 021/059/060, audio e una trasmissione di prova – con l'impostazione salvata",
                "Driver, CAT, menus 021/059/060, audio and a test transmission – uses the saved setting",
                "Treiber, CAT, Menüs 021/059/060, Ton und eine Probe-Sendung – prüft die gespeicherte Einstellung"));
            Desc(ftKeying, Lang.T("Come nasce il CW: keyer della radio, linea DTR/RTS o tono audio", "How CW is made: radio keyer, DTR/RTS line or audio tone", "Wie das CW entsteht: Keyer des Geräts, DTR/RTS-Leitung oder Ton"));
            Desc(ftKeyPort, Lang.T("«Standard COM Port»; nella radio menu 060 PC KEYING", "\"Standard COM Port\"; menu 060 PC KEYING on the radio", "„Standard COM Port“; am Gerät Menü 060 PC KEYING"));
            Desc(ftOut, Lang.T("Dove va il tono CW (USB Audio CODEC)", "Where the CW tone goes (USB Audio CODEC)", "Wohin der CW-Ton geht (USB Audio CODEC)"));
            Desc(ftLevel, Lang.T("Volume del tono: l'ALC deve muoversi appena", "Tone volume: the ALC should barely move", "Lautstärke des Tons: ALC soll kaum ausschlagen"));
            Desc(ftEdge, Lang.T("Fronti morbidi senza click (4–6 ms)", "Soft edges without clicks (4–6 ms)", "Weiche Flanken ohne Klicks (4–6 ms)"));
            Desc(ftMem, Lang.T("Memoria che viene sovrascritta (menu su TEXT)", "Memory that gets overwritten (set to TEXT)", "Speicher, der überschrieben wird (im Menü auf TEXT)"));
            Desc(ftAutoCw, Lang.T("Modo impostato alla connessione e prima di trasmettere", "Mode set on connecting and before sending", "Betriebsart beim Verbinden und vor dem Senden"));
            Desc(ftDirect, Lang.T("Acceso solo se il menu 059 è su DIRECT FREQ", "On only if menu 059 is DIRECT FREQ", "Nur an, wenn Menü 059 auf DIRECT FREQ steht"));
            Desc(my, Lang.T("Va nelle macro ({MYCALL}) e nel log", "Used in macros ({MYCALL}) and the log", "Für Makros ({MYCALL}) und das Logbuch"));
            Desc(name, Lang.T("Il tuo nome per la macro {NAME}", "Your name for the {NAME} macro", "Dein Name für das Makro {NAME}"));
            Desc(rst, Lang.T("Rapporto inviato con {RST}", "Report sent with {RST}", "Rapport, den {RST} sendet"));
            Desc(nr, Lang.T("Numero progressivo per i contest ({NR})", "Serial number for contests ({NR})", "Laufende Nummer im Contest ({NR})"));
            Desc(ptt, Lang.T("Pausa tra TX e primo segno, per relè e amplificatore", "Pause between TX and first element, for relays and amp", "Pause zwischen Senden und erstem Zeichen, für Relais und Endstufe"));
            Desc(logUdp, Lang.T("Manda ogni QSO a Log4OM", "Sends every QSO to Log4OM", "Schickt jedes QSO an Log4OM"));
            Desc(logFmt, Lang.T("Come WSJT-X va bene per la connessione JTDX di Log4OM", "Like WSJT-X fits Log4OM's JTDX connection", "„Wie WSJT-X“ passt zur JTDX-Verbindung von Log4OM"));
            Desc(logHost, Lang.T("PC su cui gira Log4OM", "PC running Log4OM", "PC, auf dem Log4OM läuft"));
            Desc(logPort, Lang.T("Porta UDP in ingresso di Log4OM", "Log4OM inbound UDP port", "Eingehender UDP-Port von Log4OM"));
            Desc(logFile, Lang.T("Copia di sicurezza di ogni QSO, importabile ovunque", "Backup of every QSO, importable anywhere", "Sicherung jedes QSOs, überall importierbar"));
            Desc(qrzOn, Lang.T("Carica ogni QSO nel logbook QRZ.com (abbonamento XML)", "Uploads every QSO to the QRZ.com logbook (XML subscription)", "Lädt jedes QSO ins QRZ.com-Logbuch (Abo ab XML)"));
            Desc(qrzKey, Lang.T("QRZ.com › My Logbook › Settings › API Key", "QRZ.com › My Logbook › Settings › API Key", "QRZ.com › My Logbook › Settings › API Key"));
            Desc(infoOn, Lang.T("Mostra se ADIF, Log4OM, QRZ.com e HRDLog sono andati a buon fine", "Shows whether ADIF, Log4OM, QRZ.com and HRDLog worked", "Zeigt, ob ADIF, Log4OM, QRZ.com und HRDLog geklappt haben"));
            Desc(deep, Lang.T("Rete neurale: meno errori, testo ~2 s dopo", "Neural network: fewer errors, text ~2 s later", "Neuronales Netz: weniger Fehler, Text ~2 s später"));
            Desc(autoPitch, Lang.T("Prende il pitch dalla radio", "Takes the pitch from the radio", "Übernimmt den Pitch vom Funkgerät"));
            Desc(pitch, Lang.T("Tono a cui ascolti il CW, se non dalla radio", "Tone you hear CW at, if not from the radio", "Tonhöhe des CW, falls nicht vom Gerät"));
            Desc(track, Lang.T("Il decoder segue il segnale vicino al pitch", "The decoder follows the signal near the pitch", "Decoder folgt dem Signal nahe dem Pitch"));
            Desc(thr, Lang.T("Solo classico: sensibilità del rilevamento", "Classic only: detection sensitivity", "Nur klassisch: Empfindlichkeit der Erkennung"));
            Desc(afc, Lang.T("Sposta il VFO per centrare la stazione", "Moves the VFO to centre the station", "Verstellt den VFO, um die Station zu mitten"));
            Desc(wpm, Lang.T("Solo classico; 0 = automatica", "Classic only; 0 = automatic", "Nur klassisch; 0 = automatisch"));
            Desc(qsyClear, Lang.T("Cambiando frequenza si pulisce il testo", "Changing frequency clears the text", "Beim Frequenzwechsel wird der Text gelöscht"));
            Desc(inten, Lang.T("Luminosità della cascata (anche Ctrl + rotella)", "Waterfall brightness (also Ctrl + wheel)", "Helligkeit des Wasserfalls (auch Strg + Mausrad)"));
            Desc(white, Lang.T("Quando i segnali forti diventano bianchi", "When strong signals turn white", "Ab wann starke Signale weiß werden"));
            Desc(zoom, Lang.T("Ingrandisce tutta l'interfaccia", "Enlarges the whole interface", "Vergrößert die ganze Oberfläche"));
            Desc(font, Lang.T("Carattere di testo, skimmer e macro", "Font for text, skimmer and macros", "Schrift für Text, Skimmer und Makros"));
            Desc(decSize, Lang.T("Grandezza del testo decodificato", "Size of the decoded text", "Größe des dekodierten Texts"));
            Desc(skimSize, Lang.T("Grandezza dell'elenco dello skimmer", "Size of the skimmer list", "Größe der Skimmer-Liste"));
            Desc(macroSize, Lang.T("Grandezza dei tasti F1–F8", "Size of the F1–F8 buttons", "Größe der Tasten F1–F8"));
            Desc(txColor, Lang.T("Riga «TX ›» in basso con ciò che hai inviato", "The \"TX ›\" line at the bottom with what you sent", "Zeile „TX ›“ unten mit dem, was du gesendet hast"));
            Desc(txSize, Lang.T("Grandezza della riga «TX ›»", "Size of the \"TX ›\" line", "Größe der Zeile „TX ›“"));
            Desc(textColor, Lang.T("Colore del testo decodificato", "Colour of the decoded text", "Farbe des dekodierten Texts"));
            Desc(iq, Lang.T("Larghezza vista dallo skimmer (FT-991A: filtro)", "Width the skimmer sees (FT-991A: filter)", "Breite, die der Skimmer sieht (FT-991A: Filter)"));
            Desc(det, Lang.T("Più alto = solo segnali forti", "Higher = strong signals only", "Höher = nur starke Signale"));
            Desc(deepN, Lang.T("Segnali decodificati con DeepCW (costa CPU)", "Signals decoded with DeepCW (uses CPU)", "Signale mit DeepCW dekodieren (kostet Rechenzeit)"));
            Desc(mir, Lang.T("Scambia I e Q se lo spettro è rovesciato", "Swaps I and Q if the spectrum is inverted", "Tauscht I und Q bei gespiegeltem Spektrum"));
            Desc(spotsWhere, Lang.T("Dove compaiono i nominativi decodificati", "Where decoded callsigns appear", "Wo dekodierte Rufzeichen erscheinen"));
            Desc(where599, Lang.T("Dove compaiono gli ultimi 599", "Where the last 599s appear", "Wo die letzten 599 erscheinen"));
            Desc(spotColor, Lang.T("Colore degli spot sul panorama della radio", "Spot colour on the radio panorama", "Farbe der Spots auf dem Panorama des Geräts"));
            Desc(last599Color, Lang.T("Colore dell'ultimo 599", "Colour of the last 599", "Farbe des letzten 599"));
            Desc(prev599Color, Lang.T("Colore del penultimo 599", "Colour of the previous 599", "Farbe des vorletzten 599"));
            Desc(spotOn, Lang.T("Offre gli spot ai programmi di log via Telnet", "Offers spots to loggers via Telnet", "Bietet Spots per Telnet für Logprogramme an"));
            Desc(spotPort, Lang.T("Porta Telnet degli spot", "Telnet port for spots", "Telnet-Port für die Spots"));
            Desc(clOn, Lang.T("Mostra i nominativi del cluster sulla cascata", "Shows cluster callsigns on the waterfall", "Zeigt Cluster-Rufzeichen auf dem Wasserfall"));
            Desc(clHost, Lang.T("127.0.0.1 = cluster server di Log4OM", "127.0.0.1 = Log4OM cluster server", "127.0.0.1 = Cluster-Server von Log4OM"));
            Desc(clPort, Lang.T("Porta Telnet del cluster", "Cluster Telnet port", "Telnet-Port des Clusters"));
            Desc(scp, Lang.T("Lo skimmer preferisce nominativi noti", "The skimmer prefers known callsigns", "Skimmer bevorzugt bekannte Rufzeichen"));
            Desc(upd, Lang.T("Controlla le nuove versioni di questa edizione", "Checks for new versions of this edition", "Sucht nach neuen Versionen dieser Fassung"));
            Desc(logBtn, Lang.T("Da mandare se qualcosa non va", "Send it if something goes wrong", "Bei Problemen die cwkey-log.txt schicken"));

            var ok = new Button { Content = Lang.T("Salva", "Save", "Speichern"), Background = Accent, Foreground = Ui.B(Ui.OnAccent), Padding = new Thickness(14, 4), Margin = new Thickness(6, 0, 0, 0) };
            var cancel = new Button { Content = Lang.T("Annulla", "Cancel", "Abbrechen"), Padding = new Thickness(12, 4) };
            ok.Click += (_, _) =>
            {
                s.Radio = radio.SelectedIndex switch { 1 => "flex", 2 => "ft991", _ => "sunsdr" };
                s.YaesuLink = Math.Max(0, ftLink.SelectedIndex);
                s.N1mmUdp = n1mmOn.IsChecked == true;
                s.N1mmPort = (int)(n1mmPort.Value ?? 12060);
                if (ftPort.SelectedItem is string fp) s.YaesuCatPort = fp;
                s.YaesuBaud = ftBaud.SelectedItem is int fb ? fb : 38400;
                s.RigctldHost = string.IsNullOrWhiteSpace(rigHost.Text) ? "127.0.0.1" : rigHost.Text.Trim();
                s.RigctldPort = (int)(rigPort.Value ?? 4532);
                if (ftAudio.SelectedItem is string fa) s.YaesuAudio = fa;
                s.YaesuKeying = Math.Max(0, ftKeying.SelectedIndex);
                s.YaesuKeyPort = ftKeyPort.SelectedItem as string ?? "";
                s.YaesuMemory = (int)(ftMem.Value ?? 5);
                s.YaesuCwDirectFreq = ftDirect.IsChecked == true;
                s.YaesuAutoCw = Math.Max(0, ftAutoCw.SelectedIndex);
                if (ftOut.SelectedItem is string fo) s.YaesuAudioOut = fo;
                s.YaesuToneLevel = (int)(ftLevel.Value ?? 50);
                s.YaesuEdgeMs = (int)(ftEdge.Value ?? 5);
                s.TciHost = (host.Text ?? "127.0.0.1").Trim();
                s.TciPort = (int)(port.Value ?? 40001);
                s.Receiver = (int)(rx.Value ?? 0);
                s.FlexHost = (flexHost.Text ?? "").Trim();
                s.FlexPort = (int)(flexPort.Value ?? 4992);
                s.FlexSlice = Math.Max(0, slice.SelectedIndex);
                s.DaxChannel = (int)(dax.Value ?? 1);
#if MB1
                s.CatEnabled = catOn.IsChecked == true;
                s.CatPort = catPort.SelectedItem as string ?? "COM1";
                s.CatBaud = catBaud.SelectedItem is int b ? b : 4800;
                s.CatId = idVals[Math.Max(0, catId.SelectedIndex)];
                s.CatAutoSend = catAuto.IsChecked == true;
#endif
                s.MyCall = (my.Text ?? "").Trim().ToUpperInvariant();
                s.Name = (name.Text ?? "").Trim().ToUpperInvariant();
                s.MyQth = (qth.Text ?? "").Trim().ToUpperInvariant();
                s.Rst = (rst.Text ?? "599").Trim().ToUpperInvariant();
                s.Nr = (int)(nr.Value ?? 1);
                s.PttDelayMs = (int)(ptt.Value ?? 30);
                s.SwrLimit = (double)(swrLim.Value ?? 2m);
                s.CqPauseS = (int)(cqPause.Value ?? 5);
                s.CqMaxCalls = (int)(cqCalls.Value ?? 10);
                s.CqMaxMin = (int)(cqMin.Value ?? 10);
                s.CqStopOnAnswer = cqAnswer.IsChecked == true;
                s.CqAllBanks = cqBanks.IsChecked == true;
                s.QsoAssistOn = assistOn.IsChecked == true;
                s.MyLocator = (myLoc.Text ?? "").Trim().ToUpperInvariant();
                s.LogUdpOn = logUdp.IsChecked == true;
                s.LogFormat = Math.Max(0, logFmt.SelectedIndex);
                s.LogUdpHost = string.IsNullOrWhiteSpace(logHost.Text) ? "127.0.0.1" : logHost.Text.Trim();
                s.LogUdpPort = (int)(logPort.Value ?? 2237);
                s.LogFile = (logFile.Text ?? "").Trim().Trim('"');
                s.QrzOn = qrzOn.IsChecked == true;
                s.QrzApiKey = (qrzKey.Text ?? "").Trim();
                s.ContestPreset = HfSunSdr.Logging.ContestPreset.All[Math.Max(0, cPreset.SelectedIndex)].Key;
                s.ContestTitle = (cTitle.Text ?? "").Trim();
                string newId = (cId.Text ?? "").Trim().ToUpperInvariant();
                if (newId != s.ContestId) s.ContestFile = "";   // anderer Contest: neue Logdatei
                s.ContestId = newId;
                s.ContestPower = cPower.SelectedItem as string ?? "LOW";
                s.ContestBand = cBand.SelectedItem as string ?? "ALL";
                s.ExchNr = xNr.IsChecked == true; s.ExchDok = xDok.IsChecked == true; s.ExchLoc = xLoc.IsChecked == true; s.ExchCountry = xCty.IsChecked == true;
                s.MyDok = (myDok.Text ?? "").Trim().ToUpperInvariant();
                s.MyCountry = (myCty.Text ?? "").Trim().ToUpperInvariant();
                s.ExchText = (xText.Text ?? "").Trim().ToUpperInvariant();
                s.ContestNr = (int)(cNr.Value ?? 1);
                s.ContestDigits = cDig.SelectedIndex switch { 1 => 4, 2 => 0, _ => 3 };
                s.ContestCut = cCut.IsChecked == true;
                s.ContestAlsoNormal = cNormal.IsChecked == true;
                s.ContestDupeWarn = cDupe.IsChecked == true;
                s.ContestFullName = (cFull.Text ?? "").Trim();
                s.ContestEmail = (cMail.Text ?? "").Trim();
                s.QrzLookupOn = qrzLook.IsChecked == true;
                s.QrzUser = (qrzUser.Text ?? "").Trim();
                s.QrzPassword = qrzPass.Text ?? "";
                s.HrdLogOn = hrdOn.IsChecked == true;
                s.HrdLogCall = (hrdCall.Text ?? "").Trim().ToUpperInvariant();
                s.HrdLogCode = (hrdCode.Text ?? "").Trim();
                s.LicenseClass = new[] { "", "A", "E", "N" }[Math.Clamp(licClass.SelectedIndex, 0, 3)];
                s.LicenseMode = Math.Clamp(licMode.SelectedIndex, 0, 2);
                s.LicenseLimitPower = licPower.IsChecked == true;
                s.RigBarOn = rigBar.IsChecked == true;
                s.MeterLook = Math.Max(0, meterLook.SelectedIndex);
                s.FreqLook = Math.Max(0, freqLook.SelectedIndex);
                s.AutoBackup = autoBk.IsChecked == true;
                s.LogInfoOn = infoOn.IsChecked == true;
                s.PitchHz = (double)(pitch.Value ?? 600);
                s.UseDeep = deep.IsChecked == true;
                s.AutoPitch = autoPitch.IsChecked == true;
                s.ScpPath = (scp.Text ?? "").Trim().Trim('"');
                s.AutoTrack = track.IsChecked == true;
                s.AutoCenter = afc.IsChecked == true;
                s.Threshold = (double)(thr.Value ?? 0.45m);
                s.FixedRxWpm = (int)(wpm.Value ?? 0);
                s.Intensity = inten.Value;
                s.WaterfallWhite = Math.Round(white.Value);
                s.UiScale = zoom.SelectedIndex switch { 0 => 0, 1 => 1, 2 => 1.25, 3 => 1.5, 4 => 1.75, 5 => 2, _ => 2.5 };
                s.IqRate = iq.SelectedIndex switch { 0 => 48000, 2 => 192000, _ => 96000 };
                s.SkimmerDetectDb = (double)(det.Value ?? 8);
                s.SkimmerMirror = mir.IsChecked == true;
                s.SkimmerDeepChannels = (int)(deepN.Value ?? 48);
                s.SpotsWhere = Math.Max(0, spotsWhere.SelectedIndex);
                s.Where599 = Math.Max(0, where599.SelectedIndex);
                s.SpotServerOn = spotOn.IsChecked == true;
                s.SpotServerPort = (int)(spotPort.Value ?? 7300);
                s.ClusterOn = clOn.IsChecked == true;
                s.CheckUpdates = upd.IsChecked == true;
                s.ClearOnQsy = qsyClear.IsChecked == true;
                s.TooltipsOn = tips.IsChecked == true;
                s.Language = lang.SelectedIndex switch { 1 => "it", 2 => "en", 3 => "de", _ => "" };
                s.ClusterHost = string.IsNullOrWhiteSpace(clHost.Text) ? "127.0.0.1" : clHost.Text.Trim();
                s.ClusterPort = (int)(clPort.Value ?? 7373);
                s.TextFont = font.SelectedIndex <= 0 ? "" : font.SelectedItem as string ?? "";
                s.DecodeFontSize = (double)(decSize.Value ?? 15);
                s.SkimFontSize = (double)(skimSize.Value ?? 12);
                s.MacroFontSize = (double)(macroSize.Value ?? 11);
                s.TextColor = ColorOf(textColor, s.TextColor);
                s.TxColor = ColorOf(txColor, s.TxColor);
                s.TxFontSize = (double)(txSize.Value ?? 12);
                s.SpotColor = ColorOf(spotColor, s.SpotColor);
                s.Spot599LastColor = ColorOf(last599Color, s.Spot599LastColor);
                s.Spot599PrevColor = ColorOf(prev599Color, s.Spot599PrevColor);
                Done?.Invoke(true);
            };
            cancel.Click += (_, _) => Done?.Invoke(false);

            // ---- Aufbau: Navigation links, Kopf, Inhalt, Fuß
            var close = new Button { Content = Ui.Icon("x", 16, Muted), Background = Brushes.Transparent, BorderThickness = new Thickness(0), Padding = new Thickness(6), VerticalAlignment = VerticalAlignment.Top };
            ToolTip.SetTip(close, Lang.T("Chiudi senza salvare", "Close without saving", "Schließen ohne Speichern"));
            close.Click += (_, _) => Done?.Invoke(false);
            var headText = new StackPanel { Spacing = 1 };
            headText.Children.Add(title); headText.Children.Add(subtitle);
            var head = new DockPanel { Margin = new Thickness(16, 12, 10, 10) };
            DockPanel.SetDock(close, Dock.Right);
            head.Children.Add(close); head.Children.Add(headText);
            var hint = new TextBlock { Text = Lang.T("Le modifiche alla radio ricollegano", "Radio changes reconnect", "Änderungen am Funkgerät verbinden neu"), FontSize = 11, Foreground = Muted, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
            var btns = new StackPanel { Orientation = Orientation.Horizontal };
            btns.Children.Add(cancel); btns.Children.Add(ok);
            var foot = new DockPanel { Margin = new Thickness(16, 10) };
            DockPanel.SetDock(btns, Dock.Right);
            foot.Children.Add(btns); foot.Children.Add(hint);
            var right = new DockPanel();
            var headBox = new Border { Child = head, BorderBrush = Line, BorderThickness = new Thickness(0, 0, 0, 1) };
            var footBox = new Border { Child = foot, BorderBrush = Line, BorderThickness = new Thickness(0, 1, 0, 0) };
            DockPanel.SetDock(headBox, Dock.Top);
            DockPanel.SetDock(footBox, Dock.Bottom);
            right.Children.Add(headBox);
            right.Children.Add(footBox);
            right.Children.Add(scroll);
            var navHead = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(14, 14, 8, 10) };
            navHead.Children.Add(Ui.Icon("settings", 17, Brushes.White));
            navHead.Children.Add(new TextBlock { Text = Lang.T("Impostazioni", "Settings", "Einstellungen"), FontWeight = FontWeight.SemiBold, Foreground = Brushes.White, FontSize = 14, VerticalAlignment = VerticalAlignment.Center });
            var navCol = new DockPanel { Background = NavBg };
            DockPanel.SetDock(navHead, Dock.Top);
            navCol.Children.Add(navHead);
            var edition = new StackPanel { Margin = new Thickness(14, 10, 10, 14), Spacing = 1 };
            edition.Children.Add(new TextBlock { Text = "FT-991A Edition", FontSize = 11, Foreground = AccentText });
            edition.Children.Add(new TextBlock { Text = HfSunSdr.Brand.Editor, FontSize = 13, FontWeight = FontWeight.SemiBold, Foreground = Brushes.White });
            edition.Children.Add(new TextBlock { Text = Lang.T("Originale: CWKey di IZ0JNY con IC8TEM", "Original: CWKey by IZ0JNY with IC8TEM", "Original: CWKey von IZ0JNY mit IC8TEM"), FontSize = 10, Foreground = Muted, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) });
            var editionBox = new Border { Child = edition, BorderBrush = Line, BorderThickness = new Thickness(0, 1, 0, 0) };
            DockPanel.SetDock(editionBox, Dock.Bottom);
            navCol.Children.Add(editionBox);
            navCol.Children.Add(new ScrollViewer { Content = nav });
            var root = new Grid { ColumnDefinitions = new ColumnDefinitions("160,*") };
            Grid.SetColumn(right, 1);
            root.Children.Add(new Border { Child = navCol, BorderBrush = Line, BorderThickness = new Thickness(0, 0, 1, 0) });
            root.Children.Add(right);
            Content = new Border { Background = PanelBg, BorderBrush = Line, BorderThickness = new Thickness(1, 0, 0, 0), Child = root };
            Width = 600;
            pages["info"].Children.Add(CreditsWindow.BuildInfo(this, null, page: true));
            ShowPage("radio");
        }
    }
}
