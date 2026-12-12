using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using HfSunSdr.Logging;
using Xunit;

namespace HfSunSdr.Tests
{
    public class AdifTests
    {
        private static Qso Sample() => new()
        {
            Call = "ik0abc", StartUtc = new DateTime(2026, 11, 28, 8, 30, 5, DateTimeKind.Utc), EndUtc = new DateTime(2026, 11, 28, 8, 33, 0, DateTimeKind.Utc),
            FrequencyHz = 7_025_040, RstSent = "599", RstRcvd = "579", Name = "Mario", StationCall = "IZ0JNY",
        };

        [Fact]
        public void Record_ADIF_con_i_campi_del_QSO()
        {
            string r = Adif.Record(Sample());
            Assert.Contains("<CALL:6>IK0ABC ", r);
            Assert.Contains("<QSO_DATE:8>20261128 ", r);
            Assert.Contains("<TIME_ON:6>083005 ", r);
            Assert.Contains("<BAND:3>40m ", r);
            Assert.Contains("<FREQ:8>7.025040 ", r);
            Assert.Contains("<MODE:2>CW ", r);
            Assert.Contains("<RST_RCVD:3>579 ", r);
            Assert.Contains("<STATION_CALLSIGN:6>IZ0JNY ", r);
            Assert.EndsWith("<EOR>", r);
        }

        [Fact]
        public void QTH_va_nel_campo_ADIF_QTH()
        {
            var q = Sample(); q.Qth = "Bernburg";
            string r = Adif.Record(q);
            Assert.Contains("<NAME:5>Mario <QTH:8>Bernburg ", r);
            Assert.DoesNotContain("COMMENT", r);
            Assert.DoesNotContain("<QTH:", Adif.Record(Sample()));
        }

        [Fact]
        public void Split_mette_la_frequenza_di_trasmissione()
        {
            var q = Sample(); q.TxFrequencyHz = 7_026_500;
            string r = Adif.Record(q);
            Assert.Contains("<FREQ:8>7.026500 ", r);
            Assert.Contains("<FREQ_RX:8>7.025040 ", r);
        }

        [Fact]
        public async Task Invio_UDP_e_file()
        {
            using var rx = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
            int port = ((IPEndPoint)rx.Client.LocalEndPoint!).Port;
            string rec = Adif.Record(Sample());
            await Adif.SendUdpAsync(rec, "127.0.0.1", port);
            var got = await rx.ReceiveAsync().WaitAsync(TimeSpan.FromSeconds(3));
            Assert.Equal(rec, Encoding.UTF8.GetString(got.Buffer));

            string path = Path.Combine(Path.GetTempPath(), $"hfsun-{Guid.NewGuid():N}.adi");
            Adif.AppendToFile(rec, path);
            Adif.AppendToFile(rec, path);
            string text = File.ReadAllText(path);
            File.Delete(path);
            Assert.StartsWith("CWKey log", text);
            Assert.Equal(1, CountOf(text, "<EOH>"));
            Assert.Equal(2, CountOf(text, "<EOR>"));
        }

        private static int CountOf(string s, string w) { int n = 0, i = 0; while ((i = s.IndexOf(w, i, StringComparison.Ordinal)) >= 0) { n++; i += w.Length; } return n; }
    }
}
