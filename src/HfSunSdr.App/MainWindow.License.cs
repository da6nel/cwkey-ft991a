// CWKey FT-991A Edition (DA6NEL) — Lizenzwächter: Zeile „KLASSE E ✓“ im Band-Feld, gesperrte Bänder in der Auswahl,
// Prüfung vor jedem Senden, Leistungsgrenze und Speicher je Band (Filter, Leistung)
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;
using HfSunSdr.Rig;

namespace HfSunSdr.App
{
    /// <summary>Ein Eintrag der Bandauswahl: Name, rechts die gemerkte Frequenz oder „nur Klasse A“.</summary>
    public sealed record BandItem(string Name, string Right, bool Locked)
    {
        public override string ToString() => Name;
    }

    public sealed partial class MainWindow
    {
        private List<BandItem> _bandItems = new();
        private StackPanel _licLine = null!;
        private Border _licPill = null!;
        private TextBlock _licPillText = null!, _licInfo = null!;
        private Button _licFix = null!;
        private int _licFixW;
        private DateTime _bandChangedAt = DateTime.MinValue;

        private static readonly IBrush LicOkFg = new SolidColorBrush(Color.FromRgb(0x3F, 0xB9, 0x50));
        private static readonly IBrush LicOkBg = new SolidColorBrush(Color.FromArgb(0x26, 0x3F, 0xB9, 0x50));
        private static readonly IBrush LicWarnBg = new SolidColorBrush(Color.FromArgb(0x26, 0xD2, 0x99, 0x22));
        private static readonly IBrush LicBadFg = new SolidColorBrush(Color.FromRgb(0xF8, 0x51, 0x49));
        private static readonly IBrush LicBadBg = new SolidColorBrush(Color.FromArgb(0x26, 0xF8, 0x51, 0x49));

        private static FuncDataTemplate<BandItem> BandItemTemplate() => new((b, _) =>
        {
            if (b == null) return new TextBlock();
            var name = new TextBlock { Text = b.Name + (b.Locked ? " 🔒" : ""), FontFamily = Ui.DaMono, FontSize = 15, VerticalAlignment = VerticalAlignment.Center };
            var right = new TextBlock { Text = b.Right, FontSize = 11, Foreground = Ui.B(Ui.Muted), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(14, 0, 0, 0) };
            var d = new DockPanel { Opacity = b.Locked ? 0.5 : 1, MinWidth = 190 };
            DockPanel.SetDock(right, Dock.Right);
            d.Children.Add(right); d.Children.Add(name);
            return d;
        });

        private static FuncDataTemplate<BandItem> BandBoxTemplate() => new((b, _) =>
            new TextBlock { Text = b == null ? "" : b.Name + (b.Locked ? " 🔒" : ""), FontFamily = Ui.DaMono, FontSize = 17 });

        /// <summary>Einträge der Bandauswahl neu aufbauen (nach Änderung der Klasse oder einer gemerkten Frequenz).</summary>
        private void RefreshBandItems()
        {
            string cls = License.Normalize(_s.LicenseClass);
            var items = BandPlan.Bands.Select(b =>
            {
                bool locked = cls.Length > 0 && !License.BandAllowed(cls, b);
                string right = locked
                    ? Lang.T("solo classe A", "class A only", "nur Klasse A", "classe A seulement")
                    : _s.BandFreqs.TryGetValue(b.Name, out long hz) && b.Contains(hz) ? BandPlan.Mhz(hz) : "";
                return new BandItem(b.Name, right, locked);
            }).ToList();
            string? sel = (_bandCombo?.SelectedItem as BandItem)?.Name;
            _bandUpdating = true;
            _bandItems = items;
            if (_bandCombo != null)
            {
                _bandCombo.ItemsSource = items;
                _bandCombo.SelectedItem = items.FirstOrDefault(x => x.Name == sel);
            }
            _bandUpdating = false;
        }

        private Control BuildLicenseLine()
        {
            _licPillText = new TextBlock { FontSize = 10, FontWeight = FontWeight.Bold };
            _licPill = new Border { Child = _licPillText, CornerRadius = new CornerRadius(4), Padding = new Thickness(5, 0), VerticalAlignment = VerticalAlignment.Center };
            _licInfo = new TextBlock { FontSize = 10, Foreground = Ui.B(Ui.Muted), VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
            _licFix = new Button
            {
                FontSize = 10, Padding = new Thickness(2, 0), MinHeight = 0, Background = Brushes.Transparent, BorderThickness = new Thickness(0),
                Foreground = Ui.B(Ui.AccentText), IsVisible = false, VerticalAlignment = VerticalAlignment.Center,
            };
            _licFix.Click += async (_, _) =>
            {
                if (_engine.Tci is IRigControls rc && _licFixW > 0) { await rc.SetPowerAsync(_licFixW); Flash(Lang.T($"Potenza ridotta a {_licFixW} W", $"Power reduced to {_licFixW} W", $"Leistung auf {_licFixW} W gestellt", $"Puissance réduite à {_licFixW} W"), 4); }
            };
            _licLine = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, IsVisible = false };
            _licLine.Children.AddRange(new Control[] { _licPill, _licInfo, _licFix });
            ToolTip.SetTip(_licLine, Lang.T("Guardiano della licenza (⚙ › Operatore)", "Licence guard (⚙ › Operator)", "Lizenzwächter: Zeugnisklasse und Verhalten in ⚙ › Operator. Grundlage: AFuV Anlage 1 (Stand 2024)", "Surveillance de licence (⚙ › Opérateur)"));
            return _licLine;
        }

