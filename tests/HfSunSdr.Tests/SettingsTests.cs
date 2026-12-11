using System.IO;
using HfSunSdr.Settings;
using Xunit;

namespace HfSunSdr.Tests
{
    public class SettingsTests
    {
        [Fact]
        public void Vecchie_impostazioni_con_8_macro_ricevono_il_secondo_banco()
        {
            string path = Path.Combine(Path.GetTempPath(), $"hfsun-{System.Guid.NewGuid():N}.json");
            var old = new AppSettings();
            old.Macros.RemoveRange(8, old.Macros.Count - 8);
            old.Macros[0].Text = "CQ TEST";
            old.Save(path);
            var s = AppSettings.Load(path);
            File.Delete(path);
            Assert.Equal(AppSettings.MacroCount, s.Macros.Count);
            Assert.Equal("CQ TEST", s.Macros[0].Text);       // le macro dell'utente restano
            Assert.Equal("Saluto", s.Macros[8].Name);         // Ebene 2: Ragchew
            Assert.Equal("CQ TEST", s.Macros[16].Name);       // Ebene 3: Contest
        }

        [Fact]
        public void Update_auf_Makro_Ebenen_bewahrt_eigene_Texte_der_alten_zweiten_Ebene()
        {
            string path = Path.Combine(Path.GetTempPath(), $"hfsun-{System.Guid.NewGuid():N}.json");
            var old = new AppSettings { SettingsVersion = 4 };
            old.Macros.RemoveRange(16, old.Macros.Count - 16);
            old.Macros[8] = new CwMacro { Name = "TEST", Text = "TEST {MYCALL} {MYCALL}" };
            old.Macros[9] = new CwMacro { Name = "Meins", Text = "MEIN EIGENER TEXT" };
            old.Save(path);
            var s = AppSettings.Load(path);
            File.Delete(path);
            Assert.Equal(24, s.Macros.Count);
            Assert.Equal(5, s.SettingsVersion);
            Assert.Contains(s.LegacyShiftMacros, m => m.Text == "MEIN EIGENER TEXT");
            Assert.DoesNotContain(s.LegacyShiftMacros, m => m.Text == "TEST {MYCALL} {MYCALL}");
            Assert.Contains("{GM}", s.Macros[8].Text);
            Assert.Contains("{EXCH}", s.Macros[18].Text);
        }

        [Fact]
        public void Austausch_und_neue_Platzhalter()
        {
            var s = new AppSettings { MyCall = "DA6NEL", Call = "DL1ABC", ContestNr = 42, MyDok = "S55", MyLocator = "JO60PU", MyQth = "BRAND-ERBISDORF", OpName = "Peter" };
            Assert.Equal("042 S55", string.Join(' ', s.ExchangeParts(cut: false)));
            Assert.Equal("T42 S55", string.Join(' ', s.ExchangeParts(cut: true)));
            s.ContestCut = false; s.ExchLoc = true; s.ContestDigits = 0;
            Assert.Equal("DL1ABC 5NN 42 S55 JO60", s.Expand("{CALL} 5NN {EXCH}"));
            s.MyDok = "";
            Assert.Equal("NM", s.ExchangeParts(false)[1]);
            Assert.Equal("DR PETER QTH BRAND-ERBISDORF LOC JO60PU", s.Expand("DR {OPNAME} QTH {QTH} LOC {LOC}"));
            Assert.Equal("GM", AppSettings.Greeting(new System.DateTime(2026, 1, 1, 8, 0, 0)));
            Assert.Equal("GA", AppSettings.Greeting(new System.DateTime(2026, 1, 1, 14, 0, 0)));
            Assert.Equal("GE", AppSettings.Greeting(new System.DateTime(2026, 1, 1, 20, 0, 0)));
            s.OpName = "";
            Assert.Equal("DR OM", s.Expand("DR {OPNAME}"));
        }
    }
}
