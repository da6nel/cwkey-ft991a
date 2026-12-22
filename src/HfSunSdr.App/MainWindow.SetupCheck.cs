// CWKey FT-991A Edition (DA6NEL) — „Einrichtung prüfen“, „Senden prüfen“ und „Mithören prüfen“
// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using HfSunSdr.Rig;
using HfSunSdr.Yaesu;

namespace HfSunSdr.App
{
    public partial class MainWindow
    {
        private SetupCheckView? _checkView;
        private List<CheckItem> _checkSetup = new(), _checkProbe = new();
        private bool _checkBusy;
        private System.Threading.CancellationTokenSource? _checkCancel;
        /// <summary>Während „Senden prüfen“/„Mithören prüfen“: alles, was der Decoder in der Zeit liefert.</summary>
        private StringBuilder? _probeRx;

        private static CheckItem Item(string title, Light l, string detail, string fix = "", double db = double.NaN)
            => new() { Title = title, State = l, Detail = detail, Fix = fix, LevelDb = db };

        // Das Programm läuft mit InvariantGlobalization: keine Kulturen wie de-DE laden (wirft), sondern Zeichen tauschen
        private static string Khz(long hz) => Swap((hz / 1000.0).ToString("#,0.000", CultureInfo.InvariantCulture));
        private static string Dec(double v) => v.ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ',');
        private static string Swap(string s) => s.Replace(',', '\u0001').Replace('.', ',').Replace('\u0001', '.');

        /// <summary>Prüfseite statt der Einstellungen zeigen und gleich prüfen.</summary>
        private void OpenSetupCheck()
        {
            var v = new SetupCheckView();
            _checkView = v;
            v.CloseRequested += () =>
            {
                // Schließen geht immer: laufende Prüfung abbrechen, eine laufende Probe sofort stoppen (Leistung stellt der finally-Block zurück)
                _checkCancel?.Cancel();
                if (_probeRx != null && !_s.AudioOnly) StopTx();
                _checkView = null;
                _settingsHost.Child = null; _settingsHost.IsVisible = false;
                ToggleSettings();
                (_settingsHost.Child as SettingsPanel)?.SelectPage("radio");
            };
            v.RecheckRequested += () => _ = RunSetupCheckAsync();
            v.ProbeRequested += () => { if (_s.AudioOnly) _ = RunListenCheckAsync(); else _ = RunProbeAsync(); };
            _settingsHost.Child = v;
            _settingsHost.IsVisible = true;
            _ = RunSetupCheckAsync();
        }

        private void ShowCheck()
        {
            _checkView?.Show(_checkSetup, _checkProbe);
            bool blocked = _checkBusy || _checkSetup.Any(i => i.State == Light.Bad || i.State == Light.Wait);
            if (_checkView != null)
            {
                _checkView.ProbeButton.IsEnabled = !blocked;
                _checkView.RecheckButton.IsEnabled = !_checkBusy;
            }
        }

        private static void LogChecks(string head, IEnumerable<CheckItem> items)
        {
            Engine.LogToFile($"{head}:");
            foreach (var i in items) Engine.LogToFile($"  [{i.State}] {i.Title}: {i.Detail}");
        }

        // ================================================================ Einrichtung

        private async Task RunSetupCheckAsync()
        {
            if (_checkBusy || _checkView == null) return;
            _checkBusy = true;
            _checkCancel = new System.Threading.CancellationTokenSource();
            try { await SetupCheckCoreAsync(); }
            catch (Exception ex)
            {
                Engine.LogToFile("Einrichtung prüfen: " + ex);
                foreach (var i in _checkSetup.Where(i => i.State == Light.Wait)) { i.State = Light.Warn; i.Detail = ex.Message; }
            }
            finally
            {
                _checkBusy = false;
                LogChecks("Einrichtung prüfen – Ergebnis", _checkSetup);
                ShowCheck();
            }
        }

