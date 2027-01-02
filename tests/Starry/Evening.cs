using System;
using System.Linq;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace Saucy;

public unsafe partial class PluginUI
{
    // Only the data and commands are substitutes. Render the same pages, sheets,
    // dialogs, hit targets, scaled faces and textures as the live plugin.
    private sealed class Samples(StarryView view)
    {
        public int Palette;
        public string? History;
        public bool Wide, Calm = true;
        public HashSet<NavItem> Hidden = [];
        public HashSet<string> Toggles = [];
        public int Changed;
        public string? Last;
        private void Touch(string value) { Last = value; ++Changed; }
        public Flag TestFlag(string id, bool initial = false) => new(Toggles.Contains(id) != initial,
            value => { if (initial == value) Toggles.Remove(id); else Toggles.Add(id); Touch(id); });
        private Pick Choose(params string[] labels) => new(labels[0], labels, i => Touch(labels[i]));
        public static readonly NavItem[] Destinations =
        [
            NavItem.TripleTriad, NavItem.Deck, NavItem.CardTour, NavItem.OpenTournament, NavItem.BattlehallCup,
            NavItem.ChocoboBreeding, NavItem.Home, NavItem.About, NavItem.Stats, NavItem.Settings, NavItem.Timeline, NavItem.GateRunner, NavItem.ChocoboRacing,
            NavItem.OutOnALimb, NavItem.FinerMiner, NavItem.CuffACur, NavItem.CrystalTowerStriker,
            NavItem.MonsterToss, NavItem.MooglesPaw, NavItem.Mahjong, NavItem.KeyboundBrawler,
            NavItem.LeapOfFaith, NavItem.Cliffhanger, NavItem.MiniCactpot, NavItem.JumboCactpot, NavItem.AirForceOne, NavItem.SliceIsRight, NavItem.AnyWayTheWindBlows,
        ];
        public RacePassport? Bird;
        public int RaceCount = 5;
        public void Race(RacePassport profile, Action begin, bool blocked = false)
        {
            view.RaceDesk(new(Choose("荒野大道", "太阳海岸", "恬静小路", "随机赛道"), $"跑够 {RaceCount} 场",
                Choose("跑够指定场数", "赢得指定场数", "练到 40 级"), new(RaceCount, 1, 9999, n => RaceCount = n),
                null, blocked ? "请先到「培养」登记参赛鸟。" : null, null, begin));
            view.Passport(profile);
            view.RaceOptionsPage(() => new(TestFlag("avoid", true), TestFlag("adaptive", true), new(47, 0, 100, _ => { }),
                TestFlag("lanes"), new(3, 1, 4, _ => { }), new(4, 3, 8, _ => { }), TestFlag("use", true), Choose("留到后程", "优先起跑", "不使用"),
                () => new[] { "陆行鸟冲刺", "陆行鸟治疗", "陆行鸟康复", "陆行鸟活力", "陆行鸟镇静", "陆行鸟反射", "陆行鸟偷取", "陆行鸟沉默", "陆行鸟震荡", "陆行鸟吸收", "道具变换", "模仿", "鸟羽结界" }
                    .Select((n, i) => new RaceChoice(n, TestFlag("ability" + i, true))).ToArray(),
                () => new[] { "陆行鸟恢复药", "体力之药", "陆行鸟跑鞋", "陆行鸟以太药", "酒神之水", "重力球", "荆棘种子", "蜘蛛丝", "英雄药", "陆行鸟陨石", "体力互换" }
                    .Select((n, i) => new RaceChoice(n, TestFlag("item" + i, true), i / 4)).ToArray(), 11, 11,
                new(1, 1, 60, _ => { }), Choose("0 毫秒", "50 毫秒"), TestFlag("learn", true), TestFlag("logs"), null,
                History, () => { History = null; Touch("clear"); }));
        }
        public Count Value(string key, int value, int min = 1, int max = 99999) =>
            new(Numbers.GetValueOrDefault(key, value), min, max, i => { Numbers[key] = i; Touch(key); });
        public Dictionary<string, int> Numbers = [];
        public HashSet<NavItem> Slots = [], Running = [];
        private Session Example(NavItem item, string label)
        {
            Flag entry = TestFlag("Arrival" + item);
            var scheduled = Slots.Contains(item);
            var playing = Running.Contains(item);
            Key primary = playing ? new("Run", "停止", () => Running.Remove(item), Stop: true) : entry.On
                ? new("Run", "关闭到场执行", () => entry.Set!(false))
                : new("Run", label, () => Running.Add(item), true);
            Key secondary = entry.On || item is NavItem.AirForceOne or NavItem.AnyWayTheWindBlows or NavItem.SliceIsRight or
                NavItem.LeapOfFaith or NavItem.Cliffhanger or NavItem.CardTour or NavItem.OpenTournament or
                NavItem.BattlehallCup or NavItem.KeyboundBrawler ? new("ManageSlots", "巡回安排", () => Touch("schedule"), Link: true) :
                new("Slot", scheduled ? "从巡回移除" : "加入巡回空档", () => { if (scheduled) Slots.Remove(item); else Slots.Add(item); });
            return new(item, entry, false, secondary, primary, "");
        }

