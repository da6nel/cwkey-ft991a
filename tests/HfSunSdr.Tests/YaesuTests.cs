using System;
using System.Linq;
using HfSunSdr.Yaesu;
using Xunit;

namespace HfSunSdr.Tests
{
    public class YaesuTests
    {
        [Fact]
        public void MemoryTextKeepsOnlyRadioCharacters()
        {
            Assert.Equal("CQ DE DA6NEL + 1 TEST", YaesuCat.MemoryText("cq de da6nel |AR| #1 ; test}"));
            Assert.Equal("5NN (", YaesuCat.MemoryText("5nn |KN|"));
        }

        [Fact]
        public void ChunksFitTheTextMemory()
        {
            string t = string.Join(" ", Enumerable.Repeat("TEST", 30));
            var ch = YaesuCat.Chunks(t);
            Assert.All(ch, c => Assert.True(c.Length <= 49));
            Assert.Equal(t, string.Concat(ch));
        }

        [Fact]
        public void CommandsAreBuiltLikeTheCatManual()
        {
            Assert.Equal("FA014025000;", YaesuCat.SetFreq('A', 14_025_000));
            Assert.Equal("KM5CQ};", YaesuCat.KeyerMemory(5, "CQ"));
            Assert.Equal("KY6;", YaesuCat.PlayMemory(1));
            Assert.Equal("KYA;", YaesuCat.PlayMemory(5));
            Assert.Equal('7', YaesuCat.ModeCode("cw", cwLower: true));
            Assert.Equal('C', YaesuCat.ModeCode("digu"));
        }

        [Fact]
        public void ParisTimingAt20Wpm()
        {
            Assert.Equal(3000, YaesuCat.DurationMs("PARIS ", 20), 3);
            Assert.Equal(600, YaesuCat.PitchFromKp(30));
            Assert.Equal(-73, YaesuCat.SMeterDbm(130), 2);
        }

        [Fact]
        public void AnswersUpdateTheState()
        {
            var c = new Ft991Client("COM5");
            foreach (var a in new[] { "ID0670", "FA014025000", "MD07", "TX0", "KP30", "FT1", "FB014026000", "KS025" }) c.OnAnswer(a);
            Assert.True(c.Ready);
            Assert.Equal("FT-991A", c.Device);
            Assert.Equal(14_025_000, c.FreqA);
            Assert.Equal(14_026_000, c.FreqB);
            Assert.True(c.IsCw && c.IsCwLower && c.Split);
            Assert.Equal(600, c.CwPitchHz);
            Assert.Equal(25, c.CwMacrosSpeed);
            // CW-L: NF a ↔ HF Anzeige + Pitch − a
            Assert.Equal(14_025_000 + 600 - 1500, c.IqCenter(1500));
            c.OnAnswer("MD03");
            Assert.Equal(14_025_000 - 600 + 1500, c.IqCenter(1500));
        }

        [Fact]
        public void AudioBecomesOneSidedIq()
        {
            var conv = new AudioToIq();
            int n = 48000;
            var x = new float[n];
            for (int i = 0; i < n; i++) x[i] = (float)(0.5 * Math.Sin(2 * Math.PI * 2100 * i / 48000.0));
            var iq = conv.Process(x, n, false, out int pairs);
            Assert.Equal(16000, pairs);
            double P(double f)
            {
                double re = 0, im = 0;
                for (int k = 4000; k < pairs; k++)
                {
                    double w = -2 * Math.PI * f * k / AudioToIq.OutRate;
                    double I = iq[2 * k], Q = iq[2 * k + 1];
                    re += I * Math.Cos(w) - Q * Math.Sin(w);
                    im += I * Math.Sin(w) + Q * Math.Cos(w);
                }
                return Math.Sqrt(re * re + im * im) / (pairs - 4000);
            }
            Assert.True(P(600) > 0.4);
            Assert.True(P(-600) < 0.004);
        }

