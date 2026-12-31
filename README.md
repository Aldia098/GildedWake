<p align="center"><img src="GildedWake/Icon.png" width="96" height="96" alt="金碟夜航的月牙、星光与金碟徽记"></p>

# 金碟夜航 · GildedWake

一个面向 FF14 国服金碟游乐场的像素导览插件。点选地图上的七个区域，进入比赛、培养、小游戏或机遇任务。常用的子菜单可以单独收藏。

当前为 **0.1.0.0 私有开发预览**。源码、离线页面和检查工具放在一起，尚未发布到卫月更新源。

![左右分栏的导览图与陆行鸟广场](docs/images/guide.png)

## 界面

下载 [左右分栏](preview/金碟夜航-像素导览.html) 或 [全景横幅](preview/金碟夜航-全景横幅.html) 的 HTML 文件，用浏览器直接打开。两个布局都能本地运行，内含示例数据、字体和动画。页面里的比赛进度、报名、训练和花费均为演示，不连接游戏或操作角色。

- **陆行鸟广场**　选择赛道后，左侧近景会跟着赛鸟跑动。点「开始比赛」，比赛横幅与任务小窗会同步显示赛程、名次和体力。青绿色飘旗标出起点，黑白方格旗标出终点。选择随机赛道时，匹配完成后才显示对应赛场。
- **演出广场**　在「巡回安排」中选择参加哪些机遇任务、空档玩什么。想自己走到现场时，在支持的单项页面开启「到场自动执行」。两种设置相互独立。
- **其他区域**　游乐机街、幻卡广场、奇妙广场、魔光剧场与仙人彩亭都可从地图进入。「全部功能」可以按原名搜索，点星标收藏具体玩法。
- **窗口**　右下角可拖动调整大小。点最小化查看当前任务，点还原回到主界面。关闭窗口与停止任务分开操作。

[全景首页](docs/images/panorama.png) · [巡回安排](docs/images/tour.png) · [虚景跳跳乐](docs/images/leap.png) · [小雏鸟的营救者](docs/images/rescue.png) · [关于与致谢](docs/images/about.png)

## 同一条赛道的四个视图

左边是赛道选择画面，右上是比赛横幅，右下从左到右为首页和任务小窗。近景跟随赛鸟，沿途的围栏和地面会向后移动，画面里没有起终点标记。其余三个视图共用同一条赛道，旗杆固定在路边。起跑前赛鸟站定，开跑后按赛程前进。减少动效会停掉装饰动画，赛程数值仍会更新。

![三条赛道的四个视图](docs/images/courses.png)

[三条赛道的起跑和冲线动图](docs/images/course-motion.gif) · [荒野大道的广场近景与起终点对照](docs/images/course-flag.gif)　动图使用离线示例进度。

下图是插件界面在本地测试程序中绘制的任务小窗。插件接入比赛读数，缺少新的赛程读数时保留上次位置。更多截图见 [比赛横幅](docs/images/native-race-forest.png)、[全景活动摘要](docs/images/native-wide-gate.png) 和 [插件关于页](docs/images/native-about.png)。

![恬静小路的任务小窗](docs/images/native-mini-forest.png)

## 开发状态

输入 `/gwake` 打开插件，输入 `/gwake stop` 停止任务。使用独立的插件标识和配置。请避免同时启用其他插件中会控制同一玩法的模块。

- 已随项目包含跳跳乐规划与移动代码、27 关路线、小雏鸟营救的两处场地共 4 张路线图，以及界面组件、像素素材和提示音。
- 独立打包仍有工作。跨区域巡回等寻路操作会调用 MappingTheRealm，部分快刀斩魔走位会调用 Boss Mod。雇员、任务和确认对话的联动仍有外部接口。详细来源见 [NOTICE.md](NOTICE.md)。
- 已做离线检查。跳跳乐的 81 个样本均可规划至终点，其中 67 个可收齐当时可用的奖牌。营救覆盖 80 份路线方案。实际报名、网络时延、角色操作及冲线结算仍需在游戏中验证。

## 构建与检查

使用 Windows x64、PowerShell 7、.NET 10 和卫月 API 15 开发文件。若开发文件位于其他目录，将 `DALAMUD_HOME` 设为含 `Dalamud.dll` 的文件夹。仓库已包含项目引用的 Genesis 和 PunishLib 源码。

```powershell
$env:DALAMUD_HOME = Join-Path $env:APPDATA 'XIVLauncherCN\addon\Hooks\dev'
./tools/verify.ps1
```

脚本会构建 Release 版本、检查插件包和资源，再执行 6 组离线测试。界面截图写入 `artifacts/native/`。已有离线 NuGet 源时可传入 `-OfflineSource`。

编辑预览源码需要 Node.js 22 或更新版本，以及本机 Chrome。可以用 `CHROME_PATH` 指向其他兼容的 Chromium 可执行文件。

```powershell
Set-Location preview
npm.cmd ci --ignore-scripts
npm.cmd run build
npm.cmd run art
npm.cmd test
npm.cmd run proof
```

`build` 生成两份单文件预览，`art` 将同一套画面导出到插件项目，`proof` 把预览截图写入 `preview/test-results/`。修改了界面文字且需要补字时，可在 `preview/src` 用装有 fontTools 的 Python 运行 `python typeface.py`，再重新构建。提示音的生成方法见 [make-effects.py](tools/make-effects.py)。

## 致谢与许可

金碟玩法源自 PunishXIV 的 Saucy 和 Aldia098 的国服分支，跳跳乐部分来自 Siren 的 SirenBox。完整组件、作者、仓库、修改范围和许可见 [项目说明](NOTICE.md)。整合代码使用 [AGPL-3.0-or-later](LICENSE)，原始组件保留各自署名与许可。