        public bool ActiveClimb, OnTour;
        public List<FillerRow> Entries = [new(new(),NavItem.OutOnALimb,"孤树无援","不限次数",true),
            new(new(),NavItem.TripleTriad,"九宫幻卡","幻卡游乐场 · 不限次数",true)];
        public HashSet<NavItem> TourSet = [NavItem.SliceIsRight, NavItem.AirForceOne, NavItem.AnyWayTheWindBlows];
        private ShowTime[] Schedule()
        {
            NavItem[] next = [NavItem.SliceIsRight, NavItem.AirForceOne, NavItem.AnyWayTheWindBlows,
                NavItem.Cliffhanger,NavItem.SliceIsRight,NavItem.LeapOfFaith];
            return Enumerable.Range(0, 18).Select(i =>
                new ShowTime(next[i % next.Length], (i >= 3 ? i / 3 + ":" : "") + $"{8 + i % 3 * 20:00}:07",
                    TourSet.Contains(next[i % next.Length]), "活动场地")).ToArray();
        }

        private void Tour()
        {
            view.TourBill = !EmptyForecast && TourSet.Count > 0 ? new(TourSet.First(), 487) : default;
            var entries = Entries.ToArray();
            view.TourPage(new(OnTour, TestFlag("wait", true), TourSet.Contains,
                (item, on) => { if (on) TourSet.Add(item); else TourSet.Remove(item); },
                TestFlag("tourbell"), TestFlag("join"), TestFlag("spare"), TestFlag("vip"),
                OnTour ? TestFlag("stopafter") : null, OnTour ? "巡回中" : null,
                Schedule,
                entries, i => new(Value("limit" + entries[i].Identity.GetHashCode(), 0, 0),
                    entries[i].Page == NavItem.ChocoboRacing ? Value("rank", 0, 0, 50) : null,
                    entries[i].Page == NavItem.TripleTriad ? Choose("金碟游乐场", "幻卡裁判") : null, TestFlag("all"), null),
                (i, action) =>
                {
                    if (action == FillerAction.Remove) Entries.RemoveAt(i);
                    else
                    {
                        int j = i + (action == FillerAction.Up ? -1 : 1);
                        (Entries[i], Entries[j]) = (Entries[j], Entries[i]);
                    }
                }, item => Entries.Add(new(new(), item, StarNavigation.Find(item).Label, "不限次数", true))));
        }
        public IReadOnlyList<(uint Id, string Text)> Words = [];
        public RaisingMode Mode = RaisingMode.OnlyRace;
        public bool Finished, NeedPair, RetiringPair, OneFeed, Blocked, Busy;
        public uint First, LastName;
        public byte Colour;
        public byte Inherited, Learned;
        public bool Growing;
        public bool BooksInBag;
        private Heredity SkillField(bool learned)
        {
            InheritedSkill[] choices = [
                new(3, "陆行鸟冲刺III", false), new(6, "陆行鸟治疗III", true), new(29, "体力消耗降低II", false),
                new(30, "体力消耗降低III", true), new(46, "经验值提高III", true), new(52, "模仿", false),
                new(54, "模仿III", true), new(58, "超级冲刺", true), new(66, "减速休息II", false)
            ];
            var current = learned ? Learned : Inherited;
            return new(current, current == 0 ? "不限技能" : choices.Single(c => c.Id == current).Name,
                () => choices, id =>
                {
                    if (learned) Learned = id;
                    else Inherited = id;
                    Review.Reset();
                    Toggles.Remove("lesson");
                });
        }
        public readonly RetirementReview Review = new();
        public bool EmptyForecast;
        public Plumage[] Dyes = [];
        public Certificate[] Forms = [];
        public void LoadStable(System.Text.Json.JsonElement fixture)
        {
            var pairs = fixture.GetProperty("plans");
            Dyes = [..fixture.GetProperty("colors").EnumerateArray().Select(c =>
            {
                var id = c.GetProperty("id").GetByte();
                return new Plumage(id, c.GetProperty("n").GetString()!, Convert.ToUInt32(c.GetProperty("c").GetString()![1..],16),
                    pairs.TryGetProperty(id + "-1", out _));
            })];
            Forms = [..fixture.GetProperty("forms").EnumerateArray().Select(form =>
            {
                var dye = Dyes.Single(d => d.Id == form.GetProperty("colour").GetByte());
                string Traits(string key) => string.Join("　",form.GetProperty(key).EnumerateArray().Select(n=>n.GetInt32()));
                string sex = form.GetProperty("female").GetBoolean() ? "母" : "公";
                return new Certificate($"#{form.GetProperty("slot")}　{sex}鸟 G{form.GetProperty("grade")}",
                    dye.Name,dye.Tint,$"余 {form.GetProperty("remaining")} 次",
                    "父系　"+Traits("sire"),"母系　"+Traits("dam"),"",false);
            })];
        }

