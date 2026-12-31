# CK UI Asset Proxy

[简体中文](README.md) · English

CK UI Asset Proxy lets Unity's `Image` and `RawImage` load assets asynchronously by key. In **Cloud Post**, you can browse 4,096 cargo items and see where each icon sits in the GPU atlas as you change pages, repack the atlas and release items.

## Cloud Post in action

![Full 32-second Cloud Post demo showing a delivery, X20 auto shipping, a sweep of all 4,096 items and live atlas repacking.](Design/CloudPost/Media/cloud-post-en.webp)

32-second loop · [English video with sound (1080p)](Design/CloudPost/Media/cloud-post-en.mp4) · [中文有声视频（1080p）](Design/CloudPost/Media/cloud-post-zh.mp4) · [6-second GIF preview](Design/CloudPost/Media/cloud-post-en.gif)

| Time | What to watch |
| --- | --- |
| 00:00 | Find all three items on the order, load them and launch the airship. |
| 00:07 | Turn on Auto ship and increase the speed to X20. |
| 00:12 | Open the atlas and start the sweep through all 4,096 items. |
| 00:16 | Repack the atlas while parcels are in flight, then browse the depot. |
| 00:30 | As the last parcels land, the atlas returns to 7 UI regions and 18 item regions. |

## Quick start

Open the repository root in **Unity 2022.3.62f3**, load [CloudPost.unity](Assets/Scenes/CloudPost.unity) and press **Play**. Select **EN** at the top left for English. The scene creates its UI at runtime, so you'll only see the startup components in Edit mode. This project uses URP 14.0.12, a customized uGUI package, CK UI Asset Proxy and CK Dynamic Atlas.

## Cloud Post · You can ship that?

The [bilingual warm-up screen](Design/CloudPost/Unity-Warmup.png) works without the atlas. Progress reflects initialization, creation of the parcel pool in batches, image binding for the first screen and audio requests. It does not measure bytes downloaded. The game appears once the backdrop, shelves, order and UI textures are ready. Select **Retry** if loading fails.

Select an item on the order to jump to its depot page. Pick the bin with the matching number and gold outline. The next item comes into focus automatically. Once all three are loaded, select **Ship now**. To undo a pick, select the loaded item on the order, then select its bin again.

Each order draws from three different pages. Two consecutive orders span six distinct pages. Each cycle of 256 draws visits every page, and each cycle of 4,096 draws covers the entire inventory. The eight destinations take turns independently of the cargo shuffle.

### Controls

- **Auto ship** waits for each page to load, picks the items, ships the order and continues with the next one. **Stop auto** keeps your progress. A page timeout pauses automatic shipping. **EN / 中文** switches languages for this session while preserving the order and automation state. The audio toggle is at the top right.
- The gold speed button cycles through **X1 → X2 → X5 → X10 → X20 → X1**, even during shipping. It shortens the wait between automatic picks and departures. Frame rate and asynchronous loading still affect throughput. Each high-speed delivery triggers a burst. Flight physics, manual sweep timing and loading timeouts stay the same. At X5 and above, the game reduces frequent sound effects. [High-speed shipping screenshot](Design/CloudPost/Unity-Fast.png)
- Click the airship, press **Space** or select **One more!** to launch 64 parcels. Every third order triggers an eight-second shower. Select **Go wild** for continuous bursts and **Stop burst** to stop.
- Select **Shuffle** to switch to **Repeat**, then choose an icon on the shelf or in the atlas. Launch copies of that item and compare the number of flying parcels with the number of atlas regions.
- Press **F2** or select **Atlas** to inspect the live GPU atlas. The title counts distinct sizes of loaded cargo, excluding UI elements. Select a region to see its key, reference count and pixel coordinates and dimensions. The inspector tracks the same key across repacks. UI and item counts come from the same snapshot, with separate totals for regions and references. The usage percentage includes allocator overhead and does not measure VRAM savings.
- **Run 4,096** starts a seeded sweep of 64 batches at one batch every 0.25 seconds. The pool holds up to 384 parcels in flight. Pending requests can finish after the last batch. **Sent** counts all launches since startup. **Remapped** counts regions updated by repacking.

![Cloud Post depot and order in English](Design/CloudPost/Unity-English.png)

[Chinese interface](Design/CloudPost/Unity-Dock.png) · [Parcel burst and atlas inspector](Design/CloudPost/Unity-Atlas.png)

## Data and builds

This project targets Windows x64. The repository includes 4,096 PNGs imported as single sprites across 64 directories. Two design sheets supply the artwork for 128 base icons and 3,968 two-item combinations. The source images are ready to use. To regenerate them, run [BuildCargo.ps1](Design/CloudPost/Source/BuildCargo.ps1) from the project root in PowerShell 7. This overwrites files with matching names.

Each depot page contains one item of each of 16 sizes. The generator shuffles the sizes per page with default seed `41317`. Keys and dimensions stay fixed at runtime. Each size occurs 256 times.

| Shape | Dimensions in pixels |
| --- | --- |
| Square | Side lengths of 56, 64, 72, 80, 88, 96, 120 and 152 |
| Landscape | 88×56, 104×64, 128×80, 160×96 |
| Portrait | 56×88, 64×104, 80×128, 96×160 |

