// CWKey FT-991A Edition (DA6NEL) — SWR-Abschaltung beim Senden
// SPDX-License-Identifier: GPL-3.0-or-later

using HfSunSdr.Rig;
using HfSunSdr.Yaesu;
using Xunit;

namespace HfSunSdr.Tests
{
    public class SwrGuardTests
    {
        private static bool Poll(Ft991Client c, SwrGuard g, string tx, int po, int swr)
        {
            c.OnAnswer(tx); c.OnAnswer("RM4070"); c.OnAnswer($"RM5{po:000}"); c.OnAnswer($"RM6{swr:000}");
            // die Anzeige liest denselben Wert oft zweimal
            bool a = g.Trips(c.TxSwr, 2.0, c.TxSwrReading), b = g.Trips(c.TxSwr, 2.0, c.TxSwrReading);
            return a || b;
        }

        [Fact]
        public void OneOutlierDoesNotStop()
        {
            var c = new Ft991Client("COM5"); var g = new SwrGuard();
            Assert.False(Poll(c, g, "TX2", 34, 26));
            Assert.False(Poll(c, g, "TX2", 34, 255));
            Assert.False(Poll(c, g, "TX2", 34, 26));
        }

        [Fact]
        public void ReadingsWithoutPowerAreIgnored()
        {
            var c = new Ft991Client("COM5"); var g = new SwrGuard();
            for (int i = 0; i < 5; i++) Assert.False(Poll(c, g, "TX2", 0, 255));
        }

        [Fact]
        public void RealHighSwrStopsEvenWithKeyingPauses()
        {
            var c = new Ft991Client("COM5"); var g = new SwrGuard();
            Assert.False(Poll(c, g, "TX2", 20, 180));
            Assert.False(Poll(c, g, "TX0", 0, 0));
            Assert.True(Poll(c, g, "TX2", 20, 180));
        }

        [Fact]
        public void WithoutReadingNumbersEveryCallCounts()
        {
            var g = new SwrGuard();
            Assert.False(g.Trips(3, 2, -1));
            Assert.True(g.Trips(3, 2, -1));
        }
    }
}
