using System;
using System.Collections.Generic;
using HfSunSdr.Morse;
using Xunit;

namespace HfSunSdr.Tests
{
    /// <summary>0.9.3: CQ-Automatik – Ruf, Pause, nächster Ruf, Obergrenzen, Antwort, Stopp.</summary>
    public class CqRepeatTests
    {
        private static readonly DateTime T0 = new(2026, 12, 12, 19, 0, 0, DateTimeKind.Utc);

        private static (CqRepeat cq, List<string> log) Make(int maxCalls = 10, double pauseS = 5, double maxMin = 10)
        {
            var cq = new CqRepeat { MaxCalls = maxCalls, Pause = TimeSpan.FromSeconds(pauseS), MaxTime = TimeSpan.FromMinutes(maxMin) };
            var log = new List<string>();
            cq.SendRequested += () => log.Add("send");
            cq.Stopped += r => log.Add("stop:" + r);
            return (cq, log);
        }

        [Fact]
        public void ErsterRufSofortDannPauseDannNaechster()
        {
            var (cq, log) = Make();
            cq.Start(T0);
            Assert.Equal(new[] { "send" }, log);
            Assert.Equal(CqRepeat.Phase.Sending, cq.Current);
            cq.Tick(T0.AddSeconds(30));                 // während des Sendens passiert nichts
            Assert.Single(log);
            cq.TxFinished(T0.AddSeconds(10));           // Ruf fertig: Pause bis 15 s
            Assert.Equal(CqRepeat.Phase.Waiting, cq.Current);
            cq.Tick(T0.AddSeconds(14));
            Assert.Single(log);
            Assert.Equal(0.8, cq.PauseProgress(T0.AddSeconds(14)), 3);
            Assert.Equal(TimeSpan.FromSeconds(1), cq.PauseLeft(T0.AddSeconds(14)));
            cq.Tick(T0.AddSeconds(15));
            Assert.Equal(new[] { "send", "send" }, log);
            Assert.Equal(2, cq.Calls);
            Assert.Equal(CqRepeat.Phase.Sending, cq.Current);
        }

        [Fact]
        public void HoechstzahlRufe()
        {
            var (cq, log) = Make(maxCalls: 2);
            cq.Start(T0);
            cq.TxFinished(T0.AddSeconds(10));
            cq.Tick(T0.AddSeconds(15));
            cq.TxFinished(T0.AddSeconds(25));           // zweiter Ruf fertig = Grenze
            Assert.Equal(new[] { "send", "send", "stop:MaxCalls" }, log);
            Assert.False(cq.Active);
        }

        [Fact]
        public void HoechstdauerAuchInDerPause()
        {
            var (cq, log) = Make(pauseS: 30, maxMin: 1);
            cq.Start(T0);
            cq.TxFinished(T0.AddSeconds(40));
            cq.Tick(T0.AddSeconds(70));                 // Pause vorbei, aber 1 min überschritten
            Assert.Equal(new[] { "send", "stop:MaxTime" }, log);
        }

        [Fact]
        public void AntwortInDerPauseStoppt()
        {
            var (cq, log) = Make();
            cq.Start(T0);
            cq.TxFinished(T0.AddSeconds(10));
            string? Find(string t) => t.Contains("DL1ABC") ? "DL1ABC" : null;
            cq.Heard("DL1ABC", T0.AddSeconds(10.3), Find);   // zu früh: Nachlauf des Decoders
            Assert.True(cq.Active);
            cq.Heard("E E", T0.AddSeconds(11), Find);         // kein Rufzeichen
            Assert.True(cq.Active);
            cq.Heard("DL1ABC DL1ABC", T0.AddSeconds(12), Find);
            Assert.False(cq.Active);
            Assert.Equal("DL1ABC", cq.AnswerCall);
            Assert.Equal(new[] { "send", "stop:Answer" }, log);
        }

        /// <summary>Zeichen für Zeichen wie vom Decoder; „EA8A“ und „EA8AR“ gelten als mögliche Rufzeichen.</summary>
        [Theory]
        [InlineData("EA8ARI ", 0.4)]
        [InlineData("EA8ARI", 0.4)]
        [InlineData("DE EA8ARI EA8ARI K", 0.9)]
        [InlineData("EA8ARI", 1.3)]
        public void RufzeichenErstWennEsFertigIst(string text, double sPerChar)
        {
            var (cq, log) = Make(pauseS: 12);
            cq.Start(T0);
            cq.TxFinished(T0);
            string? Find(string t) => QsoText.Calls(t, w => w.StartsWith("EA8") && w.Length >= 4, "DA6NEL", 1) is { Count: > 0 } l ? l[0] : null;
            for (double s = 0; s < 30 && cq.Active; s += 0.12)
            {
                int n = Math.Clamp((int)((s - 2) / sPerChar), 0, text.Length);
                if (n > 0) cq.Heard(text.Substring(0, n), T0.AddSeconds(s), Find);
                cq.Tick(T0.AddSeconds(s));
            }
            Assert.Equal("EA8ARI", cq.AnswerCall);
            Assert.Equal(new[] { "send", "stop:Answer" }, log);
        }

