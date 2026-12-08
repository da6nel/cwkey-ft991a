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
        public static string Code => German ? "de" : English ? "en" : "it";

        /// <summary>Il testo nella lingua scelta.</summary>
        public static string T(string it, string en, string? de = null) => German ? (de ?? en) : English ? en : it;

        /// <summary>Imposta la lingua: «it», «en» o vuoto (installer, poi sistema).</summary>
        public static void Init(string? setting)
        {
            string code = (setting ?? "").Trim().ToLowerInvariant();
            if (code is not ("it" or "en" or "de")) code = FromInstaller() ?? FromSystem();
            German = code == "de";
            English = code == "en" || German;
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
                    if (l is "it" or "en" or "de") return l;
                }
            }
            catch { }
            return null;
        }

        [DllImport("kernel32.dll")]
        private static extern ushort GetUserDefaultUILanguage();

        /// <summary>Lingua del sistema: italiano se è italiano, altrimenti inglese.</summary>
        public static string FromSystem()
        {
            try
            {
                if (OperatingSystem.IsWindows()) return (GetUserDefaultUILanguage() & 0x3FF) switch { 0x10 => "it", 0x07 => "de", _ => "en" };
                string env = Environment.GetEnvironmentVariable("LC_ALL") ?? Environment.GetEnvironmentVariable("LC_MESSAGES") ?? Environment.GetEnvironmentVariable("LANG") ?? "";
                if (env.Length >= 2 && !env.StartsWith("C", StringComparison.Ordinal) && !env.StartsWith("POSIX", StringComparison.Ordinal))
                    return env.StartsWith("it", StringComparison.OrdinalIgnoreCase) ? "it" : env.StartsWith("de", StringComparison.OrdinalIgnoreCase) ? "de" : "en";
                if (OperatingSystem.IsMacOS())
                {
                    var p = Process.Start(new ProcessStartInfo("defaults", "read -g AppleLocale") { RedirectStandardOutput = true, UseShellExecute = false });
                    string o = p?.StandardOutput.ReadToEnd() ?? "";
                    p?.WaitForExit(2000);
                    if (o.Trim().Length >= 2) return o.Trim().StartsWith("it", StringComparison.OrdinalIgnoreCase) ? "it" : o.Trim().StartsWith("de", StringComparison.OrdinalIgnoreCase) ? "de" : "en";
                }
            }
            catch { }
            return "it";
        }
    }
}
