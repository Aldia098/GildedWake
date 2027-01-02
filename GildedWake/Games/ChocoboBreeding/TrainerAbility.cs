using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Saucy.ChocoboBreeding;

internal static class TrainerAbility
{
    private static string Compact(string text) =>
        string.Concat(text.Normalize(NormalizationForm.FormKC).Where(c => !char.IsWhiteSpace(c)));

    // A base name can also start a higher tier. Match the most specific
    // localized name, including two-character names such as 模仿.
    public static byte Named(string prompt, IReadOnlyDictionary<byte, string> names)
    {
        var text = Compact(prompt);
        byte result = 0;
        int longest = 0;
        foreach (var (id, name) in names)
        {
            if (id == 0 || string.IsNullOrWhiteSpace(name)) continue;
            var candidate = Compact(name);
            if (candidate.Length <= longest || !text.Contains(candidate, StringComparison.OrdinalIgnoreCase)) continue;
            result = id;
            longest = candidate.Length;
        }
        return result;
    }

    public static bool CanForget(BreedingStep step, byte learned, byte keep, string prompt,
        bool trainerQuestion, string water, IReadOnlyDictionary<byte, string> names) =>
        trainerQuestion && step.Kind is BreedingStepKind.UnlearnAbility or BreedingStepKind.TeachTarget && learned != 0 &&
        step.Number == learned && learned != keep && !string.IsNullOrWhiteSpace(water) &&
        Compact(prompt).Contains(Compact(water), StringComparison.OrdinalIgnoreCase) &&
        Named(prompt, names) == learned;

    public static bool CanTeach(BreedingStep step, byte learned, byte manual, string prompt,
        IReadOnlyDictionary<byte, string> names) =>
        step.Kind is BreedingStepKind.UnlearnAbility or BreedingStepKind.TeachDressage or BreedingStepKind.TeachTarget &&
        learned == 0 && manual != 0 && Named(prompt, names) == manual;
}
