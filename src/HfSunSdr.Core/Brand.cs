// HF-Sun-SDR — decodificatore e keyer CW per SunSDR2 DX via TCI
// Copyright (C) 2026 IZ0JNY
// SPDX-License-Identifier: GPL-3.0-or-later

namespace HfSunSdr
{
    /// <summary>
    /// Nome dell'edizione: CWKey (normale, prima si chiamava SunKey) o SunKeyMB1 (per il PC interno dell'Expert Electronics MB1),
    /// scelto alla compilazione con «-p:Edition=MB1». Tutto ciò che porta il nome del programma passa da qui.
    /// </summary>
    public static class Brand
    {
#if MB1
        public const string Name = "SunKeyMB1";
        public const bool IsMB1 = true;
        /// <summary>Le release di SunKeyMB1 hanno tag «mb1-v0.5.6», così non si mescolano a quelle di SunKey.</summary>
        public const string TagPrefix = "mb1-v";
        /// <summary>Impostazioni in %APPDATA%: cartella propria, SunKey e SunKeyMB1 possono stare sullo stesso PC.</summary>
        public const string SettingsFolder = "SunKeyMB1";
        public const string AdiFile = "sunkeymb1.adi";
#else
        public const string Name = "CWKey";
        public const bool IsMB1 = false;
        public const string TagPrefix = "v";
        /// <summary>Stessa cartella delle impostazioni di SunKey: chi aggiorna ritrova tutto.</summary>
        public const string SettingsFolder = "HF-Sun-SDR";
        public const string AdiFile = "cwkey.adi";
#endif
        /// <summary>Weiterentwicklung dieser Fassung (FT-991A, QRZ.com, Club Log, deutsche Oberfläche): DA6NEL, 2026.</summary>
        public const string Editor = "DA6NEL";
        public const string Edition = "FT-991A Edition";
        /// <summary>Cartella in Documenti (registrazioni, log ADIF, MASTER.SCP scaricato).</summary>
        public const string DocsFolder = Name;
        /// <summary>Edizione con release proprie (tag con prefisso), che non sono la «latest» del repository.</summary>
        public const bool IsSideEdition = IsMB1;

        /// <summary>
        /// Neuer Decoder-Motor aus CWK 1.4 (Ivan IZ0JNY): QRN-Bereinigung vor DeepCW und Rufzeichen-Nachlesen.
        /// OLD_ENGINE nur für Vergleichsprüfungen.
        /// </summary>
#if OLD_ENGINE
        public const bool NewEngine = false;
#else
        public const bool NewEngine = true;
#endif

        /// <summary>La radio scelta nelle impostazioni è un FlexRadio (API SmartSDR) invece di un SunSDR (TCI).</summary>
        public static volatile bool Flex;
        /// <summary>Die gewählte Radio ist ein Yaesu FT-991A (CAT direkt oder über rigctld).</summary>
        public static volatile bool Yaesu;
        /// <summary>Bei Yaesu: Verbindung über rigctld statt direkt über die COM-Schnittstelle.</summary>
        public static volatile bool Rigctld;
        /// <summary>Bei Yaesu: Verbindungsart „Nur Audio“ (kein CAT, kein Senden).</summary>
        public static volatile bool AudioOnly;
        /// <summary>Il programma della radio su cui vanno gli spot: ExpertSDR3 o SmartSDR.</summary>
        public static string RadioApp => Yaesu ? (AudioOnly ? "Audio" : Rigctld ? "rigctld" : "FT-991A") : Flex ? "SmartSDR" : "ExpertSDR3";
        /// <summary>Il collegamento con la radio: TCI o l'API di SmartSDR.</summary>
        public static string Link => Yaesu ? (AudioOnly ? "AUDIO" : Rigctld ? "rigctld" : "CAT") : Flex ? "SmartSDR" : "TCI";
    }
}
