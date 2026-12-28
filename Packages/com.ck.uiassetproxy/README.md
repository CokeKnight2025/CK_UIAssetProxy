# CK UI Asset Proxy

本包采用[木兰宽松许可证第 2 版](LICENSE.md)（`MulanPSL-2.0`）。

面向 Unity 2022.3 的异步资源绑定核心。AssetBinding 管理每个视图的在途票据、当前票据和迟到结果，UIAssets.Provider 连接实际加载服务。核心程序集不引用 UnityEngine.UI。

本地安装时从 Package Manager 选择本目录的 package.json。直接在 Image / RawImage 上使用以下 API，还需要仓库里的定制 com.unity.ugui、com.ck.uiassetproxy.dynamicatlas 及 com.ck.dynamicatlas。UnitySkills 和 MCP for Unity 由开发宿主管理。

```csharp
image.TargetImage = "post01/item0064";
background.TargetTexture = "CloudPost/Backdrop/harbor";
image.TargetImage = null;
```

场景中放一个 AtlasProvider。图标路径采用图集目录名与文件名，背景采用 Resources 相对路径，均不带扩展名。Inspector 可拖入 Assets/Atlas 对应的单图 Sprite 和 Resources 下的 Texture 预览。关系、迁移风险与测试见 [接入说明](Documentation~/LLMEntrance.md)。
