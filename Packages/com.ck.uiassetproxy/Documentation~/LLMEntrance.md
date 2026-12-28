# 工程入口

打开宿主仓库的 Assets/Scenes/CloudPost.unity。使用 Unity 2022.3.62f3，编辑器和 Player 共用同一套数据。实现路径依次为定制 uGUI 的 Image.Binding.cs 或 RawImage.Binding.cs、核心 AssetBinding、独立适配包的 AtlasProvider、CK DynamicAtlas 的 AtlasManager。查看可运行示例请读 Assets/CloudPost/Runtime。

## 接入约定

1. Image 的资源标识只存 m_TargetImage。RawImage 只存 m_TargetTexture。当前值、在途值、实际显示对象与票据均不得被复制。禁用时归还全部票据，保留目标。重新启用后按目标重建。旧图保留到换图成功。复用为另一类物品应先清空，飞行池即采用这种方式。
2. 先登记在途票据，再调用 Acquire。Provider 在主线程调用 OnRelease 注册归还，再 Publish。发布 null 表示失败，重复设置目标可重试。票据身份可以区分同名键的不同代次。已经显示的票据仍能接收重排更新。最后一位使用者退出才调用 UnloadRegion。
3. 默认编辑器映射支持 Assets/Atlas 下的 Single Sprite PNG 和 Resources 下的完整纹理。示例 CloudPostCargo.Build 从导入数据导出稀疏表 Resources/CKSpriteMetadata.json，以逻辑键记录 border、归一化 pivot 和 pixelsPerUnit。AtlasProvider 在加载和重排时使用同一份表创建 FullRect Sprite。使用九宫格时设置 Image.type 为 Sliced，设置 TargetImage 为 skin/ledger 等键。无记录时使用零边距、居中轴心和配置的默认 PPU。Multiple 切片、多级路径和其他后端需扩展目录规则。运行时大图由代理独占加载并卸载。
4. 普通业务不能写 sprite、overrideSprite 或 texture。定制 uGUI 内部仍有旧控件赋值逻辑，另为 TMP、URP 及 DynamicAtlas 原调试组件保留了友元访问。不能将这些入口视为业务资产的持久化接口。旧项目需先处理 Prefab、Selectable.SpriteState、动画曲线、Dropdown 和第三方组件中的引用。保留 .meta 及程序集身份并不能自动迁移资源。
5. 运行 EditMode 的 CK.UIAssetProxy.Tests.Editor 与 PlayMode 的 CK.UIAssetProxy.Tests.PlayMode、CK.CloudPost.Tests。检查终态、票据平衡、克隆、真实重排和遍历测试。不要根据视觉上的图标数量推断 GPU 内存占用。

本轮实现了 SAS 图标与 Resources 大图。AB 基准和对比放在后续版本。原始方案见 Design/CloudPost/README.md，当前实现以宿主 README 为准。
