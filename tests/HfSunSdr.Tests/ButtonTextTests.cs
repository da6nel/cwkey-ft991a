using HfSunSdr;
using Xunit;

namespace HfSunSdr.Tests
{
    public class ButtonTextTests
    {
        [Theory]
        [InlineData("Speichern", "SPEICHERN")]
        [InlineData("Schließen", "SCHLIESSEN")]
        [InlineData("Öffnen …", "ÖFFNEN …")]
        [InlineData("Télécharger", "TÉLÉCHARGER")]
        [InlineData("● Rec", "● REC")]
        [InlineData("Zu 80 m wechseln", "ZU 80 m WECHSELN")]
        [InlineData("Mithören prüfen (30 s)", "MITHÖREN PRÜFEN (30 s)")]
        [InlineData("Probe senden (5 W)", "PROBE SENDEN (5 W)")]
        [InlineData("Wirklich 3 löschen?", "WIRKLICH 3 LÖSCHEN?")]
        [InlineData("Supprimer vraiment 3 messages", "SUPPRIMER VRAIMENT 3 MESSAGES")]
        [InlineData("DL1ABC  ✓ 80 m 40 m", "DL1ABC  ✓ 80 m 40 m")]
        [InlineData("", "")]
        public void KnopftexteGross(string t, string soll) => Assert.Equal(soll, ButtonText.Caps(t));
    }
}
