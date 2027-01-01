using Dalamud.Bindings.ImGui;
using Saucy.Resources.Core;
using System;
using System.Linq;

namespace Saucy;

public unsafe partial class PluginUI
{
    private static Flag Setting(bool current, Action<bool> write, string? hint = null) =>
        new(current, value => { write(value); C.Save(); }, hint);

    private static Pick Options(int current, string[] choices, Action<int> write, string? hint = null) =>
        new(choices[Math.Clamp(current, 0, choices.Length - 1)], choices,
            i => { write(i); C.Save(); }, hint);

    private static Count Limit(int value, int min, int max, Action<int> write, int step = 1) =>
        new(value, min, max, n => { write(n); C.Save(); }, step);

    private void DrawGuideSettings()
    {
        var languages = Resources.Localization.SupportedLanguages.Where(language => CanDrawLanguage(language.Code)).ToArray();
        var language = Array.FindIndex(languages, item => item.Code == C.Language) + 1;
        string[] labels = ["自动", .. languages.Select(LanguageLabel)];
        _view!.SettingsPage(new(
            Setting(C.PanoramicGuide, on => C.PanoramicGuide = on),
            Setting(C.GuideReduceMotion, on => C.GuideReduceMotion = on),
            Math.Clamp(C.GuidePalette, 0, 2), i => { C.GuidePalette = i; C.Save(); },
            Options(C.GuideScale - 1, GuideMetrics.Options, i => C.GuideScale = i + 1),
            new(labels[language], labels, i => SetLanguage(i == 0 ? string.Empty : languages[i - 1].Code)),
            Svc.ClientState.IsLoggedIn ? "已连接" : "等待登录",
            () =>
            {
                C.GuideScale = GuideMetrics.FollowHost;
                C.GuidePalette = 0;
                C.GuideReduceMotion = C.PanoramicGuide = false;
                C.Save();
            }));
    }

    private static string LanguageLabel((string Code, string Name, string EnglishName) language) =>
        CanDraw(language.Name) ? language.Name : language.EnglishName;

    private static void SetLanguage(string code)
    {
        C.Language = code;
        Resources.Localization.Apply();
        C.Save();
    }

    private static bool CanDrawLanguage(string code)
    {
        if (!CanDraw(Resources.Localization.SupportedLanguages.First(language => language.Code == code).Name))
        {
            return false;
        }

        var culture = Resources.Localization.CultureFor(code);
        foreach (var key in new[] { nameof(CoreStrings.Settings), nameof(CoreStrings.Language), nameof(CoreStrings.Automatic) })
        {
            if (!CanDraw(CoreStrings.ResourceManager.GetString(key, culture) ?? string.Empty))
            {
                return false;
            }
        }

        return true;
    }

    private static bool CanDraw(string text)
    {
        var font = ImGui.GetFont();
        foreach (var character in text)
        {
            if (character > 0x7F && font.FindGlyphNoFallback(character) == null)
            {
                return false;
            }
        }

        return true;
    }
}
