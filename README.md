# CK UI Asset Proxy

简体中文 · **[English README（英文版文档）](README_EN.md)**

CK UI Asset Proxy 让 Unity 的 `Image` 和 `RawImage` 按资源键异步加载图片。《云港速递》用 4,096 件货物演示快速翻页、图集重排和资源释放。打开图集后，可以同时看到货架上的图标和它们在 GPU 纹理中的位置。

## 《云港速递》实机演示

![《云港速递》32 秒完整演示，依次展示装货起航、X20 自动发货、遍历 4,096 件货物和图集重排。](Design/CloudPost/Media/cloud-post-zh.webp)

32 秒循环动图 · [中文有声视频（1080p）](Design/CloudPost/Media/cloud-post-zh.mp4) · [English video (1080p)](Design/CloudPost/Media/cloud-post-en.mp4) · [6 秒 GIF 预览](Design/CloudPost/Media/cloud-post-zh.gif)

| 时间 | 看点 |
| --- | --- |
| 00:00 | 按运单定位三件货物，装齐后起航。 |
| 00:07 | 开启自动发货，逐级加速到 X20。 |
| 00:12 | 打开图集，启动 4,096 件货物遍历。 |
| 00:16 | 在货物飞行时重排图集，再翻页查看货架。 |
| 00:30 | 货物落地后，图集回到 7 个 UI 区域和 18 个货物区域。 |

## 快速开始

用 Unity **2022.3.62f3** 打开仓库根目录，加载 [CloudPost.unity](Assets/Scenes/CloudPost.unity) 并 Play。项目使用 URP 14.0.12、定制 uGUI、CK UI Asset Proxy 和 CK Dynamic Atlas。场景运行时创建 UI，编辑模式只显示启动组件。

## 云港速递 · 这也能寄？

启动时先显示[双语预热页](Design/CloudPost/Unity-Warmup.png)。进度按初始化阶段、飞行对象池分批创建、首屏图片绑定和音频请求完成情况计算，不代表下载字节比例。启动页本身无需图集，背景、货架、运单和 UI 贴图就绪后才显示游戏。加载异常可点「重试」。

点运单上的货物跳页，按相同编号的金色高亮框取货。装好一件后自动定位下一件，三件装齐按「起航」。点已装的运单项再点货架上的对应格可撤销。每单三件来自不同页，连续两单六页不重样。每轮 256 次取货覆盖全部页，每 4,096 次抽取覆盖全部物品。八个目的地轮流接单，货物独立洗牌。

- 左上角「自动发货」会接手续单、等到整页图片就绪后依次装货和起航。点击「停止自动」保留进度。单页超时会暂停。EN / 中文切换本次游戏的界面语言，保留订单和自动状态。右上角控制声音。
- 旁边的金色倍率按钮按 **X1 → X2 → X5 → X10 → X20 → X1** 循环，发货中也能切。倍率缩短自动装货与起航的等待时间，实际吞吐受帧率和异步加载影响。高速时每单仍会触发喷发，飞行物理、手动遍历间隔及加载超时保持原速。X5 起减少密集音效。[高速发货预览](Design/CloudPost/Unity-Fast.png)
- 点飞艇、按空格或点「再塞一件」喷出 64 件。每三单自动爆仓 8 秒。点「连续爆仓」后可以再次点击停止。
- 点「跨库随机」切换到「同图连发」，点货架或图集中的图标选择要重复发射的货物。观察实例数和区域数的区别。
- 按 F2 或点「图集」查看真正的 GPU 图集。标题统计当前已加载的货物尺寸种数，不含 UI。点击区域能查键、引用数和实际像素矩形。UI 和货物分别显示同一次采样的可用区域数和引用数。重排后按逻辑键继续追踪。占用读自分配器，包含分配开销，不代表显存节省比例。
- 点「遍历 4096」启动固定种子的 64 批回放。每 0.25 秒一批，最多 384 个飞行槽。回放结束后允许在途请求完成。面板显示累计发射数，重排换图统计更新了多少区域。

![Unity 离屏渲染](Design/CloudPost/Unity-Dock.png)

[英文版文档](README_EN.md) · [英文演示视频](Design/CloudPost/Media/cloud-post-en.mp4) · [英文界面截图](Design/CloudPost/Unity-English.png) · [爆仓与图集检查](Design/CloudPost/Unity-Atlas.png)

## 数据与构建

本轮以 Windows x64 为目标。仓库包含 4,096 张 Single Sprite PNG，128 张基础图和 3,968 张双物品组合图，分为 64 个目录。静态图样来自设计阶段的两张拼版。用 PowerShell 7 在项目根目录运行 [BuildCargo.ps1](Design/CloudPost/Source/BuildCargo.ps1) 可重新生成源图，执行会覆写同名图片。常规运行无需生成。

每页 16 件货物各用一种尺寸。生成器按页洗牌，默认种子 41317，物品键和尺寸在运行时保持稳定。方图边长为 56、64、72、80、88、96、120、152 像素，横图为 88×56、104×64、128×80、160×96，竖图对调宽高。每种规格共 256 张。按每边 4 像素留白计算，混合尺寸平均每张占 10,796 平方像素，原来 96×96 规格占 10,816 平方像素。这是装箱前的矩形面积，不含碎片。

