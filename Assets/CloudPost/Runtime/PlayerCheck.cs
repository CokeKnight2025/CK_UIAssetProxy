using System;
using System.Collections;
using System.Collections.Generic;
using CK.UIAssetProxy.Atlas;
using UnityEngine;
using UnityEngine.UI;

namespace CK.CloudPost
{
    // Reproducible opt-in check of the shipping scene. Does not send player input.
    internal static class PlayerCheck
    {
#if UNITY_STANDALONE && !UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Start()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-cloudpost-check") < 0) return;
            Application.runInBackground = true;
            var game = UnityEngine.Object.FindObjectOfType<CloudPostGame>();
            if (!game) { Debug.LogError("[CloudPost.Check] Missing scene"); Application.Quit(2); return; }
            game.StartCoroutine(Run(game));
        }

        static IEnumerator Run(CloudPostGame game)
        {
            yield return null;
            var provider = game.GetComponent<AtlasProvider>();
            var live = new List<AtlasProvider.Region>();
            float start = Time.realtimeSinceStartup;
            do
            {
                yield return null;
                provider.ReadRegions(live);
            }
            while (!game.IsReady && Time.realtimeSinceStartup - start < 20);
            if (!game.IsReady || live.Count != 25 || !game.GetComponentInChildren<RawImage>().texture)
            {
                Debug.LogError($"[CloudPost.Check] Startup failed, regions={live.Count}");
                Application.Quit(3);
                yield break;
            }
            float startup=Time.realtimeSinceStartup-start;
            for(int i=0;i<4;i++) game.CycleSpeed();
            game.ToggleLanguage();
            game.SetAuto(true);
            while (game.Delivered==0 && Time.realtimeSinceStartup-start<35) yield return null;
            game.SetAuto(false);
            Debug.Log($"[CloudPost.Check] ready={startup:F3}s auto=X{game.AutoSpeed} firstOrder={Time.realtimeSinceStartup-start-startup:F3}s");
            game.ShowPage(254); game.FindItem(0);
            game.ToggleMap();
            game.StartReplay();
            int peak = 0, regions = 0;
            bool moved = false;
            while (Time.realtimeSinceStartup - start < 75)
            {
                yield return null;
                provider.ReadRegions(live);
                peak = Mathf.Max(peak, game.Flying);
                regions = Mathf.Max(regions, live.Count);
                if (!moved && game.TotalLaunched >= 1024 && !provider.Manager.IsRepacking)
                {
                    game.Repack();
                    moved = true;
                }
                if (game.TotalLaunched >= 4160 && game.Flying == 0 && live.Count == 25) break;
            }
            int ui=0, refs=0;
            var sizes=new HashSet<Vector2Int>();
            foreach(var region in live)
                if(region.Key.StartsWith("skin/")) { ui++; refs+=region.References; }
                else sizes.Add(Vector2Int.RoundToInt(region.Pixels.size));
            var ledger=game.transform.Find("Cloud Post/Ledger").GetComponent<Image>();
            bool ok = game.English && game.AutoSpeed==20 && game.HighlightedSlot==game.RequestedItem(0)%16 && game.Delivered == 1 && game.TotalLaunched == 4160 && game.Flying == 0
                && peak > 0 && peak <= 384 && regions > 64 && provider.Failures == 0
                && provider.RepackedRegions > 0 && provider.IconReferences-refs == 19 && provider.UniqueIcons == 25
                && sizes.Count==16 && ui==7 && refs>30 && ledger.sprite && ledger.sprite.border==Vector4.one*24
                && ledger.sprite.texture==provider.Manager.runtimeAtlas && live.Count == 25 && game.FirstSlot.sprite && game.FirstSlot.sprite.texture == provider.Manager.runtimeAtlas;
            Debug.Log($"[CloudPost.Check] {(ok ? "PASS" : "FAIL")} sizes={sizes.Count} delivered={game.Delivered} launched={game.TotalLaunched} peak={peak} peakRegions={regions} repacked={provider.RepackedRegions} failures={provider.Failures} live={live.Count} ui={ui}/{refs} refs={provider.IconReferences}");
            Application.Quit(ok ? 0 : 4);
        }
#endif
    }
}
