using System;
using System.Linq;
using System.Numerics;
using AnoMech.Multiplayer;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Windowing;
using static AnoMech.Windows.MultiplayerUi;

namespace AnoMech.Windows;

// The session's chat (SessionChat), on its own so it can stay up in the arena with the main window
// closed.
internal sealed class ChatWindow : Window
{
    private const string MutePopupId = "##chatmute";
    // Three UTF-8 bytes at most per UTF-16 unit, and room to go over, so a long line is refused
    // with a reason instead of the box silently taking no more.
    private const int InputBytes = ChatText.MaxLength * 6 + 1;
    private const int ShowCountFrom = ChatText.MaxLength - 40;
    // A later line by the same writer gets its own heading.
    private static readonly TimeSpan HeadingEvery = TimeSpan.FromMinutes(5);
    private static readonly Vector4 NameColor = new(0.45f, 0.7f, 1f, 1f);
    private static readonly Vector4 YouColor = new(1f, 0.85f, 0.3f, 1f);

    private readonly MultiplayerManager mp;
    private bool wasInSession;
    private bool requestedOpen;
    private bool shown;
    private string draft = "";
    private ChatSendResult lastResult;
    private bool scrollToEnd;

    internal ChatWindow(MultiplayerManager mp) : base("FluffySim Chat###AnoMechChat")
    {
        this.mp = mp;
        Size = new Vector2(320, 220);
        SizeCondition = ImGuiCond.FirstUseEver;
        SizeConstraints = new WindowSizeConstraints { MinimumSize = new Vector2(220, 140), MaximumSize = new Vector2(float.MaxValue, float.MaxValue) };
        // Never takes the keyboard by itself: it opens and fills while the player is moving.
        Flags = ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoNav | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse;
        RespectCloseHotkey = false;
        DisableWindowSounds = true;
    }

    private bool InSession => mp.ChatStatus != ChatStatus.NoSession;

    internal void Toggle(bool open) => requestedOpen = open;

    // The session strip's button, with the count of lines that came while the window was closed.
    internal void DrawToggleButton()
    {
        var unread = mp.Chat.Unread;
        if (unread > 0) MainWindow.PushSemanticColors(MainWindow.StartColor);
        var label = unread > 0 ? $"Chat ({(unread < SessionChat.MaxLines ? unread.ToString() : "99+")})" : "Chat";
        if (ImGui.Button($"{label}###chatToggle", new Vector2(0f, ImGui.GetFrameHeight()))) Toggle(!requestedOpen);
        if (unread > 0) MainWindow.PopSemanticColors();
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip((unread > 0 ? $"{unread} new.\n" : "")
                             + "Chat with everyone in this session. It never goes through the game's own chat.");
    }

    public override void PreOpenCheck()
    {
        // Closed with its own button since the last frame.
        if (shown && !IsOpen) requestedOpen = false;
        var inSession = InSession;
        if (inSession && !wasInSession) requestedOpen = Plugin.Config.OpenChatInSession;
        if (!inSession && wasInSession)
        {
            draft = "";
            lastResult = default;
        }
        wasInSession = inSession;
        IsOpen = shown = requestedOpen && inSession;
    }

    public override void Draw()
    {
        mp.Chat.MarkRead();
        var style = ImGui.GetStyle();
        var footer = ImGui.GetFrameHeight() + ImGui.GetTextLineHeight() + 2 * style.ItemSpacing.Y;
        if (ImGui.BeginChild("##chatlines", new Vector2(0, -footer), false, ImGuiWindowFlags.NoNav)) DrawLines();
        ImGui.EndChild();
        DrawInput();
        DrawHint();
    }

