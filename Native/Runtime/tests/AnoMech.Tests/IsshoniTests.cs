using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using AnoMech.Band;
using AnoMech.Multiplayer;
using AnoMech.Scenarios.Umad;

namespace AnoMech.Tests;

[TestFixture]
public sealed class IsshoniTests
{
    private static Plan Example => new("P3", [new(3, 10, 3, 40, 24298), new(3, 13, 3, 40, 24299),
        new(3, 19, 3, 40, 24303, 0), new(3, 10, 0, 32, 7535)], [new(3, 9, 100)]);
    [Test]
    public void SeparateIdentityAndLanCatalog()
    {
        Assert.That(typeof(Plugin).Assembly.GetName().Name, Is.EqualTo("IsshoniBandHelper"));
        var all = ProjectRoomDuty.All;
        Assert.That(all.Select(d => d.WireId), Is.Unique);
        Assert.That(all.Select(d => d.Id), Is.Unique);
        Assert.That(all.Count(d => d.Id.StartsWith("umad.practice.")), Is.EqualTo(20));
    }
    [TestCase(1,4)]
    [TestCase(2,2)]
    [TestCase(3,3)]
    [TestCase(4,2)]
    [TestCase(5,4)]
    public void AllRoomEntriesSelectTheSameSlice(int stage, int count)
    {
        for (int i = 0; i <= count; i++)
        {
            var choice = ProjectRoomDuty.ListedDuties.Single(d => d.Id == $"umad.practice.{stage}.{i}");
            var peer = (UmadRun)ProjectRoomDuty.FromWire(choice.WireId)!.Create();
            Assert.That(peer.StartingStage, Is.EqualTo(stage));
            Assert.That(peer.PracticeSlice, Is.EqualTo(i));
            Assert.That(peer.SingleStage, Is.True);
            Assert.That(peer.ClockReady, Is.False);
            Assert.That(peer.ReferenceOffset, Is.GreaterThanOrEqualTo(UmadPracticeDirector.GetSliceSpec(stage,i).ShiftSeconds));
        }
    }
    [Test]
    public void IndependentOptInsRebaseAndRetry()
    {
        var cfg = new Configuration();
        var line = new Timeline();
        line.Begin(Example,3,3,40,0);
        line.Tick(7);
        Assert.That(line.Next(cfg), Is.Empty);
        cfg.MitigationHints = true;
        var cue = line.Next(cfg).Single();
        Assert.That(cue.Skill, Is.EqualTo(24298));
        Assert.That(line.First(cue), Is.True);
        Assert.That(line.First(cue), Is.False);
        line.Align(100);
        line.Tick(8);
        Assert.That(line.Now, Is.EqualTo(10));
        Assert.That(line.Resolve(24298, -1), Is.EqualTo(cue));
        Assert.That(line.Next(cfg), Is.Empty);
        cfg.HealingHints = true;
        Assert.That(line.Next(cfg).Single().Skill, Is.EqualTo(24299));
        line.Begin(Example,3,3,40,11);
        Assert.That(line.Selected.Count, Is.EqualTo(2));
        line.Tick(19);
        Assert.That(line.Resolve(24303, 1), Is.Null);
        Assert.That(line.Resolve(24303, 0), Is.Not.Null);
        line.Begin(Example,3,3,40,0);
        Assert.That(line.First(cue), Is.True);
        Assert.That(line.Actual, Is.Empty);
        line.Begin(Example,3,3,28,0);
        Assert.That(line.Selected, Is.Empty);
        line.Begin(Example,3,0,32,0);
        Assert.That(line.Selected.Single().Skill, Is.EqualTo(7535));
    }
    [Test]
    public void HostMessageContainsNoLogCredentialsOrActorIdentity()
    {
        MpMessage msg = new BandPlanMessage(Example);
        var json = JsonSerializer.Serialize(msg);
        var plan = ((BandPlanMessage)JsonSerializer.Deserialize<MpMessage>(json)!).Plan;
        Assert.That(plan.Valid, Is.True);
        Assert.That(plan.Cues, Is.EqualTo(Example.Cues));
        Assert.That(json, Does.Not.Contain("Secret").And.Not.Contain("Actor"));
        Assert.That((plan with { Cues = [new(3,float.NaN,3,40,24298)] }).Valid, Is.False);
        Assert.That((plan with { Cues = [new(3,1,3,32,7535)] }).Valid, Is.False);
        Assert.That((plan with { Cues = [new(3,1,3,40,0)] }).Valid, Is.False);
        Assert.That((plan with { Anchors = [new(0,0,42)] }).Valid, Is.False);
    }
    [Test]
    public void WrongJobDuplicateAndCooldownConflicts()
    {
        var sage = Example.Cues[0];
        Assert.That((Example with { Cues = [sage with { Job = 28 }] }).Valid, Is.False);
        Assert.That((Example with { Cues = [sage, sage] }).Valid, Is.False);
        Assert.That(Plan.Allowed(35, 25858), Is.False);
        Assert.That(Plan.Allowed(33, 7440), Is.False);
        Assert.That(Plan.Conflicts([sage, sage with { Time = 18 }, sage with { Phase = 4 }]).Single().Time, Is.EqualTo(18));
        var draft = new Draft(new(1,"Other",0,40000,true,[1]), [new(1,"Test",40)], [new(500,1,1,24298,false)]);
        draft.SuggestSeats();
        Assert.Throws<InvalidDataException>(() => draft.Compile("Test"));
    }
    [Test]
    public void UserScopedVaultRoundTripsWithoutPlaintext()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "test.dat");
        try
        {
            var fake = new Credentials("dummy-client", "dummy-secret-not-a-real-token");
            BandStorage.Save(path, fake);
            Assert.That(Encoding.UTF8.GetString(File.ReadAllBytes(path)), Does.Not.Contain(fake.Secret));
            Assert.That(BandStorage.Read(path), Is.EqualTo(fake));
        }
        finally { File.Delete(path); Directory.Delete(Path.GetDirectoryName(path)!); }
    }
    [TestCase("https://fflogs.com.invalid/reports/abcdef1234")]
    [TestCase("http://127.0.0.1/reports/abcdef1234")]
    [TestCase("file:///secret")]
    public void RejectUntrustedReportAddress(string url) =>
        Assert.Throws<InvalidDataException>(() => LogsClient.Code(url));

    private sealed class FixtureHandler(bool repeat = false) : HttpMessageHandler
    {
        internal int Pages;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Assert.That(request.RequestUri!.Host, Is.EqualTo("www.fflogs.com"));
            string content;
            if (request.RequestUri.AbsolutePath == "/oauth/token")
            {
                Assert.That(request.Headers.Authorization!.Scheme, Is.EqualTo("Basic"));
                content = """{"access_token":"fake"}""";
            }
            else
            {
                Assert.That(request.Headers.Authorization!.ToString(), Is.EqualTo("Bearer fake"));
                using var root = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                var vars = root.RootElement.GetProperty("variables");
                if (!vars.TryGetProperty("start", out var start))
                    content = """{"data":{"reportData":{"report":{"fights":[{"id":5,"name":"Dancing Mad","startTime":5000,"endTime":345000,"kill":true,"friendlyPlayers":[1,2]}],"masterData":{"actors":[{"id":1,"name":"Example","subType":"Sage"},{"id":2,"name":"Tank","subType":"DarkKnight"}]}}}}}""";
                else
                {
                    Pages++;
                    if (vars.GetProperty("side").GetString() == "Enemies")
                    {
                        Assert.That(start.GetInt64(), Is.EqualTo(5000));
                        return new(HttpStatusCode.OK) {Content = new StringContent(
                            """{"data":{"reportData":{"report":{"events":{"data":[{"type":"begincast","timestamp":212230,"abilityGameID":49740,"sourceID":99}],"nextPageTimestamp":null}}}}}""")};
                    }
                    Assert.That(vars.GetProperty("side").GetString(), Is.EqualTo("Friendlies"));
                    if (!repeat) Assert.That(start.GetInt64(), Is.EqualTo(Pages == 1 ? 5000 : 228000));
                    content = Pages == 1 || repeat
                        ? """{"data":{"reportData":{"report":{"events":{"data":[{"type":"cast","timestamp":220000,"sourceID":1,"targetID":2,"abilityGameID":24303}],"nextPageTimestamp":228000}}}}}"""
                        : """{"data":{"reportData":{"report":{"events":{"data":[{"type":"cast","timestamp":232000,"sourceID":1,"abilityGameID":24298},{"type":"cast","timestamp":240000,"sourceID":2,"abilityGameID":12345}],"nextPageTimestamp":null}}}}}""";
                }
            }
            return new(HttpStatusCode.OK) {Content = new StringContent(content)};
        }
    }
    [TestCase(false)]
    [TestCase(true)]
    public async Task PublicLogPaginationAndCasterMapping(bool repeat)
    {
        var handler = new FixtureHandler(repeat);
        using var http = new HttpClient(handler);
        var client = new LogsClient(http);
        var pair = new Credentials("test","mock");
        var report = await client.Report("https://cn.fflogs.com/reports/ABC123456#fight=5",pair,default);
        var task = client.Load(report, report.Fights.Single(), pair, default);
        if (repeat) { Assert.ThrowsAsync<InvalidDataException>(async () => await task); return; }
        var preview = await task;
        Assert.That(handler.Pages, Is.EqualTo(3));
        Assert.That(preview.Starts[1], Is.EqualTo(200).Within(.01));
        Assert.That(preview.Roles[0], Is.EqualTo(3));
        preview.Starts[1] = -1;
        Assert.Throws<InvalidDataException>(() => preview.Compile("Test"));
        preview.Starts[1] = 200;
        var plan = preview.Compile("Test");
        Assert.That(plan.Cues.Length, Is.EqualTo(2));
        Assert.That(plan.Cues[0], Is.EqualTo(new Cue(2,15,3,40,24303,0)));
        preview.Roles[0] = 0;
        Assert.Throws<InvalidDataException>(() => preview.Compile("Test"));
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task ActLoopbackChecksSequenceAndError(bool error)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(6));
        var ct = timeout.Token;
        using var tcp = new TcpListener(IPAddress.Loopback,0);
        tcp.Start();
        int port = ((IPEndPoint)tcp.LocalEndpoint).Port;
        var speech = ActVoice.Say(port, "测试", ct);
        using var client = await tcp.AcceptTcpClientAsync(ct);
        var stream = client.GetStream();
        using var reader = new StreamReader(stream, Encoding.ASCII, false, 1024, true);
        string key = "";
        Assert.That(await reader.ReadLineAsync(ct), Does.StartWith("GET /ws "));
        while (await reader.ReadLineAsync(ct) is { Length: > 0 } header)
            if (header.StartsWith("Sec-WebSocket-Key:", StringComparison.OrdinalIgnoreCase)) key = header.Split(':')[1].Trim();
        var accept = Convert.ToBase64String(System.Security.Cryptography.SHA1.HashData(Encoding.ASCII.GetBytes(key+"258EAFA5-E914-47DA-95CA-C5AB0DC85B11")));
        await stream.WriteAsync(Encoding.ASCII.GetBytes($"HTTP/1.1 101 Switching Protocols\r\nConnection: Upgrade\r\nUpgrade: websocket\r\nSec-WebSocket-Accept: {accept}\r\n\r\n"),ct);
        using var server = WebSocket.CreateFromStream(stream,true,null,TimeSpan.FromSeconds(10));
        var buffer = new byte[8192];
        var received = await server.ReceiveAsync(buffer.AsMemory(),ct);
        using var packet = JsonDocument.Parse(buffer.AsMemory(0,received.Count));
        Assert.That(packet.RootElement.GetProperty("call").GetString(), Is.EqualTo("say"));
        Assert.That(packet.RootElement.GetProperty("text").GetString(), Is.EqualTo("测试"));
        var id = packet.RootElement.GetProperty("rseq").GetString();
        await server.SendAsync("{\"rseq\":\"other\"}"u8.ToArray().AsMemory(),WebSocketMessageType.Text,true,ct);
        await server.SendAsync(Encoding.UTF8.GetBytes($"{{\"rseq\":\"{id}\",\"$error\":{(error ? "true" : "false")}}}").AsMemory(),WebSocketMessageType.Text,true,ct);
        if (error) Assert.ThrowsAsync<InvalidDataException>(async () => await speech);
        else await speech;
    }
}
