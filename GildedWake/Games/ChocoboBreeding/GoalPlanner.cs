using System;
using System.Collections.Generic;
using System.Linq;

namespace Saucy.ChocoboBreeding;

// A registration rolls a phenotype once. The two gene columns, not that roll,
// are the stock available to its descendants.
internal static partial class GoalPlanner
{
    internal const int Perfect = 31;
    internal readonly record struct Goal(byte Colour, byte Ability = 0, bool RequirePerfect = true, bool LevelOnly = false,
        byte Learned = 0, bool Selection = false, IReadOnlySet<byte>? LearnedFamily = null, IReadOnlySet<byte>? InheritedFamily = null)
    {
        public bool SkillFilter => Ability != 0 || Learned != 0;
        public bool Conflicting => Ability != 0 && !Inheritable(Ability);
        public bool Inheritable(byte skill) => (Ability == 0 || skill == Ability) &&
            (Learned == 0 || skill != Learned && LearnedFamily?.Contains(skill) != true);
        public bool Accepts(BreedingForm bird) => (Colour == 0 || bird.Colour == Colour) &&
            Inheritable(bird.Ability);

        public bool CanSource(Adult own, bool hasSource) => Selection && Ability != 0 && !hasSource &&
            own.Learned != Ability && own.Stock.Ability != Ability && InheritedFamily?.Contains(own.Stock.Ability) != true;
    }

    internal sealed record Adult(BreedingForm Stock, int Rank, int ActualMask, byte Learned = 0)
    {
        // A learned skill can be passed on at retirement. It never satisfies
        // the requirement for the registered racer's own hereditary slot.
        public BreedingForm Certificate(Goal goal)
        {
            if (goal.Selection && Stock.Pedigree < ChocoboBreedingPlan.MaxPedigree)
                return Learned == ExperienceIII || Stock.Ability == 0 ? Stock with { Ability = Learned } : Stock;
            return goal.SkillFilter && Learned != 0 &&
                (Learned == goal.Ability || Stock.Ability == 0 || !goal.Inheritable(Stock.Ability) && goal.Inheritable(Learned))
                ? Stock with { Ability = Learned } : Stock;
        }
    }

    internal sealed record Pair(BreedingForm Father, BreedingForm Mother, int Grade, int Uses,
        double Carry, double Registered, double Colour, double Ability, double Quality, int Missing, bool RequirePerfect)
    {
        public double Inheritance => Colour * Ability;
        public double Success => Grade == 9 ? (RequirePerfect ? Registered : 1) * Inheritance : 0;
        public double Any(int budget) => 1 - Math.Pow(1 - Success, Math.Min(Uses, Math.Max(0, budget)));
        public BreedingStep Cover()
        {
            var (a, b) = Father.Kind == FormKind.Retired ? (Father, Mother) : (Mother, Father);
            return new(BreedingStepKind.Cover, a.ItemId, b.ItemId, Grade, MateSlot: b.SlotKey, Selected: a, Partner: b);
        }
    }
    internal sealed record Young(BreedingForm Form, double Registered, double Success, Pair? Future);
    internal sealed record Board(List<Pair> Pairs, List<Young> Youngsters, int Missing, bool HasColour, bool HasAbility);
    internal enum Reason { Ready, Finished, NoColour, NoAbility, NoMate, NoGenes, Budget, Protected, Unknown, Growing, Improve, TryRoll, Pending, NeedStock, NoRacer, Level, Train, Trained, PrepareParent, TeachFinal, Experience, Unlock }
    internal sealed record Decision(Reason Reason, BreedingStep? Step = null, BreedingStep? AfterRetirement = null,
        bool Promoting = false);

    // The active bird has a virtual slot until the trainer returns its certificate. Recheck
    // the actual mate or fledgling in the bag immediately before confirming retirement.
    public static bool CanFollow(BreedingStep? step, Func<BreedingForm, bool> inBag)
    {
        bool Available(BreedingForm f) => f.SlotKey == uint.MaxValue || inBag(f);
        return step switch
        {
            { Kind: BreedingStepKind.Register, Selected: { } foal } => inBag(foal),
            { Kind: BreedingStepKind.Cover, Selected: { } a, Partner: { } b } => a.SlotKey != b.SlotKey && Available(a) && Available(b),
            _ => false
        };
    }

