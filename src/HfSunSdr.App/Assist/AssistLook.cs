// QSO-Assistent (DA6NEL) — Anpassung an das Programm: Farben, Schrift und Knopftexte
// SPDX-License-Identifier: GPL-3.0-or-later
//
// Einzige Datei des Assistenten, die je Programm anders ist. Im RTTY-Programm verweist sie auf dessen eigene Ui-Klasse;
// QsoAssistant.cs und QsoFacts.cs bleiben dort unverändert. Außerdem nötig: Lang.T(italienisch, englisch, deutsch, französisch).

global using Lang = HfSunSdr.Lang;

using Avalonia.Controls;
using Avalonia.Media;
using HfSunSdr.App;

namespace QsoAssist
{
    internal static class AssistLook
    {
        public static FontFamily Mono => Ui.DaMono;
        public static readonly IBrush Text = Ui.B(Ui.Text), Muted = Ui.B(Ui.Muted), Label = Ui.B(Ui.Engrave), Card = Ui.B(Ui.Card), Line = Ui.B(Ui.Line),
            Field = Ui.B(Ui.Field), FieldLine = Ui.B(Ui.FieldLine), Btn = Ui.B(Ui.Btn), Accent = Ui.B(Ui.Accent), AccentText = Ui.B(Ui.AccentText),
            AccentHover = Ui.B(Ui.AccentHover), OnAccent = Ui.B(Ui.OnAccent), Good = Ui.B(Ui.Good), BadFill = Ui.B(Ui.BadFill), Log = Ui.B(Ui.LogLed);

        /// <summary>Überschrift im Stil des Programms.</summary>
        public static TextBlock Title(TextBlock t) => Ui.Engraved(t);
        /// <summary>Knopftext, der klein bleiben soll (Textlinks).</summary>
        public static object Plain(string text) => Ui.AsIs(text);
    }
}
