using System;
using System.Text;
using AnoMech.Network;

namespace AnoMech.Relay;

// What the plugin sends as X-AnoMech-* headers, carried in Sec-WebSocket-Protocol by a browser,
// which can set no other handshake header: new WebSocket(url, ["anomech.<protocol version>",
// "anomech-secret.<peer secret>", "anomech-token.<access token as UTF-8 hex>"]). The token is
// hex because a subprotocol must be an HTTP token and an operator's token may not be one.
internal sealed record BrowserCredentials(string? Protocol, string? Secret, string? Token)
{
    private const string ProtocolPrefix = "anomech.";
    private const string SecretPrefix = "anomech-secret.";
    private const string TokenPrefix = "anomech-token.";

    // The subprotocol the relay's 101 picks; it carries no credential.
    public static string Selected => ProtocolPrefix + RelayWire.Version;

    public static BrowserCredentials Parse(string? header)
    {
        string? protocol = null, secret = null, token = null;
        foreach (var raw in (header ?? "").Split(','))
        {
            var value = raw.Trim();
            if (value.StartsWith(SecretPrefix, StringComparison.Ordinal)) secret = value[SecretPrefix.Length..];
            else if (value.StartsWith(TokenPrefix, StringComparison.Ordinal)) token = DecodeHex(value[TokenPrefix.Length..]);
            else if (value.StartsWith(ProtocolPrefix, StringComparison.Ordinal)) protocol = value[ProtocolPrefix.Length..];
        }
        return new BrowserCredentials(protocol, secret, token);
    }

    private static string? DecodeHex(string hex)
    {
        try { return Encoding.UTF8.GetString(Convert.FromHexString(hex)); }
        catch (FormatException) { return null; }
    }
}
