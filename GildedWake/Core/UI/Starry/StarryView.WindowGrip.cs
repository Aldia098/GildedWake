using Dalamud.Bindings.ImGui;
using System.Numerics;

namespace Saucy;

public partial class PluginUI
{
    // The window manager keeps its native resize target and cursor. Only the tint is hidden.
    private static void PushQuietCorner()
    {
        ImGui.PushStyleColor(ImGuiCol.ResizeGrip, Vector4.Zero);
        ImGui.PushStyleColor(ImGuiCol.ResizeGripHovered, Vector4.Zero);
        ImGui.PushStyleColor(ImGuiCol.ResizeGripActive, Vector4.Zero);
    }

    private static void PopQuietCorner() => ImGui.PopStyleColor(3);
}