        private async Task SetupCheckCoreAsync()
        {
            var t = _engine.Tci;
            int link = _s.YaesuLink;               // 0 CAT direkt, 1 rigctld, 2 Nur Audio
            var keying = (YaesuKeying)Math.Clamp(_s.YaesuKeying, 0, 3);
            _checkSetup = new List<CheckItem>();
            _checkProbe = new List<CheckItem>();
            string skipCat = link == 2 ? Lang.T("Solo audio: nessun CAT", "Audio only: no CAT", "Nur Audio: ohne CAT, entfällt", "Audio seul : pas de CAT")
                                       : Lang.T("tramite rigctld: lo controlla rigctld", "via rigctld: rigctld handles this", "über rigctld – darum kümmert sich rigctld", "par rigctld : c’est rigctld qui s’en charge");
            var drv = Item(Lang.T("Driver (Silicon Labs CP2105)", "Driver (Silicon Labs CP2105)", "Treiber (Silicon Labs CP2105)", "Pilote (Silicon Labs CP2105)"), Light.Wait, "");
            var port = Item(Lang.T("Porta CAT", "CAT port", "CAT-Schnittstelle", "Port CAT"), Light.Wait, "");
            var conn = Item(Lang.T("Collegamento con l'FT-991A", "Connection to the FT-991A", "Verbindung zum FT-991A", "Liaison avec le FT-991A"), Light.Wait, "");
            int memMenu = 16 + Math.Clamp(_s.YaesuMemory, 1, 5);
            var mMem = Item(link == 1 ? Lang.T("Menu 017 CW MEMORY 1", "Menu 017 CW MEMORY 1", "Menü 017 CW MEMORY 1", "Menu 017 CW MEMORY 1") : $"{Lang.T("Menu", "Menu", "Menü", "Menu")} {memMenu:000} CW MEMORY {memMenu - 16}", Light.Wait, "");
            var m059 = Item(Lang.T("Menu 059 CW FREQ DISPLAY", "Menu 059 CW FREQ DISPLAY", "Menü 059 CW FREQ DISPLAY", "Menu 059 CW FREQ DISPLAY"), Light.Wait, "");
            var m060 = Item(Lang.T("Menu 060 PC KEYING", "Menu 060 PC KEYING", "Menü 060 PC KEYING", "Menu 060 PC KEYING"), Light.Wait, "");
            var aud = Item(Lang.T("Ingresso audio", "Audio input", "Audio-Eingang", "Entrée audio"), Light.Wait, "");
            var lvl = Item(Lang.T("Livello di ricezione (3 s)", "Receive level (3 s)", "Empfangspegel (3 s gemessen)", "Niveau de réception (3 s)"), Light.Wait, "");
            var n1 = Item(Lang.T("Frequenza da N1MM", "Frequency from N1MM", "Frequenz von N1MM", "Fréquence de N1MM"), Light.Wait, "");
            _checkSetup.AddRange(link == 2 ? new[] { aud, lvl, n1 } : new[] { drv, port, conn, mMem, m059, m060, aud, lvl });
            string probeText = ProbeText();
            if (link == 2)
            {
                if (_checkView != null) _checkView.ProbeButton.Content = Lang.T("Verifica ascolto (30 s)", "Check monitoring (30 s)", "Mithören prüfen (30 s)", "Vérifier l’écoute (30 s)");
                _checkView?.SetProbeInfo(Lang.T("CWKey non trasmette in «Solo audio». Premi il tasto, poi trasmetti entro 30 s una breve prova dall'altro programma (es. N1MM): CWKey controlla se il decodificatore la legge.",
                    "CWKey never transmits in \"Audio only\". Press the button, then send a short test from the other program (e.g. N1MM) within 30 s: CWKey checks whether the decoder reads it.",
                    "In „Nur Audio“ sendet CWKey nie. Knopf drücken und dann innerhalb von 30 s im anderen Programm (z. B. N1MM) eine kurze Probe senden – CWKey prüft, ob der Decoder sie mitliest.", "CWKey n’émet jamais en mode « Audio seul ». Appuyer sur le bouton, puis envoyer un court essai depuis l’autre programme (p. ex. N1MM) dans les 30 s : CWKey vérifie si le décodeur le lit."));
            }
            else
            {
                if (_checkView != null) _checkView.ProbeButton.Content = Lang.T("Invia prova (5 W)", "Send test (5 W)", "Probe senden (5 W)", "Essai d’émission (5 W)");
                long hz = t?.FreqA ?? 0;
                _checkView?.SetProbeInfo(Lang.T($"Invia «{probeText}» con 5 W sulla frequenza impostata{(hz > 0 ? $" ({Khz(hz)} kHz)" : "")}. Prima: antenna o carico fittizio collegati e ascolta se la frequenza è libera. Il controllo licenza vale come sempre.",
                    $"Sends \"{probeText}\" at 5 W on the current frequency{(hz > 0 ? $" ({Khz(hz)} kHz)" : "")}. First: antenna or dummy load connected, and listen whether the frequency is free. The licence guard applies as always.",
                    $"Sendet „{probeText}“ mit 5 W auf der eingestellten Frequenz{(hz > 0 ? $" ({Khz(hz)} kHz)" : "")}. Vorher: Antenne oder Kunstantenne angeschlossen und kurz hören, ob die Frequenz frei ist. Der Lizenzwächter gilt wie immer.", $"Envoie « {probeText} » avec 5 W sur la fréquence actuelle{(hz > 0 ? $" ({Khz(hz)} kHz)" : "")}. Auparavant : antenne ou charge fictive branchée, et écouter si la fréquence est libre. La surveillance de licence s’applique comme toujours."));
            }
            _checkView?.SetProbeNote("");
            ShowCheck();
            Engine.LogToFile($"Einrichtung prüfen: CWKey {CreditsWindow.AppVersion}, Verbindung {(link == 0 ? "CAT direkt " + _s.YaesuCatPort + " " + _s.YaesuBaud : link == 1 ? "rigctld " + _s.RigctldHost + ":" + _s.RigctldPort : "Nur Audio")}, Senden {keying}, Audio „{_s.YaesuAudio}“");

            try
            {
                if (link != 2)
                {
                    // ---- Treiber und Schnittstelle (nur Windows kennt die Namen „Enhanced“/„Standard“)
                    var cp = Cp2105.Find();
                    if (link == 1)
                    {
                        drv.State = port.State = Light.Skip; drv.Detail = port.Detail = skipCat;
                    }
                    else if (!OperatingSystem.IsWindows())
                    {
                        drv.State = Light.Skip; drv.Detail = Lang.T("verificabile solo su Windows", "only checkable on Windows", "nur unter Windows prüfbar", "vérifiable seulement sous Windows");
                        port.State = Light.Skip; port.Detail = drv.Detail;
                    }
                    else if (cp.Count == 0)
                    {
                        drv.State = Light.Bad;
                        drv.Detail = Lang.T("Nessun «Silicon Labs Dual CP210x» trovato", "No \"Silicon Labs Dual CP210x\" found", "Kein „Silicon Labs Dual CP210x“ gefunden – Treiber fehlt oder Gerät aus", "Pas de « Silicon Labs Dual CP210x » trouvé");
                        drv.Fix = Lang.T("Radio accesa e collegata via USB? Installa il driver Yaesu «Virtual COM Port Driver», poi ricollega il cavo USB.",
                            "Radio on and connected by USB? Install the Yaesu \"Virtual COM Port Driver\", then replug the USB cable.",
                            "Gerät eingeschaltet und per USB verbunden? Yaesu-Treiber „Virtual COM Port Driver“ installieren, dann das USB-Kabel neu stecken.", "Transceiver allumé et relié en USB ? Installer le « Virtual COM Port Driver » de Yaesu, puis rebrancher le câble USB.");
                        port.State = Light.Skip; port.Detail = Lang.T("prima il driver", "driver first", "erst nach dem Treiber", "d’abord le pilote");
                    }
                    else
                    {
                        string enh = string.Join(", ", cp.Where(c => c.enhanced).Select(c => c.port));
                        string std = string.Join(", ", cp.Where(c => !c.enhanced).Select(c => c.port));
                        drv.State = Light.Ok;
                        drv.Detail = Lang.T($"Trovato: Enhanced = {enh}, Standard = {std}", $"Found: Enhanced = {enh}, Standard = {std}", $"Gefunden: Enhanced COM Port = {enh}, Standard COM Port = {std}", $"Trouvé : Enhanced = {enh}, Standard = {std}");
                        var mine = cp.FirstOrDefault(c => string.Equals(c.port, _s.YaesuCatPort, StringComparison.OrdinalIgnoreCase));
                        if (mine.port == null)
                        {
                            port.State = Light.Bad;
                            port.Detail = Lang.T($"{_s.YaesuCatPort} non appartiene all'FT-991A", $"{_s.YaesuCatPort} does not belong to the FT-991A", $"{(_s.YaesuCatPort.Length > 0 ? _s.YaesuCatPort : "Keine Schnittstelle")} gehört nicht zum FT-991A", $"{_s.YaesuCatPort} n’appartient pas au FT-991A");
                            port.Fix = Lang.T($"In ⚙ › Radio scegli {enh} (Enhanced) e salva.", $"In ⚙ › Radio choose {enh} (Enhanced) and save.", $"In ⚙ › Funkgerät als CAT-Schnittstelle {enh} (Enhanced) wählen und speichern.", $"Sous ⚙ › Radio, choisir {enh} (Enhanced) et enregistrer.");
                        }
                        else if (!mine.enhanced)
                        {
                            port.State = Light.Bad;
                            port.Detail = Lang.T($"{mine.port} è la Standard COM Port: la radio non risponde lì", $"{mine.port} is the Standard COM Port: the radio does not answer there", $"{mine.port} ist der Standard COM Port – darüber antwortet das Gerät nicht", $"{mine.port} est le Standard COM Port : le transceiver n’y répond pas");
                            port.Fix = Lang.T($"In ⚙ › Radio scegli {enh} (Enhanced) e salva.", $"In ⚙ › Radio choose {enh} (Enhanced) and save.", $"In ⚙ › Funkgerät als CAT-Schnittstelle {enh} (Enhanced) wählen und speichern.", $"Sous ⚙ › Radio, choisir {enh} (Enhanced) et enregistrer.");
                        }
                        else
                        {
                            port.State = Light.Ok;
                            port.Detail = Lang.T($"{mine.port} è la Enhanced COM Port – giusto", $"{mine.port} is the Enhanced COM Port – correct", $"{mine.port} ist der Enhanced COM Port – richtig", $"{mine.port} est le Enhanced COM Port – correct");
                        }
                    }
                    ShowCheck();

                    // ---- Verbindung: bis zu 5 s auf eine Antwort warten
                    for (int i = 0; i < 25 && t != null && !t.Ready; i++) await Task.Delay(200);
                    t = _engine.Tci;
                    if (t != null && t.Ready)
                    {
                        string id = t is Ft991Client f0 && f0.RawId.Length > 0 ? $" (ID {f0.RawId})" : "";
                        bool is991 = t.Device.Contains("991", StringComparison.Ordinal);
                        conn.State = is991 || link == 1 ? Light.Ok : Light.Warn;
                        conn.Detail = Lang.T($"La radio risponde: {t.Device}{id}, {t.Endpoint}, {Khz(t.FreqA)} kHz {t.Modulation.ToUpperInvariant()}",
                            $"Radio answers: {t.Device}{id}, {t.Endpoint}, {Khz(t.FreqA)} kHz {t.Modulation.ToUpperInvariant()}",
                            $"Gerät antwortet: {t.Device}{id}, {t.Endpoint}, {Khz(t.FreqA)} kHz {t.Modulation.ToUpperInvariant()}", $"Le transceiver répond : {t.Device}{id}, {t.Endpoint}, {Khz(t.FreqA)} kHz {t.Modulation.ToUpperInvariant()}");
                        if (!is991 && link == 0) conn.Fix = Lang.T("Non è un FT-991A: le altre verifiche valgono solo in parte.", "Not an FT-991A: the other checks only partly apply.", "Kein FT-991A erkannt – die übrigen Prüfungen gelten nur eingeschränkt.", "Ce n’est pas un FT-991A : les autres contrôles ne valent qu’en partie.");
                    }
                    else
                    {
                        conn.State = Light.Bad;
                        conn.Detail = t?.Status ?? Lang.T("non collegato", "not connected", "nicht verbunden", "non connecté");
                        conn.Fix = link == 1
                            ? Lang.T("rigctld è avviato? Es.: rigctld -m 1035 -r COM5 -s 38400. Indirizzo e porta in ⚙ › Radio.", "Is rigctld running? E.g. rigctld -m 1035 -r COM5 -s 38400. Address and port in ⚙ › Radio.", "Läuft rigctld? Zum Beispiel: rigctld -m 1035 -r COM5 -s 38400. Adresse und Port in ⚙ › Funkgerät prüfen.", "rigctld est-il lancé ? P. ex. rigctld -m 1035 -r COM5 -s 38400. Adresse et port sous ⚙ › Radio.")
                            : Lang.T($"Radio accesa? Menu 031 CAT RATE = {_s.YaesuBaud}? Un altro programma usa la porta?", $"Radio on? Menu 031 CAT RATE = {_s.YaesuBaud}? Another program holding the port?", $"Gerät eingeschaltet? Menü 031 CAT RATE = {_s.YaesuBaud}? Hält ein anderes Programm (WSJT-X, Log4OM, N1MM) die Schnittstelle offen?", $"Transceiver allumé ? Menu 031 CAT RATE = {_s.YaesuBaud} ? Un autre programme occupe-t-il le port ?");
                    }
                    ShowCheck();

                    // ---- Menüs (nur lesen)
                    if (t is Ft991Client ft && t.Ready)
                    {
                        ft.RequestMenus(memMenu, 59, 60, 31);
                        for (int i = 0; i < 15 && !(ft.Menus.ContainsKey(memMenu) && ft.Menus.ContainsKey(59) && ft.Menus.ContainsKey(60)); i++) await Task.Delay(100);
                        Engine.LogToFile("Einrichtung prüfen: Menüs " + string.Join(", ", ft.Menus.OrderBy(k => k.Key).Select(k => $"{k.Key:000}={k.Value}")));
                        EvalMemory(mMem, ft, memMenu, keying);
                        Eval059(m059, ft);
                        Eval060(m060, ft, keying);
                    }
                    else if (t != null && t.Ready && link == 1)
                    {
                        string note = Lang.T("non leggibile via rigctld – controllalo sulla radio", "not readable via rigctld – check it on the radio", "über rigctld nicht lesbar – bitte am Gerät nachsehen", "non lisible par rigctld – à vérifier sur le transceiver");
                        mMem.State = m059.State = m060.State = Light.Skip;
                        mMem.Detail = note + Lang.T(": TEXT", ": TEXT", ": muss TEXT sein", " : TEXT");
                        m059.Detail = note + (_s.YaesuCwDirectFreq ? ": DIRECT FREQ" : ": PITCH OFFSET");
                        m060.Detail = note + (keying == YaesuKeying.Dtr ? ": DTR" : keying == YaesuKeying.Rts ? ": RTS" : ": OFF");
                    }
                    else
                    {
                        mMem.State = m059.State = m060.State = Light.Skip;
                        mMem.Detail = m059.Detail = m060.Detail = Lang.T("solo dopo il collegamento", "only after connecting", "erst möglich, wenn die Verbindung steht", "seulement une fois connecté");
                    }
                    ShowCheck();
                }

                // ---- Audio-Eingang
                if (t is ClassicRadio cr && cr.AudioOpen)
                {
                    bool codec = cr.AudioDeviceName.Contains("USB Audio CODEC", StringComparison.OrdinalIgnoreCase);
                    aud.State = codec ? Light.Ok : Light.Warn;
                    aud.Detail = Lang.T($"Aperto: «{cr.AudioDeviceName}»", $"Open: \"{cr.AudioDeviceName}\"", $"„{cr.AudioDeviceName}“ ist geöffnet", $"Ouvert : « {cr.AudioDeviceName} »");
                    if (!codec) aud.Fix = Lang.T("Con l'FT-991A di solito è «USB Audio CODEC» (⚙ › Radio).", "With the FT-991A this is usually \"USB Audio CODEC\" (⚙ › Radio).", "Beim FT-991A ist das normalerweise „Mikrofon (USB Audio CODEC)“ – in ⚙ › Funkgerät wählen.", "Avec le FT-991A, c’est en général « USB Audio CODEC » (⚙ › Radio).");
                }
                else
                {
                    aud.State = Light.Bad;
                    var names = new List<string>();
                    try { names = HfSunSdr.Audio.AudioInput.InputDevices(); } catch { }
                    bool there = names.Any(n => n.Contains("USB Audio CODEC", StringComparison.OrdinalIgnoreCase));
                    string err = t is ClassicRadio c2 && c2.AudioError.Length > 0 ? " (" + c2.AudioError + ")" : "";
                    aud.Detail = Lang.T($"L'ingresso «{_s.YaesuAudio}» non si apre{err}", $"Input \"{_s.YaesuAudio}\" does not open{err}", $"Der Eingang „{_s.YaesuAudio}“ lässt sich nicht öffnen{err}", $"L’entrée « {_s.YaesuAudio} » ne s’ouvre pas{err}");
                    aud.Fix = there
                        ? Lang.T("«USB Audio CODEC» c'è: sceglilo in ⚙ › Radio e salva.", "\"USB Audio CODEC\" is there: choose it in ⚙ › Radio and save.", "„USB Audio CODEC“ ist vorhanden: in ⚙ › Funkgerät als Audio-Eingang wählen und speichern.", "« USB Audio CODEC » est présent : le choisir sous ⚙ › Radio et enregistrer.")
                        : Lang.T("«USB Audio CODEC» manca: radio accesa? Altro cavo o presa USB.", "\"USB Audio CODEC\" missing: radio on? Try another USB cable or socket.", "„USB Audio CODEC“ fehlt in Windows: Gerät eingeschaltet? Anderes USB-Kabel oder andere Buchse probieren.", "« USB Audio CODEC » manque : transceiver allumé ? Essayer un autre câble USB ou une autre prise.");
                }
                ShowCheck();

                // ---- Empfangspegel
                if (t != null && aud.State != Light.Bad && !t.Trx) await MeasureLevelAsync(t, lvl);
                else { lvl.State = Light.Skip; lvl.Detail = aud.State == Light.Bad ? Lang.T("prima l'ingresso audio", "audio input first", "erst nach dem Audio-Eingang", "d’abord l’entrée audio") : Lang.T("non durante la trasmissione", "not while transmitting", "nicht während gesendet wird", "pas pendant l’émission"); }
                ShowCheck();

                // ---- N1MM (nur Nur Audio)
                if (link == 2)
                {
                    if (t is AudioOnlyClient ao && ao.N1mmEnabled)
                    {
                        for (int i = 0; i < 25 && !ao.N1mmAlive; i++) await Task.Delay(200);
                        if (ao.N1mmAlive && ao.FreqA > 0)
                        {
                            n1.State = Light.Ok;
                            n1.Detail = Lang.T($"Ricevuto: {Khz(ao.FreqA)} kHz {ao.Modulation.ToUpperInvariant()} da N1MM (porta {_s.N1mmPort})", $"Received: {Khz(ao.FreqA)} kHz {ao.Modulation.ToUpperInvariant()} from N1MM (port {_s.N1mmPort})", $"Empfangen: {Khz(ao.FreqA)} kHz {ao.Modulation.ToUpperInvariant()} von N1MM (Port {_s.N1mmPort})", $"Reçu : {Khz(ao.FreqA)} kHz {ao.Modulation.ToUpperInvariant()} de N1MM (port {_s.N1mmPort})");
                        }
                        else
                        {
                            n1.State = Light.Warn;
                            n1.Detail = Lang.T($"Nessun dato da N1MM sulla porta {_s.N1mmPort}", $"No data from N1MM on port {_s.N1mmPort}", $"Keine Daten von N1MM auf Port {_s.N1mmPort}", $"Pas de données de N1MM sur le port {_s.N1mmPort}");
                            n1.Fix = Lang.T($"N1MM › Config › Configure Ports… › Broadcast Data: «Radio» acceso, 127.0.0.1:{_s.N1mmPort}. Poi cambia brevemente frequenza in N1MM e verifica di nuovo.",
                                $"N1MM › Config › Configure Ports… › Broadcast Data: \"Radio\" on, 127.0.0.1:{_s.N1mmPort}. Then change frequency briefly in N1MM and check again.",
                                $"In N1MM: Config › Configure Ports, Mode Control, Winkey, etc. › Broadcast Data › „Radio“ an, 127.0.0.1:{_s.N1mmPort}. Dann in N1MM kurz die Frequenz verstellen und erneut prüfen.", $"N1MM › Config › Configure Ports… › Broadcast Data : « Radio » activé, 127.0.0.1:{_s.N1mmPort}. Changer ensuite brièvement de fréquence dans N1MM et vérifier de nouveau.");
                        }
                    }
                    else
                    {
                        n1.State = Light.Skip;
                        n1.Detail = Lang.T("spento – frequenza a mano in CWKey", "off – set the frequency by hand in CWKey", "aus – Frequenz wird in CWKey von Hand eingestellt", "arrêt – régler la fréquence à la main dans CWKey");
                    }
                    _checkProbe.Add(Item(Lang.T("Ascolto", "Monitoring", "Mithören", "Écoute"), Light.Skip, Lang.T("non ancora verificato", "not checked yet", "noch nicht geprüft", "pas encore vérifié")));
                }
                else
                    _checkProbe.Add(Item(Lang.T("Prova", "Test", "Probe senden", "Essai"), Light.Skip,
                        _checkSetup.Any(i => i.State == Light.Bad) ? Lang.T("possibile dopo aver corretto i punti rossi", "possible once the red items are fixed", "erst möglich, wenn die roten Punkte behoben sind", "possible quand les points rouges sont réglés") : Lang.T("non ancora inviata", "not sent yet", "noch nicht gesendet", "pas encore envoyé")));
            }
            finally { }
        }

