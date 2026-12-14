// HF-Sun-SDR — decodificatore e keyer CW per SunSDR2 DX via TCI
// Copyright (C) 2026 IZ0JNY
// Club Log Echtzeit-Upload, 2026
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace HfSunSdr.Logging
{
    /// <summary>
    /// Lädt ein QSO in Echtzeit zu Club Log (https://clublog.org/realtime.php): HTTP-POST mit email, password
    /// (Anwendungspasswort), callsign, adif (genau ein Record) und api (Schlüssel der Anwendung). Antwort 200 = angenommen,
    /// 400 = abgelehnt (Grund im Text), 403 = Anmeldung abgelehnt. Nach einer abgelehnten Anmeldung wird bis zur Änderung
    /// der Zugangsdaten nichts mehr gesendet: Club Log sperrt sonst die IP-Adresse.
    /// </summary>
    public static class ClubLog
    {
        public const string Endpoint = "https://clublog.org/realtime.php";
        private static readonly HttpClient Http = CreateClient();
        private static string _blocked = "";

        private static HttpClient CreateClient()
        {
            var h = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
            string ver = typeof(ClubLog).Assembly.GetName().Version?.ToString(3) ?? "0";
            h.DefaultRequestHeaders.UserAgent.ParseAdd($"{Brand.Name}/{ver}");
            return h;
        }

        private static string Key(string email, string password, string call, string api) => string.Join("\u0001", email, password, call, api);

        /// <summary>Ist Club Log nach einer abgelehnten Anmeldung für diese Zugangsdaten gesperrt?</summary>
        public static bool IsBlocked(string email, string password, string call, string api) => _blocked.Length > 0 && _blocked == Key(email, password, call, api);

        /// <summary>Ein QSO hochladen. Zurück: ok, Meldung, und ob die Anmeldung abgelehnt wurde.</summary>
        public static async Task<(bool ok, string message, bool authFailed)> UploadAsync(string email, string password, string call, string api, string adifRecord, CancellationToken ct = default)
        {
            email = (email ?? "").Trim(); password = (password ?? "").Trim(); call = (call ?? "").Trim().ToUpperInvariant(); api = (api ?? "").Trim();
            if (email.Length == 0 || password.Length == 0 || call.Length == 0 || api.Length == 0)
                return (false, Lang.T("dati di accesso incompleti", "login details incomplete", "Zugangsdaten unvollständig"), false);
            if (IsBlocked(email, password, call, api))
                return (false, Lang.T("in pausa: accesso rifiutato", "paused: login refused", "pausiert: Anmeldung abgelehnt"), true);
            using var content = new FormUrlEncodedContent(new[]
            {
                new KeyValuePair<string, string>("email", email),
                new KeyValuePair<string, string>("password", password),
                new KeyValuePair<string, string>("callsign", call),
                new KeyValuePair<string, string>("adif", adifRecord.Trim()),
                new KeyValuePair<string, string>("api", api),
            });
            using var resp = await Http.PostAsync(Endpoint, content, ct);
            string body = (await resp.Content.ReadAsStringAsync(ct)).Trim();
            if (body.Length > 160) body = body.Substring(0, 160);
            switch (resp.StatusCode)
            {
                case HttpStatusCode.OK:
                    return (true, body.IndexOf("dupe", StringComparison.OrdinalIgnoreCase) >= 0 ? Lang.T("già presente", "already there", "schon vorhanden") : "OK", false);
                case HttpStatusCode.Forbidden:
                case HttpStatusCode.Unauthorized:
                    _blocked = Key(email, password, call, api);
                    return (false, Lang.T("accesso rifiutato", "login refused", "Anmeldung abgelehnt"), true);
                case HttpStatusCode.BadRequest:
                    return (false, body.Length > 0 ? body : Lang.T("QSO rifiutato", "QSO refused", "QSO abgelehnt"), false);
                default:
                    return (false, $"HTTP {(int)resp.StatusCode}", false);
            }
        }

        public const string DeleteEndpoint = "https://clublog.org/delete.php";

        /// <summary>Club-Log-Bandnummer (160, 80 … 10, 6, 2, 70 für 70 cm).</summary>
        public static string BandId(string adifBand)
        {
            string b = (adifBand ?? "").Trim().ToLowerInvariant();
            if (b == "70cm") return "70";
            if (b == "23cm") return "23";
            return b.EndsWith('m') ? b[..^1] : b;
        }

        /// <summary>
        /// Ein QSO in Echtzeit löschen (delete.php): dxcall, datetime «yyyy-MM-dd HH:mm:ss», bandid. Antwort 200 mit „QSO OK“
        /// (gelöscht) oder „QSO Not Deleted“ (nicht gefunden).
        /// </summary>
        public static async Task<(bool ok, string message)> DeleteAsync(string email, string password, string call, string api, string dxCall, DateTime utc, string adifBand, CancellationToken ct = default)
        {
            email = (email ?? "").Trim(); password = (password ?? "").Trim(); call = (call ?? "").Trim().ToUpperInvariant(); api = (api ?? "").Trim();
            if (email.Length == 0 || password.Length == 0 || call.Length == 0 || api.Length == 0)
                return (false, Lang.T("dati di accesso incompleti", "login details incomplete", "Zugangsdaten unvollständig"));
            if (IsBlocked(email, password, call, api))
                return (false, Lang.T("in pausa: accesso rifiutato", "paused: login refused", "pausiert: Anmeldung abgelehnt"));
            using var content = new FormUrlEncodedContent(new[]
            {
                new KeyValuePair<string, string>("email", email),
                new KeyValuePair<string, string>("password", password),
                new KeyValuePair<string, string>("callsign", call),
                new KeyValuePair<string, string>("dxcall", (dxCall ?? "").Trim().ToUpperInvariant()),
                new KeyValuePair<string, string>("datetime", utc.ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture)),
                new KeyValuePair<string, string>("bandid", BandId(adifBand)),
                new KeyValuePair<string, string>("api", api),
            });
            using var resp = await Http.PostAsync(DeleteEndpoint, content, ct);
            string body = (await resp.Content.ReadAsStringAsync(ct)).Trim();
            if (body.Length > 160) body = body[..160];
            if (resp.StatusCode == HttpStatusCode.Forbidden || resp.StatusCode == HttpStatusCode.Unauthorized)
            {
                _blocked = Key(email, password, call, api);
                return (false, Lang.T("accesso rifiutato", "login refused", "Anmeldung abgelehnt"));
            }
            if (resp.StatusCode != HttpStatusCode.OK) return (false, $"HTTP {(int)resp.StatusCode}");
            bool notDeleted = body.IndexOf("Not Deleted", StringComparison.OrdinalIgnoreCase) >= 0;
            return (true, notDeleted ? Lang.T("non trovato", "not found", "nicht gefunden") : "OK");
        }

        /// <summary>Grund von QRZ.com kurz und verständlich.</summary>
        public static string QrzReason(string reason)
        {
            string r = (reason ?? "").ToLowerInvariant();
            if (r.Contains("duplicate")) return Lang.T("doppione", "duplicate", "Duplikat");
            if (r.Contains("invalid api key") || r.Contains("access denied") || r.Contains("auth")) return Lang.T("chiave API non valida", "invalid API key", "API-Schlüssel ungültig");
            if (r.Contains("subscription")) return Lang.T("serve un abbonamento QRZ", "QRZ subscription needed", "QRZ-Abo nötig");
            return reason ?? "";
        }
    }
}