    // Two retired certificates can both remain after covering. Leave room for
    // the receipt and the fledgling. A one-use permission frees its own slot.
    public static int SlotsNeeded(BreedingStep step, BreedingStep? follow, bool hasRacer) => step.Kind switch
    {
        BreedingStepKind.Retire when follow is { Kind: BreedingStepKind.Cover } => 1 + SlotsNeeded(follow, null, false),
        BreedingStepKind.BuyPermission => hasRacer ? 3 : 2,
        BreedingStepKind.Cover when step.Partner?.Kind == FormKind.Retired => 2,
        BreedingStepKind.Retire or BreedingStepKind.Cover or BreedingStepKind.Collect => 1,
        _ => 0
    };

    public static bool Valid(BreedingForm f) =>
        f.Pedigree is >= 1 and <= 9 && f.SireStars is { Length: 5 } && f.DamStars is { Length: 5 } &&
        Array.TrueForAll(f.SireStars, s => s is >= 1 and <= 4) && Array.TrueForAll(f.DamStars, s => s is >= 1 and <= 4);

    public static bool Same(BreedingForm a, BreedingForm b) =>
        a.ItemId == b.ItemId && a.Kind == b.Kind && a.Female == b.Female && a.Pedigree == b.Pedigree &&
        a.Capacity == b.Capacity && a.Ability == b.Ability && a.Colour == b.Colour && a.Identity == b.Identity &&
        a.SlotKey == b.SlotKey && a.ReadyAt == b.ReadyAt &&
        (a.SireStars ?? []).SequenceEqual(b.SireStars ?? []) && (a.DamStars ?? []).SequenceEqual(b.DamStars ?? []);

    public static bool MatchesBird(BreedingForm from, BreedingForm to, Goal goal) =>
        Valid(from) && Valid(to) && from.Pedigree == to.Pedigree && from.Female == to.Female &&
        (from.Colour != 0 ? to.Colour == from.Colour : goal.Colour == 0) &&
        (!goal.SkillFilter || Known(from, goal) && from.Ability == to.Ability) &&
        from.SireStars!.SequenceEqual(to.SireStars!) && from.DamStars!.SequenceEqual(to.DamStars!);

    public static bool Known(BreedingForm f, Goal goal) => (goal.Colour == 0 || f.Colour != 0) &&
        (!goal.SkillFilter || f.Ability != 0 || f.Pedigree == 1);
    public static bool CanBreed(BreedingForm f) => f.Kind is FormKind.Retired or FormKind.Permission && f.Capacity > 0 && Valid(f);
    private static double Share(BreedingForm f, int stat) =>
        ((f.SireStars![stat] == 4 ? 1 : 0) + (f.DamStars![stat] == 4 ? 1 : 0)) * 0.5;
    private static double Match(byte a, byte b, byte desired) =>
        desired == 0 ? 1 : ((a == desired ? 1 : 0) + (b == desired ? 1 : 0)) * 0.5;
    public static int Mask(BreedingForm f)
    {
        if (!Valid(f)) return 0;
        var mask = 0;
        for (var i = 0; i < 5; i++) if (Share(f, i) > 0) mask |= 1 << i;
        return mask;
    }

    public static double Registration(BreedingForm f)
    {
        if (!Valid(f)) return 0;
        double p = 1;
        for (var i = 0; i < 5; i++) p *= Share(f, i);
        return p;
    }

    public static Pair? Evaluate(BreedingForm a, BreedingForm b, Goal goal)
    {
        if (!CanBreed(a) || !CanBreed(b) || !Known(a, goal) || !Known(b, goal) || a.Female == b.Female ||
            (a.Kind != FormKind.Retired && b.Kind != FormKind.Retired)) return null;
        var (father, mother) = a.Female ? (b, a) : (a, b);
        var grade = Math.Min(9, Math.Min(a.Pedigree, b.Pedigree) + 1);
        var n = a.Kind == FormKind.Permission || b.Kind == FormKind.Permission ? 1 : Math.Min(a.Capacity, b.Capacity);
        double carry = 1, registered = 1, quality = 0;
        var missing = 0;
        for (var i = 0; i < 5; i++)
        {
            var f = Share(father, i);
            var m = Share(mother, i);
            var present = 1 - (1 - f) * (1 - m);
            carry *= present;
            registered *= (f + m) / 2;
            quality += present + 0.35 * f * m;
            if (present == 0) missing |= 1 << i;
        }
        return new(father, mother, grade, n, carry, registered, Match(a.Colour, b.Colour, goal.Colour),
            ((goal.Inheritable(a.Ability) ? 1 : 0) + (goal.Inheritable(b.Ability) ? 1 : 0)) * .5,
            quality, missing, goal.RequirePerfect);
    }

