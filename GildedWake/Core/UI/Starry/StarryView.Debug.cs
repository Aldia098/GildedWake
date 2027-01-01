using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using System;
using System.Numerics;

namespace Saucy;

public partial class PluginUI
{
    private sealed partial class StarryView
    {
        public void DebugSection(string name, float height, Action body)
        {
            float u = Unit;
            using var colors = ImRaii.PushColor(ImGuiCol.Text, Shade(Ink))
                .Push(ImGuiCol.TextDisabled, Shade(finish.Sub))
                .Push(ImGuiCol.FrameBg, Shade(finish.Low))
                .Push(ImGuiCol.FrameBgHovered, Shade(finish.Trim))
                .Push(ImGuiCol.FrameBgActive, Shade(finish.High))
                .Push(ImGuiCol.Header, Shade(finish.High))
                .Push(ImGuiCol.HeaderHovered, Shade(finish.Trim))
                .Push(ImGuiCol.HeaderActive, Shade(finish.Rail))
                .Push(ImGuiCol.CheckMark, Shade(finish.Aqua))
                .Push(ImGuiCol.Button, Shade(finish.High))
                .Push(ImGuiCol.ButtonHovered, Shade(finish.Trim))
                .Push(ImGuiCol.ButtonActive, Shade(finish.Rail))
                .Push(ImGuiCol.Separator, Shade(finish.Thin))
                .Push(ImGuiCol.Border, Shade(finish.Rail))
                .Push(ImGuiCol.PopupBg, Shade(finish.Base));
            using var style = ImRaii.PushStyle(ImGuiStyleVar.FramePadding, new Vector2(9, 7) * u)
                .Push(ImGuiStyleVar.FrameBorderSize, Math.Max(1, u))
                .Push(ImGuiStyleVar.ItemSpacing, new Vector2(9, 9) * u);
            var at = Cursor;
            var dims = new Vector2(Width, height * Unit);
            PanelFrame(at, dims);
            var inset = new Vector2(MathF.Round(SheetPad * u));
            ImGui.SetCursorScreenPos(at + inset);
            using (ImRaii.PushColor(ImGuiCol.ChildBg, Vector4.Zero))
            using (var card = ImRaii.Child("###GuideDebug" + name, Vector2.Max(Vector2.One, dims - 2 * inset), false))
                if (card) body();
            JoinBelow(at, dims.Y + 16 * Unit);
        }
    }
}
