// HF-Sun-SDR — decodificatore e keyer CW per SunSDR2 DX via TCI
// Copyright (C) 2026 IZ0JNY
// Gestaltung der FT-991A-Fassung (DA6NEL), 2026. Symbole: Tabler Icons (MIT), https://tabler.io/icons
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;

namespace HfSunSdr.App
{
    /// <summary>
    /// Einheitliches dunkles Design: Farben, Rundungen und Bedienelemente (über die Ressourcen des Fluent-Designs),
    /// dazu Liniensymbole von Tabler. Gilt für alle Fenster des Programms.
    /// </summary>
    public static class Ui
    {
        public static readonly Color Bg = Color.FromRgb(0x0B, 0x0D, 0x12);
        public static readonly Color Panel = Color.FromRgb(0x0E, 0x11, 0x17);
        public static readonly Color Nav = Color.FromRgb(0x11, 0x15, 0x1C);
        public static readonly Color Card = Color.FromRgb(0x14, 0x19, 0x22);
        public static readonly Color Line = Color.FromRgb(0x26, 0x2C, 0x38);
        public static readonly Color Field = Color.FromRgb(0x0F, 0x13, 0x1A);
        public static readonly Color FieldLine = Color.FromRgb(0x2F, 0x36, 0x44);
        public static readonly Color FieldLineHover = Color.FromRgb(0x3E, 0x47, 0x57);
        public static readonly Color Text = Color.FromRgb(0xE6, 0xE8, 0xEC);
        public static readonly Color Muted = Color.FromRgb(0x8A, 0x93, 0xA3);
        // Nachtthema (Entwurf Dez. 2026): Bernstein als Akzent, wie beleuchtete Anzeigen an der Frontplatte
        public static readonly Color Accent = Color.FromRgb(0xF0, 0x8C, 0x2E);
        public static readonly Color AccentHover = Color.FromRgb(0xFF, 0xAE, 0x45);
        public static readonly Color AccentText = Color.FromRgb(0xFF, 0xB8, 0x5C);
        /// <summary>Schrift auf Bernstein-Flächen (dunkel, gut lesbar).</summary>
        public static readonly Color OnAccent = Color.FromRgb(0x1A, 0x12, 0x06);
        /// <summary>LED-Strich auf Tasten: an (Bernstein) und aus (dunkel).</summary>
        public static readonly Color LedOn = Color.FromRgb(0xFF, 0xA0, 0x40);
        public static readonly Color LedOff = Color.FromRgb(0x3A, 0x3F, 0x48);
        /// <summary>Taste im Frontplatten-Stil (Entwurf .btn): Verlauf #262D39 → #1B212A, Rand #353D4A.</summary>
        public static readonly IBrush BtnFace = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative), EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
            GradientStops = { new GradientStop(Color.FromRgb(0x33, 0x3C, 0x4B), 0), new GradientStop(Color.FromRgb(0x23, 0x29, 0x34), 0.5), new GradientStop(Color.FromRgb(0x17, 0x1C, 0x24), 1) },
        };
        /// <summary>Gedrückte Taste: Verlauf umgekehrt (oben dunkel), wirkt eingedrückt.</summary>
        public static readonly IBrush BtnFacePressed = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative), EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
            GradientStops = { new GradientStop(Color.FromRgb(0x13, 0x17, 0x1E), 0), new GradientStop(Color.FromRgb(0x22, 0x28, 0x32), 1) },
        };
        public static readonly IBrush BtnFaceHover = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative), EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
            GradientStops = { new GradientStop(Color.FromRgb(0x3B, 0x45, 0x55), 0), new GradientStop(Color.FromRgb(0x29, 0x30, 0x3C), 0.5), new GradientStop(Color.FromRgb(0x1B, 0x21, 0x2A), 1) },
        };
        public static readonly Color BtnEdge = Color.FromRgb(0x35, 0x3D, 0x4A);
        /// <summary>Gravierte Gruppentitel auf dem Rahmen.</summary>
        public static readonly Color Engrave = Color.FromRgb(0x9A, 0xA3, 0xB2);
        /// <summary>Log QSO und Stop im Frontplatten-Stil: Schrift, Rand und LED grün bzw. rot.</summary>
        public static readonly Color LogText = Color.FromRgb(0x7E, 0xE7, 0x87), LogEdge = Color.FromRgb(0x2E, 0x6B, 0x3D), LogLed = Color.FromRgb(0x3F, 0xCF, 0x6B);
        public static readonly Color StopText = Color.FromRgb(0xFF, 0x8A, 0x80), StopEdge = Color.FromRgb(0x7A, 0x33, 0x30), StopLed = Color.FromRgb(0xFF, 0x5A, 0x4F);
        public static readonly Color Btn = Color.FromRgb(0x1B, 0x20, 0x29);
        public static readonly Color BtnHover = Color.FromRgb(0x24, 0x2B, 0x37);
        public static readonly Color Good = Color.FromRgb(0x4C, 0xC7, 0x6A);
        public static readonly Color GoodFill = Color.FromRgb(0x2E, 0x8B, 0x47);
        public static readonly Color Bad = Color.FromRgb(0xFF, 0x6B, 0x6B);
        public static readonly Color BadFill = Color.FromRgb(0xB3, 0x36, 0x3A);
        public static readonly Color Call = Color.FromRgb(0xFF, 0xB7, 0x4D);

        public static IBrush B(Color c) => new SolidColorBrush(c);

        /// <summary>Schrift DA6NEL Mono, im Programm eingebettet (Assets/Fonts).</summary>
        public static readonly FontFamily DaMono = new($"avares://{typeof(Ui).Assembly.GetName().Name}/Assets/Fonts#DA6NEL Mono");
        /// <summary>Dünne Variante DA6NEL Mono Light: Frequenzanzeige und UTC-Uhr im LCD-Stil.</summary>
        public static readonly FontFamily DaMonoLight = new($"avares://{typeof(Ui).Assembly.GetName().Name}/Assets/Fonts#DA6NEL Mono Light");
        /// <summary>Hintergrund der runden Felder im Kopfbereich.</summary>
        public static readonly Color Box = Color.FromRgb(0x0D, 0x11, 0x17);

        /// <summary>Fluent-Design mit eigener Akzentfarbe und eigenem Hintergrund.</summary>
        public static FluentTheme CreateFluent()
        {
            var t = new FluentTheme();
            t.Palettes[ThemeVariant.Dark] = new ColorPaletteResources
            {
                Accent = Accent,
                RegionColor = Bg,
                AltHigh = Bg,
                BaseHigh = Text,
                ChromeLow = Card,
                ChromeMediumLow = Card,
                ChromeMedium = Btn,
                ChromeHigh = FieldLine,
                ChromeAltLow = Text,
                ListLow = BtnHover,
                ListMedium = Line,
            };
            return t;
        }

        private static bool _caps;

        /// <summary>
        /// Text auf Knöpfen immer in Großbuchstaben (alle Sprachen). Schalter mit Text daneben sind keine Knöpfe; was klein bleiben
        /// soll (Textlinks, Platzhalter der Makros), kommt über <see cref="AsIs"/>.
        /// </summary>
        public static void CapsOnButtons()
        {
            if (_caps) return;
            _caps = true;
            ContentControl.ContentProperty.OverrideMetadata<Button>(new StyledPropertyMetadata<object?>(
                coerce: (o, v) => v is string t && o is not (CheckBox or RadioButton or ToggleSwitch) ? ButtonText.Caps(t) : v));
        }

        /// <summary>Knopftext unverändert lassen.</summary>
        public static TextBlock AsIs(string text) => new() { Text = text };

        /// <summary>Ressourcen, die die Vorlagen des Fluent-Designs übersteuern (Rundungen, Felder, Knöpfe, Schalter).</summary>
        public static void AddResources(IResourceDictionary r)
        {
            r["ControlCornerRadius"] = new CornerRadius(6);
            r["OverlayCornerRadius"] = new CornerRadius(8);
            // Knöpfe
            r["ButtonBackground"] = B(Btn);
            r["ButtonBackgroundPointerOver"] = B(BtnHover);
            r["ButtonBackgroundPressed"] = B(Line);
            r["ButtonBorderBrush"] = B(FieldLine);
            r["ButtonBorderBrushPointerOver"] = B(FieldLineHover);
            r["ButtonBorderBrushPressed"] = B(FieldLineHover);
            r["ButtonForeground"] = B(Text);
            r["ButtonForegroundPointerOver"] = B(Colors.White);
            r["ButtonForegroundPressed"] = B(Colors.White);
            r["ButtonBorderThemeThickness"] = new Thickness(1);
            r["RepeatButtonBackground"] = B(Btn);
            r["RepeatButtonBackgroundPointerOver"] = B(BtnHover);
            r["RepeatButtonBorderBrush"] = B(FieldLine);
            // Umschaltknöpfe (Reiter oben): gewählt = Akzentblau
            r["ToggleButtonBackground"] = B(Btn);
            r["ToggleButtonBackgroundPointerOver"] = B(BtnHover);
            r["ToggleButtonBackgroundPressed"] = B(Line);
            r["ToggleButtonBorderBrush"] = B(FieldLine);
            r["ToggleButtonBorderBrushPointerOver"] = B(FieldLineHover);
            r["ToggleButtonForeground"] = B(Text);
            r["ToggleButtonBackgroundChecked"] = B(Accent);
            r["ToggleButtonBackgroundCheckedPointerOver"] = B(AccentHover);
            r["ToggleButtonBackgroundCheckedPressed"] = B(Accent);
            r["ToggleButtonBorderBrushChecked"] = B(Accent);
            r["ToggleButtonBorderBrushCheckedPointerOver"] = B(AccentHover);
            r["ToggleButtonForegroundChecked"] = B(OnAccent);
            r["ToggleButtonForegroundCheckedPointerOver"] = B(OnAccent);
            r["ToggleButtonForegroundCheckedPressed"] = B(OnAccent);
            // Eingabefelder
            r["TextControlBackground"] = B(Field);
            r["TextControlBackgroundPointerOver"] = B(Field);
            r["TextControlBackgroundFocused"] = B(Field);
            r["TextControlBorderBrush"] = B(FieldLine);
            r["TextControlBorderBrushPointerOver"] = B(FieldLineHover);
            r["TextControlBorderBrushFocused"] = B(Accent);
            r["TextControlForeground"] = B(Text);
            r["TextControlForegroundPointerOver"] = B(Text);
            r["TextControlForegroundFocused"] = B(Colors.White);
            r["TextControlPlaceholderForeground"] = B(Muted);
            r["TextControlPlaceholderForegroundPointerOver"] = B(Muted);
            r["TextControlPlaceholderForegroundFocused"] = B(Muted);
            r["TextControlBorderThemeThickness"] = new Thickness(1);
            r["TextControlBorderThemeThicknessFocused"] = new Thickness(1);
            r["TextControlSelectionHighlightColor"] = B(Accent);
            // Auswahllisten
            r["ComboBoxBackground"] = B(Field);
            r["ComboBoxBackgroundPointerOver"] = B(Field);
            r["ComboBoxBackgroundPressed"] = B(Field);
            r["ComboBoxBorderBrush"] = B(FieldLine);
            r["ComboBoxBorderBrushPointerOver"] = B(FieldLineHover);
            r["ComboBoxBorderBrushPressed"] = B(Accent);
            r["ComboBoxForeground"] = B(Text);
            r["ComboBoxDropDownBackground"] = B(Card);
            r["ComboBoxDropDownBorderBrush"] = B(Line);
            r["ComboBoxDropDownGlyphForeground"] = B(Muted);
            r["ComboBoxItemBackgroundPointerOver"] = B(BtnHover);
            r["ComboBoxItemBackgroundSelected"] = B(Accent);
            r["ComboBoxItemBackgroundSelectedPointerOver"] = B(AccentHover);
            r["ComboBoxItemForegroundSelected"] = B(OnAccent);
            r["ComboBoxItemForegroundSelectedPointerOver"] = B(OnAccent);
            // Schalter
            r["ToggleSwitchFillOn"] = B(Accent);
            r["ToggleSwitchFillOnPointerOver"] = B(AccentHover);
            r["ToggleSwitchFillOnPressed"] = B(Accent);
            r["ToggleSwitchStrokeOn"] = B(Accent);
            r["ToggleSwitchFillOff"] = B(FieldLine);
            r["ToggleSwitchFillOffPointerOver"] = B(FieldLineHover);
            r["ToggleSwitchStrokeOff"] = B(FieldLine);
            r["ToggleSwitchStrokeOffPointerOver"] = B(FieldLineHover);
            r["ToggleSwitchKnobFillOff"] = B(Text);
            r["ToggleSwitchKnobFillOffPointerOver"] = B(Colors.White);
            r["ToggleSwitchKnobFillOn"] = B(Colors.White);
            r["ToggleSwitchKnobFillOnPointerOver"] = B(Colors.White);
            r["ToggleSwitchContentForeground"] = B(Muted);
            // Schieberegler, Fortschritt, Hinweise
            r["SliderTrackValueFill"] = B(Accent);
            r["SliderTrackValueFillPointerOver"] = B(AccentHover);
            r["SliderThumbBackground"] = B(Colors.White);
            r["SliderTrackFill"] = B(FieldLine);
            r["ToolTipBackground"] = B(Card);
            r["ToolTipBorderBrush"] = B(Line);
            r["ToolTipForeground"] = B(Text);
            r["CheckBoxCheckBackgroundFillChecked"] = B(Accent);
            r["CheckBoxCheckBackgroundStrokeChecked"] = B(Accent);
        }

        // Liniensymbole (Tabler Icons, MIT), Pfade im 24×24-Raster
        private static readonly Dictionary<string, string> Icons = new()
        {
            ["maximize"] = "M4 8v-2a2 2 0 0 1 2 -2h2 M4 16v2a2 2 0 0 0 2 2h2 M16 4h2a2 2 0 0 1 2 2v2 M16 20h2a2 2 0 0 0 2 -2v-2",
            ["download"] = "M4 17v2a2 2 0 0 0 2 2h12a2 2 0 0 0 2 -2v-2 M7 11l5 5l5 -5 M12 4l0 12",
            ["minus"] = "M5 12l14 0",
            ["pin"] = "M15 4.5l-4 4l-4 1.5l-1.5 1.5l7 7l1.5 -1.5l1.5 -4l4 -4 M9 15l-4.5 4.5 M14.5 4l5.5 5.5",
            ["info-circle"] = "M3 12a9 9 0 1 0 18 0a9 9 0 0 0 -18 0 M12 9h.01 M11 12h1v4h1",
            ["contrast"] = "M3 12a9 9 0 1 0 18 0a9 9 0 1 0 -18 0 M12 17a5 5 0 0 0 0 -10v10",
            ["alert-circle"] = "M3 12a9 9 0 1 0 18 0a9 9 0 0 0 -18 0 M12 8v4 M12 16h.01",
            ["circle-check"] = "M3 12a9 9 0 1 0 18 0a9 9 0 1 0 -18 0 M9 12l2 2l4 -4",
            ["keyboard"] = "M2 8a2 2 0 0 1 2 -2h16a2 2 0 0 1 2 2v8a2 2 0 0 1 -2 2h-16a2 2 0 0 1 -2 -2l0 -8 M6 10l0 .01 M10 10l0 .01 M14 10l0 .01 M18 10l0 .01 M6 14l0 .01 M18 14l0 .01 M10 14l4 .01",
            ["notebook"] = "M6 4h11a2 2 0 0 1 2 2v12a2 2 0 0 1 -2 2h-11a1 1 0 0 1 -1 -1v-14a1 1 0 0 1 1 -1m3 0v18 M13 8l2 0 M13 12l2 0",
            ["palette"] = "M12 21a9 9 0 0 1 0 -18c4.97 0 9 3.582 9 8c0 1.06 -.474 2.078 -1.318 2.828c-.844 .75 -1.989 1.172 -3.182 1.172h-2.5a2 2 0 0 0 -1 3.75a1.3 1.3 0 0 1 -1 2.25 M7.5 10.5a1 1 0 1 0 2 0a1 1 0 1 0 -2 0 M11.5 7.5a1 1 0 1 0 2 0a1 1 0 1 0 -2 0 M15.5 10.5a1 1 0 1 0 2 0a1 1 0 1 0 -2 0",
            ["radar-2"] = "M11 12a1 1 0 1 0 2 0a1 1 0 1 0 -2 0 M15.51 15.56a5 5 0 1 0 -3.51 1.44 M18.832 17.86a9 9 0 1 0 -6.832 3.14 M12 12v9",
            ["radio"] = "M14 3l-9.371 3.749a1 1 0 0 0 -.629 .928v11.323a1 1 0 0 0 1 1h14a1 1 0 0 0 1 -1v-11a1 1 0 0 0 -1 -1h-14.5 M4 12h16 M7 12v-2 M17 16v.01 M13 16v.01",
            ["refresh"] = "M20 11a8.1 8.1 0 0 0 -15.5 -2m-.5 -4v4h4 M4 13a8.1 8.1 0 0 0 15.5 2m.5 4v-4h-4",
            ["settings"] = "M10.325 4.317c.426 -1.756 2.924 -1.756 3.35 0a1.724 1.724 0 0 0 2.573 1.066c1.543 -.94 3.31 .826 2.37 2.37a1.724 1.724 0 0 0 1.065 2.572c1.756 .426 1.756 2.924 0 3.35a1.724 1.724 0 0 0 -1.066 2.573c.94 1.543 -.826 3.31 -2.37 2.37a1.724 1.724 0 0 0 -2.572 1.065c-.426 1.756 -2.924 1.756 -3.35 0a1.724 1.724 0 0 0 -2.573 -1.066c-1.543 .94 -3.31 -.826 -2.37 -2.37a1.724 1.724 0 0 0 -1.065 -2.572c-1.756 -.426 -1.756 -2.924 0 -3.35a1.724 1.724 0 0 0 1.066 -2.573c-.94 -1.543 .826 -3.31 2.37 -2.37c1 .608 2.296 .07 2.572 -1.065 M9 12a3 3 0 1 0 6 0a3 3 0 0 0 -6 0",
            ["tool"] = "M7 10h3v-3l-3.5 -3.5a6 6 0 0 1 8 8l6 6a2 2 0 0 1 -3 3l-6 -6a6 6 0 0 1 -8 -8l3.5 3.5",
            ["trophy"] = "M8 21h8 M12 17v4 M7 4h10 M17 4v8a5 5 0 0 1 -10 0v-8 M3 9a2 2 0 1 0 4 0a2 2 0 1 0 -4 0 M17 9a2 2 0 1 0 4 0a2 2 0 1 0 -4 0",
            ["user"] = "M8 7a4 4 0 1 0 8 0a4 4 0 0 0 -8 0 M6 21v-2a4 4 0 0 1 4 -4h4a4 4 0 0 1 4 4v2",
            ["wave-sine"] = "M21 12h-2c-.894 0 -1.662 -.857 -1.761 -2c-.296 -3.45 -.749 -6 -2.749 -6s-2.5 3.582 -2.5 8s-.5 8 -2.5 8s-2.452 -2.547 -2.749 -6c-.1 -1.147 -.867 -2 -1.763 -2h-2",
            ["x"] = "M18 6l-12 12 M6 6l12 12",
        };

        /// <summary>
        /// Tasten mit LED-Strich (Klasse „led“): oben ein kurzer Strich, der leuchtet, wenn die Funktion an ist.
        /// ToggleButton: an = gedrückt (:checked). Button: an = Klasse „on“ (siehe <see cref="SetLed"/>).
        /// Die Fläche bleibt dunkel, nur der Strich und die Schrift zeigen den Zustand.
        /// </summary>
        public static void AddStyles(Styles st)
        {
            st.Add(new Style(x => x.OfType<Button>().Class("led")) { Setters = { new Setter(TemplatedControl.TemplateProperty, LedTemplate<Button>()) } });
            st.Add(new Style(x => x.OfType<ToggleButton>().Class("led")) { Setters = { new Setter(TemplatedControl.TemplateProperty, LedTemplate<ToggleButton>()) } });
            static Selector Presenter(Selector x) => x.Template().OfType<ContentPresenter>().Name("PART_ContentPresenter");
            static Selector Led(Selector x) => x.Template().OfType<Border>().Name("PART_Led");
            // Tasten mit LED wie im Entwurf (.btn): DA6NEL Mono fett, Verlauf, Rand #353D4A
            foreach (var sel in new Func<Selector?, Selector>[] { x => x.OfType<Button>().Class("led"), x => x.OfType<ToggleButton>().Class("led") })
            {
                st.Add(new Style(x => sel(x))
                {
                    Setters =
                    {
                        new Setter(TemplatedControl.FontFamilyProperty, DaMono), new Setter(TemplatedControl.FontWeightProperty, FontWeight.Bold),
                        new Setter(TemplatedControl.BackgroundProperty, BtnFace), new Setter(TemplatedControl.BorderBrushProperty, B(BtnEdge)),
                    },
                });
                st.Add(new Style(x => Presenter(sel(x).Class(":pointerover"))) { Setters = { new Setter(ContentPresenter.BackgroundProperty, BtnFaceHover), new Setter(ContentPresenter.BorderBrushProperty, B(FieldLineHover)) } });
                // gedrückt: eingedrückt (Verlauf umgekehrt, Inhalt 1 px tiefer)
                st.Add(new Style(x => Presenter(sel(x).Class(":pressed"))) { Setters = { new Setter(ContentPresenter.BackgroundProperty, BtnFacePressed), new Setter(Visual.RenderTransformProperty, new TranslateTransform(0, 1)) } });
                // gesperrt (z. B. beim Senden): gleiche Fläche und Schrift, nur abgedunkelt
                st.Add(new Style(x => Presenter(sel(x).Class(":disabled"))) { Setters = { new Setter(ContentPresenter.BackgroundProperty, BtnFace), new Setter(ContentPresenter.BorderBrushProperty, B(BtnEdge)) } });
                st.Add(new Style(x => sel(x).Class(":disabled")) { Setters = { new Setter(Visual.OpacityProperty, 0.6) } });
            }
            // gedrückter Umschalter mit LED: dunkle Fläche statt Bernstein-Füllung
            st.Add(new Style(x => Presenter(x.OfType<ToggleButton>().Class("led").Class(":checked")))
            {
                Setters = { new Setter(ContentPresenter.BackgroundProperty, BtnFace), new Setter(ContentPresenter.BorderBrushProperty, B(BtnEdge)), new Setter(ContentPresenter.ForegroundProperty, B(Colors.White)) },
            });
            st.Add(new Style(x => Presenter(x.OfType<ToggleButton>().Class("led").Class(":checked").Class(":pointerover")))
            {
                Setters = { new Setter(ContentPresenter.BackgroundProperty, BtnFaceHover), new Setter(ContentPresenter.BorderBrushProperty, B(FieldLineHover)), new Setter(ContentPresenter.ForegroundProperty, B(Colors.White)) },
            });
            // LED aus: als Stil, nicht als lokaler Wert, sonst kommt der Stil für „an“ nicht durch
            st.Add(new Style(x => Led(x.OfType<Button>().Class("led"))) { Setters = { new Setter(Border.BackgroundProperty, B(LedOff)) } });
            st.Add(new Style(x => Led(x.OfType<ToggleButton>().Class("led"))) { Setters = { new Setter(Border.BackgroundProperty, B(LedOff)) } });
            var glow = new BoxShadows(new BoxShadow { Blur = 6, Color = LedOn }, new[] { new BoxShadow { Blur = 2, Color = LedOn } });
            foreach (var on in new Func<Selector?, Selector>[] { x => x.OfType<ToggleButton>().Class("led").Class(":checked"), x => x.OfType<Button>().Class("led").Class("on") })
                st.Add(new Style(x => Led(on(x))) { Setters = { new Setter(Border.BackgroundProperty, B(LedOn)), new Setter(Border.BoxShadowProperty, glow) } });
            // Log QSO (grün) und Stop (rot): Rand leicht getönt, LED in eigener Farbe (Entwurf 37, Variante B)
            foreach (var (cls, edge, led) in new[] { ("green", LogEdge, LogLed), ("red", StopEdge, StopLed) })
            {
                st.Add(new Style(x => x.OfType<Button>().Class("led").Class(cls)) { Setters = { new Setter(TemplatedControl.BorderBrushProperty, B(edge)) } });
                var g = new BoxShadows(new BoxShadow { Blur = 6, Color = led }, new[] { new BoxShadow { Blur = 2, Color = led } });
                st.Add(new Style(x => Led(x.OfType<Button>().Class("led").Class(cls).Class("on"))) { Setters = { new Setter(Border.BackgroundProperty, B(led)), new Setter(Border.BoxShadowProperty, g) } });
            }
        }

        private static FuncControlTemplate<T> LedTemplate<T>() where T : ContentControl => new((_, ns) =>
        {
            var cp = new ContentPresenter
            {
                Name = "PART_ContentPresenter",
                [~ContentPresenter.BackgroundProperty] = new TemplateBinding(TemplatedControl.BackgroundProperty),
                [~ContentPresenter.BorderBrushProperty] = new TemplateBinding(TemplatedControl.BorderBrushProperty),
                [~ContentPresenter.BorderThicknessProperty] = new TemplateBinding(TemplatedControl.BorderThicknessProperty),
                [~ContentPresenter.CornerRadiusProperty] = new TemplateBinding(TemplatedControl.CornerRadiusProperty),
                [~ContentPresenter.ContentProperty] = new TemplateBinding(ContentControl.ContentProperty),
                [~ContentPresenter.ContentTemplateProperty] = new TemplateBinding(ContentControl.ContentTemplateProperty),
                [~ContentPresenter.PaddingProperty] = new TemplateBinding(TemplatedControl.PaddingProperty),
                [~ContentPresenter.HorizontalContentAlignmentProperty] = new TemplateBinding(ContentControl.HorizontalContentAlignmentProperty),
                [~ContentPresenter.VerticalContentAlignmentProperty] = new TemplateBinding(ContentControl.VerticalContentAlignmentProperty),
            }.RegisterInNameScope(ns);
            var led = new Border
            {
                Name = "PART_Led", Width = 22, Height = 3, CornerRadius = new CornerRadius(2),
                HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top,
                Margin = new Thickness(0, 4, 0, 0), IsHitTestVisible = false,
            }.RegisterInNameScope(ns);
            // 3D: Schlagschatten 3 px tiefer, heller Glanzstrich oben innen, dunkle Kante unten innen
            var shadow = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(0x90, 0, 0, 0)), Margin = new Thickness(1, 2, 1, -2), IsHitTestVisible = false,
                [~Border.CornerRadiusProperty] = new TemplateBinding(TemplatedControl.CornerRadiusProperty),
            };
            var gloss = new Border
            {
                // Glanz und Kante enden vor der Rundung (Radius 6 px), damit oben und unten die Ecken gleich rund wirken
                Height = 1, Margin = new Thickness(7, 1, 7, 0), VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top, IsHitTestVisible = false,
                Background = new SolidColorBrush(Color.FromArgb(0x22, 0xFF, 0xFF, 0xFF)),
            };
            var lower = new Border
            {
                Height = 1, Margin = new Thickness(7, 0, 7, 1), VerticalAlignment = Avalonia.Layout.VerticalAlignment.Bottom, IsHitTestVisible = false,
                Background = new SolidColorBrush(Color.FromArgb(0x50, 0, 0, 0)),
            };
            return new Panel { Children = { shadow, cp, gloss, lower, led } };
        });

        /// <summary>LED einer normalen Taste (Klasse „led“) an- oder ausschalten.</summary>
        public static void SetLed(Button b, bool on) => b.Classes.Set("on", on);

        /// <summary>Gesperrte, gravierte Beschriftung (Gruppentitel wie auf einer Frontplatte).</summary>
        public static T Engraved<T>(T t, double spacing = 3.2) where T : TextBlock
        {
            t.FontSize = 9.5; t.FontWeight = FontWeight.SemiBold; t.LetterSpacing = spacing; t.Foreground = B(Engrave);
            return t;
        }

        /// <summary>
        /// Gruppe mit graviertem Titel: der Titel sitzt auf der oberen Rahmenlinie von <paramref name="box"/> und
        /// unterbricht sie (<paramref name="behind"/> = Hintergrund hinter der Einfassung).
        /// </summary>
        public static Panel Titled(TextBlock title, Border box, IBrush behind)
        {
            box.Margin = new Thickness(box.Margin.Left, box.Margin.Top + 7, box.Margin.Right, box.Margin.Bottom);
            Engraved(title);
            title.Background = behind; title.Padding = new Thickness(5, 0, 2, 0); title.Margin = new Thickness(14, 0, 0, 0);
            title.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left; title.VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top;
            title.IsHitTestVisible = false;
            return new Panel { Children = { box, title } };
        }

        public static Panel Titled(string title, Border box, IBrush behind) => Titled(new TextBlock { Text = title }, box, behind);

        /// <summary>Ein Liniensymbol in der gewünschten Größe und Farbe.</summary>
        public static Control Icon(string name, double size = 16, IBrush? brush = null) => Icon(name, size, brush, out _);

        /// <summary>Wie <see cref="Icon(string, double, IBrush?)"/>; <paramref name="path"/> erlaubt, die Farbe später zu ändern.</summary>
        public static Control Icon(string name, double size, IBrush? brush, out Path path)
        {
            var c = new Canvas { Width = 24, Height = 24 };
            path = new Path { Data = Geometry.Parse(Icons.TryGetValue(name, out var d) ? d : "M0 0"), Stroke = brush ?? B(Text), StrokeThickness = 2, StrokeLineCap = PenLineCap.Round, StrokeJoin = PenLineJoin.Round };
            c.Children.Add(path);
            return new Viewbox { Width = size, Height = size, Child = c, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center };
        }
    }
}