        /// <summary>Zeile unter dem Band-Feld: erlaubt / Leistung zu hoch / nicht freigegeben.</summary>
        private void ShowLicense(long hz)
        {
            if (_licLine == null) return;
            string cls = License.Normalize(_s.LicenseClass);
            if (cls.Length == 0 || hz <= 0 || BandPlan.Find(hz) == null) { _licLine.IsVisible = false; return; }
            var t = _engine.Tci;
            long txHz = t != null && t.Ready && t.Split && t.FreqB > 0 ? t.FreqB : hz;
            var c = License.Check(cls, txHz);
            _licLine.IsVisible = true;
            _licFix.IsVisible = false;
            if (!c.Allowed)
            {
                _licPillText.Text = Lang.T($"CLASSE {cls} ✕", $"CLASS {cls} ✕", $"KLASSE {cls} ✕", $"CLASSE {cls} ✕");
                _licPillText.Foreground = LicBadFg; _licPill.Background = LicBadBg;
                _licInfo.Text = _s.LicenseMode == 2 ? Lang.T("trasmissione bloccata", "sending blocked", "Senden gesperrt", "émission bloquée") : Lang.T("non consentito", "not permitted", "nicht freigegeben", "non autorisé");
                _licInfo.Foreground = LicBadFg;
                return;
            }
            int pw = _engine.Tci is IRigControls rc ? rc.PowerW : -1;
            if (pw > c.MaxW && c.MaxW > 0)
            {
                _licPillText.Text = Lang.T($"CLASSE {cls} · max {c.MaxW} W", $"CLASS {cls} · max {c.MaxW} W", $"KLASSE {cls} · max. {c.MaxW} W", $"CLASSE {cls} · max {c.MaxW} W");
                _licPillText.Foreground = WarnFg; _licPill.Background = LicWarnBg;
                _licInfo.Text = Lang.T($"impostati {pw} W", $"set {pw} W", $"eingestellt {pw} W", $"réglé {pw} W");
                _licInfo.Foreground = WarnFg;
                _licFixW = c.MaxW;
                _licFix.Content = $"→ {c.MaxW} W";
                _licFix.IsVisible = true;
                return;
            }
            _licPillText.Text = Lang.T($"CLASSE {cls} ✓", $"CLASS {cls} ✓", $"KLASSE {cls} ✓", $"CLASSE {cls} ✓");
            _licPillText.Foreground = LicOkFg; _licPill.Background = LicOkBg;
            _licInfo.Text = Lang.T($"max {c.MaxW} W PEP", $"max {c.MaxW} W PEP", $"max. {c.MaxW} W PEP", $"max {c.MaxW} W PEP");
            _licInfo.Foreground = Ui.B(Ui.Muted);
        }

        /// <summary>Neues Band: gemerkte Filterbreite, Leistung und RF GAIN wiederherstellen, Leistung auf das Erlaubte begrenzen.</summary>
        private async void OnBandChanged(Band b)
        {
            _bandChangedAt = DateTime.UtcNow;
            RefreshBandItems();
            if (_engine.Tci is not IRigControls rc || _engine.Tci is not { Ready: true, Trx: false } t) return;
            try
            {
                if (_s.BandFilter.TryGetValue(b.Name, out int fw) && fw > 0 && fw != rc.FilterHz && t.IsCw) await rc.SetFilterAsync(fw);
                int want = _s.BandPower.TryGetValue(b.Name, out int pw) && pw > 0 ? pw : -1;
                var c = License.Check(_s.LicenseClass, t.FreqA);
                if (_s.LicenseLimitPower && !c.Unset && c.Allowed && c.MaxW > 0)
                {
                    int now = want > 0 ? want : rc.PowerW;
                    if (now > c.MaxW) { want = c.MaxW; Flash(Lang.T($"{b.Name}: potenza limitata a {c.MaxW} W (classe {c.ClassName})", $"{b.Name}: power limited to {c.MaxW} W (class {c.ClassName})", $"{b.Name}: Leistung auf {c.MaxW} W begrenzt (Klasse {c.ClassName})", $"{b.Name} : puissance limitée à {c.MaxW} W (classe {c.ClassName})"), 5); }
                }
                if (want > 0 && want != rc.PowerW) await rc.SetPowerAsync(want);
                if (_s.BandRfGain.TryGetValue(b.Name, out int rg) && rg >= 0 && rg != rc.RfGain) await rc.SetRfGainAsync(rg);
            }
            catch (Exception ex) { Log("Band: " + ex.Message); }
        }

