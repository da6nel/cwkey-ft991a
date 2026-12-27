using System;
using HfSunSdr.Morse;
using Xunit;

namespace HfSunSdr.Tests
{
    /// <summary>CQ automatico: niente nominativi a metà e niente CQ sopra chi sta rispondendo.</summary>
    public class CqListenTests
    {
        private static readonly DateTime T0 = new(2026, 12, 27, 19, 0, 0, DateTimeKind.Utc);

        [Fact]
        public void MezzoNominativoNonVale()
        {
            var l = new CqListen();
            foreach (char c in "EA8A") l.Add(c.ToString(), T0);
            Assert.Equal("", l.Complete(T0.AddSeconds(1), false));
            l.Add("RI ", T0.AddSeconds(2));
            Assert.Equal("EA8ARI ", l.Complete(T0.AddSeconds(2), true));
        }

        [Fact]
        public void UltimaParolaValeDopoIlSilenzioENonConLettereInArrivo()
        {
            var l = new CqListen();
            l.Add("DE W1SMS", T0);
            Assert.Equal("DE ", l.Complete(T0.AddSeconds(2.4), false));
            Assert.Equal("DE ", l.Complete(T0.AddSeconds(5), true));
            Assert.Equal("DE W1SMS", l.Complete(T0.AddSeconds(2.5), false));
        }

        [Fact]
        public void IlCqAspettaChiTrasmetteMaNonPerSempre()
        {
            var l = new CqListen();
            Assert.False(l.Hold(T0, false, TimeSpan.Zero));                              // niente testo: si chiama
            Assert.True(l.Hold(T0, true, TimeSpan.Zero));                                // lettere in arrivo
            Assert.False(l.Hold(T0, true, TimeSpan.FromSeconds(10)));                    // oltre il limite
            l.Add("OH2", T0);
            Assert.True(l.Hold(T0.AddSeconds(2), false, TimeSpan.FromSeconds(1)));
            Assert.False(l.Hold(T0.AddSeconds(2.5), false, TimeSpan.FromSeconds(1.5)));
        }

        [Fact]
        public void ClearDimenticaTutto()
        {
            var l = new CqListen();
            l.Add("IZ0JNY K", T0);
            l.Clear();
            Assert.Equal("", l.Complete(T0.AddSeconds(9), false));
            Assert.False(l.Hold(T0, false, TimeSpan.Zero));
        }

        private static CallDatabase Db(params string[] calls)
        {
            string p = System.IO.Path.GetTempFileName();
            System.IO.File.WriteAllLines(p, calls);
            try { return CallDatabase.Load(p)!; } finally { System.IO.File.Delete(p); }
        }

        [Fact]
        public void NominativoFuoriDalDatabaseRestaComeLetto()
        {
            var db = Db("DL5FCO", "PA7RA");
            Assert.Null(CqListen.Answer("K DL5FCW ", db, false, _ => true));       // non ha ancora finito: può ripeterlo
            Assert.Equal("DL5FCW", CqListen.Answer("K DL5FCW ", db, true, _ => true));
            Assert.Equal("PA7RA", CqListen.Answer("K PA7RA ", db, false, _ => true));   // noto: subito
        }

        [Fact]
        public void RumoreEPrefissiInesistentiNonSonoRisposte()
        {
            var db = Db("PA7RA");
            Assert.Null(CqListen.Answer("E T 5NN 599 TU E5E ", db, true, _ => true));
            Assert.Null(CqListen.Answer("QQ1ABC ", db, true, _ => false));
        }

        [Theory]
        [InlineData("Y KIU3NAP", "IU3NAP")]        // la K del nostro CQ attaccata
        [InlineData("KK0LB", "K0LB")]
        [InlineData("K0LB", "K0LB")]               // la K è sua, non nostra
        [InlineData("Y K K 0LB", "K0LB")]          // spazio di troppo
        [InlineData("K DL5FCW K", "DL5FCW")]       // la K finale non fa parte del nominativo
        [InlineData("K DE DL5FCW DL5FCW", "DL5FCW")]
        public void CodaDelNostroCqESpaziDiTroppo(string heard, string call) =>
            Assert.Equal(call, CqListen.Answer(heard, Db("K0LB", "PA7RA"), true, _ => true, "CQ DE IZ0JNY IZ0JNY K"));
    }
}