With four pixels of padding on each side, the mixed sizes average 10,796 square pixels per item, compared with 10,816 for the original 96×96 icons. These figures describe the rectangles before packing and exclude fragmentation.

The depot and order scale sprites by their longer edge while preserving aspect ratios and fixed click targets. Flying parcels use a wider range of scales with slight random variation. Open **Atlas** and select **Repack** to see how regions with different aspect ratios move.

### Rebuild the player

1. [CloudPostCargo](Assets/Editor/CloudPostCargo.cs) configures sprite imports. After changing platforms or editing source images, run **Tools → CK → Cloud Post → Build cargo** in Edit mode. The included data uses Windows DXT5 compression.
2. With Windows x86_64 selected, run **Tools → CK → Cloud Post → Build Windows** to create `Builds/CloudPost/CloudPost.exe`. Distribute it alongside its runtime libraries and the `CloudPost_Data` folder.

The depot, bins, order, buttons and selection frames share [seven 56×56 UI sprites](Assets/Atlas/skin). Each has 24-pixel borders and a stretchable 8×8 center. These sprites use `Image.TargetImage` and the same dynamic atlas as the cargo. **Build cargo** also writes `Resources/CKSpriteMetadata.json`. The runtime uses each key to restore borders, pivot and pixels per unit. **Regenerate UI skin and build cargo** recreates the skin from code and overwrites matching PNGs.

`Image` reads SAS data from `StreamingAssets/Atlas`. The `RawImage` backdrop loads asynchronously from `Resources`. Keep textures under exclusive management out of other systems that might retain them. An AssetBundle implementation and performance comparison are still pending.

## Project structure

- [com.ck.uiassetproxy](Packages/com.ck.uiassetproxy) contains the rendering-independent binding state machine and asset tickets. Installing the core package alone leaves the host project's `Image` unchanged.
- [com.unity.ugui](Packages/com.unity.ugui) embeds the Unity 2022.3.62f3 uGUI source and preserves the original script GUIDs. Before replacing uGUI in an existing project, migrate `Image.m_Sprite`, `RawImage.m_Texture` and their animation curves. This version has no automatic migration tool.
- [com.ck.uiassetproxy.dynamicatlas](Packages/com.ck.uiassetproxy.dynamicatlas) supplies `AtlasProvider` and `AtlasMap`. Use one `AtlasProvider` in the scene. It initializes the `AtlasManager` on the same GameObject and owns the handlers.
- [com.ck.dynamicatlas](Packages/com.ck.dynamicatlas) includes the runtime and editor code from version 1.1.0 with its licenses and notices. The upstream samples and tests are omitted. This copy excludes `LoadProfile` and `runtimeAtlas` from serialization. No adjacent checkout is required.
- [Design/CloudPost](Design/CloudPost/README.md) contains the design, prototypes, recordings and audio outside Unity's asset import pipeline.
- The [integration notes](Packages/com.ck.uiassetproxy/Documentation~/LLMEntrance.md) cover conventions, limitations and tests.

## Editor tools

UnitySkills, MCP for Unity and the related Dynamic Atlas editor bridge are omitted from this distribution. The demo and runtime packages work without them. References to those tools in embedded package documentation apply to the full upstream project.

## Verification

In Unity Test Runner, run `CK.UIAssetProxy.Tests.Editor` in EditMode and both `CK.CloudPost.Tests` and `CK.UIAssetProxy.Tests.PlayMode` in PlayMode. A full sweep takes about 20 seconds and requires a graphics device capable of rendering. The tests save offscreen captures under `Logs` and print `[CloudPost]` statistics to the Console. Compare cumulative requests, currently active instances and loaded regions separately.

To check the Windows build, run the following in PowerShell from the repository root with graphics enabled. The check drives the game state directly and exits automatically. It does not test mouse input or audio quality.

```powershell
$player = Start-Process -FilePath '.\Builds\CloudPost\CloudPost.exe' -WindowStyle Hidden -PassThru -Wait -ArgumentList "-batchmode -force-d3d11 -cloudpost-check -logFile `"$PWD\Logs\WindowsCheck.log`""
$player.ExitCode
Select-String -Path .\Logs\WindowsCheck.log -SimpleMatch '[CloudPost.Check]'
```

A passing check completes warm-up, switches to English, ships one order at X20, launches 64 parcels on departure and sweeps all 4,096 keys. After repacking, the first bin and ledger must reference the new atlas, nine-slice borders must stay intact and loading failures must remain at zero. Once all parcels land, expect 7 UI regions and 18 cargo regions. The 19 cargo references include one item shared by the order and the depot. Peak counts vary with frame rate.

## License

Original code and documentation use the [Mulan Permissive Software License, Version 2](LICENSE) (`MulanPSL-2.0`). The [customized uGUI package](Packages/com.unity.ugui/LICENSE.md), [sample font](Assets/Resources/CloudPost/Fonts/THIRD-PARTY-NOTICES.md) and [third-party components in Dynamic Atlas](Packages/com.ck.dynamicatlas/THIRD-PARTY-NOTICES.md) retain their respective licenses.
