using System;
using System.IO;
using HfSunSdr.Logging;
using HfSunSdr.Morse;
using Xunit;

namespace HfSunSdr.Tests
{
    /// <summary>0.8: Contest-Log, Cabrillo-Spalten wie im DARC-Musterlog, Austausch aus dem Text.</summary>
    public class ContestTests
    {
        [Fact]
        public void QsoZeileWieImDarcMusterlog()
        {
            var q = new ContestQso(new DateTime(2013, 1, 13, 9, 0, 0, DateTimeKind.Utc), 28_002_000, "VK4DX", "599", "001 Z06", "599", "1", 1);
            Assert.Equal("QSO: 28002 CW 2013-01-13 0900 DQ4W          599 001  Z06    VK4DX         599 1    -      0",
                ContestLog.QsoLine(q, "DQ4W", 2, 2, true));
            var q2 = new ContestQso(new DateTime(2013, 1, 13, 9, 2, 0, DateTimeKind.Utc), 28_033_000, "DR1A", "599", "003 Z06", "599", "4 L06", 3);
            Assert.Equal("QSO: 28033 CW 2013-01-13 0902 DQ4W          599 003  Z06    DR1A          599 4    L06    0",
                ContestLog.QsoLine(q2, "DQ4W", 2, 2, true));
        }

        [Fact]
        public void LogWirdGespeichertGelesenUndExportiert()
        {
            string path = Path.Combine(Path.GetTempPath(), $"contest-{Guid.NewGuid():N}.adi");
            var log = new ContestLog(path);
            log.Add(new ContestQso(new DateTime(2027, 1, 10, 9, 12, 0, DateTimeKind.Utc), 28_025_000, "OK2PVF", "599", "041 S55", "599", "117", 41), "DA6NEL", "DARC-10");
            log.Add(new ContestQso(new DateTime(2027, 1, 10, 9, 14, 0, DateTimeKind.Utc), 28_027_000, "DL1ABC", "599", "042 S55", "599", "088 R01", 42), "DA6NEL", "DARC-10");
            var back = ContestLog.Load(path);
            File.Delete(path);
            Assert.Equal(2, back.Qsos.Count);
            Assert.Equal("088 R01", back.Qsos[1].ExchRcvd);
            Assert.Equal(42, back.Qsos[1].Nr);
            Assert.Equal(28_027_000, back.Qsos[1].FreqHz);
            Assert.True(back.IsDupe("DL1ABC/P", 28_030_000));
            Assert.False(back.IsDupe("DL1ABC", 7_030_000));
            string cab = ContestLog.ToCabrillo(new CabrilloHeader { Contest = "DARC-10", Callsign = "DA6NEL", Band = "10M", Specific = "S55", CreatedBy = "CWKey" }, back.Qsos, 2, 2, true);
            Assert.StartsWith("START-OF-LOG: 3.0\r\n", cab);
            Assert.Contains("CONTEST: DARC-10\r\n", cab);
            Assert.Contains("SPECIFIC: S55\r\n", cab);
            Assert.Contains("QSO: 28027 CW 2027-01-10 0914 DA6NEL        599 042  S55    DL1ABC        599 088  R01    0\r\n", cab);
            Assert.EndsWith("END-OF-LOG:\r\n", cab);
            Assert.Contains("<SRX_STRING:7>088 R01", back.ToAdif("DA6NEL", "DARC-10"));
            // bearbeiten, Zeitraum, löschen: Datei wird neu geschrieben
            string p2 = Path.Combine(Path.GetTempPath(), $"contest-{Guid.NewGuid():N}.adi");
            var ed = new ContestLog(p2);
            foreach (var x in back.Qsos) ed.Add(x, "DA6NEL", "DARC-10");
            ed.Replace(ed.Qsos[1], ed.Qsos[1] with { Nr = 40, ExchSent = "040 S55" }, "DA6NEL", "DARC-10");
            var outside = ed.Outside(new DateTime(2027, 1, 10, 9, 13, 0, DateTimeKind.Utc), null);
            Assert.Single(outside);
            ed.Remove(outside, "DA6NEL", "DARC-10");
            var again = ContestLog.Load(p2);
            File.Delete(p2); File.Delete(p2 + ".bak");
            Assert.Single(again.Qsos);
            Assert.Equal(40, again.Qsos[0].Nr);
            Assert.Equal("040 S55", again.Qsos[0].ExchSent);
        }

        [Fact]
        public void AustauschAusDemText()
        {
            Assert.Equal("117 R01", QsoText.Exchange("DA6NEL 5NN 117 R01 TU", 2));
            Assert.Equal("109", QsoText.Exchange("DA6NEL 5NN 1TN", 2));
            Assert.Equal("S55", QsoText.Exchange("UR 599 S55 S55", 1));
            Assert.Equal("088", QsoText.Exchange("5NN 088 TU", 2));
            Assert.Null(QsoText.Exchange("CQ TEST DL1ABC", 2));
            Assert.Equal("DARC-10", ContestPreset.Find("darc10").CabrilloId);
            Assert.Equal("599", QsoText.ExchangeRst("UR RST 579 579 = DA6NEL 5NN 117 TU"));
            Assert.Equal("579", QsoText.ExchangeRst("DA6NEL 579 088 R01"));
        }
    }
}
