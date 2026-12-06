using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;

namespace AnoMech.Windows.Learn;

// Full-screen confetti for a cleared Learn Mode run: two volleys from the bottom corners and the
// bottom middle, then a long rain from the top, all on the foreground draw list. Cosmetic only, so it rolls on its own
// Random, never the sim's.
internal static class Confetti
{
    private const int BurstPieces = 240;
    private const int Volleys = 2;
    private const float VolleyGapSeconds = 1.1f;
    private const int RainPieces = 600;
    private const float Gravity = 900f;
    private const float Drag = 0.6f;
    private const float LifeSeconds = 8f;

    private static readonly Vector4[] Palette =
    [
        new(1.00f, 0.33f, 0.40f, 1f), new(1.00f, 0.80f, 0.20f, 1f), new(0.30f, 0.85f, 0.45f, 1f),
        new(0.30f, 0.65f, 1.00f, 1f), new(0.75f, 0.45f, 1.00f, 1f), new(1.00f, 0.55f, 0.85f, 1f),
    ];

    private struct Piece
    {
        public Vector2 Position;
        public Vector2 Velocity;
        public float Angle;
        public float Spin;
        public float Flip;
        public float FlipSpeed;
        public Vector2 Size;
        public uint Color;
        public float Delay;
        public float Age;
    }

    private static readonly List<Piece> pieces = [];
    private static readonly Random random = new();

    internal static void Launch()
    {
        var display = ImGui.GetIO().DisplaySize;
        var scale = ImGuiHelpers.GlobalScale;
        pieces.Clear();
        for (var volley = 0; volley < Volleys; volley++)
            for (var i = 0; i < BurstPieces; i++)
            {
                var (x, angle) = (i % 3) switch
                {
                    0 => (0f, -60f),
                    1 => (display.X, -120f),
                    _ => (display.X / 2f, -90f),
                };
                var radians = (angle + Spread(25f)) * MathF.PI / 180f;
                var speed = (900f + Spread(350f)) * scale;
                pieces.Add(NewPiece(new Vector2(x, display.Y), new Vector2(MathF.Cos(radians), MathF.Sin(radians)) * speed,
                    delay: volley * VolleyGapSeconds + (float)random.NextDouble() * 0.25f, scale));
            }
        for (var i = 0; i < RainPieces; i++)
            pieces.Add(NewPiece(new Vector2((float)random.NextDouble() * display.X, -20f * scale),
                new Vector2(Spread(80f), 60f + (float)random.NextDouble() * 120f) * scale, delay: 0.6f + (float)random.NextDouble() * 3f, scale));
    }

    internal static bool Active => pieces.Count > 0;

    private static Piece NewPiece(Vector2 position, Vector2 velocity, float delay, float scale) => new()
    {
        Position = position,
        Velocity = velocity,
        Angle = (float)random.NextDouble() * MathF.Tau,
        Spin = Spread(8f),
        Flip = (float)random.NextDouble() * MathF.Tau,
        FlipSpeed = 4f + (float)random.NextDouble() * 8f,
        Size = new Vector2(6f + (float)random.NextDouble() * 6f, 10f + (float)random.NextDouble() * 8f) * scale,
        Color = ImGui.GetColorU32(Palette[random.Next(Palette.Length)]),
        Delay = delay,
    };

    private static float Spread(float range) => ((float)random.NextDouble() * 2f - 1f) * range;

    internal static void Draw()
    {
        if (pieces.Count == 0) return;
        var dt = MathF.Min(ImGui.GetIO().DeltaTime, 0.05f);
        var display = ImGui.GetIO().DisplaySize;
        var draw = ImGui.GetForegroundDrawList();
        for (var i = pieces.Count - 1; i >= 0; i--)
        {
            var p = pieces[i];
            if (p.Delay > 0f)
            {
                p.Delay -= dt;
                pieces[i] = p;
                continue;
            }
            p.Age += dt;
            p.Velocity.Y += Gravity * ImGuiHelpers.GlobalScale * dt * (p.Velocity.Y > 0f ? 0.25f : 1f);
            p.Velocity *= MathF.Max(0f, 1f - Drag * dt);
            p.Position += p.Velocity * dt + new Vector2(MathF.Sin(p.Age * 3f + p.Flip) * 40f * dt, 0f);
            p.Angle += p.Spin * dt;
            p.Flip += p.FlipSpeed * dt;
            if (p.Age > LifeSeconds || p.Position.Y > display.Y + 40f)
            {
                pieces.RemoveAt(i);
                continue;
            }
            pieces[i] = p;
            Quad(draw, p);
        }
    }

    // A paper rectangle tumbling: rotated in the screen plane, squashed along one axis for the flip.
    private static void Quad(ImDrawListPtr draw, Piece p)
    {
        var half = new Vector2(p.Size.X * MathF.Abs(MathF.Cos(p.Flip)) * 0.5f + 0.5f, p.Size.Y * 0.5f);
        var cos = MathF.Cos(p.Angle);
        var sin = MathF.Sin(p.Angle);
        Vector2 Corner(float x, float y) => p.Position + new Vector2(x * cos - y * sin, x * sin + y * cos);
        draw.AddQuadFilled(Corner(-half.X, -half.Y), Corner(half.X, -half.Y), Corner(half.X, half.Y), Corner(-half.X, half.Y), p.Color);
    }
}
