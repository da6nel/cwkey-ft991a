using System;
using System.Linq;
using System.Text;
using HfSunSdr.Logging;
using HfSunSdr.Morse;
using HfSunSdr.Rig;
using HfSunSdr.Yaesu;
using Xunit;

namespace HfSunSdr.Tests
{
    /// <summary>Neuerungen 0.7: Bandplan, Locator, QRZ-XML, ADIF lesen, Rapport/Name aus dem Text, Messwerte.</summary>
    public class HighlightsTests
    {
        [Fact]
        public void BandPlanFindsBandAndCwSegment()
        {
            var b = BandPlan.Find(7_025_000);
            Assert.NotNull(b);
            Assert.Equal("40 m", b!.Name);
            Assert.Equal(BandZone.Cw, BandPlan.Zone(7_025_000));
            Assert.Equal(BandZone.Other, BandPlan.Zone(7_100_000));
            Assert.Equal(BandZone.Outside, BandPlan.Zone(7_250_000));
            Assert.Equal("2 m", BandPlan.Find(144_050_000)!.Name);
            Assert.All(BandPlan.Bands, x => Assert.True(x.Contains(x.DefaultHz) && x.InCw(x.DefaultHz)));
            Assert.Equal("7.040", BandPlan.Mhz(7_040_000));
            Assert.Equal(0.125, BandPlan.Position(b, 7_025_000), 3);
        }

        [Fact]
        public void LocatorGivesDistanceAndBearing()
        {
            Assert.True(Locator.TryParse("JO60PU", out double lat, out double lon));
            Assert.InRange(lat, 50.8, 50.9);
            Assert.InRange(lon, 13.2, 13.3);
            Assert.False(Locator.IsValid("XX99"));
            Assert.False(Locator.IsValid("JO6"));
            Assert.True(Locator.TryParse("JO61UB", out double lat2, out double lon2));
            var (km, deg) = Locator.DistanceBearing(lat, lon, lat2, lon2);
            Assert.InRange(km, 30, 60);
            Assert.True(deg > 270 || deg < 90);   // Dresden liegt nördlich/nordöstlich
            var (km2, deg2) = Locator.DistanceBearing(0, 0, 0, 10);
            Assert.InRange(km2, 1100, 1125);
            Assert.InRange(deg2, 89.9, 90.1);
        }

        [Fact]
        public void QrzXmlIsParsed()
        {
            const string login = "<?xml version=\"1.0\" ?><QRZDatabase version=\"1.34\" xmlns=\"http://xmldata.qrz.com\"><Session><Key>abc123</Key><Count>5</Count></Session></QRZDatabase>";
            Assert.Equal("abc123", QrzXml.ParseSession(login).key);
            const string bad = "<?xml version=\"1.0\" ?><QRZDatabase xmlns=\"http://xmldata.qrz.com\"><Session><Error>Username/password incorrect</Error></Session></QRZDatabase>";
            var (k, e) = QrzXml.ParseSession(bad);
            Assert.Equal("", k);
            Assert.Contains("incorrect", e);
            const string hit = "<?xml version=\"1.0\" ?><QRZDatabase xmlns=\"http://xmldata.qrz.com\"><Callsign><call>DL1ABC</call><fname>Peter</fname><name>Müller</name><addr2>Dresden</addr2><grid>jo61ub</grid><country>Germany</country><lat>51.05</lat><lon>13.74</lon></Callsign><Session><Key>abc123</Key></Session></QRZDatabase>";
            var (info, _, ok) = QrzXml.Parse(hit);
            Assert.True(ok);
            Assert.NotNull(info);
            Assert.Equal("DL1ABC", info!.Call);
            Assert.Equal("Peter Müller", info.Name);
            Assert.Equal("Dresden", info.Qth);
            Assert.Equal("JO61UB", info.Grid);
            Assert.Equal(51.05, info.Lat, 2);
            Assert.Equal("PETER", QrzXml.FirstName(info.Name));
            const string timeout = "<?xml version=\"1.0\" ?><QRZDatabase xmlns=\"http://xmldata.qrz.com\"><Session><Error>Session Timeout</Error></Session></QRZDatabase>";
            Assert.False(QrzXml.Parse(timeout).keyOk);
        }

        [Fact]
        public void AdifFileIsRead()
        {
            string rec1 = Adif.Record(new Qso { Call = "DL1ABC", StartUtc = new DateTime(2026, 12, 1, 13, 20, 0, DateTimeKind.Utc), FrequencyHz = 14_030_000, Name = "Peter" });
            string rec2 = Adif.Record(new Qso { Call = "DL1ABC/P", StartUtc = new DateTime(2026, 12, 2, 9, 5, 0, DateTimeKind.Utc), FrequencyHz = 3_530_000 });
            string rec3 = Adif.Record(new Qso { Call = "OK2PVF", StartUtc = new DateTime(2026, 12, 3, 9, 5, 0, DateTimeKind.Utc), FrequencyHz = 7_025_000 });
            byte[] data = Encoding.UTF8.GetBytes(Adif.Header + rec1 + "\n" + rec2 + "\n" + rec3 + "\n");
            var log = new AdifLog();
            foreach (var q in AdifLog.Parse(data)) log.Add(q);
            Assert.Equal(3, log.Count);
            var w = log.Worked("DL1ABC");
            Assert.Equal(2, w.Count);
            Assert.Equal("80m", w[0].Band);   // neueste zuerst
            Assert.Equal("20m", w[1].Band);
            Assert.Equal("Peter", w[1].Name);
            Assert.Equal("OK2PVF", log.Recent(1)[0].Call);
            Assert.Equal("2m", Adif.Band(144_050_000));
        }

