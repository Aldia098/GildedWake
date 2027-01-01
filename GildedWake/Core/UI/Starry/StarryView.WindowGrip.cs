using Dalamud.Bindings.ImGui;
using System.Numerics;

namespace Saucy;

public partial class PluginUI
{
    // The window manager keeps its native resize target and cursor. Only the tint is hidden.
    private const ImGuiWindowFlags GuideWindowFlags = ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoTitleBar |
        ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse;

    private static void PushQuietCorner(float scale, bool mini)
    {
        // These styles must be in effect before ImGui.Begin, independently of the user's global theme.
        ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, 0f);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0f);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(System.MathF.Round((mini ? 7f : 10f) * scale)));
        ImGui.PushStyleVar(ImGuiStyleVar.ChildRounding, 0f);
        ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 0f);
        ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2(7, 5) * scale);
        ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(6, 4) * scale);
        ImGui.PushStyleVar(ImGuiStyleVar.ScrollbarSize, System.MathF.Round(8 * scale));
        ImGui.PushStyleVar(ImGuiStyleVar.ScrollbarRounding, 0f);
        ImGui.PushStyleColor(ImGuiCol.WindowBg, mini ? new Vector4(16 / 255f, 14 / 255f, 36 / 255f, 1) : ImGui.GetStyle().Colors[(int)ImGuiCol.WindowBg]);
        ImGui.PushStyleColor(ImGuiCol.ScrollbarBg, Vector4.Zero);
        ImGui.PushStyleColor(ImGuiCol.ScrollbarGrab, new Vector4(.29f,.25f,.39f,1));
        ImGui.PushStyleColor(ImGuiCol.ScrollbarGrabHovered, new Vector4(.46f,.40f,.56f,1));
        ImGui.PushStyleColor(ImGuiCol.ScrollbarGrabActive, new Vector4(.65f,.57f,.78f,1));
        ImGui.PushStyleColor(ImGuiCol.ResizeGrip, Vector4.Zero);
        ImGui.PushStyleColor(ImGuiCol.ResizeGripHovered, Vector4.Zero);
        ImGui.PushStyleColor(ImGuiCol.ResizeGripActive, Vector4.Zero);
    }

    private static void PopQuietCorner()
    {
        ImGui.PopStyleColor(8);
        ImGui.PopStyleVar(9);
    }
}
