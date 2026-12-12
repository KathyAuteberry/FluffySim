using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using AnoMech.Network;
using static AnoMech.Relay.Tests.TestWire;

namespace AnoMech.Relay.Tests;

public class RelayServerTests
{
    [Test]
    public void RelayRequiresTheProtocolVersionAndAWellFormedCredential()
    {
        var secret = RelayWire.NewSecret();
        var version = RelayWire.Version.ToString();
        Assert.That(RelayServer.AuthenticatePeer(version, secret), Is.EqualTo(RelayWire.PeerId(secret)));
        Assert.That(RelayServer.AuthenticatePeer(null, secret), Is.Null);
        Assert.That(RelayServer.AuthenticatePeer((RelayWire.Version + 1).ToString(), secret), Is.Null);
        Assert.That(RelayServer.AuthenticatePeer(version, null), Is.Null);
        Assert.That(RelayServer.AuthenticatePeer(version, "short"), Is.Null);
        Assert.That(RelayServer.AuthenticatePeer(version, new string('z', 64)), Is.Null);
    }

    [Test]
    public void MappedIpv4AbuseBucketsStayIndependent()
    {
        var mappedA = RelayServer.AbuseKey(IPAddress.Parse("::ffff:192.0.2.1"));
        var mappedB = RelayServer.AbuseKey(IPAddress.Parse("::ffff:192.0.2.2"));
        Assert.That(mappedA, Is.EqualTo(IPAddress.Parse("192.0.2.1")));
        Assert.That(mappedA, Is.Not.EqualTo(mappedB));
    }