        [Fact]
        public void ToneCwHasExactTimingAndSoftEdges()
        {
            var echoes = new System.Collections.Generic.List<(long sample, string echo)>();
            // PARIS bei 20 WPM = 3 s; 100 ms Vorlauf, 40 ms Nachlauf
            var pcm = YaesuCat.ToneCw("PARIS ", 20, 700, 0.5, 5, 48000, 100, 40, echoes);
            Assert.Equal(48000 * 3 + 4800 + 1920, pcm.Length);
            Assert.Equal("PARIS ", string.Concat(echoes.Select(e => e.echo)));
            // Vorlauf still, Flanke weich (erster Wert des ersten Punkts ist 0), Spitze nicht über dem Pegel
            Assert.True(pcm.Take(4800).All(v => v == 0));
            Assert.Equal(0f, pcm[4800]);
            Assert.True(pcm.Max() <= 0.5001f);
        }

        [Fact]
        public void DataLsbCountsAsCwInToneMode()
        {
            var c = new Ft991Client("COM5", keying: YaesuKeying.Audio);
            foreach (var a in new[] { "ID0670", "FA003558600", "MD08", "KP40" }) c.OnAnswer(a);
            Assert.True(c.IsCw && c.IsCwLower && c.DataMode);
            // DATA-LSB: NF a ↔ HF Anzeige − a, ohne Pitch-Versatz
            Assert.Equal(3_558_600 - 1500, c.IqCenter(1500));
        }

        [Fact]
        public void UploadReasonsAreShort()
        {
            Lang.German = true; Lang.English = true;
            try
            {
                Assert.Equal("Duplikat", HfSunSdr.Logging.QrzLogbook.QrzReason("Unable to add QSO to database: duplicate"));
                Assert.Equal("API-Schlüssel ungültig", HfSunSdr.Logging.QrzLogbook.QrzReason("invalid api key"));
            }
            finally { Lang.German = false; Lang.English = false; }
        }

        [Fact]
        public void FrenchTextsAreUsed()
        {
            try
            {
                Lang.Init("fr");
                Assert.True(Lang.French && !Lang.German);
                Assert.Equal("fr", Lang.Code);
                Assert.Equal("quatre", Lang.T("quattro", "four", "vier", "quatre"));
                Assert.Equal("four", Lang.T("quattro", "four"));
                Assert.Equal("doublon", HfSunSdr.Logging.QrzLogbook.QrzReason("Unable to add QSO to database: duplicate"));
                Assert.Equal("fr", Lang.FromLocale("fr_FR.UTF-8"));
                Assert.Equal("en", Lang.FromLocale("es_ES"));
                Lang.Init("de");
                Assert.True(Lang.German && !Lang.French);
            }
            finally { Lang.German = false; Lang.French = false; Lang.English = false; }
        }

        [Fact]
        public void QrzAnswerIsParsed()
        {
            var a = HfSunSdr.Logging.QrzLogbook.ParseAnswer("RESULT=FAIL&REASON=Unable+to+add+QSO%3A+duplicate&EXTENDED=");
            Assert.Equal("FAIL", a["RESULT"]);
            Assert.Equal("Unable to add QSO: duplicate", a["REASON"]);
            Assert.Equal("123", HfSunSdr.Logging.QrzLogbook.ParseAnswer("RESULT=OK&LOGID=123&COUNT=1")["LOGID"]);
        }

        [Fact]
        public void ExplicitCwSideband()
        {
            Assert.Equal('3', YaesuCat.ModeCode("cwu", cwLower: true));
            Assert.Equal('7', YaesuCat.ModeCode("cwl"));
            Assert.Equal("CW", RigctldClient.HamlibMode("cwu", cwLower: true));
        }

        [Fact]
        public void HamlibModes()
        {
            Assert.Equal("cw", RigctldClient.ModeName("CWR", out bool lower));
            Assert.True(lower);
            Assert.Equal("digu", RigctldClient.ModeName("PKTUSB", out lower));
            Assert.False(lower);
            Assert.Equal("CWR", RigctldClient.HamlibMode("cw", cwLower: true));
            Assert.Equal("14025000", RigctldClient.Value("Frequency: 14025000"));
        }
    }
}
