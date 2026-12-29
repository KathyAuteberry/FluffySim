using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization.Metadata;
using AnoMech.Multiplayer;
using AnoMech.Network;

namespace AnoMech.Tests;

internal static class TestWire
{
    public static byte[] Bytes(string text) => Encoding.UTF8.GetBytes(text);

    public static void Rejects(TestDelegate action, string what)
    {
        var error = Assert.Catch(action, $"Accepted invalid input: {what}");
        Assert.That(error, Is.InstanceOf<InvalidDataException>().Or.InstanceOf<JsonException>().Or.InstanceOf<ArgumentException>()
            .Or.InstanceOf<FormatException>().Or.InstanceOf<TrafficLimitException>(), what);
    }

    // What RelayClient does with a decoded body.
    private static readonly JsonSerializerOptions ClientJson = new() { PropertyNameCaseInsensitive = true };
    public static MpMessage Receive(byte[] body, bool fromHost, Guid sender)
    {
        RelayWire.Validate(body, fromHost, sender);
        return JsonSerializer.Deserialize<MpMessage>(body, ClientJson) ?? throw new InvalidDataException("Null message.");
    }

    // The message types this version has and 4.2.0 lacks, on the wire.
    private static readonly string[] Since420 = ["chat"];

    private static readonly JsonSerializerOptions ClientJson420 = new()
    {
        PropertyNameCaseInsensitive = true,
        TypeInfoResolver = new DefaultJsonTypeInfoResolver
        {
            Modifiers =
            {
                info =>
                {
                    if (info.Type != typeof(MpMessage)) return;
                    var types = info.PolymorphismOptions!.DerivedTypes;
                    foreach (var added in types.Where(t => Since420.Contains(t.TypeDiscriminator as string)).ToList()) types.Remove(added);
                },
            },
        },
    };

    // By packet kind, the fields 4.2.0 skips over.
    private static readonly Dictionary<string, string[]> FieldsSince420 = new()
    {
        ["control"] = ["Vfx"],
        ["staticVfx"] = ["Actor"],
        ["removeStaticVfx"] = ["Actor", "Lifetime"],
    };

    // The same by message type; those of a lobby state's builds are in each build.
    private static readonly Dictionary<string, string[]> MessageFieldsSince420 = new()
    {
        ["hello"] = ["Web", "Playable"],
        ["lobby"] = ["HasChat", "ScenarioId"],
    };

    private static byte[] WithoutNewFields(byte[] body)
    {
        var message = JsonNode.Parse(body)!.AsObject();
        foreach (var field in MessageFieldsSince420.GetValueOrDefault((string?)message["t"] ?? "", [])) message.Remove(field);
        if (message["Builds"] is JsonObject builds)
            foreach (var build in builds) (build.Value as JsonObject)?.Remove("Web");
        foreach (var packet in (message["Packets"] as JsonArray ?? []).OfType<JsonObject>())
            foreach (var field in FieldsSince420.GetValueOrDefault((string?)packet["k"] ?? "", []))
                packet.Remove(field);
        return JsonSerializer.SerializeToUtf8Bytes(message);
    }

    // What this version makes of a message 4.2.0 sent.
    public static MpMessage ReceiveFrom420(byte[] body, bool fromHost, Guid sender) => Receive(WithoutNewFields(body), fromHost, sender);

    // The same as FluffySim 4.2.0 does it, without the types and fields it doesn't know.
    public static MpMessage ReceiveAs420(byte[] body, bool fromHost, Guid sender)
    {
        var type = RelayWire.Validate(body, fromHost, sender);
        if (!fromHost && Since420.Contains(type)) throw new InvalidDataException("Host message sent by a peer.");
        return JsonSerializer.Deserialize<MpMessage>(WithoutNewFields(body), ClientJson420) ?? throw new InvalidDataException("Null message.");
    }
}
