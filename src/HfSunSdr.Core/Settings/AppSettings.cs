// HF-Sun-SDR — decodificatore e keyer CW per SunSDR2 DX via TCI
// Copyright (C) 2026 IZ0JNY
// Macro e variabili derivate da IP-TRX-CTRL (Core/AppSettings.cs), Copyright (C) 2026 Costantino Cerrotta IC8TEM
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace HfSunSdr.Settings
{
    public sealed class CwMacro
    {
        public string Name { get; set; } = "";
        public string Text { get; set; } = "";
    }

    /// <summary>Impostazioni salvate in settings.json nella cartella dei dati (Windows: %APPDATA%\HF-Sun-SDR).</summary>
    public sealed class AppSettings
    {
        /// <summary>Radio: «sunsdr» (ExpertSDR3 via TCI) o «flex» (FlexRadio serie 6000/8000 via API SmartSDR).</summary>
        public string Radio { get; set; } = "sunsdr";
        public bool IsFlex => string.Equals(Radio, "flex", StringComparison.OrdinalIgnoreCase);
        /// <summary>Yaesu FT-991A (CAT direkt über COM oder über rigctld, Audio vom USB Audio CODEC).</summary>
        public bool IsYaesu => string.Equals(Radio, "ft991", StringComparison.OrdinalIgnoreCase);

        /// <summary>FT-991A: 0 = CAT direkt über die COM-Schnittstelle, 1 = über Hamlib rigctld, 2 = Nur Audio (kein CAT, kein Senden).</summary>
        public int YaesuLink { get; set; }
        /// <summary>Nur Audio: RadioInfo von N1MM Logger+ per UDP mitlesen (Frequenz, Mode, sendet gerade).</summary>
        public bool N1mmUdp { get; set; }
        /// <summary>UDP-Port der N1MM-Rundsendung (Standard 12060).</summary>
        public int N1mmPort { get; set; } = 12060;
        /// <summary>Verbindungsart „Nur Audio“: CWKey dekodiert nur mit.</summary>
        [System.Text.Json.Serialization.JsonIgnore] public bool AudioOnly => IsYaesu && YaesuLink == 2;
        /// <summary>FT-991A: COM-Schnittstelle für CAT («Enhanced COM Port») und Baudrate (Menü 031 CAT RATE).</summary>
        public string YaesuCatPort { get; set; } = "COM5";
        public int YaesuBaud { get; set; } = 38400;
        /// <summary>rigctld: Adresse und Port (Standard 127.0.0.1:4532).</summary>
        public string RigctldHost { get; set; } = "127.0.0.1";
        public int RigctldPort { get; set; } = 4532;
        /// <summary>CW: 0 = Keyer des Geräts per CAT (Textspeicher / send_morse), 1 = DTR, 2 = RTS auf <see cref="YaesuKeyPort"/>, 3 = Ton über die Soundkarte (DATA).</summary>
        public int YaesuKeying { get; set; }
        /// <summary>Zweite COM-Schnittstelle («Standard COM Port») für DTR/RTS-Tastung.</summary>
        public string YaesuKeyPort { get; set; } = "";
        /// <summary>Textspeicher 1…5, den das Programm bei CAT direkt überschreibt.</summary>
        public int YaesuMemory { get; set; } = 5;
        /// <summary>Aufnahmegerät (Teil des Namens), beim FT-991A «USB Audio CODEC».</summary>
        public string YaesuAudio { get; set; } = "USB Audio CODEC";
        /// <summary>Menü 059 CW FREQ DISPLAY = DIRECT FREQ (Anzeige ohne Pitch-Versatz).</summary>
        public bool YaesuCwDirectFreq { get; set; }
        /// <summary>Beim Verbinden und vor dem Senden auf CW stellen: 0 = nein, 1 = CW-U, 2 = CW-L.</summary>
        public int YaesuAutoCw { get; set; } = 2;
        /// <summary>Ton-CW: Wiedergabegerät (Teil des Namens), Pegel in Prozent, Flankenzeit in ms.</summary>
        public string YaesuAudioOut { get; set; } = "USB Audio CODEC";
        public int YaesuToneLevel { get; set; } = 50;
        public int YaesuEdgeMs { get; set; } = 5;

        /// <summary>QRZ.com: jedes geloggte QSO ins Logbuch hochladen (Logbook-API, braucht ein XML-Abo).</summary>
        public bool QrzOn { get; set; }
        /// <summary>API-Schlüssel des QRZ.com-Logbuchs (Logbook › Settings).</summary>
        public string QrzApiKey { get; set; } = "";

        /// <summary>Nach dem Loggen eine Leiste mit dem Ergebnis der Uploads zeigen.</summary>
        public bool LogInfoOn { get; set; } = true;
        /// <summary>Rufzeichen über den XML-Dienst von QRZ.com nachschlagen (Name, QTH, Locator).</summary>
        public bool QrzLookupOn { get; set; }
        public string QrzUser { get; set; } = "";
        public string QrzPassword { get; set; } = "";
        /// <summary>Eigener Maidenhead-Locator für Entfernung und Richtung im QSO-Assistenten.</summary>
        public string MyLocator { get; set; } = "";
        /// <summary>QSO-Assistent rechts neben dem dekodierten Text.</summary>
        public bool QsoAssistOn { get; set; } = true;
        /// <summary>Schwebende Hinweise beim Überfahren mit der Maus.</summary>
        public bool TooltipsOn { get; set; } = true;
        /// <summary>Senden abbrechen, wenn das SWR darüber liegt (0 = nie).</summary>
        public double SwrLimit { get; set; } = 2.0;
        /// <summary>Letzte Frequenz je Band für die Bandauswahl („40 m“ → Hz).</summary>
        public Dictionary<string, long> BandFreqs { get; set; } = new();
        /// <summary>Filterbreite (Hz) und Sendeleistung (W) je Band, beim Bandwechsel wiederhergestellt (0.9.7).</summary>
        public Dictionary<string, int> BandFilter { get; set; } = new();
        public Dictionary<string, int> BandPower { get; set; } = new();
        /// <summary>RF GAIN (0–255) je Band (0.9.8).</summary>
        public Dictionary<string, int> BandRfGain { get; set; } = new();
        /// <summary>Zeugnisklasse für den Lizenzwächter: "A", "E", "N" oder leer (nicht gewählt, nichts wird geprüft).</summary>
        public string LicenseClass { get; set; } = "";
        /// <summary>Außerhalb der Freigabe: 0 = nur anzeigen, 1 = warnen (Senden auf Nachfrage), 2 = Senden sperren.</summary>
        public int LicenseMode { get; set; } = 2;
        /// <summary>Beim Bandwechsel die Leistung auf das für die Klasse Erlaubte begrenzen.</summary>
        public bool LicenseLimitPower { get; set; } = true;
        /// <summary>Geräteleiste unter den Kopffeldern (Filter, NB, DNR, Notch, ATT, IPO, Leistung, TUNE).</summary>
        public bool RigBarOn { get; set; } = true;
        /// <summary>Aussehen des S-Meters: 0 = Standard (Nacht-Glas), 1 = Zeiger (hinterleuchtet), 2 = LCD-Segmente. Gilt nach einem Neustart.</summary>
        public int MeterLook { get; set; }
        /// <summary>Stil der Frequenzanzeige: 0 = Nacht-Glas, 1 = Bernstein-LCD, 2 = Bernstein-VFD, 3 = Hell-LCD. Gilt nach einem Neustart.</summary>
        public int FreqLook { get; set; }
        /// <summary>HRDLog.net: jedes QSO sofort hochladen (Rufzeichen des Logbuchs und Upload-Code aus dem Profil).</summary>
        public bool HrdLogOn { get; set; }
        public string HrdLogCall { get; set; } = "";
        public string HrdLogCode { get; set; } = "";
        /// <summary>Beim Beenden eine Sicherung anlegen (Dokumente › CWKey › Sicherungen, die letzten 10).</summary>
        public bool AutoBackup { get; set; } = true;
        /// <summary>Alle FT-991A-Einstellungen in einer Zeichenkette: ändert sie sich, wird neu verbunden.</summary>
        public string YaesuSignature() => string.Join("|", YaesuLink, N1mmUdp, N1mmPort, YaesuCatPort, YaesuBaud, RigctldHost, RigctldPort, YaesuKeying, YaesuKeyPort, YaesuMemory, YaesuAudio, YaesuCwDirectFreq, YaesuAutoCw, YaesuAudioOut, YaesuToneLevel, YaesuEdgeMs);

        public string TciHost { get; set; } = "127.0.0.1";
        public int TciPort { get; set; } = 40001;
        public int Receiver { get; set; }

        /// <summary>FlexRadio: indirizzo della radio (vuoto = trovata in rete) e porta dell'API (4992).</summary>
        public string FlexHost { get; set; } = "";
        public int FlexPort { get; set; } = 4992;
        /// <summary>FlexRadio: slice seguita, 0 = quella di trasmissione, 1…8 = A…H.</summary>
        public int FlexSlice { get; set; }
        /// <summary>FlexRadio: canale DAX per l'audio del decodificatore (1…8) e per l'IQ dello skimmer (1…4).</summary>
        public int DaxChannel { get; set; } = 1;

        public double PitchHz { get; set; } = 600;
        public double FilterHz { get; set; } = 100;
        public double Threshold { get; set; } = 0.45;
        public bool AutoTrack { get; set; } = true;
        /// <summary>Decodifica con la rete neurale DeepCW (se no, il decodificatore classico).</summary>
        public bool UseDeep { get; set; } = true;
        /// <summary>Segnali dello skimmer decodificati anche con DeepCW (i più forti).</summary>
        public int SkimmerDeepChannels { get; set; } = 48;
        /// <summary>Pitch preso dalla radio (filtro di ricezione).</summary>
        public bool AutoPitch { get; set; } = true;
        /// <summary>Autocentratura: la radio si sposta perché il segnale decodificato cada sul pitch.</summary>
        public bool AutoCenter { get; set; }
        /// <summary>Secondi visibili nella cascata (rotella del mouse sulla cascata).</summary>
        public double WaterfallSeconds { get; set; } = 10;
        /// <summary>File del database dei nominativi (SCP.DB di SQLite o MASTER.SCP di testo); vuoto = cerca da solo.</summary>
        public string ScpPath { get; set; } = "";
        /// <summary>0 = velocità di ricezione automatica.</summary>
        public int FixedRxWpm { get; set; }
        public double Intensity { get; set; } = 50;
        /// <summary>Bianco dei segnali forti nella cascata (0 = niente bianco, i picchi restano verdi; 100 = fino al bianco).</summary>
        public double WaterfallWhite { get; set; } = 40;
        /// <summary>Altezza della cascata in punti (si trascina il bordo sotto la cascata).</summary>
        public double WaterfallHeight { get; set; } = 122;
        /// <summary>Ingrandimento dell'interfaccia (1 = 100 %); 0 = automatico secondo lo schermo.</summary>
        public double UiScale { get; set; }
        /// <summary>Frequenza del flusso IQ per lo skimmer: 48000, 96000 o 192000.</summary>
        public int IqRate { get; set; } = 96000;
        public double SkimmerDetectDb { get; set; } = 5;
        /// <summary>Versione delle impostazioni salvate (per aggiornare i valori predefiniti cambiati).</summary>
        public int SettingsVersion { get; set; } = 6;
        public bool SkimmerMirror { get; set; }
        /// <summary>Dove si vedono i nominativi decodificati: 0 solo SunKey, 1 solo ExpertSDR3 (SPOT), 2 entrambi.</summary>
        public int SpotsWhere { get; set; } = ShowBoth;
        /// <summary>Dove si vedono l'ultimo e il penultimo 599: 0 solo SunKey, 1 solo ExpertSDR3 (SPOT rosso/arancione), 2 entrambi.</summary>
        public int Where599 { get; set; } = ShowBoth;

        // ---- CAT Kenwood su porta seriale (solo SunKeyMB1: amplificatore sulle COM del retro dell'MB1)
        /// <summary>Porta CAT accesa all'avvio.</summary>
        public bool CatEnabled { get; set; }
        /// <summary>Porta seriale del CAT (COM1…COM4 sul retro dell'MB1).</summary>
        public string CatPort { get; set; } = "COM1";
        public int CatBaud { get; set; } = 4800;
        /// <summary>Identità Kenwood restituita a ID; (019 TS-2000, 020 TS-480, 021 TS-590S, 023 TS-590SG).</summary>
        public string CatId { get; set; } = "019";
        /// <summary>Manda la frequenza da solo a ogni cambio (per chi ascolta senza chiedere), oltre a rispondere alle domande.</summary>
        public bool CatAutoSend { get; set; } = true;
        public const int ShowSunKey = 0, ShowExpert = 1, ShowBoth = 2;
        public static bool InSunKey(int where) => where != ShowExpert;
        public static bool InExpert(int where) => where != ShowSunKey;
        public bool SkimmerOn { get; set; }
        /// <summary>Server Telnet degli spot per i programmi di log (localhost).</summary>
        public bool SpotServerOn { get; set; } = true;
        public int SpotServerPort { get; set; } = 7300;
        /// <summary>Opacità dello sfondo della finestra (0,15–1): il testo resta pieno, sotto si vede ExpertSDR3.</summary>
        public double BackgroundOpacity { get; set; } = 0.85;
        public bool Topmost { get; set; } = true;
        public double WinX { get; set; } = double.NaN;
        public double WinY { get; set; } = double.NaN;
        public double WinW { get; set; } = 520;
        public double WinH { get; set; } = 380;

        public int TxWpm { get; set; } = 22;
        /// <summary>Ritardo tra PTT e primo segno CW in ms (CW_MACROS_DELAY di ExpertSDR3).</summary>
        public int PttDelayMs { get; set; } = 30;
        /// <summary>Piccolo split per i pileup (XIT): spostamento della trasmissione in Hz e se è acceso.</summary>
        public int XitHz { get; set; } = 20;
        public bool XitOn { get; set; }
        /// <summary>Spot del DX cluster (di solito il server cluster interno di Log4OM) sulla cascata e sulla striscia.</summary>
        public bool ClusterOn { get; set; } = true;
        /// <summary>Unter den Buchstaben im Wasserfall Punkt und Strich als kurze und lange Balken zeigen (0.9.8).</summary>
        public bool MorseBarsOn { get; set; } = true;
        public string ClusterHost { get; set; } = "127.0.0.1";
        public int ClusterPort { get; set; } = 7373;
        /// <summary>All'avvio controlla su GitHub se c'è una versione nuova.</summary>
        public bool CheckUpdates { get; set; } = true;
        /// <summary>Lingua dell'interfaccia: «it», «en» o vuoto (scelta dell'installer, poi lingua del sistema).</summary>
        public string Language { get; set; } = "";
        /// <summary>Pulisce lo schermo di decodifica quando il VFO cambia frequenza (spostamenti da 300 Hz in su).</summary>
        public bool ClearOnQsy { get; set; } = true;
        /// <summary>Split massimo in trasmissione (±Hz).</summary>
        public const int MaxXitHz = 50;
        /// <summary>Log QSO: manda il QSO via UDP al programma di log.</summary>
        public bool LogUdpOn { get; set; } = true;
        /// <summary>
        /// Formato dell'invio UDP: 0 = protocollo WSJT-X «Logged ADIF» (Log4OM: connessione JT_MESSAGE, come JTDX),
        /// 1 = protocollo WSJT-X «QSO Logged», 2 = ADIF in testo (Log4OM: connessione ADIF_MESSAGE).
        /// </summary>
        public int LogFormat { get; set; }
        public string LogUdpHost { get; set; } = "127.0.0.1";
        public int LogUdpPort { get; set; } = 2237;
        /// <summary>Log QSO: file .adi a cui si aggiungono i QSO; vuoto = Documenti\SunKey\sunkey.adi.</summary>
        public string LogFile { get; set; } = "";
        // ---- aspetto del testo (⚙ › Aspetto)
        /// <summary>Carattere del testo di decodifica, skimmer, macro e trasmissione; vuoto = monospazio predefinito.</summary>
        public string TextFont { get; set; } = "";
        public double DecodeFontSize { get; set; } = 15;
        public double SkimFontSize { get; set; } = 12;
        /// <summary>Skimmer «Trust» (CWK 1.4): nur sicher gelesene Zeilen (Rufzeichen oder lesbarer Text), ab Werk an.</summary>
        public bool SkimTrust { get; set; } = true;
        /// <summary>CQ-Automatik (F1): Pause zwischen den Rufen in Sekunden.</summary>
        public int CqPauseS { get; set; } = 5;
        /// <summary>CQ-Automatik: höchstens so viele Rufe.</summary>
        public int CqMaxCalls { get; set; } = 10;
        /// <summary>CQ-Automatik: höchstens so viele Minuten.</summary>
        public int CqMaxMin { get; set; } = 10;
        /// <summary>CQ-Automatik: aufhören, sobald eine Antwort dekodiert wird.</summary>
        public bool CqStopOnAnswer { get; set; } = true;
        /// <summary>CQ-Automatik auch für F1 der Ebenen 2 und 3 (z. B. CQ TEST im Contest).</summary>
        public bool CqAllBanks { get; set; }
        public double MacroFontSize { get; set; } = 11;
        /// <summary>Colore del testo decodificato (ARGB).</summary>
        public uint TextColor { get; set; } = 0xFFFFFFFF;
        /// <summary>Farbe und Größe der Zeile mit dem gesendeten Text („TX ›“) unten im Hauptfenster.</summary>
        public uint TxColor { get; set; } = 0xFFFFAA28;
        public double TxFontSize { get; set; } = 12;
        /// <summary>Colori degli spot mandati al programma della radio (ARGB): nominativi decodificati, ultimo e penultimo 599.</summary>
        public uint SpotColor { get; set; } = 0xFF22A447;
        public uint Spot599LastColor { get; set; } = 0xFFFF4040;
        public uint Spot599PrevColor { get; set; } = 0xFFFFAA28;

        public string MyCall { get; set; } = "IZ0JNY";
        public string Call { get; set; } = "";
        public string Rst { get; set; } = "599";
        public int Nr { get; set; } = 1;
        public string Name { get; set; } = "";
        public List<CwMacro> Macros { get; set; } = DefaultMacros();

        public static List<CwMacro> DefaultMacros() => new()
        {
            // Ebene 1 · Standard (F1–F8, wie ab Werk)
            new() { Name = "CQ", Text = "CQ CQ DE {MYCALL} {MYCALL} K" },
            new() { Name = "{MYCALL}", Text = "{MYCALL}" },
            new() { Name = "599", Text = "599 TU" },
            new() { Name = "73", Text = "TU 73 |SK|" },
            new() { Name = "Risposta", Text = "{CALL} DE {MYCALL} {MYCALL} K" },
            new() { Name = "Rapporto", Text = "{CALL} DE {MYCALL} TNX FER CALL UR RST {RST} {RST} = OP {NAME} = HW? {CALL} DE {MYCALL} K" },
            new() { Name = "AGN?", Text = "AGN?" },
            new() { Name = "QRZ?", Text = "QRZ? DE {MYCALL} K" },
            // Ebene 2 · Ragchew (typischer deutscher QSO-Ablauf)
            new() { Name = "Saluto", Text = "{CALL} DE {MYCALL} = {GM} DR OM {OPNAME} ES TNX FER CALL = UR RST {RST} {RST} =" },
            new() { Name = "Nome/QTH", Text = "NAME {NAME} {NAME} = QTH {QTH} = LOC {LOC} =" },
            new() { Name = "Stazione", Text = "RIG FT991A PWR 100W = ANT G5RV =" },
            new() { Name = "Meteo", Text = "WX HR CLOUDY TEMP 5C =" },
            new() { Name = "Passo", Text = "SO HW? {CALL} DE {MYCALL} KN" },
            new() { Name = "Grazie", Text = "TNX FER NICE QSO DR {OPNAME} = HPE CUAGN SN =" },
            new() { Name = "QSL", Text = "QSL OK VIA BURO = TNX =" },
            new() { Name = "Fine", Text = "73 ES GL {CALL} DE {MYCALL} |SK| E E" },
            // Ebene 3 · Contest ({EXCH} = Austausch mit laufender Nummer, DOK, Locator … aus ⚙ › Contest)
            new() { Name = "CQ TEST", Text = "CQ TEST {MYCALL} {MYCALL} TEST" },
            new() { Name = "{MYCALL}", Text = "{MYCALL}" },
            new() { Name = "Scambio", Text = "{CALL} 5NN {EXCH}" },
            new() { Name = "TU", Text = "TU {MYCALL}" },
            new() { Name = "{CALL}", Text = "{CALL}" },
            new() { Name = "NR?", Text = "NR?" },
            new() { Name = "?", Text = "?" },
            new() { Name = "Scambio 2×", Text = "{EXCH} {EXCH}" },
        };

        /// <summary>Texte der alten zweiten Ebene (Umschalt + F1–F8) bis 0.7: daran erkennt das Update eigene Änderungen.</summary>
        private static readonly string[] OldShiftTexts =
        {
            "TEST {MYCALL} {MYCALL}", "{CALL} 5NN {NR}", "TU", "R", "NR?", "CL?", "QRL?", "{CALL} DE {MYCALL} = NAME {NAME} = HW? {CALL} DE {MYCALL} KN",
        };

        /// <summary>Eigene Texte der alten zweiten Ebene, aufbewahrt beim Update auf die Makro-Ebenen (0.8).</summary>
        public List<CwMacro> LegacyShiftMacros { get; set; } = new();

        /// <summary>Nomi di partenza delle macro nella lingua scelta (quelli cambiati dall'utente restano com'erano).</summary>
        public void LocalizeMacroNames()
        {
            var names = new[]
            {
                ("Risposta", "Answer", "Antwort", "Réponse"), ("Rapporto", "Report", "Rapport", "Report"), ("Scambio", "Exchange", "Austausch", "Échange"), ("Nome/QTH", "Name/QTH", "Name/QTH", "Nom/QTH"),
                ("Saluto", "Greeting", "Begrüßung", "Salut"), ("Stazione", "Station", "Station", "Station"), ("Meteo", "Weather", "Wetter", "Météo"), ("Passo", "Over", "Übergabe", "À vous"),
                ("Grazie", "Thanks", "Danke", "Merci"), ("Fine", "End", "Ende", "Fin"), ("Scambio 2×", "Exchange 2×", "Austausch 2×", "Échange 2×"),
            };
            foreach (var m in Macros)
                foreach (var (it, en, de, fr) in names)
                    if (m.Name == it || m.Name == en || m.Name == de || m.Name == fr) m.Name = Lang.T(it, en, de, fr);
        }

        /// <summary>Makros insgesamt: drei Ebenen zu je F1–F8.</summary>
        public const int MacroCount = 24;
        public const int BankCount = 3;
        /// <summary>Gewählte Makro-Ebene: 0 Standard, 1 Ragchew, 2 Contest.</summary>
        public int MacroBank { get; set; }
        public bool ContestMode => MacroBank == 2;

        /// <summary>Eigenes QTH für {QTH}.</summary>
        public string MyQth { get; set; } = "";
        /// <summary>Name der Gegenstation für {OPNAME} (aus dem QSO-Assistenten, wird nicht gespeichert).</summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public string OpName { get; set; } = "";

        // ---- Contest (Ebene 3)
        /// <summary>Aktion mit Sonderstationen (z. B. WWA): Alarmleiste und Stationsliste.</summary>
        public bool AwardOn { get; set; } = true;
        /// <summary>Reverse Beacon Network (CW-Skimmer weltweit) als Quelle für die Aktion.</summary>
        public bool AwardRbn { get; set; } = true;
        /// <summary>Zum Ausprobieren: Alarm schon vor dem Beginn der Aktion.</summary>
        public bool AwardPreview { get; set; }
        /// <summary>Zuletzt gewählte Aktion (Dateiname in Dokumente › CWKey › Aktionen).</summary>
        public string AwardFile { get; set; } = "";
        /// <summary>DX-Alarm: eigene Wunschliste (nur optisch).</summary>
        public bool DxAlertOn { get; set; } = true;
        /// <summary>Reverse Beacon Network als Quelle für den DX-Alarm.</summary>
        public bool DxAlertRbn { get; set; } = true;
        /// <summary>Wunschliste, eine Station je Zeile: Rufzeichen (auch mit ? und *), dahinter eine Notiz.</summary>
        public string DxAlertList { get; set; } = "";
        /// <summary>Rufzeichen einfärben: neu, auf anderem Band gearbeitet, auf diesem Band gearbeitet.</summary>
        public bool WorkedColors { get; set; } = true;
        /// <summary>Vollbild (F11), gilt auch beim nächsten Start.</summary>
        public bool FullScreen { get; set; }
        public double AwardWinW { get; set; } = 720;
        public double AwardWinH { get; set; } = 560;

        public string ContestPreset { get; set; } = "darc10";
        public string ContestId { get; set; } = "DARC-10";
        public string ContestTitle { get; set; } = "DARC 10m-Contest";
        public int ContestNr { get; set; } = 1;
        /// <summary>Stellen der laufenden Nummer: 3 (001), 4 (0001) oder 0 (ohne führende Nullen).</summary>
        public int ContestDigits { get; set; } = 3;
        /// <summary>Kurzzahlen beim Senden: 0 → T, 9 → N.</summary>
        public bool ContestCut { get; set; } = true;
        public bool ExchNr { get; set; } = true;
        public bool ExchDok { get; set; } = true;
        public bool ExchLoc { get; set; }
        public bool ExchCountry { get; set; }
        public string ExchText { get; set; } = "";
        /// <summary>DOK für den Austausch; leer = „NM“ (kein DARC-Mitglied).</summary>
        public string MyDok { get; set; } = "";
        public string MyCountry { get; set; } = "DL";
        public string ContestPower { get; set; } = "LOW";
        public string ContestBand { get; set; } = "10M";
        public bool ContestAlsoNormal { get; set; }
        public bool ContestDupeWarn { get; set; } = true;
        /// <summary>ADIF-Datei des laufenden Contests (leer = neue Datei beim ersten QSO).</summary>
        public string ContestFile { get; set; } = "";
        /// <summary>Für die Cabrillo-Kopfzeilen NAME und EMAIL.</summary>
        public string ContestFullName { get; set; } = "";
        public string ContestEmail { get; set; } = "";
        /// <summary>Contest-Zeitraum in UTC, „yyyy-MM-dd HH:mm“ (leer = ohne Grenze).</summary>
        public string ContestFrom { get; set; } = "";
        public string ContestTo { get; set; } = "";

        /// <summary>Teile des Austauschs in Reihenfolge; <paramref name="cut"/> = Kurzzahlen anwenden (nur zum Senden).</summary>
        public List<string> ExchangeParts(bool cut)
        {
            var p = new List<string>();
            if (ExchNr)
            {
                string n = ContestDigits switch { 4 => ContestNr.ToString("D4"), 0 => ContestNr.ToString(), _ => ContestNr.ToString("D3") };
                if (cut && ContestCut) n = n.Replace('0', 'T').Replace('9', 'N');
                p.Add(n);
            }
            if (ExchDok) p.Add(string.IsNullOrWhiteSpace(MyDok) ? "NM" : MyDok.Trim().ToUpperInvariant());
            if (ExchLoc && MyLocator.Trim().Length >= 4) p.Add(MyLocator.Trim().ToUpperInvariant()[..4]);
            if (ExchCountry && MyCountry.Trim().Length > 0) p.Add(MyCountry.Trim().ToUpperInvariant());
            if (ExchText.Trim().Length > 0) p.Add(ExchText.Trim().ToUpperInvariant());
            return p;
        }

        /// <summary>{GM}: GM bis 11:59 UTC, GA bis 17:59, sonst GE.</summary>
        public static string Greeting(DateTime utc) => utc.Hour >= 4 && utc.Hour < 12 ? "GM" : utc.Hour >= 12 && utc.Hour < 18 ? "GA" : "GE";

        /// <summary>Ersetzt {MYCALL}, {CALL}, {RST}, {NR}, {NAME}, {OPNAME}, {QTH}, {LOC}, {GM} und {EXCH}.</summary>
        public string Expand(string text)
        {
            return (text ?? "")
                .Replace("{MYCALL}", MyCall, StringComparison.OrdinalIgnoreCase)
                .Replace("{CALL}", Call, StringComparison.OrdinalIgnoreCase)
                .Replace("{RST}", Rst, StringComparison.OrdinalIgnoreCase)
                .Replace("{NR}", Nr.ToString("D3"), StringComparison.OrdinalIgnoreCase)
                .Replace("{NAME}", Name, StringComparison.OrdinalIgnoreCase)
                .Replace("{OPNAME}", string.IsNullOrWhiteSpace(OpName) ? "OM" : OpName.Trim(), StringComparison.OrdinalIgnoreCase)
                .Replace("{QTH}", MyQth, StringComparison.OrdinalIgnoreCase)
                .Replace("{LOC}", MyLocator, StringComparison.OrdinalIgnoreCase)
                .Replace("{GM}", Greeting(DateTime.UtcNow), StringComparison.OrdinalIgnoreCase)
                .Replace("{EXCH}", string.Join(' ', ExchangeParts(cut: true)), StringComparison.OrdinalIgnoreCase)
                .ToUpperInvariant();
        }

        public static string Folder
        {
            get
            {
                string f = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData, Environment.SpecialFolderOption.Create), Brand.SettingsFolder);
                Directory.CreateDirectory(f);
                return f;
            }
        }

        // WinX e WinY valgono NaN finché la finestra non è stata chiusa una volta: senza i letterali NaN
        // il salvataggio fallirebbe (in silenzio) fino alla prima chiusura
        private static readonly JsonSerializerOptions Json = new()
        {
            WriteIndented = true,
            NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowNamedFloatingPointLiterals,
        };

        public static AppSettings Load(string? path = null)
        {
            path ??= Path.Combine(Folder, "settings.json");
            AppSettings s;
            try { s = File.Exists(path) ? JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path), Json) ?? new() : new(); }
            catch { s = new(); }
            var def = DefaultMacros();
            while (s.Macros.Count < MacroCount) s.Macros.Add(def[s.Macros.Count]);
            if (s.Macros.Count > MacroCount) s.Macros.RemoveRange(MacroCount, s.Macros.Count - MacroCount);
            if (s.SettingsVersion < 2)
            {
                // 0.2: con DeepCW lo skimmer trova e decodifica segnali più deboli (soglia da 8 a 5 dB)
                if (s.SkimmerDetectDb >= 8) s.SkimmerDetectDb = 5;
                s.SettingsVersion = 2;
            }
            if (s.SettingsVersion < 3)
            {
                // 0.3.0: in ricezione la radio non si tocca più (il decodificatore insegue la stazione da solo)
                s.AutoCenter = false;
                s.SettingsVersion = 3;
            }
            if (s.SettingsVersion < 4)
            {
                // 0.5.1: spot e 599 su SunKey e anche sul panorama di ExpertSDR3
                s.SpotsWhere = ShowBoth;
                s.Where599 = ShowBoth;
                s.SettingsVersion = 4;
            }
            if (s.SettingsVersion < 5)
            {
                // 0.8: drei Makro-Ebenen; die alte zweite Ebene (Umschalt + F1–F8) wird zu „Ragchew“,
                // eigene Texte daraus bleiben in LegacyShiftMacros erhalten
                for (int i = 0; i < 8; i++)
                {
                    var m = s.Macros[8 + i];
                    if (!string.Equals(m.Text.Trim(), OldShiftTexts[i], StringComparison.OrdinalIgnoreCase)) s.LegacyShiftMacros.Add(new CwMacro { Name = m.Name, Text = m.Text });
                    s.Macros[8 + i] = def[8 + i];
                }
                s.SettingsVersion = 5;
            }
            if (s.SettingsVersion < 6)
            {
                // 0.9.8: Punkt/Strich-Balken unter den Buchstaben brauchen 12 px; der Wasserfall selbst bleibt gleich groß
                if (s.MorseBarsOn) s.WaterfallHeight += 12;
                s.SettingsVersion = 6;
            }
            s.MacroBank = Math.Clamp(s.MacroBank, 0, BankCount - 1);
            s.ContestNr = Math.Max(1, s.ContestNr);
            s.PitchHz = Math.Clamp(s.PitchHz, 200, 1500);
            s.FilterHz = Math.Clamp(s.FilterHz, 25, 400);
            s.Threshold = Math.Clamp(s.Threshold, 0.25, 0.75);
            s.TxWpm = Math.Clamp(s.TxWpm, 5, 60);
            s.PttDelayMs = Math.Clamp(s.PttDelayMs, 0, 1000);
            s.XitHz = Math.Clamp(s.XitHz, -MaxXitHz, MaxXitHz);
            s.LogFormat = Math.Clamp(s.LogFormat, 0, 2);
            s.SpotsWhere = Math.Clamp(s.SpotsWhere, 0, 2);
            s.Where599 = Math.Clamp(s.Where599, 0, 2);
            s.BackgroundOpacity = Math.Clamp(s.BackgroundOpacity, 0.15, 1);
            s.WaterfallWhite = Math.Clamp(s.WaterfallWhite, 0, 100);
            s.WaterfallHeight = Math.Clamp(s.WaterfallHeight, 60, 600);
            if (s.UiScale != 0) s.UiScale = Math.Clamp(s.UiScale, 0.8, 3);
            if (s.IqRate is not (48000 or 96000 or 192000)) s.IqRate = 96000;
            return s;
        }

        /// <summary>Nach dem Wiederherstellen einer Sicherung: nichts mehr speichern, bis das Programm neu gestartet ist.</summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public bool Frozen { get; set; }

        public void Save(string? path = null)
        {
            if (Frozen && path == null) return;
            path ??= Path.Combine(Folder, "settings.json");
            try { File.WriteAllText(path, JsonSerializer.Serialize(this, Json)); } catch { }
        }
    }
}
