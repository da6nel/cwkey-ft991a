// CWKey FT-991A Edition (DA6NEL) — das WPM-Feld folgt dem Tempo am Funkgerät. Idee von JI0VIF (CWK for Yaesu).
// SPDX-License-Identifier: GPL-3.0-or-later

using System;

namespace HfSunSdr.Rig
{
    /// <summary>
    /// Entscheidet, wann das am Gerät eingestellte Tempo übernommen wird: beim Verbinden und wenn es sich am Gerät ändert.
    /// Nicht während einer Sendung (dort ändern „&gt;“ und „&lt;“ das Tempo) und nicht kurz nachdem CWKey selbst eins gesetzt hat.
    /// </summary>
    public sealed class SpeedFollow
    {
        public static readonly TimeSpan HoldTime = TimeSpan.FromSeconds(3);
        private int _last;
        private DateTime _until;

        /// <summary>CWKey hat selbst <paramref name="wpm"/> eingestellt: Meldungen der nächsten Sekunden können noch das alte Tempo sein.</summary>
        public void Set(int wpm, DateTime now) { _last = wpm; _until = now + HoldTime; }

        /// <summary>Neues Tempo oder null, wenn sich am Gerät nichts geändert hat.</summary>
        public int? Next(bool ready, int radioWpm, bool sending, DateTime now)
        {
            if (!ready) { _last = 0; return null; }
            if (sending) { _until = now + HoldTime; return null; }
            if (radioWpm <= 0 || now < _until || radioWpm == _last) return null;
            _last = radioWpm;
            return radioWpm;
        }
    }
}
