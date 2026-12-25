using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;

namespace AnoMech.Windows;

// What the record is for and who can see it. RaidRecordStaysLocalTests holds what it promises.
internal static class FluffinessNote
{
    public const string Line = "This stays on your computer: never uploaded, never shared. It's a Fluffiness meter, not an EPEEN meter!";

    public const string More =
        """
        Everything here is worked out on your computer, from your own pulls. FluffySim never uploads it or sends it to anyone, so other people only learn your number if you tell them.

        It is meant to help you decide with open eyes, for example before joining a party in Party Finder. It is not for shaming anybody. Everyone has bad nights, and the wipe review can be wrong.

        Your number is different on other people's computers. Theirs comes from the pulls they were in, so it depends on how many of those they shared with you.
        """;

    public static void Draw()
    {
        const string mark = "(?)";
        ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + ImGui.GetContentRegionAvail().X - ImGui.CalcTextSize(mark).X - ImGui.GetStyle().ItemSpacing.X);
        ImGui.TextUnformatted(Line);
        ImGui.PopTextWrapPos();
        ImGui.SameLine();
        ImGui.TextDisabled(mark);
        if (!ImGui.IsItemHovered()) return;
        ImGui.BeginTooltip();
        ImGui.PushTextWrapPos(420 * ImGuiHelpers.GlobalScale);
        ImGui.TextUnformatted(More);
        ImGui.PopTextWrapPos();
        ImGui.EndTooltip();
    }
}
