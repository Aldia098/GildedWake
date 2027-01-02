<p align="center"><img src="GildedWake/Icon.png" width="96" height="96" alt="金碟夜航的月牙、星光与金碟徽记"></p>

# 金碟夜航 · GildedWake

一个面向 FF14 国服金碟游乐场的像素导览插件。点选地图上的七个区域，进入比赛、培养、小游戏或机遇任务。常用的子菜单可以单独收藏。

**国服卫月 API 15 · v0.1.0.17**　[下载本地安装包](https://github.com/Aldia098/GildedWake/releases/latest/download/GildedWake.zip) · [版本记录](https://github.com/Aldia098/GildedWake/releases) · [离线预览](#浏览器预览) · [构建说明](#构建与检查)

## 卫月安装

复制下面这一行，在游戏中输入 `/xlplugins`，打开左侧「插件仓库」，粘贴并添加。仓库刷新后，在「全部插件」搜索 **金碟夜航** 或 **GildedWake**，安装并启用。以后可在卫月的「可更新」中升级。

```text
https://raw.githubusercontent.com/Aldia098/GildedWake/main/pluginmaster.json
```

**从本地版切换**　如有任务在运行，先输入 `/gwake stop`。停用旧版，移除旧的开发插件路径，再安装仓库版。保留原有设置，同一时间只启用一份金碟夜航。

### 本地安装

下载 [GildedWake.zip](https://github.com/Aldia098/GildedWake/releases/latest/download/GildedWake.zip) 并完整解压到单独的目录。在卫月的开发插件位置添加其中的 `GildedWake.dll`，保存后在「本地」启用。其他文件留在原位，寻路和音频库会一起加载。使用此方式需自行下载新版。发行页的 `Source code` 压缩包供开发使用。

### 游戏内命令

| 命令 | 操作 |
| --- | --- |
| `/gwake` | 打开或收起面板。关闭窗口后，当前任务仍会继续。 |
| `/gwake status` | 查看版本、内置寻路、雇员处理和任务引导状态。 |
| `/gwake stop` | 停止当前任务、自动移动与到场自动执行。 |

首次建议从街机的到场开关或单场比赛开始。请先停用旧 Saucy、SirenBox 中的重复模块，以及其他会同时操控角色或对话框的自动化。第一次前往某个区域可能需要等待地图准备。详见[实测说明](docs/实测说明.txt)。

## 玩法与操作

导览图、全部功能和 28 个页面共用一套像素界面。切换菜单时保留原页面的位置，搜索和收藏只改变导航。比赛、训练、巡回等操作经各自页面的控制按钮执行。「到场自动执行」和「巡回安排」可以分别设置。

跳跳乐的「到达终点后自动确认并退出」沿用原有退出设置。开启后只确认本场终点的结束问题，看到成绩才记为完成，约 3 秒后退出成绩窗口。关闭后可手动确认和离场。

巡回寻路会忽略叠加计算和短暂的移动干扰。收到有效移动指令，或其他移动输入持续占用且角色未向目标前进时，夜航会交还控制并停止巡回。需要继续时可重新点「开始巡回」。

小雏鸟营救支持巡回和单场。报名后按当前跑速攀登，前方有炸弹时显示等待秒数，安全后自动继续。到顶后按雏鸟的实际位置走近，站稳半秒再对话。如果没有回应，会在确认脚下安全后再靠近一点，最多补试一次。游戏确认营救后才算完成。科瑞尔山和巨人柱都经过离线回放，仍需现场验证。

攀登时按方向键可以接手本轮。巡回或单场开启了「失足后重新报名」时，落到场外并松开方向键约两秒后可返回报名员。点「手动接管」会同时暂停重报。「到场自动执行」仍由自己报名。详见[两处营救场地的操作与验证](GildedWake/Games/Rescue/README.md)。

### 原生界面

下图由插件使用的原生绘制代码在本地测试窗口生成，使用示例数据。游戏内会显示实时余额、赛鸟和活动时间。拖动标题栏空白处可移动窗口。

![左右分栏的原生导览图与陆行鸟广场](docs/images/native-hall.png)

「设置 → 界面缩放」默认跟随卫月，也可单独选择 100%、125%、150%、175% 或 200%。此设置只影响金碟夜航。内容超出窗口时才显示滚动条。宽窗口下，时间表和巡回按钮固定在首页底部。窄窗口下，按钮跟在项目列表后面。

点「统计」可在本次与累计之间切换。[按项目查看](docs/images/native-statistics-mixed.png) 的蓝条表示该项目收入占所选范围内金碟币总收入的比例。点项目可展开局数和收支。只有支出的项目直接显示花费。

「收支明细」每页 5 条，每个范围只保留最近 50 条，可筛选收入或支出。累计总额和各项目局数会一直保留，直到手动重置。升级时会移除超出上限的旧明细。新增项目从升级后开始记账，旧版漏记的奖励无法补录。部分玩法按参加状态和结算前后的金碟币余额变化记账，没有识别到来源的变动不计入项目。

最小化后，把鼠标移到黄色进度条上可以查看当前局数、操作阶段或剩余时间。「约剩」表示估算。没有可靠进度时，一段黄色光带来回移动。

### 按羽色和星级选育

1. 在「陆行鸟广场 → 培养」选择「按羽色和星级选育」。选好羽色和想要的先天、后天技能。想要满星就勾选「要求五项全 4 星」。不要求的技能选「不限技能」。
2. 在[技能下方](docs/images/native-breeding-growth.png)勾选自动换技能。优先用背包里的教材和遗忘水，只补买缺少的部分。G9 前按需学习「经验值提高 III」，练到 40 级退役配种。
3. 升到 G9 后才按目标筛选。没有目标先天技能来源时，可让准备退役的亲鸟先学习，再传给下一代。选到符合羽色、星级和先天技能的赛鸟后，为它学习指定的后天技能。两次换技能分别计费，每轮各限一次。
4. 在「配种与补证」设置次数上限。「下一胎预估」的「预计花费」分别汇总金币和金碟币。鼠标移到这一行可查看[费用明细](docs/images/native-breeding-bill.png)，移开即收起。配种次数会影响实际开销，传送费另计。**退役无法撤销**，更换当前赛鸟需要单独确认。达标后保留赛鸟并练到 50 级，次数用完会暂停。

中途退出后，用同一角色回到培养页，检查已用次数和费用，重新确认后点「继续配种与巡回」或「继续选育」。已有领鸟凭证时先等候或领鸟。接着上一轮跑时请保留原来的计数。

「练当前赛鸟到 50 级」和「逐代提升血统至 G9」都不使用上述技能筛选。

[赛鸟培养](docs/images/native-stable.png) · [训练偏好](docs/images/native-train.png) · [全部功能](docs/images/native-menu.png) · [时间表](docs/images/native-timeline.png) · [设置](docs/images/native-settings.png) · [比赛设置](docs/images/native-race-full.png) · [巡回安排](docs/images/native-tour.png) · [游乐机街](docs/images/native-arcade-desk.png) · [对照浏览器预览](docs/images/guide.png)

## 浏览器预览

下载 [左右分栏](preview/金碟夜航-像素导览.html) 或 [全景横幅](preview/金碟夜航-全景横幅.html) 的 HTML 文件，用浏览器直接打开。两个布局都能本地运行，内含示例数据、字体和动画。页面里的比赛进度、报名、训练和花费均为演示，不连接游戏或操作角色。

- **陆行鸟广场**　选择赛道后，左侧近景会跟着赛鸟跑动。点「开始比赛」，比赛横幅与任务小窗会同步显示赛程、名次和体力。青绿色飘旗标出起点，黑白方格旗标出终点。选择随机赛道时，匹配完成后才显示对应赛场。
- **演出广场**　在「巡回安排」中选择参加哪些机遇任务、空档玩什么。想自己走到现场时，在支持的单项页面开启「到场自动执行」。两种设置相互独立。
- **其他区域**　游乐机街、幻卡广场、奇妙广场、魔光剧场与仙人彩亭都可从地图进入。「全部功能」可以按原名搜索，点星标收藏具体玩法。
- **窗口**　右下角可拖动调整大小。最小化后，小窗会显示金碟币余额和当前任务进度。点还原回到主界面。关闭窗口与停止任务分开操作。

[全景首页](docs/images/panorama.png) · [巡回安排](docs/images/tour.png) · [虚景跳跳乐](docs/images/leap.png) · [小雏鸟的营救者](docs/images/rescue.png) · [关于与致谢](docs/images/about.png)

## 同一条赛道的四个视图

左边是赛道选择画面，右上是比赛横幅，右下从左到右为首页和任务小窗。近景跟随赛鸟，沿途的围栏和地面会向后移动，画面里没有起终点标记。其余三个视图共用同一条赛道，旗杆固定在路边。起跑前赛鸟站定，开跑后按赛程前进。减少动效会停掉装饰动画，赛程数值仍会更新。

![三条赛道的四个视图](docs/images/courses.png)

[三条赛道的起跑和冲线动图](docs/images/course-motion.gif) · [荒野大道的广场近景与起终点对照](docs/images/course-flag.gif)　动图使用离线示例进度。

下图是插件界面在本地测试程序中绘制的任务小窗。比赛时，小窗和横幅根据赛鸟的实际位移逐帧前进，并用赛程读数校正位置。暂时读不到位置时，动画会平滑过渡到最近收到的进度。冲线后立即显示终点。名次、体力和赛程百分比直接使用比赛读数。更多截图见 [比赛横幅](docs/images/native-race-forest.png)、[全景活动摘要](docs/images/native-wide-gate.png) 和 [插件关于页](docs/images/native-about.png)。

![恬静小路的任务小窗](docs/images/native-mini-forest.png)

## 开发状态

- 一个卫月插件入口。内置本地寻路与跨区移动，使用独立目录保存设置和地图缓存。快刀斩魔按危险范围选择落点，喷风在舞台上直接走位，手动输入会交还本场控制。
- 巡回或街机中可选择让雇员重复已完成的原探险。默认关闭，会消耗探险币。仅处理当前角色，异常窗口、背包不足或任务不符时交给玩家。
- 107 条任务路线覆盖当前国服幻卡 NPC 的解锁任务和「将希望托付于未来」。支持导航、指定交互与可确认的任务对话。战斗、副本、采集制作、可选奖励及无法确认的操作由玩家处理，进度更新后继续。不会接取无关任务。
- 随包提供跳跳乐 27 关路线、两处营救场地的 4 张路线图、像素素材及提示音。离线检查中，跳跳乐 81 个样本均可规划到终点，其中 67 个可收齐当时可用的奖牌。营救覆盖 88 份路线方案，另检查连续落弹 12 秒后恢复起跳、失足重报和到顶对话。
- 离线测试会从实测包加载主程序和寻路库，使用模拟的卫月服务执行首次前往报名点的回调。检查取消、重复申请服务、初始化异常与后续请求，在实际角色读取前停止。0.1.0.2 会触发重复申请检查。
- 本次修复后的验证为离线检查。卫月实际加载、服务器回执、自动移动、报名和奖励结算仍需实机验证。各组件来源见 [NOTICE.md](NOTICE.md)。

## 构建与检查

使用 Windows x64、PowerShell 7、.NET 10 和卫月 API 15 开发文件。若开发文件位于其他目录，将 `DALAMUD_HOME` 设为含 `Dalamud.dll` 的文件夹。仓库已包含窗口样式所用的 Genesis 源码。

```powershell
$env:DALAMUD_HOME = Join-Path $env:APPDATA 'XIVLauncherCN\addon\Hooks\dev'
./tools/verify.ps1
```

脚本构建 Release 版本、检查插件包和资源，再执行 7 组离线测试。界面截图写入 `artifacts/native/`。可传入 `-OfflineSource` 使用本地 NuGet 源。可选的 `-SqPack` 指向国服客户端的 `game/sqpack` 目录，会额外检验国服地图、任务和雇员静态表。

使用 `./tools/package.ps1 -OutputDirectory ./artifacts/test-kit` 在新目录中构建实测包，包含同样的测试和解压加载检查。支持相同的 `-SqPack` 和 `-OfflineSource` 参数。

维护者准备发行版时，给打包脚本传入 `-Changelog` 和本版更新说明。检查通过后，输出目录会包含 `GildedWake.zip` 和按包内版本生成的 `pluginmaster.json`。将 ZIP 作为对应 `v版本号` 的 GitHub Release 附件，确认可以下载后再更新主分支根目录的清单。打包脚本只写本地文件。

编辑预览源码需要 Node.js 22 或更新版本，以及本机 Chrome。可以用 `CHROME_PATH` 指向其他兼容的 Chromium 可执行文件。

```powershell
Set-Location preview
npm.cmd ci --ignore-scripts
npm.cmd run build
npm.cmd run art
npm.cmd test
npm.cmd run test:native
npm.cmd run proof
```

`build` 生成两份单文件预览，`art` 将同一套画面导出到插件项目，`proof` 把预览截图写入 `preview/test-results/`。修改了界面文字且需要补字时，可在 `preview/src` 用装有 fontTools 的 Python 运行 `python typeface.py`，再用 `python display_font.py` 更新标题和小字号字库。若仅修改了原生导览图文字，可直接运行后一个脚本。两份字库都已随源码提供。提示音的生成方法见 [make-effects.py](tools/make-effects.py)。

### 维护界面

`export-native.cjs` 同时导出 PNG 和 `Guide.pixels`。后者保存画布的原始像素和烟花等透明图层的可见色块。游戏与离线绘制共用取样逻辑，按需读取各张图，不改动其他插件的纹理设置。修改画面后请一起重新导出。

游戏内的 28 个页面从 [StarNavigation](GildedWake/Core/UI/Starry/StarNavigation.cs) 进入，由 [StarryView](GildedWake/Core/UI/Starry/) 绘制。表单、分栏和弹窗共用 [Forms](GildedWake/Core/UI/Starry/StarryView.Forms.cs)。[PluginUI](GildedWake/Core/UI/) 将控件绑定到真实配置和任务。在这里增补交互，可以让导览图、全部功能和收藏都打开同一页。

先在项目根目录运行 `./tools/verify.ps1`，再在 `preview` 目录运行 `npm.cmd run test:native`。检查会离线打开预览的 `#evening` 场景，用浏览器测得的字号和控件位置对照 `artifacts/native/` 下的 `type.json` 和 `pages.json`。覆盖 5 种窗口宽度，主要控件的位置与尺寸允许相差 5 个逻辑像素，字号应一致。示例数据由 [Evening.cs](tests/Starry/Evening.cs) 提供。

如需核对 175% 缩放的弹窗，在运行 `verify.ps1` 前设置 `$env:GUIDE_COMPARE = '1'`。设置 `$env:GUIDE_NARROW = '1'` 还会保存窄窗截图。两项只影响离线测试的输出。

### 动效与交互回归

在根目录运行 `./tools/verify.ps1` 后，进入 `preview` 运行 `npm.cmd test`。以下检查使用离线数据，不会操作游戏。

- [场景与指针](preview/src/test-motion.cjs) 逐页移入和移出控件，对照浏览器与插件在七个时刻的图标位移，覆盖普通回弹、街机抬起和保持静止的图标。另检查六种窗口尺寸下的插画宽度与背景显示，并对照 29 种宽度下街机和单项活动的换列、图标位置与尺寸。
- [素材](preview/src/test-atlas.cjs) 逐帧比较浏览器原始画布、插件像素包和 PNG，并单独核对仪表图。
- [赛程回放](tests/Starry/RaceMotion.cs) 检查不同帧率与数据更新间隔下的前进、断读、恢复和冲线。比赛页的赛程和体力条另按八种窗口宽度、五档缩放检查左右边界。

## 致谢与许可

金碟玩法源自 PunishXIV 的 Saucy 和 Aldia098 的国服分支，跳跳乐部分来自 Siren 的 SirenBox。完整组件、作者、仓库、修改范围和许可见 [项目说明](NOTICE.md)。整合代码使用 [AGPL-3.0-or-later](LICENSE)，原始组件保留各自署名与许可。