        /// <summary>Mit dem echten Decoder und cty.dat: Antworten in verschiedenem Tempo, das Rufzeichen kommt vollständig an.</summary>
        [Theory]
        [InlineData("EA8ARI", 22, 1.0)]
        [InlineData("EA8ARI EA8ARI", 18, 1.0)]
        [InlineData("OE5CSP OE5CSP", 25, 0.5)]
        [InlineData("DL0ABC", 20, 1.5)]
        [InlineData("SP9XYZ SP9XYZ", 24, 2.0)]
        [InlineData("EA8ARI", 18, 2.0)]
        [InlineData("EA8ARI EA8ARI", 15, 1.0)]
        [InlineData("DL1ABC", 25, 2.5)]   // später als etwa 3 s: der Decoder hat am Ende von 5 s Pause noch nichts gelesen
        [InlineData("IZ0JNY IZ0JNY", 28, 1.0)]
        public void AntwortMitEchtemDecoder(string text, int wpm, double delayS)
        {
            const int rate = HfSunSdr.Dsp.CwReceiver.Rate, step = 960;   // 120 ms
            var cty = CtyDat.Load("nessun-file.dat");
            var a = new MorseSynth { Wpm = wpm, PitchHz = 700, SnrDb = 20 }.Generate(text);
            var x = new float[(int)(delayS * rate) + a.Length + 8 * rate];
            a.CopyTo(x, (int)(delayS * rate));
            var heard = new System.Text.StringBuilder();
            var rx = new HfSunSdr.Dsp.CwReceiver(700, 100, HfSunSdr.Dsp.DeepCwModel.TryLoad());
            if (rx.Deep is { } d) d.Text += t => heard.Append(t); else rx.Decoder.Text += t => heard.Append(t);
            string preview = "";   // graue Vorschau, wie im Programm
            if (rx.Deep is { } dp) dp.PendingChanged += (t, _) => preview = t.Trim();
            var (cq, _) = Make();
            if (rx.Deep != null) cq.Quiet = TimeSpan.FromSeconds(0.7);
            cq.Start(T0);
            cq.TxFinished(T0);
            for (int i = 0; i + step <= x.Length && cq.Current == CqRepeat.Phase.Waiting; i += step)
            {
                rx.Process(x[i..(i + step)], step, rate);
                var now = T0.AddSeconds((i + step) / (double)rate);
                if (preview.Length > 0) cq.Receiving(now);
                cq.Heard(heard.ToString(), now, t => QsoText.Calls(t, w => cty.Check(w).Valid, "DA6NEL", 1) is { Count: > 0 } l ? l[0] : null);
                cq.Tick(now);
            }
            Assert.Equal(1, cq.Calls);   // kein zweiter CQ dazwischen
            Assert.Equal(text.Split(' ')[0], cq.AnswerCall);
        }

        [Fact]
        public void NichtDazwischenrufenSolangeTextKommt()
        {
            var (cq, log) = Make();                       // Pause 5 s
            cq.Start(T0);
            cq.TxFinished(T0);
            cq.Heard("E", T0.AddSeconds(4.5), _ => null);
            cq.Tick(T0.AddSeconds(5.2));
            Assert.Single(log);                           // wartet
            cq.Receiving(T0.AddSeconds(5.8));             // Vorschau des Decoders zählt auch
            cq.Tick(T0.AddSeconds(7));
            Assert.Single(log);
            cq.Tick(T0.AddSeconds(7.4));                  // 1,5 s Ruhe: weiter
            Assert.Equal(2, cq.Calls);
            // neue Pause: der Text von vorher zählt nicht mehr, Dauertext hält höchstens 5 s auf
            cq.TxFinished(T0.AddSeconds(20));
            for (double s = 20; s < 29.9; s += 0.1) { cq.Receiving(T0.AddSeconds(s)); cq.Tick(T0.AddSeconds(s)); }
            Assert.Equal(2, cq.Calls);
            cq.Receiving(T0.AddSeconds(30)); cq.Tick(T0.AddSeconds(30));
            Assert.Equal(3, cq.Calls);
        }

        [Fact]
        public void FestePauseWennNichtAufAntwortGeachtetWird()
        {
            var (cq, _) = Make();
            cq.StopOnAnswer = false;
            cq.Start(T0);
            cq.TxFinished(T0);
            cq.Receiving(T0.AddSeconds(4.9));
            cq.Tick(T0.AddSeconds(5));
            Assert.Equal(2, cq.Calls);
        }

        [Fact]
        public void AntwortIgnoriertWennAbgeschaltet()
        {
            var (cq, _) = Make();
            cq.StopOnAnswer = false;
            cq.Start(T0);
            cq.TxFinished(T0.AddSeconds(10));
            cq.Heard("DL1ABC", T0.AddSeconds(12), _ => "DL1ABC");
            Assert.True(cq.Active);
        }

        [Fact]
        public void StoppVomBedienerUndZweimalStoppHarmlos()
        {
            var (cq, log) = Make();
            cq.Start(T0);
            cq.Stop(CqRepeat.StopReason.Typing);
            cq.Stop(CqRepeat.StopReason.User);
            cq.TxFinished(T0.AddSeconds(10));
            cq.Tick(T0.AddSeconds(60));
            Assert.Equal(new[] { "send", "stop:Typing" }, log);
            Assert.Equal(CqRepeat.StopReason.Typing, cq.LastStop);
        }

        [Fact]
        public void RestRufeUndRestzeit()
        {
            var (cq, _) = Make(maxCalls: 10, maxMin: 10);
            cq.Start(T0);
            Assert.Equal(9, cq.CallsLeft);
            Assert.Equal(TimeSpan.FromMinutes(8), cq.TimeLeft(T0.AddMinutes(2)));
        }
    }
}
