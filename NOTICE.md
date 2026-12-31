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
| [Kagekazu / Genesis](https://github.com/Kagekazu/Genesis/tree/30458f45c055a47d691cc00323cd0b94cbff6ee7) | 界面主题和控件。保留[许可](Genesis/LICENSE)，调整了 SaucyLook。 |
| [OhKannaDuh / Ocelot](https://github.com/OhKannaDuh/Ocelot) 和 [PunishXIV / WrathCombo](https://github.com/PunishXIV/WrathCombo) | Genesis 引用的控件与缓动，见[上游署名](Genesis/THIRD-PARTY.md)。 |
| [PunishXIV / PunishLib](https://github.com/PunishXIV/PunishLib/tree/96c0cefa8ebf948b3d3d71d85994c61dc8430b5c) | 随源码附带的公共组件，保留[许可](PunishLib/LICENCE.md)。 |
| [NightmareXIV / ECommons](https://github.com/NightmareXIV/ECommons) 和 [naudio / NAudio](https://github.com/naudio/NAudio) | 通过 NuGet 引入的公共服务和音频播放库，版本见工程及锁文件。 |
| [TakWolf / Fusion Pixel](https://github.com/TakWolf/fusion-pixel-font) | 字体按界面用字制作子集，调整基线和少量符号映射后改名 Guide12。保留 [SIL OFL 1.1](GildedWake/Art/Pixel/LICENSE-FusionPixel.txt)。 |
| [goatcorp / Dalamud](https://github.com/goatcorp/Dalamud) | 插件宿主和开发接口。仓库不包含游戏客户端或宿主二进制。 |

## 联动项目

[PunishXIV / MappingTheRealm](https://github.com/PunishXIV/MappingTheRealm)、[awgil / ffxiv_bossmod](https://github.com/awgil/ffxiv_bossmod)、[PunishXIV / AutoRetainer](https://github.com/PunishXIV/AutoRetainer)、[PunishXIV / Questionable](https://github.com/PunishXIV/Questionable)、[PunishXIV / YesAlready](https://github.com/PunishXIV/YesAlready) 提供可选的外部接口。仓库内包含调用这些接口的适配代码，未打包上述插件本身。

## 许可与边界

整合代码按 [GNU AGPL 第 3 版或更新版本](LICENSE) 提供，不提供担保。各原始组件、字体和第三方内容的原有署名及许可继续适用。游戏名称和数据归各自权利人所有。构建说明和离线预览源码一并保留。本次仅作私有开发存档，未向插件订阅源发布。
