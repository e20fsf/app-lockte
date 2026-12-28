using Lockte.Web.Monitoring;

namespace Lockte.Web.Tests;

/// <summary>ปุ่มอัปเดต Ubuntu บน /admin/monitor: the web app only leaves a request; a root service on the server does the work.</summary>
public sealed class OsUpdateTests : IDisposable
{
    private readonly string root = Directory.CreateTempSubdirectory("lockte-osupdate-").FullName;
    private readonly DateTimeOffset now = DateTimeOffset.UtcNow;
    private string Requests => Path.Combine(root, "request");
    private string Status => Path.Combine(root, "status");

    public OsUpdateTests()
    {
        Directory.CreateDirectory(Requests);
        Directory.CreateDirectory(Status);
    }

    public void Dispose() => Directory.Delete(root, recursive: true);

    private void Agent() => File.WriteAllText(Path.Combine(Status, "agent"), "1");
    private void Say(string state, DateTimeOffset at) => File.WriteAllText(Path.Combine(Status, "status"), $"{state} {at.ToUnixTimeSeconds()}\n");

    [Fact]
    public void Without_the_servers_service_nothing_can_be_requested()
    {
        Assert.Equal(OsUpdateState.NotSetUp, OsUpdate.Read(Requests, Status, now).State);
        Assert.Equal(OsUpdateState.NotSetUp, OsUpdate.Read(null, null, now).State);
        Assert.False(OsUpdate.Request(Requests, Status, "admin"));
        Assert.Empty(Directory.GetFiles(Requests));
    }

    [Fact]
    public void A_request_is_left_once_and_shows_as_waiting()
    {
        Agent();
        Assert.Equal(OsUpdateState.Idle, OsUpdate.Read(Requests, Status, now).State);
        Assert.True(OsUpdate.Request(Requests, Status, "admin"));
        Assert.Equal(OsUpdateState.Requested, OsUpdate.Read(Requests, Status, now).State);
        Assert.False(OsUpdate.Request(Requests, Status, "admin"));
    }

    [Theory]
    [InlineData("running", OsUpdateState.Running)]
    [InlineData("done", OsUpdateState.Done)]
    [InlineData("failed", OsUpdateState.Failed)]
    public void The_servers_status_is_shown_with_its_log(string written, OsUpdateState expected)
    {
        Agent();
        Say(written, now.AddMinutes(-1));
        File.WriteAllLines(Path.Combine(Status, "log.txt"), Enumerable.Range(1, 100).Select(i => $"line {i}"));
        var status = OsUpdate.Read(Requests, Status, now);
        Assert.Equal(expected, status.State);
        Assert.Equal(now.AddMinutes(-1).ToUnixTimeSeconds(), status.At!.Value.ToUnixTimeSeconds());
        Assert.StartsWith("line 61", status.Log);
        Assert.EndsWith("line 100", status.Log);
    }

    [Fact]
    public void A_run_that_never_ended_counts_as_failed_and_can_be_asked_again()
    {
        Agent();
        Say("running", now.AddHours(-2));
        Assert.Equal(OsUpdateState.Failed, OsUpdate.Read(Requests, Status, now).State);
        Assert.True(OsUpdate.Request(Requests, Status, "admin"));
    }

    [Theory]
    [InlineData(OsUpdateState.Idle, 11, true)]
    [InlineData(OsUpdateState.Done, 0, false)]
    [InlineData(OsUpdateState.Failed, 3, true)]
    [InlineData(OsUpdateState.Idle, null, true)]
    [InlineData(OsUpdateState.Requested, 11, false)]
    [InlineData(OsUpdateState.Running, 11, false)]
    [InlineData(OsUpdateState.NotSetUp, 11, false)]
    public void The_button_works_only_when_there_is_something_to_install(OsUpdateState state, int? pending, bool expected)
        => Assert.Equal(expected, OsUpdate.CanInstall(new OsUpdateStatus(state), pending));

    [Fact]
    public void Nothing_is_requested_while_the_server_is_installing()
    {
        Agent();
        Say("running", now);
        Assert.False(OsUpdate.Request(Requests, Status, "admin"));
    }
}
