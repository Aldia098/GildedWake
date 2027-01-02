// SPDX-License-Identifier: AGPL-3.0-or-later
using System;
using System.Collections.Generic;
using System.Linq;

namespace Saucy.ChocoboBreeding;

internal static partial class GoalPlanner
{
    internal const byte ExperienceIII = 46;
    internal const int LastTrainingGrade = ChocoboBreedingPlan.MaxPedigree - 1;
    internal static readonly Goal RaisePedigree = new(0, RequirePerfect: false);

    internal static bool ExperienceFamily(byte skill) => skill is 44 or 45 or ExperienceIII;

    // Do not spend a manual on a bird that can retire now. An inherited
    // lower tier also occupies the family and cannot be washed away.
    internal static bool NeedsExperience(Adult own) =>
        own.Stock.Pedigree is >= 1 and <= LastTrainingGrade && own.Rank is > 0 and < ChocoboBreedingPlan.RetireRank &&
        own.Learned != ExperienceIII && !ExperienceFamily(own.Stock.Ability);

    // Shop permissions aren't the player's bloodline. Only a registered bird,
    // a live retired certificate or a young bird can establish its current grade.
    internal static int Grade(Adult? own, IReadOnlyList<BreedingForm> forms) => own?.Stock.Pedigree ??
        forms.Where(f => f.Kind == FormKind.Retired && CanBreed(f) || f.Kind == FormKind.Fledgling && Valid(f))
            .Select(f => f.Pedigree).DefaultIfEmpty(0).Max();

    // A G8 parent can still produce a G9 foal. A lower certificate cannot,
    // and must not suppress a G9 lesson or send the plan back to a lower grade.
    internal static bool ForSelection(BreedingForm f) =>
        f.Kind == FormKind.Fledgling ? f.Pedigree == ChocoboBreedingPlan.MaxPedigree && Valid(f)
            : f.Pedigree >= LastTrainingGrade && CanBreed(f);

    internal static int TrainingGrades(Adult? own, IReadOnlyList<BreedingForm> forms, int left)
    {
        int first = Grade(own, forms);
        if (own == null)
        {
            bool waiting = forms.Any(f => f.Kind == FormKind.Proof);
            if (first == 0 && waiting) first = 2; // Earliest possible offspring of an unknown pair.
            else if (forms.Any(f => f.Kind == FormKind.Retired && f.Pedigree == first && CanBreed(f)))
            {
                first++;
                if (!waiting) left--; // Producing this child still costs one covering.
            }
        }
        return ExperienceMask(own, first, left);
    }

    internal static int ExperienceMask(Adult? own, int first, int covers)
    {
        if (first is < 1 or > LastTrainingGrade || covers <= 0) return 0;
        int mask = 0;
        for (int grade = first; grade <= LastTrainingGrade && grade - first < covers; grade++)
            if (grade != first || own == null || NeedsExperience(own)) mask |= 1 << grade;
        return mask;
    }

    // Selection gets its own bounded climb. While climbing, choose an improving
    // generation first, without requiring a colour, a skill or a perfect roll.
    private static Decision Promote(Adult? own, IReadOnlyList<BreedingForm> forms, Goal goal,
        int coversLeft, int purchasesLeft, bool allowRetire, bool canCover)
    {
        if (own != null && !allowRetire) return new(Reason.Protected);
        var parents = forms.Where(f => f.Kind == FormKind.Retired && CanBreed(f)).ToList();
        if (own != null) parents.Add(own.Certificate(goal));
        var best = parents.OrderByDescending(f => f.Pedigree).ThenByDescending(Registration).FirstOrDefault();
        var young = forms.Where(f => f.Kind == FormKind.Fledgling && Valid(f) && f.Pedigree > (best?.Pedigree ?? 0))
            .OrderByDescending(f => f.Pedigree).ThenByDescending(Registration).FirstOrDefault();
        if (coversLeft <= 0 && young == null) return new(Reason.Budget);
        Pair? pair = null;
        if (young == null)
        {
            if (best == null) return new(Reason.NoMate);
            var pool = forms.Where(f => CanBreed(f) && f.Pedigree >= best.Pedigree).ToList();
            if (own != null && own.Stock.Pedigree >= best.Pedigree) pool.Add(own.Certificate(goal));
            pair = parents.Where(f => f.Pedigree == best.Pedigree)
                .Select(f => BestMate(f, pool, RaisePedigree)).OfType<Pair>()
                .OrderByDescending(p => p.Registered).ThenByDescending(p => p.Quality).FirstOrDefault();
            if (pair == null && purchasesLeft <= 0) return new(Reason.NoMate);
        }
        if (own is { Rank: < ChocoboBreedingPlan.RetireRank })
        {
            if (coversLeft > 0 && NeedsExperience(own))
                return new(Reason.Experience, new(BreedingStepKind.TeachTarget, Number: own.Learned,
                    Selected: own.Stock, Lesson: new(ExperienceIII, own.Learned, false, own.Stock.Pedigree)));
            return new(Reason.Growing, new(BreedingStepKind.Race, Number: ChocoboBreedingPlan.RetireRank));
        }
        BreedingStep follow;
        if (young != null)
            follow = new(BreedingStepKind.Register, young.ItemId, Selected: young);
        else
        {
            if (best == null) return new(Reason.NoMate);
            if (!canCover) return new(Reason.Unlock, new(BreedingStepKind.UnlockCovering));
            if (pair == null)
            {
                return new(Reason.NeedStock, new(BreedingStepKind.BuyPermission, best.ItemId,
                    Number: ChocoboBreedingPlan.MaxPedigree, Female: !best.Female, Selected: best));
            }
            follow = pair.Cover();
        }
        return own == null ? new(Reason.Improve, follow) :
            new(Reason.Growing, new(BreedingStepKind.Retire, Selected: own.Stock), follow);
    }
}