        /// <summary>Filter, Leistung und RF GAIN des aktuellen Bands merken (nicht kurz nach einem Bandwechsel: das Gerät meldet dann noch die alten Werte).</summary>
        private void RememberBandSettings()
        {
            if (_engine.Tci is not IRigControls rc || _engine.Tci is not { Ready: true, Trx: false } t) return;
            if ((DateTime.UtcNow - _bandChangedAt).TotalSeconds < 4) return;
            var b = BandPlan.Find(t.FreqA);
            if (b == null) return;
            bool dirty = false;
            if (rc.FilterHz > 0 && t.IsCw && (!_s.BandFilter.TryGetValue(b.Name, out int f) || f != rc.FilterHz)) { _s.BandFilter[b.Name] = rc.FilterHz; dirty = true; }
            if (rc.PowerW > 0 && (!_s.BandPower.TryGetValue(b.Name, out int p) || p != rc.PowerW)) { _s.BandPower[b.Name] = rc.PowerW; dirty = true; }
            if (rc.RfGain >= 0 && (!_s.BandRfGain.TryGetValue(b.Name, out int g) || g != rc.RfGain)) { _s.BandRfGain[b.Name] = rc.RfGain; dirty = true; }
            if (dirty) _dirty = true;
        }

        /// <summary>
        /// Vor jedem Senden: darf die Klasse auf der Sendefrequenz senden? Sperren → Hinweis, nichts geht raus; Warnen → Rückfrage;
        /// Nur anzeigen → kurzer Hinweis, gesendet wird trotzdem.
        /// </summary>
        private async Task<bool> LicenseGateAsync(string what)
        {
            var t = _engine.Tci;
            if (t == null || !t.Ready) return true;
            long txHz = t.Split && t.FreqB > 0 ? t.FreqB : t.FreqA;
            var c = License.Check(_s.LicenseClass, txHz);
            if (c.Unset || c.Allowed) return true;
            string mhz = (txHz / 1e6).ToString("0.000", CultureInfo.InvariantCulture).Replace('.', ',');
            if (_s.LicenseMode == 0)
            {
                Flash(Lang.T($"Attenzione: {mhz} MHz fuori dalla classe {c.ClassName}", $"Note: {mhz} MHz is outside class {c.ClassName}", $"Achtung: {mhz} MHz ist für Klasse {c.ClassName} nicht freigegeben", $"Remarque : {mhz} MHz est hors de la classe {c.ClassName}"), 6, error: true);
                return true;
            }
            _cq.Stop(HfSunSdr.Morse.CqRepeat.StopReason.User);
            var target = SuggestBand(c.ClassName);
            var dlg = new LicenseWindow(c.ClassName, mhz, BandPlan.Find(txHz)?.Name ?? "", what, warn: _s.LicenseMode == 1, target?.Name);
            var r = await dlg.ShowDialog<LicenseWindow.Choice>(this);
            if (r == LicenseWindow.Choice.SendAnyway) { Log($"Lizenz: trotzdem gesendet auf {mhz} MHz"); return true; }
            if (r == LicenseWindow.Choice.SwitchBand && target != null && t.Ready && !t.Trx)
            {
                long hz = _s.BandFreqs.TryGetValue(target.Name, out long last) && target.Contains(last) && License.Check(c.ClassName, last).Allowed ? last : target.DefaultHz;
                SelfQsy();
                await t.SetFreqAAsync(hz);
            }
            Flash(Lang.T($"Non trasmesso: {mhz} MHz fuori dalla classe {c.ClassName}", $"Not sent: {mhz} MHz outside class {c.ClassName}", $"Nicht gesendet: {mhz} MHz ist für Klasse {c.ClassName} nicht freigegeben", $"Non émis : {mhz} MHz hors de la classe {c.ClassName}"), 6, error: true);
            return false;
        }

        /// <summary>Wohin wechseln: 80 m, wenn erlaubt, sonst das erste erlaubte Band.</summary>
        private static Band? SuggestBand(string cls)
        {
            var b80 = BandPlan.ByName("80 m");
            if (b80 != null && License.BandAllowed(cls, b80)) return b80;
            return BandPlan.Bands.FirstOrDefault(b => License.BandAllowed(cls, b));
        }
    }

