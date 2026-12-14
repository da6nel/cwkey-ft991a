// CWKey FT-991A Edition (DA6NEL) — Deutung der Antworten bei „Verbindung prüfen“
// SPDX-License-Identifier: GPL-3.0-or-later
using HfSunSdr.Logging;
using Xunit;

public class ConnectionCheckTests
{
    [Fact]
    public void QrzStatusOk()
    {
        var (st, msg) = ConnectionCheck.ParseQrzStatus("RESULT=OK&COUNT=1284&CALLSIGN=DA6NEL&LOGID=0");
        Assert.Equal(CheckState.Ok, st);
        Assert.Contains("DA6NEL", msg);
        Assert.Contains("1284", msg);
    }

    [Fact]
    public void QrzStatusBadKey()
    {
        var (st, _) = ConnectionCheck.ParseQrzStatus("RESULT=FAIL&REASON=invalid api key");
        Assert.Equal(CheckState.Failed, st);
    }

    [Fact]
    public void HrdCheck()
    {
        Assert.Equal(CheckState.Failed, ConnectionCheck.ParseHrdCheck("<RobotResponse><error>Invalid upload code</error></RobotResponse>").state);
        Assert.Equal(CheckState.Unclear, ConnectionCheck.ParseHrdCheck("<RobotResponse><error>No ADIF data</error></RobotResponse>").state);
        Assert.Equal(CheckState.Unclear, ConnectionCheck.ParseHrdCheck("<RobotResponse></RobotResponse>").state);
    }
}
