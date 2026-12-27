// CQ-Automatik, Hören in der Pause: von IZ0JNY (CWK 705/905/9700, Commit c3490e3), unverändert übernommen.
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Text;
using System.Text.RegularExpressions;

namespace HfSunSdr.Morse
{
    /// <summary>
    /// L'ascolto nella pausa del CQ automatico: quale testo è già completo (per non prendere mezzo nominativo) e se la
    /// prossima chiamata deve aspettare perché qualcuno sta ancora trasmettendo. Regole e tempi dalle prove di Daniel DA6NEL
    /// (12–28 WPM con DeepCW) e di Yasu JI0VIF (IC-7760).
    /// </summary>
    public sealed class CqListen
    {
        /// <summary>Senza testo nuovo da tanto, anche l'ultima parola vale come finita (a 12 WPM un solo zero dura circa 2 s).</summary>
        public TimeSpan Quiet { get; set; } = TimeSpan.FromSeconds(2.5);
        /// <summary>Al massimo tanto ritardo oltre la pausa scelta: il rumore letto come testo non blocca il CQ per sempre.</summary>
        public TimeSpan MaxHold { get; set; } = TimeSpan.FromSeconds(10);

        private readonly StringBuilder _text = new();
        private DateTime _last = DateTime.MinValue;

        /// <summary>Tutto il testo della pausa, anche l'ultima parola a metà.</summary>
        public string Text => _text.ToString();

        public void Clear() { _text.Clear(); _last = DateTime.MinValue; }

        public void Add(string text, DateTime nowUtc)
        {
            if (string.IsNullOrEmpty(text)) return;
            _text.Append(text);
            _last = nowUtc;
        }

        /// <summary>Chi trasmetteva ha smesso: niente testo nuovo da <see cref="Quiet"/> e niente lettere in decodifica.</summary>
        public bool Finished(DateTime nowUtc, bool pending) => !pending && nowUtc - _last >= Quiet;

        /// <summary>
        /// Le parole finite. L'ultima conta solo dopo uno spazio, o dopo <see cref="Quiet"/> senza testo nuovo e senza
        /// lettere ancora in decodifica (<paramref name="pending"/>).
        /// </summary>
        public string Complete(DateTime nowUtc, bool pending)
        {
            string s = _text.ToString();
            if (Finished(nowUtc, pending)) return s;
            int i = s.LastIndexOfAny(new[] { ' ', '\n', '\r', '\t' });
            return i < 0 ? "" : s.Substring(0, i + 1);
        }

        private static readonly Regex Shape = new(@"^(?:[A-Z0-9]{1,3}/)?(?:[A-Z]{1,2}|[0-9][A-Z]|[A-Z][0-9])[0-9]{1,2}[A-Z]{1,4}(?:/[A-Z0-9]{1,3})?$", RegexOptions.Compiled);

        /// <summary>
        /// Il nominativo di chi risponde, o null. Chi risponde a un CQ spesso dà il nominativo una volta sola, e molti non sono
        /// nel database dei contest: <see cref="Callsign.Find(string, CallDatabase)"/> da solo li scarta o li cambia in uno simile
        /// (DL5FCW diventava DL5FCO). Qui un nominativo noto o ripetuto vale subito; uno sconosciuto, quando ha finito
        /// (<paramref name="finished"/>), così come è stato letto.
        /// <para>
        /// Quando ha finito si provano anche due errori tipici del decodificatore: la coda del nostro CQ attaccata al nominativo
        /// («KIU3NAP», <paramref name="sent"/> è il testo trasmesso) e uno spazio di troppo dentro il nominativo («K 0LB»).
        /// </para>
        /// <paramref name="valid"/>: prefisso esistente e non il proprio nominativo.
        /// </summary>
        public static string? Answer(string words, CallDatabase? db, bool finished, Func<string, bool> valid, string sent = "")
        {
            var w = Split(words);
            string? found = Callsign.Find(words, db);
            if (found != null && Array.IndexOf(w, found) >= 0) return found;
            if (!finished) return null;
            bool Good(string c) => c.Length >= 4 && !c.EndsWith("5NN", StringComparison.Ordinal) && Shape.IsMatch(c) && valid(c);

            var untailed = Split(WithoutTail(words, sent));
            var joined = new string[Math.Max(0, untailed.Length - 1)];
            for (int i = 0; i < joined.Length; i++) joined[i] = untailed[i] + untailed[i + 1];
            if (db != null)
                foreach (var set in new[] { untailed, joined })
                    if (Array.FindLast(set, c => Good(c) && db.Contains(c)) is { } known) return known;
            foreach (var set in new[] { w, untailed, joined })
                if (Array.FindLast(set, Good) is { } c) return c;
            return null;
        }

        private static string[] Split(string s) => s.Split(new[] { ' ', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries);

        /// <summary>Toglie dall'inizio del testo ascoltato la fine del nostro messaggio, decodificata in ritardo (gli spazi non contano).</summary>
        private static string WithoutTail(string heard, string sent)
        {
            string own = string.Concat(Split(sent.ToUpperInvariant()));
            int cut = 0;
            var sb = new StringBuilder();
            for (int i = 0; i < heard.Length && sb.Length < own.Length; i++)
            {
                if (char.IsWhiteSpace(heard[i])) continue;
                sb.Append(heard[i]);
                if (own.EndsWith(sb.ToString(), StringComparison.Ordinal)) cut = i + 1;
            }
            return heard.Substring(cut);
        }

        /// <summary>La pausa è finita da <paramref name="overdue"/>: aspettare ancora, perché sta arrivando del testo?</summary>
        public bool Hold(DateTime nowUtc, bool pending, TimeSpan overdue) =>
            overdue < MaxHold && (pending || (_text.Length > 0 && nowUtc - _last < Quiet));
    }
}
