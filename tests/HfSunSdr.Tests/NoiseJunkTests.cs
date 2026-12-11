using HfSunSdr.Morse;
using Xunit;

namespace HfSunSdr.Tests
{
    public class NoiseJunkTests
    {
        // righe vere dello skimmer di IK5PWJ (IC-7760, 40 m): QRM largo letto come lettere incerte
        [Theory]
        [InlineData("HH>5****<HH>I*******E*****SI**HE E *I**SI5<HH>I**55**IH*****I*")]
        [InlineData("****H5****<HH>I*******5****SI**S E  E*II**II5I**55*I  E***EIE")]
        [InlineData("E  IE*SI**SI5I5**SEE ** ******HSE ESE EH E EH *HEE E EE **")]
        [InlineData("5*<HH>EHE ***I*I H **E * *S*****S*<HH>S5S*H I****<HH>**<HH>**")]
        [InlineData("EIKT* * * 0* *J DE \"S*H I E*T * <HH>I TTTTTTM ETTTTATEPDE***")]
        public void Junk_lines_are_noise(string t) => Assert.True(NoiseText.IsNoise(t));

        [Theory]
        [InlineData("R3H W U TEST RYHJ R3HJ Q TEST R3HJ N3HAA C TEST R3HJ A IE HJ", true)]
        [InlineData("EEE E TV RV3Z N TEST E E E CQ RE 3ZN RV3ZN TEST RV3ZN RVV ZN", true)]
        [InlineData("DC TEST R6CW J6 KONSHNT14 UN AGN W N9 BTU R3DC U?? R3DC R3DC", true)]
        [InlineData("0 O CQ RL3O MSEM CQ RL3O WSE A RRE3O CQ R S3O WSEM WSEM RL3O", true)]
        [InlineData("CQ CQ DE OH2BH OH2BH K", false)]
        public void Real_cw_stays(string t, bool hasCall) => Assert.False(NoiseText.IsNoise(t, hasCall));
    }
}
