// CWKey FT-991A Edition (DA6NEL) — lange CW-Texte über den Textspeicher des Funkgeräts
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using HfSunSdr.Yaesu;
using Xunit;

namespace HfSunSdr.Tests
{
    public class LongCwTextTests
    {
        private const int Wpm = 50;
        private const string Report = "DL1ABC DE DO8XC TNX FER CALL UR RST 599 599 = OP FRANK = HW? DL1ABC DE DO8XC K";
        /// <summary>Zwei Stücke wie beim Rapport, aber schnell gesendet.</summary>
        private const string Quick = "TEE ITE TEE ITE TEE ITE TEE ITE TEE ITE TEE ITE TEE ITE TEE";

        /// <summary>Annahme: Das Gerät läuft verzögert an und lehnt KM/KY mit «?» ab, solange es noch sendet.</summary>
        private sealed class FakeRadio
        {
            public readonly List<string> Sent = new();
            public int Rejected, IgnorePlays;
            public bool FullBreakIn;
            public readonly Ft991Client Client;
            private readonly Stopwatch _sw = Stopwatch.StartNew();
            private string _memory = "";
            private double _from, _until;
            private List<int> _elements = new();
            private readonly object _lock = new();

            public FakeRadio()
            {
                Client = new Ft991Client("COM5") { Link = Receive };
                foreach (var a in new[] { "ID0670", "FA003540000", "MD03", "BI1", "TX0", "KS0" + Wpm }) Client.OnAnswer(a);
            }

            private bool Receive(string commands)
            {
                lock (_lock)
                    foreach (var c in commands.Split(';', StringSplitOptions.RemoveEmptyEntries))
                    {
                        double now = _sw.Elapsed.TotalMilliseconds;
                        if (c == "TX") Client.OnAnswer(KeyDown(now) ? "TX2" : "TX0");
                        else if (c.StartsWith("KM") || c.StartsWith("KY"))
                        {
                            if (now < _until) { Rejected++; Client.OnAnswer("?"); }
                            else if (c.StartsWith("KM")) _memory = c.Substring(3).TrimEnd('}');
                            else if (Sent.Count > 0 && IgnorePlays > 0) IgnorePlays--;
                            else
                            {
                                Sent.Add(_memory.Trim());
                                _elements = YaesuCat.Elements(_memory);
                                _from = now + 250;
                                _until = _from + YaesuCat.DurationMs(_memory, Wpm);
                            }
                        }
                    }
                return true;
            }

            private bool KeyDown(double now)
            {
                if (now < _from || now >= _until) return false;
                if (!FullBreakIn) return true;
                double t = _from;
                foreach (int e in _elements) { t += Math.Abs(e) * 1200.0 / Wpm; if (now < t) return e > 0; }
                return false;
            }
        }

        private static async Task SendAsync(FakeRadio r, params string[] texts)
        {
            var done = new TaskCompletionSource();
            r.Client.CwQueueEmpty += () => done.TrySetResult();
            foreach (var t in texts) await r.Client.SendCwAsync(t);
            await done.Task.WaitAsync(TimeSpan.FromSeconds(40));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task ReportIsSentCompletely(bool fullBreakIn)
        {
            var r = new FakeRadio { FullBreakIn = fullBreakIn };
            await SendAsync(r, Report + " ");
            Assert.Equal(Report, string.Join(" ", r.Sent));
            Assert.Equal(2, r.Sent.Count);
            Assert.Equal(0, r.Rejected);
        }

        [Fact]
        public async Task SecondMacroWaitsForTheFirst()
        {
            var r = new FakeRadio();
            await SendAsync(r, "TU 73 ", "QRZ? ");
            Assert.Equal(new[] { "TU 73", "QRZ?" }, r.Sent);
            Assert.Equal(0, r.Rejected);
        }

        [Fact]
        public async Task LostPartIsRepeatedOnce()
        {
            var r = new FakeRadio { IgnorePlays = 1 };
            await SendAsync(r, Quick + " ");
            Assert.Equal(Quick, string.Join(" ", r.Sent));
        }

        [Fact]
        public async Task GivesUpAfterOneRepeat()
        {
            var r = new FakeRadio { IgnorePlays = 9 };
            var log = new List<string>();
            r.Client.Log += log.Add;
            await SendAsync(r, Quick + " ");
            Assert.Single(r.Sent);
            Assert.Equal(7, r.IgnorePlays);
            Assert.Contains(log, l => l.StartsWith("CW:"));
        }

        [Fact]
        public async Task StopDropsTheRest()
        {
            var r = new FakeRadio();
            await r.Client.SendCwAsync(Quick + " ");
            await Task.Delay(500);
            await r.Client.StopCwAsync();
            await Task.Delay(3000);
            Assert.Single(r.Sent);
        }
    }
}
