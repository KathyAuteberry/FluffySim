using System;
using System.Globalization;
using System.Numerics;
using System.Text;
using AnoMech.Core.SimObjects;

namespace AnoMech.Core.Game.Learn;

// The instruction line for a step: the strat's own text (ILearnTexts) where it has one, else one
// built from the step's kind and where it points. Positions are scenario-local, north is -Z.
public static class GuidanceText
{
    private const float CentreRadius = 2.5f;
    private static readonly string[] Directions = ["N", "NE", "E", "SE", "S", "SW", "W", "NW"];

    public static string Describe(GuidanceStep step, ILearnTexts? texts, Func<uint, string> actionName)
    {
        var template = texts?.LearnTexts.TryGetValue(step.Label, out var written) == true ? written : DefaultTemplate(step);
        return template
               .Replace("{title}", Title(step.Label))
               .Replace("{where}", Where(step.Spot))
               .Replace("{dir}", Direction(step.Spot))
               .Replace("{dist}", Distance(step.Spot).ToString("0", CultureInfo.InvariantCulture))
               .Replace("{target}", TargetName(step.Target))
               .Replace("{action}", step.ActionId == 0 ? "" : actionName(step.ActionId));
    }

    private static string DefaultTemplate(GuidanceStep step) => step.Kind switch
    {
        GuidanceKind.Stand => "{title}: stand {where}",
        GuidanceKind.Follow => "{title}: stay on {target}",
        GuidanceKind.Tether => "{title}: grab the tether {where}",
        _ => "Use {action}",
    };

    public static string Title(string label)
    {
        var text = new StringBuilder(label.Length + 8);
        for (var i = 0; i < label.Length; i++)
        {
            var c = label[i];
            if (i > 0 && char.IsUpper(c) && !char.IsUpper(label[i - 1])) text.Append(' ');
            text.Append(i == 0 ? char.ToUpperInvariant(c) : c);
        }
        return text.ToString();
    }

    public static string Where(Vector3 spot)
        => Distance(spot) < CentreRadius ? "in the middle" : $"{Direction(spot)}, {Distance(spot):0}y out";

    public static string Direction(Vector3 spot)
    {
        var bearing = MathF.Atan2(spot.X, -spot.Z);
        var octant = (int)MathF.Round(bearing / (MathF.PI / 4f));
        return Directions[((octant % 8) + 8) % 8];
    }

    private static float Distance(Vector3 spot) => new Vector2(spot.X, spot.Z).Length();

    private static string TargetName(SimCharacter? target) => target switch
    {
        SimEnemy enemy => enemy.DisplayName,
        ISimPartyMember member => member.Role.ToString(),
        null => "",
        _ => "your target",
    };

    // The strat's order expression as the caller wrote it, down to the method it calls:
    // "() => DodgeSlap(slapIndex: 1, kefkaIndex: 1)" and "StackCentre" both name their method, and
    // "() => AiMove.Create(SoakTowers()).NaturalOrder()" names the method inside the wrapper.
    public static string Label(string expression)
    {
        var text = expression.AsSpan().Trim();
        var arrow = text.IndexOf("=>");
        if (arrow >= 0) text = text[(arrow + 2)..].TrimStart();
        var name = Identifier(text);
        if (name.Length == 0) return "Order";
        if (!name.SequenceEqual("AiMove") || !text[name.Length..].StartsWith(".")) return name.ToString();
        var open = text.IndexOf('(');
        if (open < 0) return "Move";
        var inner = text[(open + 1)..].TrimStart();
        var call = Identifier(inner);
        return call.Length > 0 && !call.SequenceEqual("new") && inner[call.Length..].TrimStart().StartsWith("(") ? call.ToString() : "Move";
    }

    private static ReadOnlySpan<char> Identifier(ReadOnlySpan<char> text)
    {
        var end = 0;
        while (end < text.Length && (char.IsLetterOrDigit(text[end]) || text[end] == '_')) end++;
        return text[..end];
    }
}
