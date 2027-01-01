using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using System;
using System.Numerics;

namespace Saucy;

public partial class PluginUI
{
    private sealed record Raffle(Pick Mode, bool Specific, Count Amount, string[] Numbers,
        Action<int, string> Edit, Action Roll, bool Valid, string? Status);

    private sealed partial class StarryView
    {
        private void EditBox(string id, string hint, string text, int limit, Action<string> edit,
            Vector2 p, Vector2 s, bool digits = false)
        {
            float u = Unit;
            using var colors = DeskColors();
            using var style = ImRaii.PushStyle(ImGuiStyleVar.FramePadding, new Vector2(10, Math.Max(1, (s.Y / u - 16) * .5f)) * u)
                .Push(ImGuiStyleVar.FrameBorderSize, 2 * u).Push(ImGuiStyleVar.FrameRounding, 0f);
            ImGui.SetCursorScreenPos(p);
            ImGui.SetNextItemWidth(s.X);
            if (ImGui.InputTextWithHint("###Edit" + id, hint, ref text, limit + 1,
                digits ? ImGuiInputTextFlags.CharsDecimal : ImGuiInputTextFlags.None))
            {
                if (text.Length > limit) text = text[..limit];
                if (!digits || Array.TrueForAll(text.ToCharArray(), char.IsAsciiDigit)) edit(text);
            }
#if STARRY_TEST
            Trace?.Invoke("Edit"+id,p,s);
#endif
            Border(p, s, 2 * u, ImGui.IsItemActive() ? finish.Sun : finish.Rail);
        }

        public void ScratchPage(Session run, Flag all, string tickets) => PlaySheet(run, "每日刮奖", "本次安排", f =>
        {
            f.Columns(2, 210, (i, c) =>
            {
                if (i == 0) c.Info("今日剩余", tickets);
                else c.Check("ScratchAll", "一次刮完剩余的券", all, height: 42);
            }, center: true);
        });

        public void LotteryPage(Session run, Raffle plan) => PlaySheet(run, "每周选号", "本次安排", f =>
        {
            f.Columns(2, 210, (i, c) =>
            {
                if (i == 0) c.Select("PickMode", "选号方式", plan.Mode, true);
                else c.Number("Tickets", "购买张数", plan.Amount, true);
            });
            int n = plan.Numbers.Length;
            var roll = new Key("Roll", "换一组", plan.Roll);
            if (plan.Specific)
            {
                f.Columns(n, 155, (i, c) =>
                {
                    c.Text($"第 {i + 1} 张", 14);
                    c.Row(42, (p, s) => EditBox("Ticket" + i, "留空随机", plan.Numbers[i], 4, v => plan.Edit(i, v), p, s, true), 6);
                });
                f.Button(roll);
            }
            else
            {
                int columns = Math.Clamp((int)((f.W - 90) / 143), 1, n);
                bool beside = f.W >= 222;
                int rows = (n + columns - 1) / columns;
                f.Row(42 + (rows - 1) * 52, (p, s) =>
                {
                    float u = Unit;
                    for (int i = 0; i < n; i++)
                    {
                        var digits = plan.Numbers[i];
                        var line = p + new Vector2(i % columns * 143, i / columns * 52 + 2) * u;
                        for (int j = 0; j < 4; j++)
                        {
                            var pos = line + new Vector2(33 * j * u, 0);
                            var cell = new Vector2(28, 38) * u;
                            Solid(pos, cell, finish.Low);
                            Solid(pos + new Vector2(1 * u, 0), new(cell.X - 2 * u, 2 * u), finish.Rail);
                            Solid(pos + new Vector2(1 * u, 36 * u), new(cell.X - 2 * u, 2 * u), finish.Rail);
                            LineText(pos, cell, digits[j].ToString(), finish.Sun, 20, .5f);
                        }
                    }
                    if (beside)
                    {
                        float button = (Compact ? 70 : 76) * u;
                        float x = Compact ? Math.Min(s.X - button, (columns * 143 - 7) * u) : s.X - button;
                        DrawKey(roll, p + new Vector2(x, (s.Y - 42 * u) / 2), new(button, 42 * u));
                    }
                }, 27);
                if (!beside) f.Button(roll);
            }
            const string prices = "第 1 至 3 张分别为 100、150、200 金碟币。以柜台为准。";
            if (!plan.Valid) f.Text("每张请填满四位数字，留空则随机选号。", 14, finish.Sun);
            else
            {
                // There is no reliable weekly ticket count away from the broker.
                var cost = n == 1 ? "100–200" : n == 2 ? "250–350" : "450";
                float u = Unit;
                string label = $"本次 {n} 张 · 预计";
                string total = cost + " 金碟币";
                float labelW = FaceWidth(label, 1) + u;
                float amountW = FaceWidth(total, 1) + u;
                float used = labelW + 34 * u + amountW;
                bool split = used > f.W * u;
                bool inline = !split && used + 16 * u + FaceWidth(prices, 14f / 16) <= f.W * u;
                f.Row(split ? 54 : 27, (p, s) =>
                {
                    float line = 27 * u;
                    LineText(p, new(labelW, line), label, finish.Sub);
                    var coin = p + (split ? new Vector2(0, line) : new Vector2(labelW + 8 * u, 0));
                    Art("mgp", coin + new Vector2(0, 3 * u), new(21 * u));
                    LineText(coin + new Vector2(26 * u, 0), new(amountW, line), total, finish.Sun);
                    if (inline) LineText(p + new Vector2(used, 0), new(s.X - used, line), prices, finish.Sub, 14, 1);
                }, Compact ? f.Gap : 25);
                if (!inline) f.Text(prices, 14);
                if (plan.Specific) f.Text("号码可从 0 开头，留空的券按随机号码购买。", 14);
            }
            if (plan.Status != null) f.Text(plan.Status, 15, finish.Aqua);
        });
    }
}
