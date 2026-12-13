using HfSunSdr.Morse;
using Xunit;

namespace HfSunSdr.Tests
{
    public class CtyDatTests
    {
        private static readonly CtyDat Cty = CtyDat.Load("nessun-file.dat");

        [Fact]
        public void Copia_interna_caricata()
        {
            Assert.Equal("interno", Cty.Source);
            Assert.True(Cty.EntityCount > 300);
            Assert.StartsWith("VER", Cty.Version);
        }

        [Theory]
        [InlineData("IZ0JNY", "Italy")]
        [InlineData("ik0abc", "Italy")]
        [InlineData("IT9ABC", "Sicily")]
        [InlineData("IS0XYZ", "Sardinia")]
        [InlineData("K1ABC", "United States")]
        [InlineData("DL1ABC/P", "Fed. Rep. of Germany")]
        [InlineData("EA8/IK0ABC", "Canary Islands")]
        [InlineData("IK0ABC/EA8", "Canary Islands")]
        [InlineData("2E0ABC", "England")]
        [InlineData("9A1AA", "Croatia")]
        [InlineData("3DA0XX", "Kingdom of Eswatini")]
        [InlineData("JA1ABC", "Japan")]
        [InlineData("VK2ZZ", "Australia")]
        [InlineData("OH2BH.", "Finland")]
        public void Nominativi_validi(string call, string entity)
        {
            var r = Cty.Check(call);
            Assert.True(r.Valid, r.Reason);
            Assert.Equal(entity, r.Entity!.Name);
        }

        [Theory]
        [InlineData("5NN")]
        [InlineData("599")]
        [InlineData("TU")]
        [InlineData("CQ")]
        [InlineData("QRZ?")]
        [InlineData("IK0")]
        [InlineData("ABCDEF")]
        [InlineData("IK0ABC1")]
        [InlineData("E+K")]
        [InlineData("")]
        public void Non_nominativi(string text) => Assert.False(Cty.Check(text).Valid);
    
        [Fact]
        public void Sonderangaben_fuer_Zone_und_Kontinent()
        {
            // wie in der echten cty.dat: Land in Zone 5, einzelne Präfixe und Rufzeichen mit eigener Zone / eigenem Kontinent
            const string dat = "United States:            05:  08:  NA:   37.53:    91.67:     5.0:  K:\n" +
                               "    K,W,W6(3)[6],=KH6XX(31)[61]{OC};\n";
            var c = CtyDat.Parse(new System.IO.StringReader(dat), "test");
            Assert.Equal(5, c.Lookup("W1AW")!.CqZone);
            Assert.Equal(3, c.Lookup("W6ABC")!.CqZone);
            Assert.Equal(6, c.Lookup("W6ABC")!.ItuZone);
            var x = c.Lookup("KH6XX")!;
            Assert.Equal(31, x.CqZone);
            Assert.Equal("OC", x.Continent);
            Assert.Equal("NA", c.Lookup("K1ABC")!.Continent);
        }
    }
}