        private static string MenuValue(Ft991Client ft, int n, out bool known)
        {
            known = ft.Menus.TryGetValue(n, out var v);
            return v ?? "";
        }

        private static void NoAnswer(CheckItem it, int n)
        {
            it.State = Light.Warn;
            it.Detail = Lang.T($"Nessuna risposta per il menu {n:000}", $"No answer for menu {n:000}", $"Keine Antwort auf die Abfrage von Menü {n:000}", $"Pas de réponse pour le menu {n:000}");
            it.Fix = Lang.T("Controllalo sulla radio.", "Check it on the radio.", "Bitte am Gerät nachsehen.", "À vérifier sur le transceiver.");
        }

        private static void EvalMemory(CheckItem it, Ft991Client ft, int n, YaesuKeying keying)
        {
            string v = MenuValue(ft, n, out bool known);
            if (!known) { NoAnswer(it, n); return; }
            bool text = v.TrimStart('0').Length == 0;   // 0 = TEXT, 1 = MESSAGE
            if (keying != YaesuKeying.Memory)
            {
                it.State = Light.Skip;
                it.Detail = (text ? "TEXT" : "MESSAGE") + Lang.T(" – non serve: CWKey non usa il keyer della radio", " – not needed: CWKey does not use the radio keyer", " – hier nicht nötig, CWKey sendet nicht über den Keyer des Geräts", " – pas nécessaire : CWKey n’utilise pas le manipulateur du transceiver");
                return;
            }
            if (text)
            {
                it.State = Light.Ok;
                it.Detail = Lang.T($"TEXT – CWKey può scrivere il testo nella memoria {n - 16}", $"TEXT – CWKey can write the text into memory {n - 16}", $"TEXT – CWKey kann den Sendetext in Speicher {n - 16} schreiben", $"TEXT – CWKey peut écrire le texte dans la mémoire {n - 16}");
            }
            else
            {
                it.State = Light.Bad;
                it.Detail = Lang.T($"MESSAGE (valore {v}) – così non trasmette", $"MESSAGE (value {v}) – nothing gets sent like this", $"MESSAGE (Wert {v}) – so wird nicht gesendet", $"MESSAGE (valeur {v}) – ainsi, rien n’est émis");
                it.Fix = Lang.T($"Sulla radio: MENU › {n:000} › TEXT, poi «Verifica di nuovo».", $"On the radio: MENU › {n:000} › TEXT, then \"Check again\".", $"Am FT-991A: MENU › {n:000} CW MEMORY {n - 16} › TEXT, dann „Erneut prüfen“.", $"Sur le transceiver : MENU › {n:000} › TEXT, puis « Vérifier de nouveau ».");
            }
        }

