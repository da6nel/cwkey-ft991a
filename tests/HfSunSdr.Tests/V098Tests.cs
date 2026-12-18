// CWKey FT-991A Edition (DA6NEL) — 0.9.8: RF GAIN, Punkt/Strich unter den Buchstaben, Club Log entfernt
// SPDX-License-Identifier: GPL-3.0-or-later
using System.IO;
using HfSunSdr.Morse;
using HfSunSdr.Settings;
using HfSunSdr.Yaesu;
using Xunit;

public class V098Tests
{
    [Fact]
    public void RfGainCommandAndPercent()
    {
        Assert.Equal("RG0204;", YaesuCat.SetRfGain(204));
        Assert.Equal("RG0255;", YaesuCat.SetRfGain(999));
        Assert.Equal("RG0000;", YaesuCat.SetRfGain(-5));
        Assert.Equal(100, YaesuCat.RfPercent(255));
        Assert.Equal(80, YaesuCat.RfPercent(204));
        Assert.Equal(-1, YaesuCat.RfPercent(-1));
        Assert.Equal(204, YaesuCat.RfRaw(80));
        Assert.Equal(255, YaesuCat.RfRaw(100));
        Assert.Equal(0, YaesuCat.RfRaw(0));
    }

    [Fact]
    public void MorseSymbolsForLetters()
    {
        Assert.Equal("--", MorseCode.SymbolsFor("M"));
        Assert.Equal(".....", MorseCode.SymbolsFor("5"));
        Assert.Equal("-.--", MorseCode.SymbolsFor("y"));
        Assert.Equal("...-.-", MorseCode.SymbolsFor("<SK>"));
        Assert.Equal("", MorseCode.SymbolsFor(" "));
        Assert.Equal("", MorseCode.SymbolsFor("<XX>"));
    }

    [Fact]
    public void OldClubLogSettingsLoadAndDisappearOnSave()
    {
        string path = Path.Combine(Path.GetTempPath(), $"cwk-{System.Guid.NewGuid():N}.json");
        File.WriteAllText(path, "{\"MyCall\":\"DA6NEL\",\"ClubLogOn\":true,\"ClubLogEmail\":\"a@b.c\",\"ClubLogPassword\":\"geheim\",\"ClubLogApiKey\":\"k\",\"SettingsVersion\":5,\"WaterfallHeight\":110}");
        var s = AppSettings.Load(path);
        Assert.Equal("DA6NEL", s.MyCall);
        Assert.Equal(6, s.SettingsVersion);
        Assert.Equal(122, s.WaterfallHeight);
        s.Save(path);
        string json = File.ReadAllText(path);
        File.Delete(path);
        Assert.DoesNotContain("ClubLog", json);
        Assert.DoesNotContain("geheim", json);
    }
}

public class V099FilterTests
{
    [Fact]
    public void FilterCommands()
    {
        Assert.Equal("IS0-0120;", YaesuCat.SetIfShift(-120));
        Assert.Equal("IS0+0000;", YaesuCat.SetIfShift(5));
        Assert.Equal("IS0+1000;", YaesuCat.SetIfShift(5000));
        Assert.Equal("CO020001;", YaesuCat.SetApf(true));
        Assert.Equal("CO030026;", YaesuCat.SetApfOffset(10));
        Assert.Equal("CO030000;", YaesuCat.SetApfOffset(-999));
        Assert.Equal(-250, YaesuCat.ApfHz(0));
        Assert.Equal(250, YaesuCat.ApfHz(50));
        Assert.Equal("GT01;", YaesuCat.SetAgc(1));
        Assert.Equal(2, YaesuCat.NextAgc(1));
        Assert.Equal(0, YaesuCat.NextAgc(5));
        Assert.Equal(1, YaesuCat.NextAgc(0));
        Assert.Equal("AUTO", YaesuCat.AgcName(6));
        Assert.Equal("NL0005;", YaesuCat.SetNbLevel(5));
        Assert.Equal("RL008;", YaesuCat.SetDnrLevel(8));
        Assert.Equal("RL001;", YaesuCat.SetDnrLevel(0));
        Assert.Equal("BP00001;", YaesuCat.SetManualNotch(true));
        Assert.Equal("BP01150;", YaesuCat.SetNotchHz(1500));
    }
}
