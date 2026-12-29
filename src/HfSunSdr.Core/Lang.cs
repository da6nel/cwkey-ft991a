// HF-Sun-SDR — decodificatore e keyer CW per SunSDR2 DX via TCI
// Copyright (C) 2026 IZ0JNY
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

namespace HfSunSdr
{
    /// <summary>
    /// Lingua dell'interfaccia: italiano o inglese. Si sceglie in ⚙, con l'installer di Windows (file «language.ini»
    /// accanto al programma) o, se nessuno dei due la indica, dalla lingua del sistema.
    /// </summary>
    public static class Lang
    {
        public static bool English { get; set; }
        /// <summary>Deutsch (Texte mit drittem Argument; fehlt es, gilt Englisch).</summary>
        public static bool German { get; set; }
        /// <summary>Français (Texte mit viertem Argument; fehlt es, gilt Englisch).</summary>
        public static bool French { get; set; }
        public static string Code => German ? "de" : French ? "fr" : English ? "en" : "it";

        /// <summary>Il testo nella lingua scelta.</summary>
        public static string T(string it, string en, string? de = null, string? fr = null) => German ? (de ?? en) : French ? (fr ?? en) : English ? en : it;

        /// <summary>Imposta la lingua: «it», «en» o vuoto (installer, poi sistema).</summary>
        public static void Init(string? setting)
        {
            string code = (setting ?? "").Trim().ToLowerInvariant();
            if (code is not ("it" or "en" or "de" or "fr")) code = FromInstaller() ?? FromSystem();
            German = code == "de";
            French = code == "fr";
            English = code == "en" || German || French;
        }

        /// <summary>language.ini scritto dall'installer accanto all'eseguibile: una riga «it» o «en» (anche «language=en»).</summary>
        public static string? FromInstaller()
        {
            try
            {
                string f = Path.Combine(AppContext.BaseDirectory, "language.ini");
                if (!File.Exists(f)) return null;
                foreach (var raw in File.ReadAllLines(f))
                {
                    string l = raw.Trim().ToLowerInvariant();
                    int eq = l.IndexOf('=');
                    if (eq >= 0) l = l[(eq + 1)..].Trim();
                    if (l is "it" or "en" or "de" or "fr") return l;
                }
            }
            catch { }
            return null;
        }

        [DllImport("kernel32.dll")]
        private static extern ushort GetUserDefaultUILanguage();

        /// <summary>Sprache aus einer Kennung wie «fr_FR.UTF-8» oder «de_DE»; alles andere ist Englisch.</summary>
        public static string FromLocale(string locale)
        {
            foreach (var c in new[] { "it", "de", "fr" })
                if (locale.StartsWith(c, StringComparison.OrdinalIgnoreCase)) return c;
            return "en";
        }

        /// <summary>Lingua del sistema: italiano, tedesco o francese, altrimenti inglese.</summary>
        public static string FromSystem()
        {
            try
            {
                if (OperatingSystem.IsWindows()) return (GetUserDefaultUILanguage() & 0x3FF) switch { 0x10 => "it", 0x07 => "de", 0x0C => "fr", _ => "en" };
                string env = Environment.GetEnvironmentVariable("LC_ALL") ?? Environment.GetEnvironmentVariable("LC_MESSAGES") ?? Environment.GetEnvironmentVariable("LANG") ?? "";
                if (env.Length >= 2 && !env.StartsWith("C", StringComparison.Ordinal) && !env.StartsWith("POSIX", StringComparison.Ordinal))
                    return FromLocale(env);
                if (OperatingSystem.IsMacOS())
                {
                    var p = Process.Start(new ProcessStartInfo("defaults", "read -g AppleLocale") { RedirectStandardOutput = true, UseShellExecute = false });
                    string o = p?.StandardOutput.ReadToEnd() ?? "";
                    p?.WaitForExit(2000);
                    if (o.Trim().Length >= 2) return FromLocale(o.Trim());
                }
            }
            catch { }
            return "it";
        }
    }
}