    private static IOrderedEnumerable<Pair> Rank(IEnumerable<Pair> pairs, Goal goal) =>
        pairs.OrderByDescending(p => p.Success).ThenByDescending(p => p.Inheritance > 0)
            .ThenByDescending(p => p.Grade).ThenByDescending(p => p.Inheritance)
            .ThenByDescending(p => p.Registered).ThenByDescending(p => p.Carry)
            .ThenByDescending(p => p.Quality).ThenByDescending(p => p.Ability)
            .ThenByDescending(p => goal.Ability == 0 ? Match(p.Father.Ability, p.Mother.Ability, 58) : 0)
            .ThenByDescending(p => p.Uses).ThenBy(p => p.Father.SlotKey).ThenBy(p => p.Mother.SlotKey);

    public static Pair? BestMate(BreedingForm parent, IEnumerable<BreedingForm> forms, Goal goal) =>
        Rank(forms.Where(CanBreed).Select(m => Evaluate(parent, m, goal)).OfType<Pair>(), goal).FirstOrDefault();

    public static Board Assess(IReadOnlyList<BreedingForm> forms, Goal goal)
    {
        var parents = forms.Where(f => CanBreed(f) && (!goal.Selection || ForSelection(f))).ToList();
        var pairs = new List<Pair>();
        var youngsters = new List<Young>();
        var genePool = 0;
        var colour = goal.Colour == 0;
        var ability = !goal.SkillFilter;
        foreach (var f in forms)
        {
            if (!Known(f, goal) || goal.Selection && !ForSelection(f)) continue;
            if (!CanBreed(f) && (f.Kind != FormKind.Fledgling || !Valid(f))) continue;
            genePool |= Mask(f);
            colour |= f.Colour == goal.Colour;
            ability |= goal.Inheritable(f.Ability);
            if (f.Kind == FormKind.Fledgling)
            {
                var chance = Registration(f);
                var adult = f with { Kind = FormKind.Retired, Capacity = 10 };
                var potential = BestMate(adult, parents, goal);
                youngsters.Add(new(f, chance, f.Pedigree == 9 && goal.Accepts(f) ? (goal.RequirePerfect ? chance : 1) : 0, potential));
            }
            else if (!f.Female)
            {
                foreach (var m in parents)
                    if (m.Female && Evaluate(f, m, goal) is { } p) pairs.Add(p);
            }
        }
        return new(Rank(pairs, goal).ToList(), youngsters.OrderByDescending(y => y.Success)
            .ThenByDescending(y => y.Success > 0 ? y.Registered : 0)
            .ThenByDescending(y => y.Future?.Success ?? 0).ThenByDescending(y => y.Future?.Inheritance > 0)
            .ThenByDescending(y => y.Future?.Grade ?? 0).ThenByDescending(y => y.Future?.Quality ?? 0)
            .ThenByDescending(y => y.Registered).ThenBy(y => y.Form.SlotKey).ToList(), Perfect ^ genePool, colour, ability);
    }

    public static bool Achieved(Adult own, Goal goal) => goal.LevelOnly || own.Stock.Pedigree == 9 &&
        (!goal.RequirePerfect || own.ActualMask == Perfect) && goal.Accepts(own.Stock);