货架和运单按 Sprite 的实际长边调整显示大小，保持宽高比和固定的点击范围。喷发时拉开显示尺度并略加随机变化。打开图集点「重排」，可对比不同长宽比的区域在重排前后的位置。

源图由 [CloudPostCargo](Assets/Editor/CloudPostCargo.cs) 配置导入。换平台或修改散图后，先在编辑模式执行 **Tools → CK → Cloud Post → Build cargo**。当前随库提供的是 Windows DXT5 数据。**Build Windows** 会生成 Builds/CloudPost/CloudPost.exe。分发时保留同目录的运行库和 CloudPost_Data。

仓库、货格、运单、按钮、定位框等共用 [7 张 56×56 的 UI 图](Assets/Atlas/skin)。四边各保留 24 像素，中心 8×8 拉伸。它们与货物共用 Image.TargetImage 和同一张动态图集。Build cargo 同步生成 Resources/CKSpriteMetadata.json，运行时按键恢复边距、轴心及 PPU。若需从代码重新生成皮肤，可执行 **Regenerate UI skin and build cargo**，会覆盖同名 PNG。

Image 从 StreamingAssets/Atlas 读取 SAS 数据。RawImage 背景由 Resources 异步加载，独占管理的纹理不要再通过其他系统持有。AB 方案与性能对比还未实现。

## 工程结构

- [com.ck.uiassetproxy](Packages/com.ck.uiassetproxy) 包含与渲染无关的状态机及资源票据。单独安装核心包不会改写宿主 Image。
- [com.unity.ugui](Packages/com.unity.ugui) 是基于本机 2022.3.62f3 源码的内嵌包，保留原脚本 GUID。旧项目需要先迁移 Image 的 m_Sprite、RawImage 的 m_Texture 及相关动画曲线，再替换包。此版没有自动迁移器。
- [com.ck.uiassetproxy.dynamicatlas](Packages/com.ck.uiassetproxy.dynamicatlas) 提供 AtlasProvider 和 AtlasMap。场景只放一个 AtlasProvider。它负责初始化同物体的 AtlasManager，统一持有 Handler。
- [com.ck.dynamicatlas](Packages/com.ck.dynamicatlas) 为 1.1.0 的本地运行时和编辑器副本，保留许可及声明，省略原样例与测试。当前副本将 LoadProfile 和 runtimeAtlas 排除在序列化之外。无需引用相邻工程。
- [Design/CloudPost](Design/CloudPost/README.md) 存放《云港速递》设计、原型和音频。此目录不进入 Unity 资源导入流程。
- [开发说明](Packages/com.ck.uiassetproxy/Documentation~/LLMEntrance.md) 记录接入约定、边界和测试。

## 编辑器工具

此版本未附带 UnitySkills、MCP for Unity 和对应的 Dynamic Atlas 编辑器桥接代码。演示场景和运行时包无需安装这些工具。内嵌包文档中的工具说明仅适用于上游完整工程。

## 验证

在 Test Runner 中运行 EditMode 的 CK.UIAssetProxy.Tests.Editor，以及 PlayMode 的 CK.CloudPost.Tests 和 CK.UIAssetProxy.Tests.PlayMode。完整货物回放约 20 秒，使用可渲染的图形设备。回放会在 Logs 下输出离屏渲染与 Console 中的 [CloudPost] 统计。比较时应区分累计请求、瞬时活跃实例与加载完成的区域。

Windows 成品可从仓库根目录用 PowerShell 复测，保留图形设备。此模式操作内部游戏状态，结束后自动退出，不测试鼠标输入和听感。

```powershell
$player = Start-Process -FilePath '.\Builds\CloudPost\CloudPost.exe' -WindowStyle Hidden -PassThru -Wait -ArgumentList "-batchmode -force-d3d11 -cloudpost-check -logFile `"$PWD\Logs\WindowsCheck.log`""
$player.ExitCode
Select-String -Path .\Logs\WindowsCheck.log -SimpleMatch '[CloudPost.Check]'
```

通过条件包括首屏预热完成、切换英文、X20 自动发货 1 单、起航喷出 64 枚并完成 4,096 键遍历、重排后首格和账本绑定新图集、九宫格边距不变、无加载失败。停稳后应有 7 个 UI 区域与 18 个货物区域，货物的 19 份引用中有一件被运单与货架共享。峰值会随帧率变化。

## 许可

本项目的原创代码和文档采用[木兰宽松许可证第 2 版](LICENSE)（`MulanPSL-2.0`）。[定制 uGUI](Packages/com.unity.ugui/LICENSE.md)、[示例字体](Assets/Resources/CloudPost/Fonts/THIRD-PARTY-NOTICES.md)和 [Dynamic Atlas 中的第三方组件](Packages/com.ck.dynamicatlas/THIRD-PARTY-NOTICES.md)沿用各自的许可。
