// CWKey FT-991A Edition (DA6NEL) — Knopf „Verbindung prüfen“ in ⚙ › Logbuch: Zugangsdaten für QRZ.com, Club Log und
// HRDLog.net prüfen, ohne ein QSO hochzuladen
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace HfSunSdr.Logging
{
    /// <summary>Ergebnis einer Prüfung: gut, abgelehnt, oder nur erreichbar (Zugangsdaten ohne Upload nicht prüfbar).</summary>
    public enum CheckState { Ok, Failed, Unclear }

    /// <summary>
    /// Prüft Zugangsdaten mit Abfragen, die im Logbuch nichts ändern:
    /// QRZ-Logbuch ACTION=STATUS, QRZ-XML Anmeldung, Club Log getmatches.php (nur lesen).
    /// HRDLog kennt keine reine Prüfung: dort wird ein leerer Eintrag geschickt, der nichts anlegt, und die Antwort gedeutet.
    /// </summary>
    public static class ConnectionCheck
    {
        private static readonly HttpClient Http = CreateClient();

        private static HttpClient CreateClient()
        {
            var h = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
            string ver = typeof(ConnectionCheck).Assembly.GetName().Version?.ToString(3) ?? "0";
            h.DefaultRequestHeaders.UserAgent.ParseAdd($"{Brand.Name}/{ver}");
            return h;
        }

        private static string Short(string s)
        {
            s = Regex.Replace(s ?? "", @"\s+", " ").Trim();
            return s.Length > 140 ? s[..140] + " …" : s;
        }

        private static string NetError(Exception ex) => ex switch
        {
            TaskCanceledException => Lang.T("nessuna risposta (timeout)", "no answer (timeout)", "keine Antwort (Zeitüberschreitung)"),
            HttpRequestException => Lang.T("server non raggiungibile – connessione internet?", "server not reachable – internet connection?", "Server nicht erreichbar – Internetverbindung?"),
            _ => Short(ex.Message),
        };

        /// <summary>QRZ-Logbuch: API-Schlüssel mit ACTION=STATUS prüfen (liefert Rufzeichen und Anzahl der QSOs).</summary>
        public static async Task<(CheckState state, string message)> QrzLogbookAsync(string apiKey, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(apiKey)) return (CheckState.Failed, Lang.T("manca la chiave API", "API key missing", "API-Schlüssel fehlt"));
            try
            {
                using var content = new FormUrlEncodedContent(new[] { new KeyValuePair<string, string>("KEY", apiKey.Trim()), new KeyValuePair<string, string>("ACTION", "STATUS") });
                using var resp = await Http.PostAsync(QrzLogbook.Endpoint, content, ct);
                string body = await resp.Content.ReadAsStringAsync(ct);
                if (!resp.IsSuccessStatusCode) return (CheckState.Failed, $"HTTP {(int)resp.StatusCode}");
                return ParseQrzStatus(body);
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested) { return (CheckState.Failed, NetError(ex)); }
        }

        /// <summary>Antwort auf ACTION=STATUS deuten (öffentlich für die Tests).</summary>
        public static (CheckState state, string message) ParseQrzStatus(string body)
        {
            var a = QrzLogbook.ParseAnswer(body);
            a.TryGetValue("RESULT", out string? result);
            if (string.Equals(result, "OK", StringComparison.OrdinalIgnoreCase))
            {
                a.TryGetValue("CALLSIGN", out string? call);
                string count = a.TryGetValue("COUNT", out var c) ? c : "";
                if (count.Length == 0 && a.TryGetValue("DATA", out var data))
                {
                    var m = Regex.Match(data, @"TOTAL_QSOS=(\d+)", RegexOptions.IgnoreCase);
                    if (m.Success) count = m.Groups[1].Value;
                }
                string what = string.IsNullOrEmpty(call) ? Lang.T("Logbook", "Logbook", "Logbuch") : Lang.T($"Log {call}", $"Logbook {call}", $"Logbuch {call}");
                return (CheckState.Ok, count.Length > 0 ? $"{what} · {count} QSOs" : what);
            }
            string reason = a.TryGetValue("REASON", out var r) && r.Length > 0 ? r : body;
            if (string.Equals(result, "AUTH", StringComparison.OrdinalIgnoreCase))
                reason = Lang.T("chiave senza permesso (abbonamento?)", "key without permission (subscription?)", "Schlüssel ohne Berechtigung (Abo?)") + (reason.Length > 0 && reason != body ? " – " + reason : "");
            else if (reason.Contains("invalid api key", StringComparison.OrdinalIgnoreCase))
                reason = Lang.T("chiave API non valida", "invalid API key", "API-Schlüssel ungültig");
            return (CheckState.Failed, Short(reason));
        }

        /// <summary>QRZ-XML: Anmeldung mit Benutzer und Passwort (für das Nachschlagen im QSO-Assistenten).</summary>
        public static async Task<(CheckState state, string message)> QrzXmlAsync(string user, string password, CancellationToken ct = default)
        {
            user = (user ?? "").Trim();
            if (user.Length == 0 || string.IsNullOrEmpty(password)) return (CheckState.Failed, Lang.T("mancano utente o password", "user or password missing", "Benutzername oder Passwort fehlt"));
            try
            {
                string agent = $"{Brand.Name}-{typeof(ConnectionCheck).Assembly.GetName().Version?.ToString(3) ?? "0"}";
                string url = $"{QrzXml.Endpoint}?username={Uri.EscapeDataString(user)};password={Uri.EscapeDataString(password)};agent={Uri.EscapeDataString(agent)}";
                string body = await Http.GetStringAsync(url, ct);
                var (key, error) = QrzXml.ParseSession(body);
                if (key.Length > 0)
                {
                    var sub = Regex.Match(body, @"<SubExp>(.*?)</SubExp>", RegexOptions.IgnoreCase);
                    string exp = sub.Success ? sub.Groups[1].Value.Trim() : "";
                    if (exp.Contains("non-subscriber", StringComparison.OrdinalIgnoreCase))
                        return (CheckState.Unclear, Lang.T("accesso ok, ma senza abbonamento XML: pochi dati", "login ok, but no XML subscription: limited data", "Anmeldung ok, aber kein XML-Abo: nur wenige Daten"));
                    return (CheckState.Ok, exp.Length > 0 ? Lang.T($"accesso ok · abbonamento fino a {exp}", $"login ok · subscription until {exp}", $"Anmeldung ok · Abo bis {exp}") : Lang.T("accesso ok", "login ok", "Anmeldung ok"));
                }
                return (CheckState.Failed, error.Length > 0 ? Short(error) : Lang.T("accesso rifiutato", "login refused", "Anmeldung abgelehnt"));
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested) { return (CheckState.Failed, NetError(ex)); }
        }

        /// <summary>Club Log: Anmeldung über getmatches.php prüfen (liest nur, ändert nichts).</summary>
        public static async Task<(CheckState state, string message)> ClubLogAsync(string email, string password, string call, string api, CancellationToken ct = default)
        {
            email = (email ?? "").Trim(); password = (password ?? "").Trim(); call = (call ?? "").Trim().ToUpperInvariant(); api = (api ?? "").Trim();
            if (email.Length == 0 || password.Length == 0 || call.Length == 0 || api.Length == 0)
                return (CheckState.Failed, Lang.T("dati di accesso incompleti", "login details incomplete", "Zugangsdaten unvollständig (E-Mail, App-Passwort, Rufzeichen, API-Schlüssel)"));
            try
            {
                string url = "https://clublog.org/getmatches.php?api=" + Uri.EscapeDataString(api) + "&email=" + Uri.EscapeDataString(email)
                    + "&password=" + Uri.EscapeDataString(password) + "&callsign=" + Uri.EscapeDataString(call)
                    + "&startyear=" + DateTime.UtcNow.Year + "&startmonth=" + DateTime.UtcNow.Month + "&startday=" + DateTime.UtcNow.Day;
                using var resp = await Http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
                string body = await ReadStartAsync(resp, ct);
                switch (resp.StatusCode)
                {
                    case HttpStatusCode.OK:
                        return (CheckState.Ok, Lang.T($"accesso ok · log {call}", $"login ok · logbook {call}", $"Anmeldung ok · Logbuch {call}"));
                    case HttpStatusCode.Forbidden:
                    case HttpStatusCode.Unauthorized:
                        return (CheckState.Failed, Lang.T("accesso rifiutato – controlla e-mail, password app e nominativo", "login refused – check e-mail, app password and callsign", "Anmeldung abgelehnt – E-Mail, App-Passwort und Rufzeichen prüfen") + (body.Length > 0 ? " (" + Short(body) + ")" : ""));
                    default:
                        return (CheckState.Failed, $"HTTP {(int)resp.StatusCode}" + (body.Length > 0 ? " – " + Short(body) : ""));
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested) { return (CheckState.Failed, NetError(ex)); }
        }

        /// <summary>
        /// HRDLog.net: es gibt keine Abfrage nur zum Prüfen. Geschickt wird ein Eintrag ohne QSO (leeres ADIFData), der nichts
        /// anlegt. Nennt die Antwort Rufzeichen oder Code als falsch, ist die Prüfung rot; sonst ist der Server erreichbar und der
        /// Upload-Code wird spätestens beim ersten QSO bestätigt.
        /// </summary>
        public static async Task<(CheckState state, string message)> HrdLogAsync(string call, string code, CancellationToken ct = default)
        {
            call = (call ?? "").Trim().ToUpperInvariant(); code = (code ?? "").Trim();
            if (call.Length == 0 || code.Length == 0) return (CheckState.Failed, Lang.T("manca nominativo o codice di upload", "callsign or upload code missing", "Rufzeichen oder Upload-Code fehlt"));
            try
            {
                using var content = new FormUrlEncodedContent(new[]
                {
                    new KeyValuePair<string, string>("Callsign", call),
                    new KeyValuePair<string, string>("Code", code),
                    new KeyValuePair<string, string>("App", Brand.Name + " FT-991A Edition"),
                    new KeyValuePair<string, string>("ADIFData", ""),
                });
                using var resp = await Http.PostAsync(HrdLog.Endpoint, content, ct);
                string body = await ReadStartAsync(resp, ct);
                if (!resp.IsSuccessStatusCode) return (CheckState.Failed, $"HTTP {(int)resp.StatusCode}");
                return ParseHrdCheck(body);
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested) { return (CheckState.Failed, NetError(ex)); }
        }

        /// <summary>Antwort von HRDLog auf den leeren Eintrag deuten (öffentlich für die Tests).</summary>
        public static (CheckState state, string message) ParseHrdCheck(string body)
        {
            var err = Regex.Match(body ?? "", @"<error>(.*?)</error>", RegexOptions.IgnoreCase | RegexOptions.Singleline);
            string e = err.Success ? Short(err.Groups[1].Value) : "";
            if (e.Length > 0 && Regex.IsMatch(e, @"code|callsign|user|login|password|unknown|not\s+found|invalid\s+call", RegexOptions.IgnoreCase))
                return (CheckState.Failed, Lang.T("rifiutato: ", "refused: ", "abgelehnt: ") + e);
            return (CheckState.Unclear, Lang.T("server raggiungibile; il codice di upload sarà confermato al primo QSO", "server reachable; the upload code is confirmed with the first QSO", "Server erreichbar; der Upload-Code wird beim ersten QSO bestätigt")
                + (e.Length > 0 ? " (" + e + ")" : ""));
        }

        /// <summary>Höchstens die ersten 2 KB der Antwort lesen (Club Log liefert sonst womöglich viel).</summary>
        private static async Task<string> ReadStartAsync(HttpResponseMessage resp, CancellationToken ct)
        {
            await using var st = await resp.Content.ReadAsStreamAsync(ct);
            var buf = new byte[2048];
            int n = 0, r;
            while (n < buf.Length && (r = await st.ReadAsync(buf.AsMemory(n, buf.Length - n), ct)) > 0) n += r;
            return Encoding.UTF8.GetString(buf, 0, n).Trim();
        }
    }
}