        private void Stable()
        {
            if (Busy && NeedPair)
            {
                view.StableStatus(new("配种与巡回", false, "等待领鸟", [], [new("已花费", 3480, 2950)], null, 0, 0,
                    new("StopStable", "停止", () => Busy = false, Stop: true)));
                return;
            }
            if (Busy)
            {
                view.StableStatus(new("自动训练和比赛", true, "训练进行中", ["最高速度 · 体力　已训练 2 次"], [], null, 2690, 32280,
                    new("StopStable", "停止", () => Busy = false, Stop: true)));
                view.Passport(Bird!);
                return;
            }
            bool keep = !NeedPair || Mode == RaisingMode.OnlyRace;
            string Word(uint id) => Words.FirstOrDefault(w => w.Id == id).Text ?? "";
            var tag = new Registration(First, LastName, Word(First), Word(LastName), () => Words, (prefix, id) =>
            {
                if (prefix) { First = id; if (id == 0) LastName = 0; }
                else LastName = id;
            });
            var train = new TrainingPlan(TestFlag("autoTrain", !Finished), ["最高速度", "加速力", "体力", "持久力", "适应力"],
                i => TestFlag("stat" + i, i is 0 or 2 or 3), "最高速度 · 体力 · 持久力", 24, 1345, null);
            var items = new List<StablePrice>();
            bool skills = Mode == RaisingMode.Breed && Inherited == 30 && Learned == 58;
            if (skills)
            {
                if (Growing) items.Add(new("G9 前练级 · 经验值提高III", Mgp: BooksInBag ? 0 : 4860,
                    Note: BooksInBag ? null : "教材 × 2、遗忘水 × 2"));
                items.Add(new("退役前传承 · 体力消耗降低III", Mgp: BooksInBag ? 0 : 2430, Note: BooksInBag ? null : "教材 × 1、遗忘水 × 1"));
                items.Add(new("达标后学习 · 超级冲刺", Mgp: BooksInBag ? 0 : 1620, Note: BooksInBag ? null : "教材 × 1、遗忘水 × 1"));
            }
            int lessons = items.Sum(item => item.Mgp ?? 0);
            if (Mode == RaisingMode.Breed && train.Enabled.On)
                items.Add(new("达标后训练", Mgp: train.Remaining * train.Price, Note: "3 级饲料 × 24"));
            var plan = new StablePlan(Mode, new(RaisingNames[(int)Mode], RaisingNames, i => { Mode = (RaisingMode)i; Review.Reset(); }),
                train, new(Colour, Colour == 0 ? "不限羽色" : Dyes.Single(d => d.Id == Colour).Name, Colour == 0 ? null : Dyes.Single(d => d.Id == Colour).Tint, () => Dyes,
                    i => { Colour = i; Review.Reset(); }), TestFlag("perfect"),
                keep ? null : new(TestFlag("wait", true), Value("covers", 4, 1, 40), TestFlag("buy"), Value("buys", 12, 1, 40)),
                Mode != RaisingMode.Pedigree ? null : new(Value("compare", 8, 1, 20), TestFlag("discard"), TestFlag("old")), tag,
                keep, Finished ? "已练到 50 级，保留当前参赛鸟。" : Mode == RaisingMode.Pedigree && keep ? "当前赛鸟已达 G9，直接练到 50 级。" : null,
                Blocked ? "暂时不能训练。" : null, Finished ? new("ToRace", "返回比赛", () => Touch("race"), true)
                    : new("Raise", train.Enabled.On ? "开始训练并练级" : "开始练级", Blocked ? null : () => Touch("start"), true),
                OneFeed && !Blocked ? new("TrainNow", "只训练一次", () => Touch("once")) : null,
                SkillField(false), SkillField(true),
                skills ? lessons : null, skills ? TestFlag("lesson") : null,
                KeptPrice: keep && items.Count > 0 ? BreedingBill(0, 0, 0, 0, [.. items]) : null);
            view.StableDesk(plan);
            var docs = new Documents(Forms.Length, () => Forms.Select((row, i) => row with { Selected = !keep && i < 2 }).ToArray(), null, null);
            if (keep)
            {
                view.Passport(Bird!);
                view.DocumentsPage(docs);
            }
            else
            {
                var pair = RetiringPair
                    ? new PairInfo(new("父鸟　G9 · 背包 3-22", "素雪白", 0xE4DFD0, () => "配种 ×1"),
                        new("母鸟　G9 · 背包 4-28", "橡果棕", 0x925A1C, () => "退役 ×8"), "56.25%", "50%", "28.13%", "已比较 539 组")
                    : new PairInfo(new("父鸟　G9 · #1", "橡果棕", 0x925A1C, () => "父鸟证书"),
                        new("母鸟　G9 · #2", "苍白灰", 0xADAAA4, () => "母鸟证书"), "56.25%", "50%", "28.13%", "登记与羽色概率");
                var consent = Review.Bind($"{Colour}/{Numbers.GetValueOrDefault("covers", 4)}/{Toggles.Contains("perfect")}/{RetiringPair}");
                StablePrice[] costs = [BreedingBill(RetiringPair ? 3480 : 9071, 0,
                    RetiringPair ? 41760 : 13920, RetiringPair ? 35400 : 0, [.. items])];
                bool consentMissing = plan.ApproveLessons is { On:false };
                view.ReviewPair(new(new(pair, null, null),
                    consentMissing ? [LessonReminder] : RetiringPair ? ["下一步　在陆行鸟广场的竞赛陆行鸟训练师处让你的陆行鸟退役。此操作无法撤销。"] : [],
                    costs, null, "未达标的新鸟会在 40 级后永久退役。达标后练到 50 级并保留。", consent,
                    new("StartGoal", "开始配种与巡回", consent.On && !consentMissing ? () => Touch("startPair") : null, true),
                    new(null, "下一步", new("SingleErrand", "前往", () => Touch("single")))), docs);
            }
        }