    private void DrawLines()
    {
        var atEnd = ImGui.GetScrollY() >= ImGui.GetScrollMaxY();
        ImGui.PushTextWrapPos(0f);
        ChatLine? last = null;
        foreach (var line in mp.Chat.Lines)
        {
            if (last == null || last.Sender != line.Sender || last.Seat != line.Seat || line.At - last.At > HeadingEvery)
            {
                if (last != null) ImGui.Spacing();
                ImGui.PushStyleColor(ImGuiCol.Text, line.Own ? YouColor : NameColor);
                ImGui.TextUnformatted(line.Seat is { } seat ? $"{seat} {line.Name}" : line.Name);
                ImGui.PopStyleColor();
                ImGui.SameLine();
                ImGui.TextDisabled(line.At.ToString("HH:mm"));
            }
            var delivery = mp.Chat.DeliveryOf(line);
            if (delivery != ChatDelivery.Delivered) ImGui.PushStyleColor(ImGuiCol.Text, delivery == ChatDelivery.Sending ? MutedColor : BadColor);
            // Unformatted: what others write is never a format string, a link or a command.
            ImGui.TextUnformatted(delivery == ChatDelivery.NotDelivered ? $"{line.Text} (not delivered)" : line.Text);
            if (delivery != ChatDelivery.Delivered) ImGui.PopStyleColor();
            last = line;
        }
        ImGui.PopTextWrapPos();
        if (atEnd || scrollToEnd) ImGui.SetScrollHereY(1f);
        scrollToEnd = false;
    }

    private void DrawInput()
    {
        var style = ImGui.GetStyle();
        const string mute = "Mute";
        // Not while the link is down: disabling the box takes the keyboard from it mid-word, and the
        // rest of the word would move the character.
        ImGui.BeginDisabled(mp.ChatStatus == ChatStatus.HostWithoutChat);
        ImGui.SetNextItemWidth(-(ImGui.CalcTextSize(mute).X + 2 * style.FramePadding.X + style.ItemSpacing.X));
        var entered = ImGui.InputTextWithHint("##chatinput", "Message", ref draft, InputBytes, ImGuiInputTextFlags.EnterReturnsTrue);
        // Enter has already let go of the box.
        if (entered && Send()) ImGui.SetKeyboardFocusHere(-1);
        if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            ImGui.SetTooltip("Enter sends and gives the keyboard back to the game.\nShift+Enter sends and lets you go on typing.");
        ImGui.EndDisabled();
        ImGui.SameLine();
        if (ImGui.Button(mute)) ImGui.OpenPopup(MutePopupId);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("Hide what someone writes, for you only, until you leave the session.");
        DrawMutePopup();
    }

    // Whether the box keeps the keyboard. It does with a line that wasn't sent, or the keys meant
    // to fix it would move the character.
    private bool Send()
    {
        lastResult = mp.SendChat(draft);
        if (lastResult == ChatSendResult.Empty)
        {
            draft = "";
            return false;
        }
        if (lastResult != ChatSendResult.Sent) return true;
        draft = "";
        scrollToEnd = true;
        return ImGui.GetIO().KeyShift;
    }

    private void DrawHint()
    {
        var length = draft.Length;
        switch (mp.ChatStatus)
        {
            case ChatStatus.HostWithoutChat:
                ImGui.TextColored(WarnColor, "The host's FluffySim has no chat yet.");
                return;
            case ChatStatus.Disconnected:
                ImGui.TextColored(WarnColor, "Not connected to the server.");
                return;
        }
        if (length > ChatText.MaxLength) ImGui.TextColored(BadColor, $"Too long: {length}/{ChatText.MaxLength}");
        else if (lastResult == ChatSendResult.TooFast && length > 0) ImGui.TextColored(WarnColor, "Too fast. Wait a moment, then press Enter again.");
        else if (length >= ShowCountFrom) ImGui.TextDisabled($"{length}/{ChatText.MaxLength}");
    }

    private void DrawMutePopup()
    {
        if (!ImGui.BeginPopup(MutePopupId)) return;
        ImGui.TextDisabled("Mute for this session");
        var others = mp.Session.Names.Keys.Where(id => id != mp.MyPeerId).ToList();
        if (others.Count == 0) ImGui.TextUnformatted("Nobody else is here.");
        foreach (var id in others)
        {
            var muted = mp.Chat.IsMuted(id);
            var name = mp.SeatLabelOf(id) is { } seat ? $"{seat} {mp.Session.NameOf(id)}" : mp.Session.NameOf(id);
            ImGui.PushID(id.ToString());
            if (ImGui.Checkbox("##mute", ref muted)) mp.Chat.SetMuted(id, muted);
            ImGui.SameLine();
            ImGui.TextUnformatted(name);
            ImGui.PopID();
        }
        ImGui.EndPopup();
    }
}