    public static Decision Next(Adult? own, IReadOnlyList<BreedingForm> forms, Board board, Goal goal, DateTime now,
        int coversLeft, int purchasesLeft, bool allowRetire, GoalTraining? training = null, bool trainingOnly = false,
        bool allowParentLesson = false, bool canCover = true)
    {
        if (goal.LevelOnly && own == null) return new(Reason.NoRacer);
        if (!goal.LevelOnly && (goal.Conflicting || own != null &&
            (!Valid(own.Stock) || own.ActualMask < 0 || !Known(own.Stock, goal))))
            return new(Reason.Unknown);
        if (trainingOnly && (own == null || !Achieved(own, goal))) return new(Reason.Protected);
        if (own != null && Achieved(own, goal))
        {
            if (!trainingOnly && !goal.LevelOnly && goal.Learned != 0 && own.Learned != goal.Learned)
                return Teach(own, goal.Learned, false);
            if (training is { Sessions: > 0 })
                return new(Reason.Train, new(BreedingStepKind.Train, Number: 1, Training: training));
            if (trainingOnly) return new(Reason.Trained);
            if (own.Rank >= ChocoboBreedingPlan.MaxRank) return new(Reason.Finished);
            // Use the normal rank check after rewards, before another race can queue.
            var checkpoint = training == null ? ChocoboBreedingPlan.MaxRank : own.Rank + 1;
            return new(Reason.Level, new(BreedingStepKind.Race, Number: checkpoint));
        }

        var proofs = forms.Where(f => f.Kind == FormKind.Proof).ToArray();
        if (proofs.Length > 1) return new(Reason.Unknown);
        if (proofs.Length == 1)
        {
            var proof = proofs[0];
            if (proof.ReadyAt == default || proof.ReadyAt > now.AddHours(1)) return new(Reason.Unknown);
            return new(Reason.Pending, proof.ReadyAt <= now
                ? new(BreedingStepKind.Collect, proof.ItemId, Selected: proof)
                : new(BreedingStepKind.Wait, proof.ItemId, At: proof.ReadyAt));
        }

        if (goal.Selection)
        {
            if (Grade(own, forms) is >= 1 and <= LastTrainingGrade)
                return Promote(own, forms, goal, coversLeft, purchasesLeft, allowRetire, canCover) with { Promoting = true };
            // A first G9 is a candidate even if its hereditary roll missed.
            // Register it before deciding whether it needs a retirement lesson.
            if (own == null && !forms.Any(f => f.Kind == FormKind.Retired && CanBreed(f) && f.Pedigree == 9) &&
                board.Youngsters.FirstOrDefault(y => y.Form.Pedigree == 9) is { } firstG9)
                return Register(firstG9, Reason.TryRoll);
            if (!canCover && (own != null || Grade(own, forms) > 0))
            {
                if (own != null && !allowRetire) return new(Reason.Protected);
                return own is { Rank: < ChocoboBreedingPlan.RetireRank }
                    ? new(Reason.Growing, new(BreedingStepKind.Race, Number: ChocoboBreedingPlan.RetireRank))
                    : new(Reason.Unlock, new(BreedingStepKind.UnlockCovering));
            }
        }

        if (own != null)
        {
            if (!allowRetire) return new(Reason.Protected);
            // The preview and the retirement guard must agree on the exact next pair.
            bool source = allowParentLesson && coversLeft > 0 && goal.CanSource(own, board.HasAbility);
            var certificate = own.Certificate(goal);
            var withAdult = forms.Append(source ? certificate with { Ability = goal.Ability } : certificate).ToArray();
            var follow = Next(null, withAdult, Assess(withAdult, goal), goal, now, coversLeft, purchasesLeft, false);
            if (source && follow.Step is { Kind: BreedingStepKind.BuyPermission, Selected.SlotKey: uint.MaxValue } buy)
                return follow with { Step = buy with { Selected = certificate } };
            if (follow.Step == null || follow.Step.Kind == BreedingStepKind.BuyPermission) return follow;
            if (source && follow.Step.Kind == BreedingStepKind.Cover &&
                (follow.Step.Selected?.SlotKey == uint.MaxValue || follow.Step.Partner?.SlotKey == uint.MaxValue))
                return own.Rank < ChocoboBreedingPlan.RetireRank
                    ? new(Reason.Growing, new(BreedingStepKind.Race, Number: ChocoboBreedingPlan.RetireRank))
                    : Teach(own, goal.Ability, true) with { AfterRetirement = follow.Step };
            if (own.Rank < ChocoboBreedingPlan.RetireRank)
                return new(Reason.Growing, new(BreedingStepKind.Race, Number: ChocoboBreedingPlan.RetireRank), follow.Step);
            return new(Reason.Growing, new(BreedingStepKind.Retire, Selected: own.Stock), follow.Step);
        }

        var best = board.Pairs.FirstOrDefault();
        var young = board.Youngsters.FirstOrDefault();
        if (young != null && young.Success > 0 && (coversLeft <= 0 || young.Success >= (best?.Success ?? 0)))
            return Register(young, Reason.TryRoll);
        if (coversLeft <= 0) return new(Reason.Budget);

        bool Target(BreedingForm f) => goal.Accepts(f);
        var stock = forms.Where(f => f.Kind == FormKind.Retired && CanBreed(f) && Known(f, goal) &&
                (!goal.Selection || ForSelection(f)))
            .OrderByDescending(Target).ThenByDescending(f => goal.Ability != 0 && f.Ability == goal.Ability)
            .ThenByDescending(f => f.Pedigree).ThenByDescending(Registration).FirstOrDefault();
        var unknown = forms.Any(f => (goal.Selection ? ForSelection(f) : CanBreed(f) || f.Kind == FormKind.Fledgling) && !Known(f, goal));

        Decision Replenish(Reason fallback)
        {
            if (unknown) return new(Reason.Unknown);
            if (stock == null) return new(Reason.NoMate);
            if (purchasesLeft <= 0) return new(fallback);
            return new(Reason.NeedStock, new(BreedingStepKind.BuyPermission, stock.ItemId, Number: 9, Female: !stock.Female, Selected: stock));
        }

        // Returning with only retired G9s: there is no live bird to teach.
        // Prefer a suitable existing foal. Otherwise breed a candidate once,
        // reserving a covering for its offspring instead of buying blind.
        if (goal.Selection && allowParentLesson && goal.Ability != 0 && !board.HasAbility && !unknown)
        {
            bool CanLearn(BreedingForm f) => goal.InheritedFamily?.Contains(f.Ability) != true;
            var candidate = board.Youngsters.FirstOrDefault(y => CanLearn(y.Form) &&
                (goal.Colour == 0 || y.Form.Colour == goal.Colour || board.HasColour));
            if (candidate != null) return Register(candidate, Reason.Improve);
            if (coversLeft > 1 && board.Pairs.FirstOrDefault(p => p.Grade == 9 && p.Colour > 0 &&
                (CanLearn(p.Father) || CanLearn(p.Mother))) is { } initialPair)
                return new(Reason.Improve, initialPair.Cover());
        }

        // A new colour or a higher pedigree can be the only way forward even if
        // its future mate still needs to be bought. Never repeatedly breed G1 x G2 for G2.
        var upgrade = board.Youngsters.Where(y => Target(y.Form))
            .OrderByDescending(y => y.Form.Pedigree).ThenByDescending(y => y.Future?.Success ?? 0)
            .ThenByDescending(y => y.Registered).FirstOrDefault();
        if (upgrade != null && !(best?.Success > 0) && (stock == null || !Target(stock) || upgrade.Form.Pedigree > stock.Pedigree) &&
            (best == null || best.Inheritance == 0 || upgrade.Form.Pedigree >= best.Grade) &&
            (purchasesLeft > 0 || upgrade.Future is { Inheritance: > 0 } mate && mate.Grade > upgrade.Form.Pedigree))
            return Register(upgrade, Reason.Improve);
        if (stock == null && young != null && purchasesLeft > 0 && (goal.Ability == 0 || Target(young.Form)))
            return Register(young, Reason.Improve);

        var future = board.Youngsters.Where(y => y.Future?.Inheritance > 0)
            .OrderByDescending(y => y.Future!.Success).ThenByDescending(y => y.Future!.Grade)
            .ThenByDescending(y => y.Future!.Quality).FirstOrDefault();
        if (future?.Future is { } next && (best == null || best.Inheritance == 0 ||
            next.Success > best.Success + 1e-9 || best.Success == 0 &&
            (next.Grade > best.Grade || next.Grade == best.Grade && next.Quality > best.Quality + 0.15)))
            return Register(future, Reason.Improve);

        if (!board.HasAbility) return Replenish(Reason.NoAbility);
        if (!board.HasColour) return Replenish(Reason.NoColour);
        if (best == null || best.Inheritance == 0) return Replenish(Reason.NoMate);
        if (stock != null && (Target(stock) || goal.Ability != 0) &&
            best.Grade < Math.Min(9, stock.Pedigree + 1))
            return Replenish(Reason.NoMate);
        // An unrelated low-grade permit can carry the missing stars but cannot
        // make a repeatedly selected G9 pairing produce the required phenotype.
        if (goal.RequirePerfect && best.Grade == 9 && best.Success <= 0)
            return Replenish(Reason.NoGenes);
        return new(Reason.Ready, best.Cover());
    }

    private static Decision Teach(Adult own, byte ability, bool parent) =>
        new(parent ? Reason.PrepareParent : Reason.TeachFinal, new(BreedingStepKind.TeachTarget,
            Number: own.Learned, Selected: own.Stock, Lesson: new(ability, own.Learned, parent)));

    private static Decision Register(Young young, Reason why) =>
        new(why, new(BreedingStepKind.Register, young.Form.ItemId, Selected: young.Form));
}
