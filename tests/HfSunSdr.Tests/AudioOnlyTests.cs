// CWKey FT-991A Edition (DA6NEL) — „Nur Audio“: N1MM-RadioInfo lesen
// SPDX-License-Identifier: GPL-3.0-or-later
using HfSunSdr.Yaesu;
using Xunit;

public class AudioOnlyTests
{
    [Fact]
    public void ParsesN1mmRadioInfo()
    {
        const string xml = "<?xml version=\"1.0\" encoding=\"utf-8\"?><RadioInfo><app>N1MM</app><StationName>PC</StationName><RadioNr>1</RadioNr>"
            + "<Freq>354600</Freq><TXFreq>354600</TXFreq><Mode>CW</Mode><OpCall>DA0WWA</OpCall><IsRunning>False</IsRunning><FocusEntry>0</FocusEntry>"
            + "<Antenna>1</Antenna><Rotors></Rotors><FocusRadioNr>1</FocusRadioNr><IsStereo>False</IsStereo><IsSplit>False</IsSplit>"
            + "<ActiveRadioNr>1</ActiveRadioNr><IsTransmitting>True</IsTransmitting><FunctionKeyCaption></FunctionKeyCaption><RadioName>FT-991</RadioName></RadioInfo>";
        var i = AudioOnlyClient.ParseRadioInfo(xml);
        Assert.NotNull(i);
        Assert.Equal(3_546_000, i!.Value.FreqHz);
        Assert.Equal(3_546_000, i.Value.TxFreqHz);
        Assert.Equal("CW", i.Value.Mode);
        Assert.True(i.Value.Transmitting);
        Assert.Equal(1, i.Value.RadioNr);
    }

    [Fact]
    public void IgnoresOtherPackets()
    {
        Assert.Null(AudioOnlyClient.ParseRadioInfo("<?xml version=\"1.0\"?><contactinfo><call>DL1ABC</call></contactinfo>"));
        Assert.Null(AudioOnlyClient.ParseRadioInfo(""));
    }

    [Fact]
    public void NotTransmittingWhenFalse()
    {
        var i = AudioOnlyClient.ParseRadioInfo("<RadioInfo><Freq>1402500</Freq><Mode>CW</Mode><IsTransmitting>False</IsTransmitting></RadioInfo>");
        Assert.NotNull(i);
        Assert.Equal(14_025_000, i!.Value.FreqHz);
        Assert.False(i.Value.Transmitting);
    }
}