    [Test]
    public async Task RelaySerializesConcurrentWriters()
    {
        var socket = new StubSocket();
        var server = new RelayServer(new RelayOptions(), new QuietLog());
        var peer = new PeerConn(socket, 1u, IPAddress.Loopback, Guid.NewGuid());
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => server.SendOneAsync(peer, new byte[] { 1 }, WebSocketMessageType.Text, timeout.Token)));
        Assert.That(socket.PeakSends, Is.EqualTo(1));
        Assert.That(socket.Sends, Is.EqualTo(20));
    }

    [Test]
    public async Task HttpFrontDoor()
    {
        await using var server = new RelayServer(new RelayOptions { BindAddress = IPAddress.Loopback, Port = 0 }, new QuietLog());
        server.Start();
        var port = server.LocalEndPoint!.Port;

        var info = await RawHttp(port, "GET /info HTTP/1.1\r\nHost: x\r\n\r\n");
        Assert.That(info, Does.StartWith("HTTP/1.1 200 "));
        var infoJson = JsonDocument.Parse(info[(info.IndexOf("\r\n\r\n") + 4)..]).RootElement;
        Assert.That(infoJson.GetProperty("requiresToken").GetBoolean(), Is.False, "info served without a token requirement");
        Assert.That(infoJson.TryGetProperty("group", out _) || infoJson.TryGetProperty("server", out _), Is.False, "a relay outside a group lists none");
        Assert.That(await RawHttp(port, "not http at all\r\n\r\n"), Does.StartWith("HTTP/1.1 400 "), "malformed request line refused");
        Assert.That(await RawHttp(port, "GET /host HTTP/1.1\r\nHost: x\r\n\r\n"), Does.StartWith("HTTP/1.1 400 "), "plain GET to a WebSocket path refused");
        var oversized = await RawHttp(port, "GET /info HTTP/1.1\r\nX-Pad: " + new string('a', RelayHttp.MaxHeaderBytes) + "\r\n\r\n");
        Assert.That(oversized, Is.Empty.Or.StartWith("HTTP/1.1 400 "), "oversized header block refused");
        Assert.That(await RawHttp(port, "GET /admin/stats HTTP/1.1\r\nHost: x\r\n\r\n"), Does.StartWith("HTTP/1.1 404 "), "admin hidden without an admin token");
    }

    // A wss:// attempt at the plain port; the timeout it would otherwise wait out is 10 s.
    [TestCase("\u0016\u0003\u0001\u0000\u002f\u0001\u0000\u0000\u002b\u0003\u0003")]
    [TestCase("\u0016")]
    public async Task TlsHandshakeIsTurnedAwayAtOnce(string clientHello)
    {
        await using var server = new RelayServer(new RelayOptions { BindAddress = IPAddress.Loopback, Port = 0 }, new QuietLog());
        server.Start();
        var elapsed = Stopwatch.StartNew();
        var response = await RawHttp(server.LocalEndPoint!.Port, clientHello);
        Assert.Multiple(() =>
        {
            Assert.That(elapsed.Elapsed, Is.LessThan(TimeSpan.FromSeconds(2)));
            Assert.That(response, Is.Empty.Or.StartWith("HTTP/1.1 400 "));
        });
    }

    [Test]
    public async Task SlowPlainRequestKeepsItsHandshakeTime()
    {
        await using var server = new RelayServer(new RelayOptions { BindAddress = IPAddress.Loopback, Port = 0 }, new QuietLog());
        server.Start();
        using var client = new TcpClient();
        await client.ConnectAsync(IPAddress.Loopback, server.LocalEndPoint!.Port);
        var stream = client.GetStream();
        await stream.WriteAsync(Bytes("GET /info HTTP/1.1\r\nHo"));
        await Task.Delay(TimeSpan.FromSeconds(1));
        await stream.WriteAsync(Bytes("st: x\r\n\r\n"));
        using var reader = new StreamReader(stream, Encoding.UTF8);
        Assert.That(await reader.ReadToEndAsync().WaitAsync(TimeSpan.FromSeconds(5)), Does.StartWith("HTTP/1.1 200 "));
    }

    [Test]
    public async Task InfoListsTheGroup()
    {
        List<RelayGroupMember> group = [new(0, "wss://us.example.com", "US East"), new(1, "wss://de.example.com", "EU Central")];
        await using var server = new RelayServer(new RelayOptions { BindAddress = IPAddress.Loopback, Port = 0, GroupNumber = 1, Group = group }, new QuietLog());
        server.Start();
        var info = await RawHttp(server.LocalEndPoint!.Port, "GET /info HTTP/1.1\r\nHost: x\r\n\r\n");
        var json = JsonDocument.Parse(info[(info.IndexOf("\r\n\r\n") + 4)..]).RootElement;
        Assert.That(json.GetProperty("server").GetInt32(), Is.EqualTo(1));
        Assert.That(json.GetProperty("group").Deserialize<RelayGroupMember[]>(RelayGroup.Json), Is.EqualTo(group));
    }

    [Test]
    public async Task JoinForAnotherRelaysCodeIsSentThereWithoutCountingAsAGuess()
    {
        await using var server = new RelayServer(new RelayOptions
        {
            BindAddress = IPAddress.Loopback, Port = 0, MaxFailedJoinsPerWindow = 2, GroupNumber = 1,
            Group = [new(0, "wss://us.example.com", "US East"), new(1, "wss://de.example.com", "EU Central")],
        }, new QuietLog());
        server.Start();
        var url = $"ws://127.0.0.1:{server.LocalEndPoint!.Port}";
        for (var i = 0; i < 5; i++)
            Assert.That(await JoinRefusal(url, RelayWire.NewCode(0)), Is.EqualTo(RelayWire.MovedPrefix + "wss://us.example.com"));
        Assert.That(await JoinRefusal(url, RelayWire.NewCode(1)), Is.EqualTo("session not found"), "not locked out");
    }

    [Test]
    public async Task StoppedRelayReleasesItsPort()
    {
        await using var server = new RelayServer(new RelayOptions { BindAddress = IPAddress.Loopback, Port = 0 }, new QuietLog());
        server.Start();
        var port = server.LocalEndPoint!.Port;
        await server.StopAsync().WaitAsync(TimeSpan.FromSeconds(10));
        var rebound = new TcpListener(IPAddress.Loopback, port);
        Assert.That(rebound.Start, Throws.Nothing);
        rebound.Stop();
    }

    [Test]
    public void HostControlFramesNameAnOperationAndAnIdentity()
    {
        var id = Guid.NewGuid();
        Assert.That(RelayServer.ParseControl(Bytes($$"""{"t":"relayControl","Operation":"ban","PeerId":"{{id}}"}""")), Is.EqualTo(("ban", id)));
        Assert.That(RelayServer.ParseControl(Bytes("""{"t":"relayControl","Operation":"ban","PeerId":"not a guid"}""")), Is.Null);
        Assert.That(RelayServer.ParseControl(Bytes($$"""{"t":"relayControl","Operation":1,"PeerId":"{{id}}"}""")), Is.Null);
        Assert.That(RelayServer.ParseControl(Bytes($$"""{"t":"relayControl","PeerId":"{{id}}"}""")), Is.Null);
        Assert.That(RelayServer.ParseControl(Bytes("""{"t":"relayControl",""")), Is.Null);
        Assert.That(RelayServer.ParseControl(Bytes("[]")), Is.Null);
    }

    [Test]
    public void BrowserCredentialsComeFromTheSubprotocolList()
    {
        var secret = RelayWire.NewSecret();
        var token = Convert.ToHexString(Encoding.UTF8.GetBytes("a token/with=odd chars"));
        var parsed = BrowserCredentials.Parse($"anomech.{RelayWire.Version}, anomech-secret.{secret}, anomech-token.{token}");
        Assert.That(parsed, Is.EqualTo(new BrowserCredentials(RelayWire.Version.ToString(), secret, "a token/with=odd chars")));
        Assert.That(BrowserCredentials.Parse(null), Is.EqualTo(new BrowserCredentials(null, null, null)));
        Assert.That(BrowserCredentials.Parse("anomech-token.zz").Token, Is.Null, "malformed hex");
    }

    [Test]
    public async Task BrowserHandshakeNeedsAnAllowedOrigin()
    {
        await using var server = new RelayServer(new RelayOptions { BindAddress = IPAddress.Loopback, Port = 0, AllowedOrigins = ["http://localhost:5173"] }, new QuietLog());
        server.Start();
        var port = server.LocalEndPoint!.Port;
        string Upgrade(string? origin, string? protocols) =>
            "GET /host HTTP/1.1\r\nHost: x\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Version: 13\r\n" +
            "Sec-WebSocket-Key: dGhlIHNhbXBsZSBub25jZQ==\r\n" +
            (origin is null ? "" : $"Origin: {origin}\r\n") + (protocols is null ? "" : $"Sec-WebSocket-Protocol: {protocols}\r\n") + "\r\n";
        var offered = $"anomech.{RelayWire.Version}, anomech-secret.{RelayWire.NewSecret()}";

        var accepted = await RawHttpHead(port, Upgrade("http://localhost:5173", offered));
        Assert.That(accepted, Does.StartWith("HTTP/1.1 101 "), "an allowed origin with subprotocol credentials");
        Assert.That(accepted, Does.Contain($"Sec-WebSocket-Protocol: anomech.{RelayWire.Version}\r\n"), "the 101 picks the version subprotocol");
        Assert.That(await RawHttp(port, Upgrade("https://evil.example.com", offered)), Does.StartWith("HTTP/1.1 403 "), "an origin not on the list");
        Assert.That(await RawHttp(port, Upgrade("http://localhost:5173", null)), Does.StartWith("HTTP/1.1 400 "), "an allowed origin without credentials");
    }

    // Reads only the response head: a 101 leaves the connection open.
    private static async Task<string> RawHttpHead(int port, string request)
    {
        using var client = new TcpClient();
        await client.ConnectAsync(IPAddress.Loopback, port);
        var stream = client.GetStream();
        await stream.WriteAsync(Bytes(request));
        var buffer = new byte[4096];
        var length = 0;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        while (!Encoding.ASCII.GetString(buffer, 0, length).Contains("\r\n\r\n"))
        {
            var read = await stream.ReadAsync(buffer.AsMemory(length), timeout.Token);
            if (read == 0) break;
            length += read;
        }
        return Encoding.ASCII.GetString(buffer, 0, length);
    }

    private static async Task<string?> JoinRefusal(string url, string code)
    {
        using var socket = new ClientWebSocket();
        socket.Options.SetRequestHeader("X-AnoMech-Protocol", RelayWire.Version.ToString());
        socket.Options.SetRequestHeader("X-AnoMech-Peer-Secret", RelayWire.NewSecret());
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await socket.ConnectAsync(new Uri($"{url}/session/{code}"), timeout.Token);
        var result = await socket.ReceiveAsync(new byte[1024], timeout.Token);
        Assert.That(result.MessageType, Is.EqualTo(WebSocketMessageType.Close));
        return result.CloseStatusDescription;
    }

    // A refusal may reach the client as a reset rather than a readable response when the
    // relay closes with part of the request still unread; that comes back as "".
    private static async Task<string> RawHttp(int port, string request)
    {
        using var client = new TcpClient();
        await client.ConnectAsync(IPAddress.Loopback, port);
        var stream = client.GetStream();
        try
        {
            await stream.WriteAsync(Bytes(request));
            using var reader = new StreamReader(stream, Encoding.UTF8);
            return await reader.ReadToEndAsync().WaitAsync(TimeSpan.FromSeconds(5));
        }
        catch (IOException) { return ""; }
    }
}
