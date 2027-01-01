# 金碟夜航 · GildedWake

Aldia098 维护的非官方开发预览。用于 FF14 金碟游乐场。项目免费提供，无需购买激活码。此说明不改变下列开源许可赋予的权利。

## 来源与改动

- [PunishXIV / Saucy](https://github.com/PunishXIV/Saucy) 提供金碟玩法基础。以 [Aldia098 / Saucy 的 2.3.0.25 版本](https://github.com/Aldia098/Saucy/tree/9e233ab57b0a88cdcd4feb727ec8da67a25f370b) 为起点。保留 Puni.sh 的 [BSD 3-Clause 原文](licenses/Saucy-BSD-3-Clause.md) 和项目署名。原清单署名为 Taurenkey、Kagekazu、Knightmore、kawaii、wah。
- [extrant / SirenBox](https://github.com/extrant/SirenBox/tree/de15e983c26dddd11b07e5bbbe9fdea08d6639cf) 由 Siren 维护。采用虚景跳跳乐的移动、路线规划、27 关导航数据及修正，接入独立活动、巡回和手动接管。小雏鸟的营救者复用规划与移动部分，另有两处场地的路线和场次判断。详见[整合说明](GildedWake/Games/Leap/NOTICE.md)和[上游文档](GildedWake/Games/Leap/UPSTREAM.md)。
- [rooroodev / ffxivgateschedule](https://github.com/rooroodev/ffxivgateschedule) 为机遇活动时间推算提供参考。
- 新项目加入双布局像素导览、场景动效、任务小窗、到场开关、子菜单收藏与国服取名。使用独立命令、项目标识和配置空间。界面图标由预览源码绘制，三段提示音由 [make-effects.py](tools/make-effects.py) 合成。

## 组件与字体

| 项目 | 用途与来源 |
| --- | --- |
| [Kagekazu / Genesis](https://github.com/Kagekazu/Genesis/tree/30458f45c055a47d691cc00323cd0b94cbff6ee7) | 保留[许可](Genesis/LICENSE)和窗口主题适配，移除了旧侧栏与控件。 |
| [OhKannaDuh / Ocelot](https://github.com/OhKannaDuh/Ocelot) 和 [PunishXIV / WrathCombo](https://github.com/PunishXIV/WrathCombo) | 早期 Genesis 引用的控件与缓动，见[上游署名](Genesis/THIRD-PARTY.md)。 |
| [PunishXIV / PunishLib](https://github.com/PunishXIV/PunishLib/tree/96c0cefa8ebf948b3d3d71d85994c61dc8430b5c) | 曾用于早期界面。0.1.0.5 已移除该依赖，保留原始[许可](PunishLib/LICENCE.md)。 |
| [NightmareXIV / ECommons](https://github.com/NightmareXIV/ECommons) 和 [naudio / NAudio](https://github.com/naudio/NAudio) | 随包提供公共服务和音频播放库。保留 [ECommons 许可](licenses/ECommons-MIT.md) 和 [NAudio 许可](licenses/NAudio-MIT.md)。 |
| [oleg-st / ZstdSharp](https://github.com/oleg-st/ZstdSharp/tree/0ee6121aaa173b42e68d3c6c8816a68e910e0557) | 地图缓存压缩，ZstdSharp.Port 0.8.7，见 [MIT 许可](licenses/ZstdSharp-MIT.md)。 |
| [TakWolf / Fusion Pixel](https://github.com/TakWolf/fusion-pixel-font) | 字体按界面用字制作子集，调整基线和少量符号映射后改名 Guide12。保留 [SIL OFL 1.1](GildedWake/Art/Pixel/LICENSE-FusionPixel.txt)。 |
| [goatcorp / Dalamud](https://github.com/goatcorp/Dalamud) | 插件宿主和开发接口。仓库不包含游戏客户端或宿主二进制。 |

## 内置功能和参考项目

- [PunishXIV / MappingTheRealm](https://github.com/PunishXIV/MappingTheRealm/tree/7c5dd95e59cf1b16abc9e6d158a03ef015d8f2ad2f2ac47e71bd58aa114cefdd) 的地形、导航及跨区数据放在 Wayfinding。源项目最初来自 [awgil / ffxiv_navmesh](https://github.com/awgil/ffxiv_navmesh)。保留 [AGPL-3.0](licenses/MappingTheRealm-AGPL.md)。本项目去除独立插件入口、菜单和公开调用通道，增加进程内路线调用、独立缓存、按需启停和国服接口适配。
- [awgil / ffxiv_bossmod](https://github.com/awgil/ffxiv_bossmod) 的快刀斩魔模块为舞台范围、竹子动作与攻击几何提供参考。保留 [BSD 3-Clause](licenses/BossMod-BSD-3-Clause.md)。本项目自行计算安全落点和转移路径，手动输入后交还控制。
- [PunishXIV / AutoRetainer](https://github.com/PunishXIV/AutoRetainer/tree/a1665775f607b886a282d39df9b8663f0e508b4b) 的传唤铃与雇员菜单交互提供参考，保留 [BSD 3-Clause](licenses/AutoRetainer-BSD-3-Clause.md)。这里只处理当前角色已完成的同一项探险，独立核对身份、到期时间、背包和费用。
- [PunishXIV / Questionable](https://github.com/PunishXIV/Questionable/tree/25aa0505efe96a238e3712a6c4bb3a3b84c9f305) 提供任务路线与对话表结构，保留 [AGPL-3.0](licenses/Questionable-AGPL.md)。[转换工具](tools/quest-routes.py) 选取国服幻卡与配种解锁所需路线，保留原始作者与源文件名，补充三个国服条目。执行器位于 GildedWake/Quests，仅处理当前指定任务。
- [PunishXIV / YesAlready](https://github.com/PunishXIV/YesAlready) 和 [NightmareXIV / TextAdvance](https://github.com/NightmareXIV/TextAdvance) 仅涉及已有插件的对话互斥。未安装时不会请求它们执行任何操作。

以上变更随 0.1.0.1 实测版提供。插件仅在宿主中加载一个入口，不提供上述项目的通用功能或独立设置窗口。

## 许可与边界

整合代码按 [GNU AGPL 第 3 版或更新版本](LICENSE) 提供，不提供担保。各原始组件、字体和第三方内容的原有署名及许可继续适用。游戏名称和数据归各自权利人所有。[项目仓库](https://github.com/Aldia098/GildedWake)提供卫月仓库地址、构建说明和离线预览。[发行页](https://github.com/Aldia098/GildedWake/releases)提供各版本的安装包和对应源码。
