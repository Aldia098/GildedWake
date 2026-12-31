using Dalamud.Bindings.ImGui;
using System;
using System.Numerics;

namespace Saucy;

// Only the purely cosmetic underline and the unused danger button are stubbed.
// This test runs the plugin's actual SaucyWidgets.Tabs helper and ImRaii.TabItem.
internal static class Widgets
{
    public static void TabUnderline() {}
    public static bool DangerButton(string text) => throw new NotSupportedException();
}

public partial class PluginUI
{
    private static void CheckLiveTabs(Action<bool, string> check)
    {
        const string race="比赛###SaucyChocoboRacing",raising="培养###SaucyChocoboBreeding",
            play="对战###SaucyTriadPlay",deck="卡组###SaucyTriadDeck";
        var routes = new[]{NavItem.ChocoboBreeding,NavItem.ChocoboRacing,NavItem.Deck,
            NavItem.CardTour,NavItem.OpenTournament,NavItem.BattlehallCup,NavItem.TripleTriad,NavItem.Deck};
        foreach (int width in new[]{900,390})
        foreach (var expected in routes)
        {
            NavItem? drew = null;
            SaucyWidgets.TabToOpen = TabFor(expected,race,raising,play,deck);
            for(int f=0;f<4;f++)
            {
                drew = null;
                ImGui.NewFrame();
                ImGui.SetNextWindowPos(Vector2.Zero);
                ImGui.SetNextWindowSize(new(width,400));
                ImGui.Begin("Tab test###StarTabs",ImGuiWindowFlags.NoSavedSettings);
                if(StarNavigation.Parent(expected)==NavItem.ChocoboRacing)
                    SaucyWidgets.Tabs("###Chocobo",(race,()=>drew=NavItem.ChocoboRacing),(raising,()=>drew=NavItem.ChocoboBreeding));
                else
                    SaucyWidgets.Tabs("###StarTriad",(play,()=>drew=NavItem.TripleTriad),(deck,()=>drew=NavItem.Deck),
                        (TourTab,()=>drew=NavItem.CardTour),(OpenTab,()=>drew=NavItem.OpenTournament),(CupTab,()=>drew=NavItem.BattlehallCup));
                ImGui.End();
                ImGui.Render();
            }
            check(drew==expected && SaucyWidgets.TabToOpen==null,$"Requested {expected}, opened {drew}, width {width}");
        }
        Console.WriteLine("16 native race and card tab transitions passed.");
    }
}
