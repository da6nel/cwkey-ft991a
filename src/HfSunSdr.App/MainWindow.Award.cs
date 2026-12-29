// CWKey FT-991A Edition (DA6NEL) — Aktion mit Sonderstationen (z. B. WWA 01/2027):
// Alarmleiste über dem Wasserfall (nur optisch, kein Ton) und Fenster mit allen gemeldeten Stationen.
// Quellen: Reverse Beacon Network, eigener DX-Cluster, eigener Decoder. Punkte nur vorläufig aus dem eigenen Log.
// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Collections.Generic;
using System.Globalization;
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
    public partial class MainWindow
    {
        private sealed class AwardSeen
        {
            public string Call = "", Country = "", Source = "";
            public long Hz;
            public DateTime Utc, FirstOpenUtc;
        }

        private AwardAction _award = AwardAction.WwaJan2027();
        private readonly Dictionary<string, AwardSeen> _awardSeen = new(StringComparer.OrdinalIgnoreCase);
        private readonly StringBuilder _awardHeard = new();
        private Border? _awardBar;
        private TextBlock? _awardName, _awardAlert, _awardInfo;
        private Border? _awardAlertBox;
        private AwardSeen? _awardShown;
        private AwardWindow? _awardWin;
        private static readonly TimeSpan AwardMaxAge = TimeSpan.FromMinutes(15);

        private static string AwardDir => System.IO.Path.Combine(Engine.LogFolder, "Aktionen");
        private string _awardFile = "WWA-2027-01.json";
        private string AwardPath => System.IO.Path.Combine(AwardDir, _awardFile);

        /// <summary>Alle Aktionen im Ordner (Dateiname, Aktion).</summary>
        private static List<(string file, AwardAction a)> AwardAll()
        {
            var list = new List<(string, AwardAction)>();
            try
            {
                if (System.IO.Directory.Exists(AwardDir))
                    foreach (var f in System.IO.Directory.GetFiles(AwardDir, "*.json").OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
                        list.Add((System.IO.Path.GetFileName(f), AwardAction.Load(f)));
            }
            catch { }
            return list;
        }

        /// <summary>
        /// Aktion wählen: die gerade laufende, sonst die nächste innerhalb von 14 Tagen, sonst die zuletzt gewählte.
        /// So ist im Januar automatisch WWA 01 aktiv und im Juni die Juni-Aktion.
        /// </summary>
        private void AwardLoadAuto()
        {
            var all = AwardAll();
            if (all.Count == 0)
            {
                var d = AwardAction.WwaJan2027();
                try { d.Save(System.IO.Path.Combine(AwardDir, "WWA-2027-01.json")); } catch { }
                all.Add(("WWA-2027-01.json", d));
            }
            var now = DateTime.UtcNow;
            var pick = all.FirstOrDefault(x => x.a.IsRunning(now));
            if (pick.a == null) pick = all.Where(x => x.a.FromUtc > now && x.a.FromUtc <= now.AddDays(14)).OrderBy(x => x.a.FromUtc).FirstOrDefault();
            if (pick.a == null) pick = all.FirstOrDefault(x => string.Equals(x.file, _s.AwardFile, StringComparison.OrdinalIgnoreCase));
            if (pick.a == null) pick = all[0];
            AwardSelect(pick.file, pick.a);
        }

        private void AwardSelect(string file, AwardAction a)
        {
            _awardFile = file;
            _award = a;
            _awardSeen.Clear();
            // alte Liste (Platzhalter) gleich in der neuen Form speichern
            try { if (a.Format >= 1) a.Save(AwardPath); } catch { }
        }

        /// <summary>Alarmleiste bauen und die Aktion laden (einmal beim Start).</summary>
        private Control BuildAwardBar()
        {
            AwardLoadAuto();

            _awardName = new TextBlock { FontSize = 11, FontFamily = Ui.DaMono, LetterSpacing = 1, Foreground = Ui.B(Ui.OnAccent), FontWeight = FontWeight.Bold, VerticalAlignment = VerticalAlignment.Center };
            var nameBox = new Border { Child = _awardName, Background = Ui.B(Ui.Accent), CornerRadius = new CornerRadius(4), Padding = new Thickness(7, 2), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) };
            _awardAlert = new TextBlock { FontSize = 13, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
            _awardAlertBox = new Border { Child = _awardAlert, Background = Brushes.Transparent, CornerRadius = new CornerRadius(5), Padding = new Thickness(8, 2), Cursor = new Cursor(StandardCursorType.Hand) };
            ToolTip.SetTip(_awardAlertBox, Lang.T("Clic: QSY e nominativo", "Click: QSY and callsign", "Klick: Frequenz einstellen und Rufzeichen übernehmen", "Clic : QSY et indicatif"));
            _awardAlertBox.PointerPressed += (_, e) => { if (e.GetCurrentPoint(_awardAlertBox).Properties.IsLeftButtonPressed && _awardShown != null) AwardGo(_awardShown.Call, _awardShown.Hz); };
            _awardInfo = new TextBlock { FontSize = 11, Foreground = Ui.B(Ui.Muted), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 8, 0) };
            // im Stil der übrigen Knöpfe (Leuchtstrich oben, DA6NEL Mono), Schrift in Aktionsfarbe: hier sind Liste und Einstellungen
            var listBtn = new Button
            {
                Content = Lang.T("Lista ›", "List ›", "Liste ›", "Liste ›"), Padding = new Thickness(10, 8, 10, 3), FontSize = 11, FontFamily = Ui.DaMono,
                Foreground = Ui.B(Ui.AccentText), VerticalAlignment = VerticalAlignment.Center, Classes = { "led" },
            };
            ToolTip.SetTip(listBtn, Lang.T("Stazioni, punti, impostazioni e lista dei nominativi", "Stations, points, settings and callsign list", "Stationen, Punkte, Einstellungen und Rufzeichenliste", "Stations, points, réglages et liste d’indicatifs"));
            listBtn.Click += (_, _) => OpenAwardWindow();
            var right = new StackPanel { Orientation = Orientation.Horizontal };
            right.Children.Add(_awardInfo); right.Children.Add(listBtn);
            var dock = new DockPanel();
            DockPanel.SetDock(nameBox, Dock.Left); DockPanel.SetDock(right, Dock.Right);
            dock.Children.Add(nameBox); dock.Children.Add(right); dock.Children.Add(_awardAlertBox);
            _awardBar = new Border
            {
                Child = dock, Margin = new Thickness(6, 2, 6, 2), Padding = new Thickness(6, 4), CornerRadius = new CornerRadius(7),
                Background = Ui.B(Ui.Box), BorderBrush = Ui.B(Ui.Line), BorderThickness = new Thickness(1), IsVisible = false,
            };
            return _awardBar;
        }

        private bool AwardAlarmOn(DateTime now) => _s.AwardOn && (_award.IsRunning(now) || _s.AwardPreview);

        /// <summary>Leiste zeigen, solange die Aktion läuft, im Vorab-Test oder in den 14 Tagen davor (als Ankündigung).</summary>
        private bool AwardBarVisible(DateTime now) => _s.AwardOn && (now <= _award.ToUtc && now >= _award.FromUtc.AddDays(-14) || _s.AwardPreview);

        /// <summary>Neuer Text der Gegenstationen (für „selbst gehört“).</summary>
        private void AwardHeardText(string t)
        {
            if (!_s.AwardOn) return;
            _awardHeard.Append(t);
            if (_awardHeard.Length > 400) _awardHeard.Remove(0, _awardHeard.Length - 200);
        }

        private static readonly Regex AwardToken = new(@"[A-Z0-9/]{3,12}", RegexOptions.CultureInvariant);

        /// <summary>Spots sammeln, Leiste und Fenster aktualisieren (etwa alle 2 s aus dem Tick).</summary>
        private void AwardTick()
        {
            if (_awardBar == null) return;
            var now = DateTime.UtcNow;
            bool bar = AwardBarVisible(now);
            _awardBar.IsVisible = bar;
            bool alarm = AwardAlarmOn(now);
            _engine.StartRbn((alarm && _s.AwardRbn) || (DxActive && _s.DxAlertRbn));
            if (!bar && _awardWin == null) return;

            if (alarm)
            {
                // RBN und eigener Cluster: die gemerkten Spots der letzten Minuten
                if (_s.AwardRbn && _engine.Rbn is { } rbn) foreach (var sp in rbn.Spots(1_000_000, 60_000_000)) AwardSpot(sp.Call, sp.FrequencyHz, sp.Utc, sp.Comment, "RBN");
                if (_engine.Cluster is { } cl) foreach (var sp in cl.Spots(1_000_000, 60_000_000)) AwardSpot(sp.Call, sp.FrequencyHz, sp.Utc, sp.Comment, "Cluster");
                // selbst gehört: Rufzeichen der Liste im Text der Gegenstationen
                if (_awardHeard.Length > 0 && _engine.Tci?.Ready == true)
                {
                    string txt = _awardHeard.ToString().ToUpperInvariant();
                    _awardHeard.Clear();
                    foreach (Match m in AwardToken.Matches(txt))
                        if (_award.Match(m.Value) != null) AwardSpot(m.Value, _engine.Tci.FreqA, now, "CW", Lang.T("sentito", "heard", "gehört", "entendu"));
                }
            }
            foreach (var k in _awardSeen.Where(p => now - p.Value.Utc > AwardMaxAge).Select(p => p.Key).ToList()) _awardSeen.Remove(k);

            // heute (UTC) gearbeitet: Rufzeichen + Band
            var all = _adif.All();
            var today = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var counted = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var q in all)
            {
                string band = (q.Band ?? "").ToLowerInvariant();
                if (q.Utc.Date == now.Date) today.Add(AdifLog.Base(q.Call) + "|" + band);
                if (_award.IsRunning(q.Utc) && _award.Bands.Contains(band, StringComparer.OrdinalIgnoreCase) && _award.Match(AdifLog.Base(q.Call)) != null)
                    counted.Add(AdifLog.Base(q.Call) + "|" + band + "|" + q.Utc.Date.ToString("yyyyMMdd", CultureInfo.InvariantCulture));
            }
            int pts = counted.Count * _award.PointsFor(_award.Modes.FirstOrDefault() ?? "CW");

            // Zeilen
            var rows = new List<AwardRow>();
            foreach (var s in _awardSeen.Values.OrderByDescending(x => x.Utc))
            {
                string band = Adif.Band(s.Hz);
                bool worked = today.Contains(AdifLog.Base(s.Call) + "|" + band);
                var lc = License.Check(_s.LicenseClass, s.Hz);
                int state = !lc.Unset && !lc.Allowed ? 2 : worked ? 1 : 0;
                if (state == 0 && s.FirstOpenUtc == default) s.FirstOpenUtc = now;
                rows.Add(new AwardRow
                {
                    Call = s.Call, Country = s.Country, Hz = s.Hz, Freq = AwardKhz(s.Hz), Band = PrettyBand(band), Age = AwardAge(now - s.Utc), Source = s.Source,
                    Today = state == 2 ? Lang.T($"non per classe {lc.ClassName}", $"not for class {lc.ClassName}", $"nicht für Klasse {lc.ClassName}", $"pas pour la classe {lc.ClassName}") : AwardTodayText(s.Call, today), State = state,
                });
            }
            // nicht gemeldete Stationen (für „alle zeigen“)
            foreach (var st in _award.Stations)
                if (!rows.Any(r => _award.Match(r.Call) == st))
                    rows.Add(new AwardRow { Call = st.Call, Country = st.Country, Today = st.Call.Contains('?') || st.Call.Contains('*') ? "" : AwardTodayText(st.Call, today), State = 3, Age = "—", Freq = "—" });
            rows = rows.OrderBy(r => r.State == 0 ? 0 : r.State == 1 ? 1 : r.State == 2 ? 2 : 3).ToList();

            // Leiste: neueste noch offene Station
            if (_awardName != null) _awardName.Text = _award.Name.ToUpperInvariant();
            int open = rows.Count(r => r.State == 0), active = rows.Count(r => r.State < 3);
            AwardSeen? best = _awardSeen.Values.Where(s => rows.Any(r => r.State == 0 && r.Call == s.Call)).OrderByDescending(s => s.FirstOpenUtc).ThenByDescending(s => s.Utc).FirstOrDefault();
            _awardShown = best;
            if (_awardAlert != null && _awardAlertBox != null)
            {
                if (!alarm)
                {
                    _awardAlert.Text = Lang.T($"Inizia il {_award.FromUtc:dd.MM.yyyy} alle {_award.FromUtc:HH:mm} UTC", $"Starts {_award.FromUtc:yyyy-MM-dd} at {_award.FromUtc:HH:mm} UTC", $"Beginnt am {_award.FromUtc:dd.MM.yyyy} um {_award.FromUtc:HH:mm} UTC – Liste und Einstellungen unter „Liste ›“", $"Début le {_award.FromUtc:dd/MM/yyyy} à {_award.FromUtc:HH:mm} UTC");
                    _awardAlert.Foreground = Ui.B(Ui.Muted);
                    _awardAlertBox.Background = Brushes.Transparent;
                }
                else if (best != null)
                {
                    string band = PrettyBand(Adif.Band(best.Hz));
                    _awardAlert.Text = $"●  {best.Call}  ·  {best.Country}  ·  {AwardKhz(best.Hz)} kHz  ·  {band}  ·  {((now - best.Utc).TotalSeconds < 60 ? Lang.T("ora", "now", "gerade", "0 min") : Lang.T("da ", "", "vor ", "") + AwardAge(now - best.Utc))}  ·  {best.Source}  —  "
                                       + Lang.T($"oggi ancora aperta su {band}", $"still open today on {band}", $"heute auf {band} noch offen", $"encore à contacter aujourd’hui sur {band}");
                    _awardAlert.Foreground = Ui.B(Ui.Good);
                    bool fresh = (now - best.FirstOpenUtc).TotalSeconds < 60;
                    _awardAlertBox.Background = new SolidColorBrush(Color.FromArgb(fresh ? (byte)0x40 : (byte)0x1C, Ui.Good.R, Ui.Good.G, Ui.Good.B));
                    _awardBar.BorderBrush = fresh ? Ui.B(Ui.GoodFill) : Ui.B(Ui.Line);
                }
                else
                {
                    _awardAlert.Text = active > 0
                        ? Lang.T("Tutte le stazioni segnalate sono già collegate oggi su quella banda", "All reported stations already worked today on that band", "Alle gemeldeten Stationen sind heute auf ihrem Band schon gearbeitet", "Toutes les stations signalées sont déjà contactées aujourd’hui sur leur bande")
                        : Lang.T("Nessuna stazione della lista segnalata in CW al momento", "No station from the list reported in CW right now", "Gerade keine Station der Liste in CW gemeldet", "Aucune station de la liste signalée en CW en ce moment");
                    _awardAlert.Foreground = Ui.B(Ui.Muted);
                    _awardAlertBox.Background = Brushes.Transparent;
                    _awardBar.BorderBrush = Ui.B(Ui.Line);
                }
            }
            string ptsText = Lang.T($"{pts} punti (provvisori)", $"{pts} points (provisional)", $"{pts} Punkte (vorläufig)", $"{pts} points (provisoires)");
            if (_awardInfo != null)
                _awardInfo.Text = alarm ? Lang.T($"{open} aperte · {active} attive · ", $"{open} open · {active} active · ", $"{open} offen · {active} aktiv · ", $"{open} à contacter · {active} actives · ") + ptsText : ptsText;

            if (_awardWin != null)
            {
                int next = _award.Levels.FirstOrDefault(l => l > pts);
                int idx = _award.Levels.IndexOf(next);
                string reached = string.Join(", ", _award.Levels.Select((l, i) => (l, i)).Where(x => pts >= x.l).Select(x => (x.i < _award.LevelNames.Count ? _award.LevelNames[x.i] : x.l.ToString(CultureInfo.InvariantCulture)) + " ✓"));
                string head = Lang.T($"{pts} punti provvisori · {counted.Count} QSO validi", $"{pts} provisional points · {counted.Count} valid QSOs", $"{pts} Punkte vorläufig · {counted.Count} gültige QSOs", $"{pts} points provisoires · {counted.Count} QSO valables")
                              + (reached.Length > 0 ? " · " + reached : "")
                              + (next > 0 ? Lang.T($" · prossimo livello {next}", $" · next level {next}", $" · {(idx >= 0 && idx < _award.LevelNames.Count ? _award.LevelNames[idx] : "nächste Stufe")} bei {next}", $" · niveau suivant {next}") : "");
                double prog = next > 0 ? pts / (double)next : 1;
                _awardWin.Show(head, prog, rows);
            }
        }

        private static readonly (double lo, double hi)[] CwParts =
        {
            (1.810, 1.838), (3.500, 3.600), (7.000, 7.040), (10.100, 10.130), (14.000, 14.070), (18.068, 18.095), (21.000, 21.070), (24.890, 24.915), (28.000, 28.070),
        };
        private static readonly Regex OtherMode = new(@"\b(RTTY|FT8|FT4|PSK\d*|SSB|USB|LSB|AM|FM|JT65|MSK|DIGI|BPSK)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private static readonly Regex CwWord = new(@"\bCW\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        /// <summary>CW laut Kommentar oder, ohne Angabe einer anderen Betriebsart, laut Bandplan.</summary>
        private static bool IsCwSpot(long hz, string comment)
            => CwWord.IsMatch(comment) || (!OtherMode.IsMatch(comment) && CwParts.Any(p => hz >= p.lo * 1e6 && hz <= p.hi * 1e6));

        /// <summary>Ein Spot: nur Stationen der Liste, nur CW, nur die Bänder der Aktion.</summary>
        private void AwardSpot(string call, long hz, DateTime utc, string comment, string source)
        {
            var st = _award.Match(call);
            if (st == null || hz <= 0) return;
            string band = Adif.Band(hz);
            if (!_award.Bands.Contains(band, StringComparer.OrdinalIgnoreCase)) return;
            if (_award.Modes.Contains("CW", StringComparer.OrdinalIgnoreCase) && !IsCwSpot(hz, comment)) return;
            string key = call.ToUpperInvariant();
            if (_awardSeen.TryGetValue(key, out var old))
            {
                if (utc < old.Utc) return;
                bool newBand = Adif.Band(old.Hz) != band;
                old.Hz = hz; old.Utc = utc; old.Source = source;
                if (newBand) old.FirstOpenUtc = default;
                return;
            }
            _awardSeen[key] = new AwardSeen { Call = key, Country = st.Country, Hz = hz, Utc = utc, Source = source };
        }

        private string AwardTodayText(string call, HashSet<string> today)
        {
            var sb = new StringBuilder();
            foreach (var b in _award.Bands)
            {
                bool w = today.Contains(AdifLog.Base(call) + "|" + b.ToLowerInvariant());
                if (sb.Length > 0) sb.Append(' ');
                sb.Append(b.TrimEnd('m', 'M')).Append(w ? "✓" : "·");
            }
            return sb.ToString();
        }

        private static string AwardKhz(long hz) => (hz / 1000.0).ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ',');

        private static string AwardAge(TimeSpan t) => t.TotalSeconds < 60 ? Lang.T("ora", "now", "gerade", "0 min") : $"{(int)t.TotalMinutes} min";

        private async void AwardGo(string call, long hz)
        {
            try
            {
                if (_engine.Tci != null && hz > 0) await _engine.Tci.SetFreqAAsync(hz);
                if (_call != null) _call.Text = call;
            }
            catch (Exception ex) { Engine.LogToFile("Aktion QSY: " + ex.Message); }
        }

        private void ReopenAwardWindow(bool settingsTab)
        {
            var old = _awardWin;
            _awardWin = null;
            old?.Close();
            OpenAwardWindow();
            if (settingsTab) _awardWin?.ShowSettings();
        }

        private void OpenAwardWindow()
        {
            if (_awardWin != null) { _awardWin.Activate(); return; }
            var w = new AwardWindow(_award, _s, AwardAll().Select(x => (x.file, x.a.Name)).ToList(), _awardFile);
            w.RowChosen += r => { w.Close(); AwardGo(r.Call, r.Hz); };
            DimFor(w);
            w.ActionChosen += file =>
            {
                var a = AwardAction.Load(System.IO.Path.Combine(AwardDir, file));
                _s.AwardFile = file; _dirty = true;
                AwardSelect(file, a);
                ReopenAwardWindow(false);
            };
            w.NewAction += () =>
            {
                // Kopie der aktuellen Aktion als Vorlage (z. B. WWA im Juni): gleiche Liste und Regeln, Name und Zeitraum anpassen
                string json = System.Text.Json.JsonSerializer.Serialize(_award);
                var a = System.Text.Json.JsonSerializer.Deserialize<AwardAction>(json) ?? new AwardAction();
                a.Name = Lang.T("Nuova azione", "New action", "Neue Aktion", "Nouvelle action");
                a.Format = 1;
                string file = "Aktion-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + ".json";
                try { a.Save(System.IO.Path.Combine(AwardDir, file)); } catch (Exception ex) { Engine.LogToFile("Aktion anlegen: " + ex.Message); return; }
                _s.AwardFile = file; _dirty = true;
                AwardSelect(file, AwardAction.Load(System.IO.Path.Combine(AwardDir, file)));
                ReopenAwardWindow(true);
            };
            w.Saved += () =>
            {
                try { _award.Save(AwardPath); } catch (Exception ex) { Engine.LogToFile("Aktion speichern: " + ex.Message); }
                _awardSeen.Clear();
                _dirty = true;
                AwardTick();
            };
            w.Closed += (_, _) => { _awardWin = null; _dirty = true; };
            _awardWin = w;
            w.Show(this);
            AwardTick();
        }
    }
}
