using System;
using System.IO;
using System.Linq;
using HfSunSdr.Dsp;
using HfSunSdr.Logging;
using HfSunSdr.Morse;
using HfSunSdr.Rig;
using Xunit;

namespace HfSunSdr.Tests
{
    /// <summary>0.9.12: Aufnahme öffnen, Wunschliste, gearbeitete Stationen, Tempo vom Gerät.</summary>
    public class V0912Tests
    {
        private static string Tmp(string ext) => Path.Combine(Path.GetTempPath(), $"cwkey-{Guid.NewGuid():N}{ext}");
        private static string Mp3 => Path.Combine(AppContext.BaseDirectory, "Data", "cq-750hz.mp3");
        private static readonly Lazy<DeepCwModel?> Model = new(() => DeepCwModel.TryLoad());

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void Mp3StereoWirdGelesenUndDekodiert(bool deep)
        {
            var r = Recording.Load(Mp3);
            Assert.InRange(r.Seconds, 14, 18);
            double hz = r.StrongestHz();
            Assert.InRange(hz, 735, 765);
            string t = r.Decode(deep ? Model.Value : null, hz);
            Assert.StartsWith("0:0", t);
            Assert.Contains("DL1ABC", t);
        }

        [Fact]
        public void WavMitZweiSignalenUndPause()
        {
            var a = new MorseSynth { Wpm = 22, PitchHz = 700, SnrDb = 20 }.Generate("CQ DE DL1ABC K");
            var b = new MorseSynth { Wpm = 20, PitchHz = 1100, Amplitude = 0.12 }.Generate("TEST DE PA7RA TEST");
            var x = new float[Math.Max(a.Length * 2 + 8 * 8000, b.Length)];
            a.CopyTo(x, 0); a.CopyTo(x, a.Length + 8 * 8000);
            for (int i = 0; i < b.Length; i++) x[i] += b[i];
            string p = Tmp(".wav");
            try
            {
                WavFile.WriteMono16(p, x, 8000);
                var r = Recording.Load(p);
                double hz = r.StrongestHz();
                Assert.InRange(hz, 685, 715);
                double last = 0;
                string t = r.Decode(Model.Value, hz, null, v => last = v);
                Assert.Equal(1, last);
                Assert.Equal(2, t.Split("DL1ABC").Length - 1);
                Assert.Contains("\n", t);   // nach der langen Pause neue Zeile mit Zeit
                Assert.Contains("PA7RA", r.Decode(Model.Value, 1100));
            }
            finally { File.Delete(p); }
        }

        [Fact]
        public void UebersichtHatDieGewuenschteBreite()
        {
            var r = new Recording(new float[8000 * 30]);
            var o = r.Overview(500);
            Assert.Equal(500, o.Length);
            Assert.All(o, c => Assert.Equal(Spectrum.Bins, c.Length));
            Assert.Empty(new Recording(new float[100]).Overview(500));
        }

        [Theory]
        [InlineData("das ist kein Ton", ".wav")]
        [InlineData("das ist kein Ton", ".mp3")]
        [InlineData("", ".wav")]
        [InlineData("RIFFxxxxWAVE", ".wav")]
        public void KeineAufnahmeGibtKlareMeldung(string inhalt, string ext)
        {
            string p = Tmp(ext);
            File.WriteAllText(p, inhalt);
            try { Assert.Throws<InvalidDataException>(() => Recording.Load(p)); }
            finally { File.Delete(p); }
        }

        [Fact]
        public void WunschlisteMitPlatzhaltern()
        {
            var a = new AwardAction();
            a.SetListText("3y0k  Bouvet\nVP8*  Falkland\nDL0AB?\n\n3Y0K doppelt");
            Assert.Equal(3, a.Stations.Count);
            Assert.Equal("Bouvet", a.Match("3Y0K")!.Country);
            Assert.NotNull(a.Match("vp8abc"));
            Assert.NotNull(a.Match("DL0ABC"));
            Assert.Null(a.Match("DL0AB"));
            Assert.Null(a.Match("DL1ABC"));
            a.SetListText("DL1ABC");
            Assert.NotNull(a.Match("DL1ABC"));
            Assert.Null(a.Match("3Y0K"));
        }

        [Fact]
        public void GearbeitetAufDiesemOderAnderemBand()
        {
            var log = new AdifLog();
            var t = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
            log.Add(new LoggedQso("PA7RA", "10m", t, ""));
            log.Add(new LoggedQso("PA7RA", "40m", t.AddDays(1), ""));
            log.Add(new LoggedQso("PA7RA/P", "40M", t.AddDays(2), ""));
            Assert.Equal(WorkedState.New, WorkedInfo.Of(log, "DL1ABC", "80m", out var b0));
            Assert.Empty(b0);
            Assert.Equal(WorkedState.OtherBand, WorkedInfo.Of(log, "PA7RA", "80m", out var b1));
            Assert.Equal(new[] { "40m", "10m" }, b1.ToArray());
            Assert.Equal(WorkedState.ThisBand, WorkedInfo.Of(log, "PA7RA/M", "10m", out _));
            Assert.Equal(WorkedState.OtherBand, WorkedInfo.Of(log, "PA7RA", null, out _));
        }

        [Fact]
        public void TempoFolgtDemGeraet()
        {
            var f = new SpeedFollow();
            var t = new DateTime(2026, 12, 26, 12, 0, 0, DateTimeKind.Utc);
            Assert.Null(f.Next(false, 0, false, t));
            Assert.Null(f.Next(true, 0, false, t));          // noch keine Antwort auf KS
            Assert.Equal(22, f.Next(true, 22, false, t));    // beim Verbinden gilt das Gerät
            Assert.Null(f.Next(true, 22, false, t));
            Assert.Equal(25, f.Next(true, 25, false, t));    // am Knopf verstellt
            // CWKey setzt 18: die alte Meldung (25) darf das Feld nicht zurückstellen
            f.Set(18, t);
            Assert.Null(f.Next(true, 25, false, t.AddSeconds(1)));
            Assert.Null(f.Next(true, 18, false, t.AddSeconds(4)));
            // Sendung mit „>“: Tempo ändert sich nur vorübergehend
            Assert.Null(f.Next(true, 20, true, t.AddSeconds(10)));
            Assert.Null(f.Next(true, 20, false, t.AddSeconds(11)));
            Assert.Null(f.Next(true, 18, false, t.AddSeconds(14)));
            // neu verbunden: wieder das Gerät
            Assert.Null(f.Next(false, 0, false, t.AddSeconds(20)));
            Assert.Equal(18, f.Next(true, 18, false, t.AddSeconds(21)));
        }
    }
}
