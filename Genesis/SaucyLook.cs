using Dalamud.Bindings.ImGui;
using System.Numerics;

namespace Genesis;

// Host colours for auxiliary windows, menus and the guide's outer frame.
internal static class SaucyLook
{
    public static readonly Vector4 Text = Rgb(0xFF, 0xF0, 0xD1);
    public static readonly Vector4 Muted = Rgb(0xCB, 0xC0, 0xE7);
    public static readonly (ImGuiCol Key, Vector4 Value)[] Styles = Make();

    private static (ImGuiCol, Vector4)[] Make()
    {
        var darkest = Rgb(0x10, 0x0D, 0x22);
        var window = Rgb(0x19, 0x17, 0x2E);
        var panel = Rgb(0x26, 0x20, 0x40);
        var control = Rgb(0x38, 0x30, 0x55);
        var controlHover = Rgb(0x4E, 0x40, 0x73);
        var controlActive = Rgb(0x60, 0x4C, 0x88);
        var purple = Rgb(0x4C, 0x42, 0x75);
        var purpleHover = Rgb(0x65, 0x54, 0x90);
        var purpleActive = Rgb(0x84, 0x6A, 0xAA);
        var gold = Rgb(0xFF, 0xCD, 0x72);
        var goldBright = Rgb(0xFF, 0xE5, 0x97);
        var pink = Rgb(0x4B, 0x67, 0x80);
        var text = Text;
        var muted = Muted;
        var goldSoft = Rgb(0x72, 0x61, 0x8E);
        return
            [
                (ImGuiCol.Text, text),
                (ImGuiCol.TextDisabled, muted),
                (ImGuiCol.TextSelectedBg, pink),
                (ImGuiCol.WindowBg, window),
                (ImGuiCol.ChildBg, Vector4.Zero),
                (ImGuiCol.PopupBg, window),
                (ImGuiCol.Border, goldSoft),
                (ImGuiCol.BorderShadow, Vector4.Zero),
                (ImGuiCol.FrameBg, control),
                (ImGuiCol.FrameBgHovered, controlHover),
                (ImGuiCol.FrameBgActive, controlActive),
                (ImGuiCol.CheckMark, goldBright),
                (ImGuiCol.SliderGrab, gold),
                (ImGuiCol.SliderGrabActive, goldBright),
                (ImGuiCol.TitleBg, darkest),
                (ImGuiCol.TitleBgActive, darkest),
                (ImGuiCol.TitleBgCollapsed, darkest),
                (ImGuiCol.MenuBarBg, panel),
                (ImGuiCol.ScrollbarBg, Vector4.Zero),
                (ImGuiCol.ScrollbarGrab, purple),
                (ImGuiCol.ScrollbarGrabHovered, purpleHover),
                (ImGuiCol.ScrollbarGrabActive, purpleActive),
                (ImGuiCol.Button, control),
                (ImGuiCol.ButtonHovered, purple),
                (ImGuiCol.ButtonActive, purpleHover),
                (ImGuiCol.Header, purple),
                (ImGuiCol.HeaderHovered, purpleHover),
                (ImGuiCol.HeaderActive, purpleActive),
                (ImGuiCol.Separator, goldSoft),
                (ImGuiCol.SeparatorHovered, gold),
                (ImGuiCol.SeparatorActive, goldBright),
                (ImGuiCol.ResizeGrip, purple),
                (ImGuiCol.ResizeGripHovered, purpleHover),
                (ImGuiCol.ResizeGripActive, purpleActive),
                (ImGuiCol.PlotHistogram, purple),
                (ImGuiCol.PlotHistogramHovered, purpleHover),
                (ImGuiCol.TableHeaderBg, panel),
                (ImGuiCol.TableBorderStrong, goldSoft),
                (ImGuiCol.TableBorderLight, control),
                (ImGuiCol.Tab, panel),
                (ImGuiCol.TabHovered, purple),
                (ImGuiCol.TabActive, purple),
                (ImGuiCol.TabUnfocused, panel),
                (ImGuiCol.TabUnfocusedActive, control),
            ];
    }

    private static Vector4 Rgb(byte r, byte g, byte b) => new(r / 255f, g / 255f, b / 255f, 1f);
}
