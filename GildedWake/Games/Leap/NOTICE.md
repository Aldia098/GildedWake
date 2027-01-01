# 虚景跳跳乐大挑战

本地整合日期为 2026-12-31。跳跳乐引擎、关卡路线和修正来自 Siren 的 [SirenBox 0.2.1.2](https://github.com/extrant/SirenBox/tree/de15e983c26dddd11b07e5bbbe9fdea08d6639cf)，原版 [自动跳跳乐说明](https://github.com/extrant/SirenBox/blob/de15e983c26dddd11b07e5bbbe9fdea08d6639cf/docs/自动跳跳乐.md) 随附为 UPSTREAM.md。原作者对该项目标注 AGPL-3.0-or-later。完整许可见 LICENSE-AGPL-3.0.txt。保留 Saucy 原 BSD 3-Clause 和各依赖的原有署名、许可及免责条款。

本地改动包括连接 Saucy 服务和巡回、限制报名和成绩窗口的操作时机、手动接管、冲突与停止处理、将 27 关路线和修正作为内置资源、精简日志及增加两种布局下的进度面板。未包含 SirenBox 的街机、旅馆、命令注册和网络模块。上游的 /sbox 命令和插件设置与此实现相互独立。

小雏鸟的营救者使用同一套规划及移动引擎。此次增加了从压缩路线流载入、查询下一处目标和暂停移动的支持。营救会保留助跑和起跳点，在路线耗时接近时优先选择原地跳或充分助跑的跳点，并在窄台转向和接近起跳点时处理低帧率下的移动误差。原有跳跳乐仍使用自己的起跳策略。营救的两处路线与场次控制为本地新增。

This modified integration incorporates SirenBox by Siren under the GNU Affero General Public License version 3 or later. It comes WITHOUT ANY WARRANTY. The combined integration is provided under AGPL-3.0-or-later, preserving each component's original notices. Source and build instructions are available at https://github.com/Aldia098/GildedWake. Include the applicable license, notices, and complete corresponding source with any release of the combined work.
