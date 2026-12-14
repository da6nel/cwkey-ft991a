using System;
using System.IO;
using System.Linq;
using HfSunSdr.Logging;
using HfSunSdr.Rig;
using HfSunSdr.Yaesu;
using Xunit;

namespace HfSunSdr.Tests
{
    /// <summary>0.9.7: Lizenzwächter, Geräteleiste (CAT), Logbuch, HRDLog.</summary>
    public class V097Tests
    {
        [Fact]
        public void ClassE_Bands_And_Power()
        {
            Assert.True(License.Check("E", 3_540_000).Allowed);
            Assert.Equal(100, License.Check("E", 3_540_000).MaxW);
            Assert.False(License.Check("E", 7_025_000).Allowed);
            Assert.False(License.Check("E", 14_030_000).Allowed);
            Assert.True(License.Check("E", 21_030_000).Allowed);
            Assert.True(License.Check("E", 28_040_000).Allowed);
            Assert.Equal(75, License.Check("E", 1_860_000).MaxW);
            Assert.Equal(10, License.Check("E", 1_950_000).MaxW);
            Assert.Equal(75, License.Check("E", 144_050_000).MaxW);
            Assert.True(License.Check("", 7_025_000).Allowed);
            Assert.True(License.Check("", 7_025_000).Unset);
            Assert.True(License.Check("A", 7_025_000).Allowed);
            Assert.False(License.Check("N", 3_540_000).Allowed);
            Assert.True(License.Check("N", 28_040_000).Allowed);
            Assert.False(License.BandAllowed("E", BandPlan.ByName("40 m")!));
            Assert.True(License.BandAllowed("E", BandPlan.ByName("160 m")!));
        }

        [Fact]
        public void Ft991_Filter_And_Controls_From_Cat()
        {
            var c = new Ft991Client("COM5");
            c.OnAnswer("MD03");
            c.OnAnswer("NA01");
            c.OnAnswer("SH010");
            Assert.Equal(500, c.FilterHz);
            c.OnAnswer("SH006");
            Assert.Equal(300, c.FilterHz);
            c.OnAnswer("NB01"); c.OnAnswer("NR01"); c.OnAnswer("BC00"); c.OnAnswer("RA01"); c.OnAnswer("PA02"); c.OnAnswer("PC050");
            Assert.True(c.NoiseBlanker);
            Assert.True(c.NoiseReduction);
            Assert.False(c.AutoNotch);
            Assert.True(c.Attenuator);
            Assert.Equal(2, c.Preamp);
            Assert.Equal(50, c.PowerW);
            Assert.Equal(10, YaesuCat.WidthIndex(500, true));
            Assert.Equal(17, YaesuCat.WidthIndex(3000, true));
            Assert.Equal(12, YaesuCat.WidthIndex(1200, true));
            Assert.Equal("PC050;", YaesuCat.SetPower(50, 3_540_000));
            Assert.Equal("PC050;", YaesuCat.SetPower(100, 144_100_000));
        }

        [Fact]
        public void LogBook_Roundtrip_And_Edit()
        {
            string dir = Path.Combine(Path.GetTempPath(), "cwk097-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            string file = Path.Combine(dir, "test.adi");
            var q = new Qso { Call = "DL1ABC", StartUtc = new DateTime(2026, 12, 14, 18, 52, 0, DateTimeKind.Utc), EndUtc = new DateTime(2026, 12, 14, 18, 55, 0, DateTimeKind.Utc), FrequencyHz = 3_540_200, Name = "Peter", Qth = "Dresden", StationCall = "DA6NEL" };
            Adif.AppendToFile(Adif.Record(q), file);
            var book = LogBook.Load(file);
            Assert.Single(book.Entries);
            var e = book.Entries[0];
            Assert.Equal("DL1ABC", e.Call);
            Assert.Equal("80m", e.Band);
            Assert.Equal(3_540_200, e.FreqHz);
            Assert.Equal("DL1ABC|20261214|185200|80m", e.Key);
            var n = e.Clone();
            n.Name = "Pit";
            n.Locator = "jo61ua";
            book.Entries[0] = n;
            book.Save();
            var again = LogBook.Load(file);
            Assert.Equal("Pit", again.Entries[0].Name);
            Assert.Equal("JO61UA", again.Entries[0].Locator);
            Assert.Equal("DA6NEL", again.Entries[0].Get("STATION_CALLSIGN"));
            Assert.True(File.Exists(file + ".bak"));

            var st = UploadState.Load(file);
            st.Get(n.Key).Qrz = "fail";
            st.Save();
            Assert.Equal(1, UploadState.Load(file).Failed());
            Directory.Delete(dir, true);
        }

        [Fact]
        public void LogCheck_Finds_Problems()
        {
            LogEntry E(string call, int min, string rr = "599", long hz = 3_540_000)
            {
                var e = new LogEntry { Call = call, Utc = new DateTime(2026, 12, 14, 18, min, 0, DateTimeKind.Utc), RstSent = "599", RstRcvd = rr };
                e.FreqHz = hz;
                return e;
            }
            var list = new[] { E("DL1ABC", 0), E("DL1ABR?", 5), E("OK1RR", 10, rr: ""), E("OK2PVF", 20), E("OK2PVF", 23), E("SP6JLW", 30, hz: 7_020_000) };
            var issues = LogCheck.Run(list, "E");
            Assert.Contains(issues, i => i.Entry.Call == "DL1ABR?" && i.Severe);
            Assert.Contains(issues, i => i.Entry.Call == "OK1RR");
            Assert.Contains(issues, i => i.Entry.Call == "OK2PVF");
            Assert.Contains(issues, i => i.Entry.Call == "SP6JLW" && i.Severe);
            Assert.DoesNotContain(issues, i => i.Entry.Call == "DL1ABC");
            Assert.True(LogCheck.CallLooksValid("DA6NEL"));
            Assert.True(LogCheck.CallLooksValid("OE/DL1ABC/P"));
            Assert.False(LogCheck.CallLooksValid("DL1AB?"));
        }

        [Fact]
        public void HrdLog_Answer()
        {
            Assert.True(HrdLog.ParseAnswer("<?xml version=\"1.0\"?><NewEntryResponse><insert>1</insert></NewEntryResponse>").ok);
            var bad = HrdLog.ParseAnswer("<NewEntryResponse><error>Invalid token</error></NewEntryResponse>");
            Assert.False(bad.ok);
            Assert.Equal("Invalid token", bad.message);
            Assert.Equal("80", ClubLog.BandId("80m"));
            Assert.Equal("70", ClubLog.BandId("70cm"));
        }
    }
}
