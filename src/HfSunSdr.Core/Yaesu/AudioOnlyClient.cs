// CWKey FT-991A Edition (DA6NEL) — Verbindungsart „Nur Audio“: nur mithören und dekodieren, keine COM-Schnittstelle, nie
// senden. Für den Betrieb neben einem Programm, das CAT und Tastung hält (z. B. N1MM Logger+). Wahlweise liest CWKey die
// RadioInfo-Rundsendung von N1MM (UDP, Standard-Port 12060) mit: Frequenz, Mode und „sendet gerade“.
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace HfSunSdr.Yaesu
{
    /// <summary>Was aus einem N1MM-RadioInfo-Paket gelesen wurde.</summary>
    public readonly record struct RadioInfo(long FreqHz, long TxFreqHz, string Mode, bool Transmitting, int RadioNr);

    public sealed class AudioOnlyClient : ClassicRadio
    {
        private readonly bool _n1mm;
        private readonly int _udpPort;
        private UdpClient? _udp;
        private Task? _loop;
        private DateTime _lastInfo = DateTime.MinValue;
        private bool _infoNoted;

        public AudioOnlyClient(string audioDevice, bool n1mm, int udpPort, bool cwDirectFreq)
            : base(YaesuKeying.Memory, "", audioDevice, cwDirectFreq)
        {
            _n1mm = n1mm;
            _udpPort = Math.Clamp(udpPort, 1, 65535);
        }

        public override string LinkName => Lang.T("Solo audio", "Audio only", "Nur Audio", "Audio seul");
        public override string Endpoint => _n1mm ? $"UDP {_udpPort}" : "Audio";
        /// <summary>True, solange in den letzten 30 s ein RadioInfo von N1MM kam.</summary>
        public bool N1mmAlive => _n1mm && (DateTime.UtcNow - _lastInfo).TotalSeconds < 30;
        public bool N1mmEnabled => _n1mm;

        public override void Start()
        {
            Modulation = "cw";
            LowerSideband = false;
            StartAudio();
            Connected = true;
            Ready = true;
            Status = Lang.T("Solo audio: CWKey decodifica soltanto", "Audio only: CWKey only decodes", "Nur Audio: CWKey dekodiert nur mit", "Audio seul : CWKey ne fait que décoder");
            Write(Lang.T("Solo audio: nessuna porta COM, nessuna trasmissione", "Audio only: no COM port, never transmits", "Nur Audio: keine COM-Schnittstelle, CWKey sendet nicht", "Audio seul : pas de port COM, n’émet jamais"));
            OnReady();
            if (_n1mm) _loop ??= Task.Run(ListenAsync);
            Changed();
        }

        private async Task ListenAsync()
        {
            try
            {
                var u = new UdpClient();
                u.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                u.Client.Bind(new IPEndPoint(IPAddress.Any, _udpPort));
                _udp = u;
                Write(Lang.T($"N1MM: ascolto RadioInfo su UDP {_udpPort}", $"N1MM: listening for RadioInfo on UDP {_udpPort}", $"N1MM: warte auf RadioInfo an UDP-Port {_udpPort}", $"N1MM : attente de RadioInfo sur UDP {_udpPort}"));
            }
            catch (Exception ex)
            {
                Write(Lang.T($"N1MM: porta UDP {_udpPort} non disponibile ({ex.Message})", $"N1MM: UDP port {_udpPort} not available ({ex.Message})", $"N1MM: UDP-Port {_udpPort} nicht verfügbar ({ex.Message})", $"N1MM : port UDP {_udpPort} non disponible ({ex.Message})"));
                return;
            }
            var ct = Cts.Token;
            while (!ct.IsCancellationRequested)
            {
                UdpReceiveResult r;
                try { r = await _udp.ReceiveAsync(ct); }
                catch (OperationCanceledException) { break; }
                catch (ObjectDisposedException) { break; }
                catch (Exception ex) { TraceLine("! N1MM UDP: " + ex.Message); await Task.Delay(500); continue; }
                string xml;
                try { xml = Encoding.UTF8.GetString(r.Buffer); } catch { continue; }
                var info = ParseRadioInfo(xml);
                if (info == null) continue;
                Apply(info.Value);
            }
        }

        private void Apply(RadioInfo i)
        {
            _lastInfo = DateTime.UtcNow;
            if (!_infoNoted) { _infoNoted = true; Write(Lang.T("N1MM: frequenza ricevuta", "N1MM: frequency received", "N1MM: Frequenz empfangen", "N1MM : fréquence reçue")); }
            bool changed = false;
            if (i.FreqHz > 0 && i.FreqHz != FreqA) { FreqA = i.FreqHz; changed = true; }
            long tx = i.TxFreqHz > 0 ? i.TxFreqHz : i.FreqHz;
            bool split = tx > 0 && i.FreqHz > 0 && tx != i.FreqHz;
            if (tx != FreqB) { FreqB = tx; changed = true; }
            if (split != Split) { Split = split; changed = true; }
            if (i.Transmitting != Trx) { Trx = i.Transmitting; changed = true; }
            string m = (i.Mode ?? "").Trim().ToUpperInvariant();
            if (m.Length > 0)
            {
                bool cw = m.StartsWith("CW");
                bool lower = m == "CW-R" || m == "CWR" || m == "LSB";
                string mod = cw ? "cw" : m.ToLowerInvariant();
                if (mod != Modulation || lower != LowerSideband) { Modulation = mod; LowerSideband = lower; changed = true; }
            }
            if (changed) Changed();
        }

        /// <summary>
        /// Liest ein N1MM-RadioInfo-Paket (XML). Freq und TXFreq stehen in Zehn-Hertz-Schritten (1410000 = 14,100 MHz),
        /// IsTransmitting als True/False. Andere Pakete (Spots, Kontakte) ergeben null.
        /// </summary>
        public static RadioInfo? ParseRadioInfo(string xml)
        {
            if (string.IsNullOrEmpty(xml) || xml.IndexOf("<RadioInfo", StringComparison.OrdinalIgnoreCase) < 0) return null;
            static string Tag(string x, string name)
            {
                var m = Regex.Match(x, $"<{name}>\\s*([^<]*?)\\s*</{name}>", RegexOptions.IgnoreCase);
                return m.Success ? m.Groups[1].Value : "";
            }
            static long Hz(string v) => long.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out long t) && t > 0 ? t * 10 : 0;
            long f = Hz(Tag(xml, "Freq"));
            long tx = Hz(Tag(xml, "TXFreq"));
            string mode = Tag(xml, "Mode");
            string trx = Tag(xml, "IsTransmitting");
            bool sending = trx.Equals("true", StringComparison.OrdinalIgnoreCase) || trx == "1";
            int.TryParse(Tag(xml, "RadioNr"), NumberStyles.Integer, CultureInfo.InvariantCulture, out int nr);
            if (f <= 0 && tx <= 0) return null;
            return new RadioInfo(f, tx, mode, sending, nr);
        }

        // ================================================================ keine Steuerung, kein Senden

        /// <summary>Frequenz von Hand (Bandwahl, Mausrad): nur in CWKey, das Funkgerät wird nicht verstellt.</summary>
        public override Task<bool> SetFreqAAsync(long hz)
        {
            if (hz <= 0) return Task.FromResult(false);
            FreqA = hz; FreqB = hz; Split = false;
            Changed();
            return Task.FromResult(true);
        }
        public override Task<bool> SetFreqBAsync(long hz) => Task.FromResult(false);
        public override Task<bool> SetSplitAsync(bool on) => Task.FromResult(false);
        public override Task<bool> SetXitAsync(bool on, int hz) => Task.FromResult(false);
        public override Task<bool> SetModulationAsync(string mode) => Task.FromResult(false);
        public override Task<bool> SetTrxAsync(bool tx) => Task.FromResult(false);
        public override Task<bool> SetCwMacrosSpeedAsync(int wpm) { CwMacrosSpeed = wpm; return Task.FromResult(true); }

        private bool _sendNoted;
        protected override Task<bool> RadioSendCwAsync(string text, int wpm, CancellationToken ct)
        {
            if (!_sendNoted) { _sendNoted = true; Write(Lang.T("Solo audio: CWKey non trasmette", "Audio only: CWKey does not transmit", "Nur Audio: CWKey sendet nicht – Senden im anderen Programm", "Audio seul : CWKey n’émet pas")); }
            return Task.FromResult(false);
        }
        protected override void RadioStopCw() { }
        protected override void Ptt(bool on) { }

        public override void Dispose()
        {
            try { _udp?.Dispose(); } catch { }
            _udp = null;
            base.Dispose();
        }
    }
}
