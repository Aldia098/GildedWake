using Dalamud.Bindings.ImGui;
using System.Numerics;

namespace Saucy;

public partial class PluginUI
{
    // The window manager keeps its native resize target and cursor. Only the tint is hidden.
    private const ImGuiWindowFlags GuideWindowFlags = ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoTitleBar |
        ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse;

    private static void PushQuietCorner(float scale = 1)
    {
        // These styles must be in effect before ImGui.Begin, independently of the user's global theme.
        ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, 0f);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0f);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(System.MathF.Round(10f * scale)));
        ImGui.PushStyleVar(ImGuiStyleVar.ChildRounding, 0f);
        ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 0f);
        ImGui.PushStyleColor(ImGuiCol.ResizeGrip, Vector4.Zero);
        ImGui.PushStyleColor(ImGuiCol.ResizeGripHovered, Vector4.Zero);
        ImGui.PushStyleColor(ImGuiCol.ResizeGripActive, Vector4.Zero);
    }

    private static void PopQuietCorner()
    {
        ImGui.PopStyleColor(3);
        ImGui.PopStyleVar(5);
    }
}