        [Fact]
        public void ReportAndNameComeFromTheText()
        {
            Assert.Equal("579", QsoText.Rst("DA6NEL DE DL1ABC R TNX FER CALL UR RST 579 579 NAME PETER QTH DRESDEN"));
            Assert.Equal("599", QsoText.Rst("GM UR 5NN 5NN"));
            Assert.Null(QsoText.Rst("CQ CQ DE DL1ABC K"));
            Assert.Equal("PETER", QsoText.Name("UR RST 579 NAME PETER QTH DRESDEN"));
            Assert.Equal("HANS", QsoText.Name("OP HANS HW?"));
            Assert.Equal("ANNA", QsoText.Name("NAME IS ANNA"));
            Assert.Null(QsoText.Name("NAME HR"));
        }

        [Fact]
        public void QthComesFromTheText()
        {
            Assert.Equal("DRESDEN", QsoText.Qth("UR RST 579 NAME PETER QTH DRESDEN"));
            Assert.Equal("BERNBURG", QsoText.Qth("NAME JOERG = QTH IS BERNBURG = HW?"));
            Assert.Equal("HALLE", QsoText.Qth("QTH HR HALLE HALLE"));
            Assert.Equal("LEIPZIG", QsoText.Qth("QTH DRESDEN ... QTH LEIPZIG"));
            Assert.Null(QsoText.Qth("QTH NAME PETER"));
            Assert.Null(QsoText.Qth("CQ CQ DE DL1ABC K"));
        }

        [Fact]
        public void OwnNameAndQthAreNeverTaken()
        {
            var own = new[] { "Daniel", "Brand-Erbisdorf", "DA6NEL", "JO60PU" };
            // nur die eigene Sendung (über den Mithörton mitgelesen): nichts übernehmen
            Assert.Null(QsoText.Name("NAME DANIEL DANIEL = QTH BRAND-ERBISDORF", own));
            Assert.Null(QsoText.Qth("NAME DANIEL DANIEL = QTH BRAND-ERBISDORF", own));
            // auch mit einem falsch dekodierten Zeichen
            Assert.Null(QsoText.Name("NAME DANIFL", own));
            Assert.Null(QsoText.Qth("QTH BRANT", own));
            // die Angaben der Gegenstation davor oder danach bleiben
            Assert.Equal("PETER", QsoText.Name("NAME PETER QTH DRESDEN = NAME DANIEL QTH BRAND", own));
            Assert.Equal("DRESDEN", QsoText.Qth("NAME PETER QTH DRESDEN = NAME DANIEL QTH BRAND", own));
            Assert.Equal("ANNA", QsoText.Name("NAME DANIEL = NAME ANNA", own));
            // ohne eigene Angaben wie bisher
            Assert.Equal("DANIEL", QsoText.Name("NAME DANIEL"));
        }

        [Fact]
        public void CallsAreFoundNewestFirst()
        {
            var cty = CtyDat.Load();
            var calls = QsoText.Calls("CQ DE OK2PVF K DA6NEL DE DL1ABC DL1ABC K", w => cty.Check(w).Valid, "DA6NEL");
            Assert.Equal(new[] { "DL1ABC", "OK2PVF" }, calls.ToArray());
            var ent = cty.Lookup("DL1ABC");
            Assert.NotNull(ent);
            Assert.InRange(ent!.Lat, 45, 56);
            Assert.InRange(ent.Lon, 5, 16);   // Osten positiv
        }

        [Fact]
        public void Ft991MetersAreConverted()
        {
            Assert.Equal(1.0, YaesuCat.Swr(0), 2);
            Assert.Equal(2.0, YaesuCat.Swr(89), 2);
            Assert.InRange(YaesuCat.Swr(70), 1.5, 2.0);
            Assert.Equal(0, YaesuCat.PowerW(0), 2);
            Assert.InRange(YaesuCat.PowerW(150), 50, 58);
            Assert.Equal(1.0, YaesuCat.Alc(255), 3);
            var c = new Ft991Client("COM99");
            c.OnAnswer("TX1");
            c.OnAnswer("RM5150");
            c.OnAnswer("RM6089");
            c.OnAnswer("RM4000");
            Assert.InRange(c.TxPowerW, 50, 58);
            Assert.Equal(2.0, c.TxSwr, 2);
            Assert.Equal(0, c.TxAlc, 3);
            c.OnAnswer("TX0");
            Assert.True(double.IsNaN(c.TxSwr));
            c.Dispose();
        }
    }
}
