using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace Genesis;

// Saucy's own purple and gold.
public static class SaucyLook
{
    public static readonly Look Look = Make(false);
    public static readonly Look Starry = Make(true);

    private static Look Make(bool starry)
    {
        var darkest = Rgb(0x13, 0x07, 0x22);
        var window = Rgb(0x1A, 0x0B, 0x2E);
        var panel = Rgb(0x2A, 0x11, 0x45);
        var control = Rgb(0x3D, 0x1B, 0x5C);
        var controlHover = Rgb(0x4D, 0x24, 0x70);
        var controlActive = Rgb(0x5D, 0x2D, 0x85);
        var purple = Rgb(0x7B, 0x2D, 0x8E);
        var purpleHover = Rgb(0x9B, 0x3F, 0xB0);
        var purpleActive = Rgb(0xB8, 0x5C, 0xCC);
        var gold = Rgb(0xD0, 0x9E, 0x43);
        var goldBright = Rgb(0xE6, 0xB4, 0x58);
        var pink = Rgb(0xFF, 0x4B, 0x9E);
        var text = Rgb(0xF4, 0xE4, 0xBC);
        var muted = Rgb(0xB8, 0xA5, 0x80);
        if (starry)
        {
            darkest = Rgb(0x10, 0x0D, 0x22);
            window = Rgb(0x19, 0x17, 0x2E);
            panel = Rgb(0x26, 0x20, 0x40);
            control = Rgb(0x38, 0x30, 0x55);
            controlHover = Rgb(0x4E, 0x40, 0x73);
            controlActive = Rgb(0x60, 0x4C, 0x88);
            purple = Rgb(0x4C, 0x42, 0x75);
            purpleHover = Rgb(0x65, 0x54, 0x90);
            purpleActive = Rgb(0x84, 0x6A, 0xAA);
            gold = Rgb(0xFF, 0xCD, 0x72);
            goldBright = Rgb(0xFF, 0xE5, 0x97);
            pink = Rgb(0x4B, 0x67, 0x80);
            text = Rgb(0xFF, 0xF0, 0xD1);
            muted = Rgb(0xCB, 0xC0, 0xE7);
        }
        var goldSoft = starry ? Rgb(0x72, 0x61, 0x8E) : gold with { W = 0.5f };
        return new(
            new(new(gold, goldBright, goldSoft, text), darkest, text, muted, panel, goldSoft, control, controlHover, controlActive, controlActive),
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
            ]);
    }

    private static Vector4 Rgb(byte r, byte g, byte b) => new(r / 255f, g / 255f, b / 255f, 1f);
}
