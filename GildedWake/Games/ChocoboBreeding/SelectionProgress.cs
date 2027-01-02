// SPDX-License-Identifier: AGPL-3.0-or-later
using System;
using System.Numerics;

namespace Saucy.ChocoboBreeding;

// Stored per character. The game owns the actual bird, certificate, receipt and
// skill slots. Never persist a clicked button, a bag slot, or retirement consent.
[Serializable]
public sealed class SelectionProgress
{
    public byte Colour { get; set; }
    public bool Perfect { get; set; }
    public byte Inherited { get; set; }
    public byte Learned { get; set; }
    public int Covers { get; set; }
    public int Permits { get; set; }
    public int CoverLimit { get; set; }
    public int BuyLimit { get; set; }
    public int Mgp { get; set; }
    public int Gil { get; set; }
    public bool ParentTaught { get; set; }
    public bool FinalTaught { get; set; }
    public bool ParentManual { get; set; }
    public bool ParentWater { get; set; }
    public bool FinalManual { get; set; }
    public bool FinalWater { get; set; }

    // Bits 1 through 8 belong to G1..G8. A restart must not purchase
    // the same book again or reset the two later graduation lessons.
    public int ExperienceManuals { get; set; }
    public int ExperienceWaters { get; set; }
    public int ExperienceTaught { get; set; }

    internal static SelectionProgress For(GoalPlanner.Goal goal) => new()
    {
        Colour = goal.Colour, Perfect = goal.RequirePerfect, Inherited = goal.Ability, Learned = goal.Learned
    };

    internal bool Matches(GoalPlanner.Goal goal) => goal.Selection && !goal.LevelOnly &&
        (Colour, Perfect, Inherited, Learned) == (goal.Colour, goal.RequirePerfect, goal.Ability, goal.Learned);

    internal int CoversLeft(int limit) => Math.Max(0, limit - Math.Clamp(Covers, 0, Math.Max(0, limit)));
    internal int PermitsLeft(int limit) => Math.Max(0, limit - Math.Clamp(Permits, 0, Math.Max(0, limit)));

    internal bool Paid(bool parent, bool water) => parent
        ? water ? ParentWater : ParentManual
        : water ? FinalWater : FinalManual;

    internal bool Taught(bool parent) => parent ? ParentTaught : FinalTaught;

    internal bool ReservePair(bool permit, int price)
    {
        if (price <= 0) return false;
        if (permit)
        {
            if (PermitsLeft(BuyLimit) == 0) return false;
            Permits++;
            Mgp += price;
        }
        else
        {
            if (CoversLeft(CoverLimit) == 0) return false;
            Covers++;
            Gil += price;
        }
        return true;
    }

    internal bool Taught(Lesson order) => order.Experience
        ? (ExperienceTaught & order.Bit) != 0 : Taught(order.Parent);

    internal void MarkTaught(Lesson order)
    {
        if (order.Experience) ExperienceTaught |= order.Bit;
        else if (order.Parent) ParentTaught = true;
        else FinalTaught = true;
    }

    internal int ExperiencePaid(bool water) => water ? ExperienceWaters : ExperienceManuals;

    internal bool Reserve(Lesson order, bool water, int price)
    {
        if (!order.Experience) return Reserve(order.Parent, water, price);
        if (price <= 0 || order.Bit == 0 || Taught(order) || (ExperiencePaid(water) & order.Bit) != 0) return false;
        if (water) ExperienceWaters |= order.Bit;
        else ExperienceManuals |= order.Bit;
        Mgp += price;
        return true;
    }

    internal bool Reserve(bool parent, bool water, int price)
    {
        if (price <= 0 || Taught(parent) || Paid(parent, water)) return false;
        if (parent)
        {
            if (water) ParentWater = true;
            else ParentManual = true;
        }
        else if (water) FinalWater = true;
        else FinalManual = true;
        Mgp += price;
        return true;
    }
}

internal readonly record struct Lesson(byte Skill, byte Previous, bool Parent, int Generation = 0)
{
    public bool Experience => Generation != 0;
    public int Bit => Generation is >= 1 and <= GoalPlanner.LastTrainingGrade ? 1 << Generation : 0;
    public bool MayForget(byte learned, bool hasWater, bool hasBook) =>
        Previous != 0 && learned == Previous && learned != Skill && hasWater && hasBook;
    public StableAction Action(byte learned, bool hasWater, bool hasBook) =>
        learned == Skill ? StableAction.Done :
        !hasBook ? StableAction.BuyManual :
        learned == 0 ? StableAction.Teach :
        hasWater ? StableAction.Unlearn : StableAction.BuyLethe;
}