        public int CardGoal;
        public CardCache[] Cache = [];
        public Stats Money = new();
        public Stats Life = new() { ChocoboRaceMGP = 340 };
        public void Draw(NavItem item)
        {
            switch (item)
            {
                case NavItem.OutOnALimb:
                case NavItem.FinerMiner:
                case NavItem.CuffACur:
                case NavItem.CrystalTowerStriker:
                case NavItem.MonsterToss:
                case NavItem.MooglesPaw:
                    MachineTune? tuning = item is NavItem.OutOnALimb or NavItem.FinerMiner ?
                        new(Choose("魔界花", "仙人刺", "泰坦"), TestFlag("bank"), Value("step", 10),
                            Value("stop", item == NavItem.OutOnALimb ? 12 : 3), () => Touch("reset")) : null;
                    view.MachinePage(Example(item, "开始游戏"), new(TestFlag("limited" + item, true), Value("games" + item, 3),
                        new(TestFlag("balance"), Value("target", 9999999)), TestFlag("rest"), Value("play", 60), Value("break", 5),
                        TestFlag("bell"), null, tuning, TestFlag("arcadeLogout")));
                    break;
                case NavItem.AnyWayTheWindBlows:
                case NavItem.AirForceOne:
                case NavItem.SliceIsRight:
                    view.ActivityPage(Example(item, "进场后执行"), item == NavItem.AirForceOne ? null : TestFlag("move" + item, true)); break;
                case NavItem.LeapOfFaith:
                case NavItem.Cliffhanger:
                    bool leap = item == NavItem.LeapOfFaith;
                    bool east = view.RescueEast;
                    var game = Example(item, leap ? "只等下一场跳跳乐" : "只等下一场营救");
                    if (ActiveClimb) game = game with { Start = new("StopClimb", "停止", () => ActiveClimb = false, Stop: true) };
                    view.ClimbPage(new(game, leap ? "收集奖牌 · 抵达终点" : east ? "巨人柱 · 奇妙广场" : "科瑞尔山 · 圆形广场",
                        ActiveClimb ? "08:42" : "1:08:07", null, null, leap ? TestFlag("auto", true) : null,
                        leap ? TestFlag("leave", true) : null, leap ? null : TestFlag("retry", true),
                        leap ? new("Here", "已进场，开始跳跃", null) : ActiveClimb ? new("TakeOver", "手动接管", () => Touch("manual")) : null,
                        leap ? 34 : east ? 11 : 7, leap ? 18 : east ? 7 : 3,
                        Medals: leap && ActiveClimb ? [new(2,true,false,0),new(3,true,false,0),new(1,true,false,0),new(3,true,false,0),
                            new(3,true,false,0),new(2,false,true,1),new(3,false,false,2),new(3,false,false,3),new(2,false,false,4),new(3,false,false,5)] : null,
                        Active: ActiveClimb, Inside: ActiveClimb)); break;
                case NavItem.Mahjong:
                    view.MahjongPage(Example(item, "开始对局"), new(Choose("初级桌", "中级桌", "高级桌"),
                        Choose("完成指定局数", "获得指定次数的第一名", "达到指定时长"), 0, Value("matches", 3), TestFlag("rating")));
                    break;
                case NavItem.KeyboundBrawler:
                    view.TypingPage(Example(item, "开始挑战"), new(TestFlag("queue", true), TestFlag("typed", true),
                        Value("count", 3), TestFlag("open", true), Value("fast", 100), Value("slow", 180), Value("delay", 5), TestFlag("cap", true),
                        "当前魔光币 0 / 9,999", null)); break;
                case NavItem.MiniCactpot:
                    view.ScratchPage(Example(item, "打开后刮奖"), TestFlag("scratch", true), "以柜台为准"); break;
                case NavItem.JumboCactpot:
                    var amount = Value("tickets", 1, 1, 3);
                    view.LotteryPage(Example(item, "柜台购券"), new(Choose("随机选号", "指定四位号码"), false,
                        amount, new[] { "0731", "0824", "0127" }[..amount.Value], (_, _) => { }, () => Touch("rolled"), true, null)); break;
                case NavItem.ChocoboRacing:
                    Race(Bird!, () => Touch("start")); break;
                case NavItem.GateRunner: Tour(); break;
                case NavItem.TripleTriad:
                    view.DuelPage(Example(item, "开始对战"), new(Choose("自动选牌", "当前卡组", "卡组 1", "卡组 2"), CardGoal,
                        new(CardGoals[CardGoal], CardGoals, i => CardGoal = i), Value("card", 3), TestFlag("wins"), TestFlag("missing"),
                        CardGoal == 2 ? new("测试对手", [("已获得", 1), ("待收集", 0)], false) : null,
                        new(TestFlag("goal"), Value("target", 9999999)), TestFlag("register", true), TestFlag("spare"),
                        new("SellNow", "立即整理", () => Touch("sell")), TestFlag("search", true), TestFlag("open", true),
                        TestFlag("notify", true), TestFlag("out"), TestFlag("audio"), Choose("音乐盒", "夜风"), () => Touch("folder")));
                    break;
                case NavItem.Deck:
                    view.DeckPage(new(Choose("自动选牌", "当前卡组", "卡组 1", "卡组 2"), [],
                        "以上为示例卡背。首次挑战 NPC 后读取实际卡组。", true, Choose(DeckSources), Value("threads", 0, 0, 32), Value("time", 4, 1, 15),
                        TestFlag("chat"), TestFlag("skip", true), TestFlag("pause", true), "优化时使用 8 / 8 个逻辑核心。",
                        null, Cache, () => Cache = [.. Cache.Where(row => !row.Current)], () => Touch("cache")));
                    break;
                case NavItem.CardTour:
                case NavItem.OpenTournament:
                case NavItem.BattlehallCup:
                    int index = Array.IndexOf(CardPages, item);
                    view.CardEvent(Example(item, new[] { "", "开始集卡", "参加公开赛", "报名大赛" }[index]),
                        index == 1 ? Value("opponent", 50) : null, index == 3 ? TestFlag("npcs") : null,
                        index == 3 ? new("ClaimCup", "领取奖品", () => Touch("prize")) : null);
                    break;
                case NavItem.About: view.About(Touch); break;
                case NavItem.ChocoboBreeding: Stable(); break;
                case NavItem.Stats:
                    view.StatsPage(new(330786, Money, Life, s => ProjectReports(s),
                        total => { if (total) Life = new(); else Money = new(); }));
                    break;
                case NavItem.Settings:
                    view.SettingsPage(new(new(Wide, on => Wide = on), new(Calm, on => Calm = on), Palette,
                        i => Palette = i, Choose(GuideMetrics.Options), Choose("自动", "简体中文"), "离线测试",
                        () => { Wide = Calm = false; Palette = 0; }));
                    break;
                case NavItem.Timeline:
                    view.TimelinePage(new(Schedule(), key => !Hidden.Contains(key), (key, on) =>
                        { if (on) Hidden.Remove(key); else Hidden.Add(key); },
                        Hidden.Clear, TestFlag("notify"), TestFlag("quiet"), TestFlag("chime"), Choose("叮咚"),
                        () => Touch("sounds"), "等待报名", "开放中"));
                    break;
                default: throw new InvalidOperationException("Missing real page " + item);
            }
        }
    }
}