    /// <summary>Hinweis „Nicht gesendet“ bzw. Rückfrage „Trotzdem senden?“ des Lizenzwächters.</summary>
    public sealed class LicenseWindow : Window
    {
        public enum Choice { Close, SwitchBand, SendAnyway }

        public LicenseWindow(string cls, string mhz, string band, string what, bool warn, string? targetBand)
        {
            Title = Lang.T("Guardiano della licenza", "Licence guard", "Lizenzwächter", "Surveillance de licence");
            Width = 470; SizeToContent = SizeToContent.Height; CanResize = false;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Background = new SolidColorBrush(Color.FromRgb(0x2D, 0x12, 0x14));
            FontSize = 12;
            var head = new TextBlock
            {
                Text = warn
                    ? Lang.T($"{mhz} MHz non è consentito con la classe {cls}", $"{mhz} MHz is not permitted for class {cls}", $"{mhz} MHz ist für Klasse {cls} nicht freigegeben", $"{mhz} MHz n’est pas autorisé pour la classe {cls}")
                    : Lang.T($"Non trasmesso: {mhz} MHz non consentito con la classe {cls}", $"Not sent: {mhz} MHz is not permitted for class {cls}", $"Nicht gesendet: {mhz} MHz ist für Klasse {cls} nicht freigegeben", $"Non émis : {mhz} MHz n’est pas autorisé pour la classe {cls}"),
                FontWeight = FontWeight.Bold, FontSize = 13, Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0xA1, 0x98)), TextWrapping = TextWrapping.Wrap,
            };
            var body = new TextBlock
            {
                Text = (band.Length > 0
                        ? Lang.T($"{band} non è nella classe {cls} (AFuV allegato 1). ", $"{band} is not part of class {cls} (AFuV annex 1). ", $"{band} ist für Klasse {cls} nicht vorgesehen (AFuV Anlage 1). ", $"{band} ne fait pas partie de la classe {cls} (AFuV, annexe 1). ")
                        : Lang.T("Fuori dalle frequenze consentite. ", "Outside the permitted frequencies. ", "Außerhalb der freigegebenen Frequenzen. ", "Hors des fréquences autorisées. "))
                    + (warn ? Lang.T($"Trasmettere comunque «{what}»?", $"Send \"{what}\" anyway?", $"„{what}“ trotzdem senden?", $"Émettre « {what} » quand même ?") : Lang.T($"«{what}» non è stato trasmesso.", $"\"{what}\" was not sent.", $"„{what}“ wurde nicht gesendet.", $"« {what} » n’a pas été émis.")),
                TextWrapping = TextWrapping.Wrap, Foreground = Ui.B(Ui.Text), Margin = new Thickness(0, 4, 0, 0),
            };
            var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 12, 0, 0) };
            if (targetBand != null)
            {
                var sw = new Button { Content = Lang.T($"Passa a {targetBand}", $"Switch to {targetBand}", $"Zu {targetBand} wechseln", $"Passer sur {targetBand}"), Background = Ui.B(Ui.Accent), Foreground = Ui.B(Ui.OnAccent), Padding = new Thickness(12, 5) };
                sw.Click += (_, _) => Close(Choice.SwitchBand);
                buttons.Children.Add(sw);
            }
            var close = new Button { Content = warn ? Lang.T("Annulla", "Cancel", "Abbrechen", "Annuler") : Lang.T("Chiudi", "Close", "Schließen", "Fermer"), Padding = new Thickness(12, 5) };
            close.Click += (_, _) => Close(Choice.Close);
            buttons.Children.Add(close);
            if (warn)
            {
                var any = new Button { Content = Lang.T("Trasmetti comunque", "Send anyway", "Trotzdem senden", "Émettre quand même"), Background = Ui.B(Ui.BadFill), Foreground = Brushes.White, Padding = new Thickness(12, 5) };
                any.Click += (_, _) => Close(Choice.SendAnyway);
                buttons.Children.Add(any);
            }
            var icon = new TextBlock { Text = "🔒", FontSize = 22, Margin = new Thickness(0, 0, 12, 0), VerticalAlignment = VerticalAlignment.Top };
            var col = new StackPanel();
            col.Children.AddRange(new Control[] { head, body, buttons });
            var row = new DockPanel { Margin = new Thickness(18, 16) };
            DockPanel.SetDock(icon, Dock.Left);
            row.Children.Add(icon); row.Children.Add(col);
            Content = new Border { BorderBrush = new SolidColorBrush(Color.FromRgb(0xB6, 0x23, 0x24)), BorderThickness = new Thickness(1), Child = row };
            KeyDown += (_, e) => { if (e.Key == Avalonia.Input.Key.Escape) Close(Choice.Close); };
        }
    }
}