// A price is an upper bound, never an instruction to purchase. Allocate
// on-hand books and bottles once in the same order as the actual lessons.
internal readonly record struct LessonLimit(byte Skill, int Manual, int Water, bool MayUseWater = false,
    int Grades = 0, int Books = 1, int Bottles = 1, int PriorBooks = 0, int PriorBottles = 0)
{
    public int Total => Manual * Books + Water * Bottles;
    public bool Allows(Lesson order, bool water, int price, SelectionProgress progress)
    {
        if (Skill == 0 || Skill != order.Skill || price <= 0 || water && !MayUseWater ||
            price > (water ? Water : Manual) || progress.Taught(order)) return false;
        if (!order.Experience) return Grades == 0 && !progress.Paid(order.Parent, water);
        int paid = progress.ExperiencePaid(water);
        int already = water ? PriorBottles : PriorBooks;
        return (Grades & order.Bit) != 0 && (paid & order.Bit) == 0 &&
            BitOperations.PopCount((uint)(paid & ~already)) < (water ? Bottles : Books);
    }
}

internal readonly record struct SkillQuote(LessonLimit Parent, LessonLimit Final, string? Issue = null,
    LessonLimit Experience = default)
{
    public bool Required => Experience.Skill != 0 || Parent.Skill != 0 || Final.Skill != 0;
    public int Total => Experience.Total + Parent.Total + Final.Total;
    public LessonLimit For(Lesson order) => order.Experience ? Experience : order.Parent ? Parent : Final;

    public static SkillQuote Estimate(GoalPlanner.Goal target, GoalPlanner.Adult? own, bool hasSource,
        SelectionProgress? saved, int waters, int waterPrice, Func<byte, bool> inBag, Func<byte, int> bookPrice,
        int grades = 0, int expBooks = 0, bool futureParent = false)
    {
        if (!target.Selection || target.LevelOnly || !target.SkillFilter && grades == 0) return default;
        if (target.Conflicting) return new(default, default, "先天与后天不能选同一类技能，请更换其中一项。");
        bool keep = own != null && GoalPlanner.Achieved(own, target);
        bool prepare = !keep && !hasSource && target.Ability != 0 && saved?.ParentTaught != true &&
            (futureParent || own != null && target.CanSource(own, false));
        bool finish = target.Learned != 0 && (!keep || own!.Learned != target.Learned);
        string? issue = null;

        LessonLimit experience = default;
        if (!keep && grades != 0)
        {
            if ((grades & (saved?.ExperienceTaught ?? 0)) != 0)
                issue = "本代已学过经验技能，请核对当前赛鸟，避免重复用药。";
            int count = BitOperations.PopCount((uint)grades);
            int current = own == null ? 0 : grades & (1 << own.Stock.Pedigree);
            bool empty = current != 0 && own!.Learned == 0;
            if (saved != null && (expBooks == 0 && (current & saved.ExperienceManuals) != 0 ||
                !empty && waters == 0 && (current & saved.ExperienceWaters) != 0))
                issue ??= "本代已购买过道具，请核对背包里的经验值提高 III 教材和遗忘水。";
            int books = Math.Max(0, count - expBooks);
            int bottles = Math.Max(0, count - (empty ? 1 : 0) - waters);
            expBooks = Math.Max(0, expBooks - count);
            waters = Math.Max(0, waters - count + (empty ? 1 : 0));
            int unit = bookPrice(GoalPlanner.ExperienceIII);
            if (books > 0 && unit <= 0 || bottles > 0 && waterPrice <= 0)
                issue ??= "无法确认经验值提高 III 教材或遗忘水的价格。";
            experience = new(GoalPlanner.ExperienceIII, unit, waterPrice, true, grades, books, bottles,
                saved?.ExperienceManuals ?? 0, saved?.ExperienceWaters ?? 0);
        }

        LessonLimit Quote(byte id, bool parent, bool water)
        {
            bool missingBook = id == GoalPlanner.ExperienceIII && grades != 0 ? expBooks-- <= 0 : !inBag(id);
            bool missingWater = water && waters-- <= 0;
            int manual = missingBook ? bookPrice(id) : 0;
            int cost = missingWater ? waterPrice : 0;
            if (saved != null && (saved.Taught(parent) || missingBook && saved.Paid(parent, false) ||
                    missingWater && saved.Paid(parent, true)))
                issue ??= "本轮技能用量已达上限，请核对技能和背包。";
            else if (missingBook && manual <= 0)
                issue ??= "商店没有对应教材，请先把教材放进背包。";
            else if (missingWater && cost <= 0)
                issue ??= "无法确认遗忘水价格。";
            return new(id, manual, cost, water);
        }
        var parent = prepare ? Quote(target.Ability, true, futureParent || own!.Learned != 0 || own.Rank < ChocoboBreedingPlan.RetireRank) : default;
        var final = finish ? Quote(target.Learned, false, !keep || own!.Learned != 0) : default;
        return new(parent, final, issue, experience);
    }
}
