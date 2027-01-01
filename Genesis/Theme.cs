using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;

namespace Genesis;

public abstract class ThemedWindow(string name, ImGuiWindowFlags flags = ImGuiWindowFlags.None) : Window(name, flags)
{
    private int styleCount;

    public override void PreDraw()
    {
        styleCount = 0;
        void PushVar(ImGuiStyleVar key, float value)
        {
            ImGui.PushStyleVar(key, value * ImGuiHelpers.GlobalScale);
            styleCount++;
        }

        PushVar(ImGuiStyleVar.WindowRounding, 0f);
        PushVar(ImGuiStyleVar.ChildRounding, 0f);
        PushVar(ImGuiStyleVar.PopupRounding, 0f);
        PushVar(ImGuiStyleVar.FrameRounding, 0f);
        PushVar(ImGuiStyleVar.GrabRounding, 0f);
        PushVar(ImGuiStyleVar.ScrollbarRounding, 0f);
        PushVar(ImGuiStyleVar.TabRounding, 0f);
        PushVar(ImGuiStyleVar.ScrollbarSize, 8f);
        PushVar(ImGuiStyleVar.WindowBorderSize, 1f);
        PushVar(ImGuiStyleVar.FrameBorderSize, 0f);
        ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, ImGuiHelpers.ScaledVector2(6f, 4f));
        ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, ImGuiHelpers.ScaledVector2(7f, 5f));
        styleCount += 2;
        foreach (var (key, value) in SaucyLook.Styles) ImGui.PushStyleColor(key, value);
    }

    public override void PostDraw()
    {
        ImGui.PopStyleColor(SaucyLook.Styles.Length);
        ImGui.PopStyleVar(styleCount);
    }

    public sealed override void Draw() => DrawContent();
    protected abstract void DrawContent();
}
