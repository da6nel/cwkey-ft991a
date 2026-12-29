// CWKey FT-991A Edition (DA6NEL) — Neues in 0.9.13: QSO-Assistent mit eigenem Log, besserer Erkennung und Rapportvorschlag
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Linq;
using HfSunSdr.Logging;
using QsoAssist;
using Xunit;

namespace HfSunSdr.Tests
{
    public class V0913Tests
    {
        private static readonly string[] Own = { "Daniel", "Brand-Erbisdorf", "DA6NEL", "JO60PU" };
        private static string? S(Heard? h) => h is { } x ? $"{x.Value} {x.Count}×" : null;

        [Theory]
        [InlineData("DA6NEL DE DL1ABC R TNX FER CALL UR RST 579 579 NAME PETER", "579 2×")]
        [InlineData("UR SIGS 579 579", "579 2×")]
        [InlineData("UR RST 5 7 9 5 7 9 =", "579 2×")]
        [InlineData("UR RST 579 579 599 BK", "579 2×")]
        [InlineData("UR 5NN", "599 1×")]
        [InlineData("UR NAME PETER", null)]
        [InlineData("UR", null)]
        public void ReportIsReadInAllUsualForms(string text, string? want) => Assert.Equal(want, S(QsoFacts.Rst(text)));

        [Theory]
        [InlineData("NAME PETER PETEE", "PETER 1×")]
        [InlineData("NAME PETER = NAME PETEE NAME PETER", "PETER 2×")]
        [InlineData("MY NAME HR IS PETER PETER", "PETER 2×")]
        [InlineData("NAME ES QTH DRESDEN", null)]
        [InlineData("NAME DANIFL", null)]
        [InlineData("NAME", null)]
        public void NameHeardMostOftenWins(string text, string? want) => Assert.Equal(want, S(QsoFacts.Name(text, Own)));

        [Theory]
        [InlineData("QTH BAD ELSTER BAD ELSTER BT", "BAD ELSTER 2×")]
        [InlineData("QTH BAD ELSTER HW?", "BAD ELSTER 1×")]
        [InlineData("QTH NR DRESDEN DRESDEN", "DRESDEN 2×")]
        [InlineData("QTH IN HALLE", "HALLE 1×")]
        [InlineData("QTH DRESDEN DRESDEM DRESDEN", "DRESDEN 2×")]
        [InlineData("QTH FRANKFURT AM MAIN FRANKFURT AM MAIN", "FRANKFURT AM MAIN 2×")]
        [InlineData("QTH DRESDEN NICE DAY TODAY", "DRESDEN 1×")]
        [InlineData("QTH BRAND-ERBISDORF", null)]
        public void QthMayHaveSeveralWords(string text, string? want) => Assert.Equal(want, S(QsoFacts.Qth(text, Own)));

        [Theory]
        [InlineData("LOC JO61UB JO61UB", "JO61UB 2×")]
        [InlineData("LOC JO 61 UB", "JO61UB 1×")]
        [InlineData("LOC JO61 = LOC JO61UB", "JO61UB 2×")]
        [InlineData("QTH JO61UB", "JO61UB 1×")]
        [InlineData("LOC JO60PU", null)]
        [InlineData("CQ DE DL1ABC K", null)]
        public void LocatorIsReadButNeverTheOwn(string text, string? want) => Assert.Equal(want, S(QsoFacts.Locator(text, "JO60PU")));

        [Fact]
        public void GoodbyeOnlyAsItsOwnWord()
        {
            Assert.True(QsoFacts.Goodbye("TNX QSO 73 DE DL1ABC"));
            Assert.True(QsoFacts.Goodbye("DL1ABC SK E E"));
            Assert.False(QsoFacts.Goodbye("UR RST 573 NR 731"));
        }

        [Fact]
        public void ReportSuggestionFollowsMeterAndNoise()
        {
            Assert.Equal(("579", 7), QsoFacts.SuggestRst(-85, 20));
            Assert.Equal(("599", 9), QsoFacts.SuggestRst(-60, 20));
            Assert.Equal(("449", 4), QsoFacts.SuggestRst(-100, 9));
            Assert.Null(QsoFacts.SuggestRst(-85, 3));
            Assert.Null(QsoFacts.SuggestRst(double.NaN, 20));
        }

        [Fact]
        public void KnownStationComesFromTheOwnLog()
        {
            var log = new AdifLog();
            var t = new DateTime(2026, 11, 1, 18, 0, 0, DateTimeKind.Utc);
            log.Add(new LoggedQso("DL1ABC", "80m", t, "PETER", "DRESDEN", "JO61UB"));
            log.Add(new LoggedQso("DL1ABC/P", "40m", t.AddDays(3), "", "SASSNITZ", "JO64UM"));
            Assert.Equal(("PETER", "DRESDEN", "JO61UB"), log.Known("DL1ABC"));
            // portabel: der Name gilt, QTH und Locator von dort
            Assert.Equal(("PETER", "SASSNITZ", "JO64UM"), log.Known("DL1ABC/P"));
            Assert.Equal(("", "", ""), log.Known("OE5CSP"));
        }

        [Fact]
        public void LocatorGoesIntoTheLogAndBack()
        {
            var q = new Qso { Call = "DL1ABC", FrequencyHz = 3_540_000, Name = "PETER", Qth = "DRESDEN", Grid = "jo61ub" };
            string rec = Adif.Record(q);
            Assert.Contains("<GRIDSQUARE:6>JO61UB", rec);
            var back = AdifLog.Parse(System.Text.Encoding.UTF8.GetBytes(Adif.Header + rec)).Single();
            Assert.Equal(("DRESDEN", "JO61UB"), (back.Qth, back.Grid));
            Assert.DoesNotContain("GRIDSQUARE", Adif.Record(new Qso { Call = "DL1ABC" }));
        }
    }
}