        private void Eval059(CheckItem it, Ft991Client ft)
        {
            string v = MenuValue(ft, 59, out bool known);
            if (!known) { NoAnswer(it, 59); return; }
            bool direct = v.TrimStart('0').Length == 0;   // 0 = DIRECT FREQ, 1 = PITCH OFFSET
            string name = direct ? "DIRECT FREQ" : "PITCH OFFSET";
            if (direct == _s.YaesuCwDirectFreq)
            {
                it.State = Light.Ok;
                it.Detail = name + Lang.T(" – corrisponde a CWKey", " – matches CWKey", " – passt zur Einstellung in CWKey", " – correspond à CWKey");
            }
            else
            {
                it.State = Light.Warn;
                it.Detail = name + Lang.T(" – CWKey è impostato diversamente: la frequenza nel log sbaglia del pitch", " – CWKey is set differently: the logged frequency is off by the pitch", " – CWKey ist anders eingestellt: die geloggte Frequenz liegt um den Pitch daneben", " – CWKey est réglé autrement : la fréquence enregistrée est décalée du pitch");
                it.Fix = direct
                    ? Lang.T("In ⚙ › Radio attiva «Menu 059 DIRECT FREQ».", "In ⚙ › Radio switch on \"Menu 059 DIRECT FREQ\".", "In ⚙ › Funkgerät „Menü 059 DIRECT FREQ“ einschalten (oder am Gerät 059 auf PITCH OFFSET).", "Sous ⚙ › Radio, activer « Menu 059 DIRECT FREQ ».")
                    : Lang.T("In ⚙ › Radio spegni «Menu 059 DIRECT FREQ».", "In ⚙ › Radio switch off \"Menu 059 DIRECT FREQ\".", "In ⚙ › Funkgerät „Menü 059 DIRECT FREQ“ ausschalten.", "Sous ⚙ › Radio, désactiver « Menu 059 DIRECT FREQ ».");
            }
        }

        private static void Eval060(CheckItem it, Ft991Client ft, YaesuKeying keying)
        {
            string v = MenuValue(ft, 60, out bool known);
            if (!known) { NoAnswer(it, 60); return; }
            int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n);
            string[] names = { "OFF", "DAKY", "RTS", "DTR" };
            string name = n >= 0 && n < names.Length ? names[n] : $"Wert {v}";
            int want = keying switch { YaesuKeying.Dtr => 3, YaesuKeying.Rts => 2, _ => 0 };
            if (n == want)
            {
                it.State = Light.Ok;
                it.Detail = name + Lang.T(" – giusto", " – correct", keying == YaesuKeying.Memory ? " – richtig für „Keyer des Geräts“" : " – richtig", " – correct");
            }
            else if (want == 0)
            {
                it.State = Light.Warn;
                it.Detail = name + Lang.T(" – serve solo per DTR/RTS; una linea aperta può manipolare per sbaglio", " – only needed for DTR/RTS keying; an open line can key by mistake", " – nur nötig bei DTR/RTS-Tastung; eine offene Leitung kann ungewollt tasten", " – nécessaire seulement pour la manipulation DTR/RTS ; une ligne ouverte peut manipuler par erreur");
                it.Fix = Lang.T("Sulla radio: MENU › 060 PC KEYING › OFF.", "On the radio: MENU › 060 PC KEYING › OFF.", "Am FT-991A: MENU › 060 PC KEYING › OFF.", "Sur le transceiver : MENU › 060 PC KEYING › OFF.");
            }
            else
            {
                it.State = Light.Bad;
                it.Detail = name + Lang.T($" – per la manipolazione scelta serve {names[want]}", $" – the chosen keying needs {names[want]}", $" – für die gewählte Tastung muss hier {names[want]} stehen", $" – la manipulation choisie demande {names[want]}");
                it.Fix = Lang.T($"Sulla radio: MENU › 060 PC KEYING › {names[want]}.", $"On the radio: MENU › 060 PC KEYING › {names[want]}.", $"Am FT-991A: MENU › 060 PC KEYING › {names[want]}.", $"Sur le transceiver : MENU › 060 PC KEYING › {names[want]}.");
            }
        }

        private static async Task MeasureLevelAsync(IRadio t, CheckItem lvl)
        {
            double sum = 0, peak = 0; long count = 0;
            void On(float[] x, int n, int rate)
            {
                lock (lvl)
                {
                    for (int i = 0; i < n && i < x.Length; i++) { double v = x[i]; sum += v * v; if (Math.Abs(v) > peak) peak = Math.Abs(v); }
                    count += n;
                }
            }
            t.RxAudio += On;
            try { await Task.Delay(3000); }
            finally { t.RxAudio -= On; }
            double rmsDb, peakDb;
            lock (lvl)
            {
                rmsDb = count > 0 ? 10 * Math.Log10(Math.Max(sum / count, 1e-12)) : double.NegativeInfinity;
                peakDb = peak > 0 ? 20 * Math.Log10(peak) : double.NegativeInfinity;
            }
            Engine.LogToFile($"Einrichtung prüfen: Pegel {count} Werte, RMS {rmsDb:0.0} dBFS, Spitze {peakDb:0.0} dBFS");
            string fixQuiet = Lang.T("Windows › Suono › Registrazione › «USB Audio CODEC» › Proprietà › Livelli più alto; sulla radio RF GAIN su e ATT spento.",
                "Windows › Sound › Recording › \"USB Audio CODEC\" › Properties › Levels higher; on the radio RF GAIN up and ATT off.",
                "Windows › Sound › Aufnahme › „Mikrofon (USB Audio CODEC)“ › Eigenschaften › Pegel höher (Richtwert Mitte); am Gerät RF GAIN auf und ATT aus.", "Windows › Son › Enregistrement › « USB Audio CODEC » › Propriétés › Niveaux : augmenter ; sur le transceiver, RF GAIN plus haut et ATT coupé.");
            if (count == 0)
            {
                lvl.State = Light.Bad;
                lvl.Detail = Lang.T("Nessun audio ricevuto in 3 s", "No audio received in 3 s", "In 3 s kam kein Ton an", "Pas d’audio reçu en 3 s");
                lvl.Fix = Lang.T("Windows › Privacy › Microfono: consenti alle app desktop. Nessun altro programma deve usare l'ingresso in modo esclusivo.",
                    "Windows › Privacy › Microphone: allow desktop apps. No other program may use the input exclusively.",
                    "Windows › Einstellungen › Datenschutz und Sicherheit › Mikrofon › „Desktop-Apps den Zugriff erlauben“ einschalten. Kein anderes Programm darf den Eingang allein belegen.", "Windows › Confidentialité › Microphone : autoriser les applications de bureau. Aucun autre programme ne doit utiliser l’entrée en mode exclusif.");
                return;
            }
            lvl.LevelDb = Math.Max(-80, rmsDb);
            string fmt(double d) => double.IsNegativeInfinity(d) ? "−∞" : d.ToString("0", CultureInfo.InvariantCulture).Replace("-", "−");
            if (rmsDb < -90)
            {
                lvl.State = Light.Bad;
                lvl.Detail = Lang.T("Silenzio assoluto: ingresso muto o bloccato", "Complete silence: input muted or blocked", "Völlige Stille – der Eingang ist stumm oder gesperrt", "Silence complet : entrée coupée ou bloquée");
                lvl.Fix = Lang.T("Windows › Privacy › Microfono: consenti alle app desktop; in Suono › Registrazione l'ingresso non deve essere muto.",
                    "Windows › Privacy › Microphone: allow desktop apps; in Sound › Recording the input must not be muted.",
                    "Windows › Datenschutz › Mikrofon › „Desktop-Apps den Zugriff erlauben“; unter Sound › Aufnahme darf „USB Audio CODEC“ nicht stumm sein.", "Windows › Confidentialité › Microphone : autoriser les applications de bureau ; sous Son › Enregistrement, l’entrée ne doit pas être coupée.");
            }
            else if (rmsDb < -55)
            {
                lvl.State = Light.Warn;
                lvl.Detail = Lang.T($"{fmt(rmsDb)} dBFS – molto basso, il decodificatore sente poco", $"{fmt(rmsDb)} dBFS – very quiet, the decoder hears little", $"{fmt(rmsDb)} dBFS – sehr leise, der Decoder hört kaum etwas", $"{fmt(rmsDb)} dBFS – très faible, le décodeur entend peu de chose");
                lvl.Fix = fixQuiet;
            }
            else if (peakDb > -1 || rmsDb > -12)
            {
                lvl.State = Light.Warn;
                lvl.Detail = Lang.T($"{fmt(rmsDb)} dBFS, picchi {fmt(peakDb)} dBFS – troppo forte, distorce", $"{fmt(rmsDb)} dBFS, peaks {fmt(peakDb)} dBFS – too loud, it distorts", $"{fmt(rmsDb)} dBFS, Spitzen {fmt(peakDb)} dBFS – zu laut, das Signal wird verzerrt", $"{fmt(rmsDb)} dBFS, crêtes {fmt(peakDb)} dBFS – trop fort, il y a saturation");
                lvl.Fix = Lang.T("Abbassa il livello in Windows › Suono › Registrazione, o ATT acceso / RF GAIN giù.", "Lower the level in Windows › Sound › Recording, or ATT on / RF GAIN down.", "Pegel unter Windows › Sound › Aufnahme zurücknehmen, oder am Gerät ATT ein bzw. RF GAIN etwas zurück.", "Baisser le niveau sous Windows › Son › Enregistrement, ou activer ATT / réduire RF GAIN.");
            }
            else
            {
                lvl.State = Light.Ok;
                lvl.Detail = Lang.T($"{fmt(rmsDb)} dBFS, picchi {fmt(peakDb)} dBFS – buono", $"{fmt(rmsDb)} dBFS, peaks {fmt(peakDb)} dBFS – good", $"{fmt(rmsDb)} dBFS Rauschen, Spitzen {fmt(peakDb)} dBFS – gut", $"{fmt(rmsDb)} dBFS, crêtes {fmt(peakDb)} dBFS – bon");
            }
        }

        // ================================================================ Senden prüfen

        private string ProbeText() => "VVV DE " + (string.IsNullOrWhiteSpace(_s.MyCall) ? "" : _s.MyCall.Trim().ToUpperInvariant());

        private async Task RunProbeAsync()
        {
            if (_checkBusy || _checkView == null) return;
            var t = _engine.Tci;
            if (t == null || !t.Ready) return;
            string text = ProbeText().Trim();
            _checkProbe = new List<CheckItem>();
            var sent = Item(Lang.T("Inviato", "Sent", "Gesendet", "Envoyé"), Light.Wait, "");
            _checkProbe.Add(sent);
            _checkView.SetProbeNote("");

            // Lizenzwächter ohne Rückfrage-Fenster: außerhalb der Klasse wird nicht gesendet
            long txHz = t.Split && t.FreqB > 0 ? t.FreqB : t.FreqA;
            var lc = License.Check(_s.LicenseClass, txHz);
            if (!lc.Unset && !lc.Allowed)
            {
                sent.State = Light.Bad;
                sent.Detail = Lang.T($"{Khz(txHz)} kHz non è permesso per la classe {lc.ClassName}", $"{Khz(txHz)} kHz is not allowed for class {lc.ClassName}", $"{Khz(txHz)} kHz ist für Klasse {lc.ClassName} nicht freigegeben – nichts gesendet", $"{Khz(txHz)} kHz n’est pas autorisé pour la classe {lc.ClassName}");
                sent.Fix = Lang.T("Scegli una frequenza CW libera della tua classe.", "Choose a free CW frequency in your class.", "Eine freie CW-Frequenz im Bereich der eigenen Klasse wählen, dann erneut senden.", "Choisir une fréquence CW libre dans sa classe.");
                ShowCheck();
                return;
            }
            if (string.IsNullOrWhiteSpace(_s.MyCall))
            {
                sent.State = Light.Bad;
                sent.Detail = Lang.T("Nominativo mancante", "Callsign missing", "Kein Rufzeichen eingetragen", "Indicatif manquant");
                sent.Fix = Lang.T("⚙ › Operatore: inserisci il nominativo.", "⚙ › Operator: enter your callsign.", "⚙ › Operator: Rufzeichen eintragen und speichern.", "⚙ › Opérateur : saisir votre indicatif.");
                ShowCheck();
                return;
            }
            _checkBusy = true;
            _checkCancel = new System.Threading.CancellationTokenSource();
            var ct = _checkCancel.Token;
            ShowCheck();
            var rc = t as IRigControls;
            int oldPower = rc?.PowerW ?? -1;
            double maxW = 0, maxSwr = 0, maxAlc = 0;
            bool sawTx = false;
            var meters = t as ITxMeters;
            _probeRx = new StringBuilder();
            Engine.LogToFile($"Senden prüfen: „{text}“ auf {Khz(txHz)} kHz, Leistung vorher {oldPower} W");
            try
            {
                if (rc != null) { await rc.SetPowerAsync(5); await Task.Delay(600); }
                SendText(text);
                var start = DateTime.UtcNow;
                DateTime? endSeen = null;
                while ((DateTime.UtcNow - start).TotalSeconds < 40 && !ct.IsCancellationRequested)
                {
                    await Task.Delay(100);
                    if (t.Trx)
                    {
                        sawTx = true; endSeen = null;
                        if (meters != null)
                        {
                            if (!double.IsNaN(meters.TxPowerW)) maxW = Math.Max(maxW, meters.TxPowerW);
                            if (!double.IsNaN(meters.TxSwr)) maxSwr = Math.Max(maxSwr, meters.TxSwr);
                            if (!double.IsNaN(meters.TxAlc)) maxAlc = Math.Max(maxAlc, meters.TxAlc);
                        }
                    }
                    else if (sawTx && _engine.TxQueueEmpty)
                    {
                        endSeen ??= DateTime.UtcNow;
                        if ((DateTime.UtcNow - endSeen.Value).TotalSeconds > 2) break;   // Nachlauf für den Decoder
                    }
                    else if (!sawTx && (DateTime.UtcNow - start).TotalSeconds > 8) break;
                }
            }
            catch (Exception ex) { Engine.LogToFile("Senden prüfen: " + ex); }
            finally
            {
                try { if (rc != null && oldPower > 0) await rc.SetPowerAsync(oldPower); } catch { }
                _checkBusy = false;
            }
            string heard = OthersAndOwn(_probeRx?.ToString() ?? "");
            _probeRx = null;
            Engine.LogToFile($"Senden prüfen: gesendet {sawTx}, PO max {maxW:0.0} W, SWR max {maxSwr:0.0}, ALC max {maxAlc:0.00}, mitgelesen „{heard}“");

            if (!sawTx)
            {
                sent.State = Light.Bad;
                sent.Detail = Lang.T("La radio non è passata in trasmissione", "The radio did not switch to transmit", "Das Gerät hat nicht auf Senden geschaltet", "Le transceiver n’est pas passé en émission");
                sent.Fix = t is Ft991Client
                    ? Lang.T($"Menu {16 + Math.Clamp(_s.YaesuMemory, 1, 5):000} CW MEMORY su TEXT? Modo CW? Licenza «Trasmissione bloccata»?", $"Menu {16 + Math.Clamp(_s.YaesuMemory, 1, 5):000} CW MEMORY set to TEXT? Mode CW? Licence line says \"blocked\"?", $"Menü {16 + Math.Clamp(_s.YaesuMemory, 1, 5):000} CW MEMORY auf TEXT? Betriebsart CW? Steht in der Lizenzzeile „Senden gesperrt“?", $"Menu {16 + Math.Clamp(_s.YaesuMemory, 1, 5):000} CW MEMORY sur TEXT ? Mode CW ? La ligne de licence indique « bloquée » ?")
                    : Lang.T("Controlla rigctld e il modo CW.", "Check rigctld and CW mode.", "rigctld und Betriebsart CW prüfen; bei rigctld Menü 017 CW MEMORY 1 = TEXT.", "Vérifier rigctld et le mode CW.");
            }
            else
            {
                sent.State = Light.Ok;
                sent.Detail = Lang.T($"«{text}» con 5 W su {Khz(txHz)} kHz", $"\"{text}\" at 5 W on {Khz(txHz)} kHz", $"„{text}“ mit 5 W auf {Khz(txHz)} kHz", $"« {text} » avec 5 W sur {Khz(txHz)} kHz");
                if (meters != null)
                {
                    var po = Item(Lang.T("Potenza", "Output power", "Ausgangsleistung", "Puissance de sortie"), Light.Ok, Dec(maxW) + " W " + Lang.T("misurati", "measured", "gemessen", "mesuré"));
                    if (maxW < 1) { po.State = Light.Bad; po.Fix = Lang.T("Antenna collegata? Potenza nella barra della radio? Con il tono: menu 070–072 e modo DATA.", "Antenna connected? Power in the rig bar? With tone: menus 070–072 and DATA mode.", "Antenne angeschlossen? Leistung in der Geräteleiste? Bei „Ton über Soundkarte“: Menüs 070–072 und Betriebsart DATA.", "Antenne branchée ? Puissance dans la barre de commande ? Avec tonalité : menus 070–072 et mode DATA."); }
                    else if (maxW < 3 || maxW > 8) { po.State = Light.Warn; po.Fix = Lang.T("Atteso circa 5 W: controlla la potenza della radio.", "About 5 W expected: check the radio's power.", "Erwartet waren etwa 5 W – Leistungseinstellung am Gerät prüfen.", "Environ 5 W attendus : vérifier la puissance du transceiver."); }
                    var swr = Item("SWR", Light.Ok, maxSwr <= 0 ? "—" : Dec(maxSwr) + Lang.T(" – l'antenna va bene", " – antenna is fine", " – Antenne passt", " – l’antenne convient"));
                    if (maxSwr > 3) { swr.State = Light.Bad; swr.Detail = Dec(maxSwr) + Lang.T(" – troppo alto", " – too high", " – zu hoch", " – trop élevé"); swr.Fix = Lang.T("Accorda con ⚡ TUNE o controlla l'antenna.", "Tune with ⚡ TUNE or check the antenna.", "Mit ⚡ TUNE in der Geräteleiste abstimmen oder die Antenne prüfen.", "Accorder avec ⚡ TUNE ou vérifier l’antenne."); }
                    else if (maxSwr > 2) { swr.State = Light.Warn; swr.Detail = Dec(maxSwr) + Lang.T(" – al limite", " – borderline", " – grenzwertig", " – limite"); swr.Fix = Lang.T("Meglio accordare con ⚡ TUNE.", "Better tune with ⚡ TUNE.", "Besser mit ⚡ TUNE abstimmen.", "Mieux vaut accorder avec ⚡ TUNE."); }
                    var alc = Item("ALC", maxAlc > 0.6 ? Light.Warn : Light.Ok, maxAlc > 0.6 ? Lang.T("alta – il segnale può allargarsi", "high – the signal may widen", "hoch – das Signal kann breit werden", "élevé – le signal peut s’élargir") : Lang.T("tranquilla – nessuna sovramodulazione", "quiet – no overdrive", "ruhig – kein Übersteuern", "calme – pas de saturation"));
                    if (alc.State == Light.Warn) alc.Fix = Lang.T("Con il tono: abbassa il livello del tono in ⚙ › Radio.", "With tone: lower the tone level in ⚙ › Radio.", "Bei „Ton über Soundkarte“: Tonpegel in ⚙ › Funkgerät zurücknehmen.", "Avec tonalité : baisser le niveau de la tonalité sous ⚙ › Radio.");
                    _checkProbe.AddRange(new[] { po, swr, alc });
                }
                else
                    _checkProbe.Add(Item(Lang.T("Potenza, SWR, ALC", "Power, SWR, ALC", "Leistung, SWR, ALC", "Puissance, SWR, ALC"), Light.Skip, Lang.T("non misurabili via rigctld – guarda la radio", "not measurable via rigctld – look at the radio", "über rigctld nicht messbar – bitte am Gerät ablesen", "non mesurable par rigctld – regarder le transceiver")));
                _checkProbe.Add(HeardItem(heard, text, own: true));
            }
            _checkView?.SetProbeNote(rc != null && oldPower > 0
                ? Lang.T($"Potenza rimessa a {oldPower} W. Il risultato è anche nel registro (cwkey-log.txt).", $"Power set back to {oldPower} W. The result is also in the log (cwkey-log.txt).", $"Leistung wieder auf {oldPower} W gestellt. Das Ergebnis steht auch im Protokoll (cwkey-log.txt).", $"Puissance remise à {oldPower} W. Le résultat figure aussi dans le journal (cwkey-log.txt).")
                : Lang.T("Il risultato è anche nel registro (cwkey-log.txt).", "The result is also in the log (cwkey-log.txt).", "Das Ergebnis steht auch im Protokoll (cwkey-log.txt).", "Le résultat figure aussi dans le journal (cwkey-log.txt)."));
            _checkBusy = false;
            LogChecks("Senden prüfen – Ergebnis", _checkProbe);
            ShowCheck();
        }

        /// <summary>Text ohne Marker der eigenen Zeilen (beim Mitlesen der Probe zählt gerade die eigene Sendung).</summary>
        private static string OthersAndOwn(string s)
        {
            var sb = new StringBuilder(s.Length);
            foreach (char c in s) if (c >= ' ') sb.Append(c); else if (c == '\n') sb.Append(' ');
            return string.Join(' ', sb.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
        }

        private CheckItem HeardItem(string heard, string expected, bool own)
        {
            var it = Item(Lang.T("Letto dal decodificatore", "Read by the decoder", "Mitgelesen", "Lu par le décodeur"), Light.Ok, "");
            string h = heard.ToUpperInvariant();
            string call = _s.MyCall.Trim().ToUpperInvariant();
            bool vvv = h.Contains("VVV", StringComparison.Ordinal);
            bool hasCall = call.Length > 2 && h.Split(' ').Any(w => w == call || Near(w, call));
            string shown = heard.Length > 40 ? heard[..40] + "…" : heard;
            if (own && vvv && hasCall)
                it.Detail = Lang.T($"Il decodificatore ha letto «{shown}» nel tono di ascolto", $"The decoder read \"{shown}\" in the sidetone", $"Der Decoder hat „{shown}“ im Mithörton erkannt", $"Le décodeur a lu « {shown} » dans l’écoute locale");
            else if (!own && h.Replace(" ", "").Length >= 3)
                it.Detail = Lang.T($"Letto: «{shown}»", $"Read: \"{shown}\"", $"Mitgelesen: „{shown}“ – der Ton kommt an", $"Lu : « {shown} »");
            else if (h.Length > 0)
            {
                it.State = Light.Warn;
                it.Detail = Lang.T($"Letto solo in parte: «{shown}»", $"Only partly read: \"{shown}\"", $"Nur teilweise mitgelesen: „{shown}“", $"Lu en partie seulement : « {shown} »");
                it.Fix = Lang.T("Pitch e filtro: «Pitch dalla radio» acceso, filtro non troppo stretto, livello audio buono.", "Pitch and filter: \"Pitch from radio\" on, filter not too narrow, good audio level.", "„Pitch vom Funkgerät“ an, Filter nicht zu schmal, Empfangspegel prüfen. Beim Keyer des Geräts kommt der Mithörton nur mit, wenn das Gerät ihn auf USB ausgibt.", "Pitch et filtre : « Pitch du transceiver » activé, filtre pas trop étroit, bon niveau audio.");
            }
            else
            {
                it.State = Light.Warn;
                it.Detail = Lang.T("Il decodificatore non ha letto niente", "The decoder read nothing", "Der Decoder hat nichts mitgelesen", "Le décodeur n’a rien lu");
                it.Fix = own
                    ? Lang.T("Il tono di ascolto non arriva sull'ingresso USB: non è un errore per trasmettere, ma senza non vedi le tue righe.", "The sidetone does not reach the USB input: not an error for sending, but without it you won't see your own lines.", "Der Mithörton kommt nicht am USB-Eingang an. Für das Senden ist das kein Fehler, nur erscheinen die eigenen Zeilen dann nicht im Fenster „Dekodiert“.", "L’écoute locale n’arrive pas à l’entrée USB : pas une erreur pour l’émission, mais vos propres lignes n’apparaîtront pas.")
                    : Lang.T("Ingresso audio, livello e modo CW? La prova è partita entro 30 s?", "Audio input, level and CW mode? Did the test start within 30 s?", "Audio-Eingang, Pegel und Betriebsart CW prüfen. Wurde innerhalb der 30 s gesendet?", "Entrée audio, niveau et mode CW ? L’essai a-t-il commencé dans les 30 s ?");
            }
            return it;
        }

        // ================================================================ Mithören prüfen (Nur Audio)

        private async Task RunListenCheckAsync()
        {
            if (_checkBusy || _checkView == null) return;
            var t = _engine.Tci;
            _checkBusy = true;
            var wait = Item(Lang.T("Ascolto", "Monitoring", "Mithören", "Écoute"), Light.Wait, Lang.T("Trasmetti ora una breve prova dall'altro programma …", "Send a short test from the other program now …", "Jetzt im anderen Programm eine kurze Probe senden …", "Envoyer maintenant un court essai depuis l’autre programme …"));
            _checkProbe = new List<CheckItem> { wait };
            _checkView.SetProbeNote("");
            ShowCheck();
            _probeRx = new StringBuilder();
            _checkCancel = new System.Threading.CancellationTokenSource();
            var ct = _checkCancel.Token;
            bool sawTx = false;
            var start = DateTime.UtcNow;
            DateTime? quietSince = null;
            while ((DateTime.UtcNow - start).TotalSeconds < 30 && !ct.IsCancellationRequested)
            {
                await Task.Delay(200);
                int left = 30 - (int)(DateTime.UtcNow - start).TotalSeconds;
                if (t?.Trx == true) { sawTx = true; quietSince = null; }
                else if (sawTx) { quietSince ??= DateTime.UtcNow; if ((DateTime.UtcNow - quietSince.Value).TotalSeconds > 2.5) break; }
                wait.Detail = Lang.T($"Trasmetti ora una breve prova dall'altro programma … ancora {left} s", $"Send a short test from the other program now … {left} s left", $"Jetzt im anderen Programm eine kurze Probe senden … noch {left} s", $"Envoyer maintenant un court essai depuis l’autre programme … encore {left} s")
                              + (_probeRx.Length > 0 ? " · " + OthersAndOwn(_probeRx.ToString()) : "");
                ShowCheck();
            }
            string heard = OthersAndOwn(_probeRx.ToString());
            _probeRx = null;
            Engine.LogToFile($"Mithören prüfen: N1MM sendet {sawTx}, mitgelesen „{heard}“");
            _checkProbe = new List<CheckItem>();
            if (t is AudioOnlyClient ao && ao.N1mmEnabled)
                _checkProbe.Add(sawTx
                    ? Item(Lang.T("Trasmissione vista da N1MM", "Transmit seen from N1MM", "Senden von N1MM erkannt", "Émission vue par N1MM"), Light.Ok, Lang.T("N1MM ha segnalato la trasmissione", "N1MM reported transmitting", "N1MM hat „sendet“ gemeldet – das eigene Signal wird nicht als Gegenstation ausgewertet", "N1MM a signalé l’émission"))
                    : Item(Lang.T("Trasmissione vista da N1MM", "Transmit seen from N1MM", "Senden von N1MM erkannt", "Émission vue par N1MM"), Light.Warn, Lang.T("Nessun segnale di trasmissione da N1MM", "No transmit signal from N1MM", "Keine Meldung „sendet“ von N1MM", "Pas de signal d’émission de N1MM"),
                        Lang.T("In N1MM «Radio» nei Broadcast Data acceso?", "Is \"Radio\" on in N1MM's Broadcast Data?", "In N1MM unter Broadcast Data „Radio“ einschalten.", "« Radio » est-il activé dans Broadcast Data de N1MM ?")));
            _checkProbe.Add(HeardItem(heard, "", own: false));
            _checkView?.SetProbeNote(Lang.T("Il risultato è anche nel registro (cwkey-log.txt).", "The result is also in the log (cwkey-log.txt).", "Das Ergebnis steht auch im Protokoll (cwkey-log.txt).", "Le résultat figure aussi dans le journal (cwkey-log.txt)."));
            _checkBusy = false;
            LogChecks("Mithören prüfen – Ergebnis", _checkProbe);
            ShowCheck();
        }
    }

    /// <summary>Die beiden Schnittstellen des CP2105 im FT-991A aus der Windows-Registrierung (Enhanced = Schnittstelle 0).</summary>
    internal static class Cp2105
    {
        public static List<(string port, bool enhanced)> Find()
        {
            var list = new List<(string, bool)>();
            if (!OperatingSystem.IsWindows()) return list;
            try
            {
                var present = new HashSet<string>(System.IO.Ports.SerialPort.GetPortNames(), StringComparer.OrdinalIgnoreCase);
                using var usb = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Enum\USB");
                if (usb == null) return list;
                foreach (string dev in usb.GetSubKeyNames())
                {
                    // Silicon Labs CP2105: VID_10C4&PID_EA70, MI_00 = Enhanced, MI_01 = Standard
                    if (!dev.StartsWith("VID_10C4&PID_EA70", StringComparison.OrdinalIgnoreCase)) continue;
                    using var dk = usb.OpenSubKey(dev);
                    if (dk == null) continue;
                    foreach (string inst in dk.GetSubKeyNames())
                    {
                        using var ik = dk.OpenSubKey(inst);
                        using var pk = ik?.OpenSubKey("Device Parameters");
                        if (pk?.GetValue("PortName") is not string port || !present.Contains(port)) continue;
                        string friendly = ik?.GetValue("FriendlyName") as string ?? "";
                        bool enhanced = friendly.Contains("Enhanced", StringComparison.OrdinalIgnoreCase)
                                        || (!friendly.Contains("Standard", StringComparison.OrdinalIgnoreCase) && dev.Contains("MI_00", StringComparison.OrdinalIgnoreCase));
                        if (!list.Exists(x => string.Equals(x.Item1, port, StringComparison.OrdinalIgnoreCase))) list.Add((port, enhanced));
                    }
                }
            }
            catch (Exception ex) { Engine.LogToFile("CP2105 suchen: " + ex.Message); }
            list.Sort((a, b) => string.Compare(a.Item1, b.Item1, StringComparison.OrdinalIgnoreCase));
            return list;
        }
    }
}
