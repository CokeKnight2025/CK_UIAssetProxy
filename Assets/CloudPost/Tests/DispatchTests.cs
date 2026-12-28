using System.Collections;
using System.Collections.Generic;
using CK.UIAssetProxy.Atlas;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace CK.CloudPost.Tests
{
    public class DispatchTests
    {
        GameObject host;
        [UnityTearDown] public IEnumerator Cleanup()
        {
            if (host) Object.Destroy(host);
            yield return null;
        }

        [Test]
        public void BalancedDeckAcrossTwoCycles()
        {
            var deck=new OrderDeck(42);
            var recent=new Queue<int>();
            for(int cycle=0;cycle<2;cycle++)
            {
                var ids=new HashSet<int>();
                for(int round=0;round<16;round++)
                {
                    var pages=new HashSet<int>();
                    for(int i=0;i<256;i++)
                    {
                        int id=deck.Draw();
                        Assert.That(id,Is.InRange(0,4095));
                        Assert.IsTrue(ids.Add(id));
                        Assert.IsTrue(pages.Add(id/16));
                        Assert.IsFalse(recent.Contains(id/16));
                        recent.Enqueue(id/16);
                        if(recent.Count>5) recent.Dequeue();
                    }
                }
            }
        }

        CloudPostGame CreateGame()
        {
            host=new GameObject("Dispatch test",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
            host.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
            return host.AddComponent<CloudPostGame>();
        }

        [UnityTest, Timeout(45000)]
        public IEnumerator WarmupAndHighSpeedDispatch()
        {
            var game=CreateGame();
            yield return null;
            Assert.IsFalse(game.IsReady);
            Assert.IsTrue(host.transform.Find("Warmup").gameObject.activeInHierarchy);
            var gate=host.transform.Find("Cloud Post").GetComponent<CanvasGroup>();
            Assert.IsFalse(gate.blocksRaycasts);
            Assert.AreEqual(0,gate.alpha);
#if UNITY_EDITOR
            yield return DrawProof(host,"Warmup");
#endif
            float deadline=Time.realtimeSinceStartup+30;
            while(!game.IsReady && Time.realtimeSinceStartup<deadline) yield return null;
            Assert.IsTrue(game.IsReady && game.PageReady && gate.blocksRaycasts && gate.interactable);
            Assert.AreEqual(1,gate.alpha);
            var button=host.transform.Find("Cloud Post/X1").GetComponent<Button>();
            Assert.AreEqual(1,game.AutoSpeed);
            game.SetAuto(true);
            foreach(int speed in new[]{2,5,10,20,1,2,5,10,20})
            {
                button.onClick.Invoke();
                Assert.AreEqual(speed,game.AutoSpeed);
                Assert.AreEqual("X"+speed,button.GetComponentInChildren<Text>().text);
            }
            game.ToggleLanguage();
            Assert.AreEqual("X20",button.GetComponentInChildren<Text>().text);
            float start=Time.realtimeSinceStartup;
            int peak=0;
            while(game.Delivered<15 && Time.realtimeSinceStartup<deadline)
            {
                peak=Mathf.Max(peak,game.Flying);
                yield return null;
            }
            Assert.AreEqual(15,game.Delivered);
            Assert.GreaterOrEqual(game.TotalLaunched,15*64);
            Assert.That(peak,Is.InRange(65,384));
            Debug.Log($"[CloudPost] X20 delivered={game.Delivered} elapsed={Time.realtimeSinceStartup-start:F2}s launched={game.TotalLaunched} peak={peak}");
            Assert.AreEqual(0,host.GetComponent<AtlasProvider>().Failures);
#if UNITY_EDITOR
            yield return DrawProof(host,"Fast");
#endif
            game.SetAuto(false);
            int stoppedAt=game.Delivered, stored=game.Loaded;
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.AreEqual(stoppedAt,game.Delivered);
            Assert.AreEqual(stored,game.Loaded);
            Assert.IsFalse(game.AutoShipping);
        }

        static void CheckBindings(List<AtlasProvider.Region> regions,int goodsReferences)
        {
            int ui=0,goods=0;
            var sizes=new HashSet<Vector2Int>();
            foreach(var region in regions)
                if(region.Key.StartsWith("skin/")) ui+=region.References;
                else
                {
                    goods+=region.References;
                    sizes.Add(Vector2Int.RoundToInt(region.Pixels.size));
                }
            Assert.AreEqual(16,sizes.Count);
            Assert.IsTrue(sizes.Contains(new Vector2Int(56,56)));
            Assert.IsTrue(sizes.Contains(new Vector2Int(160,96)));
            Assert.IsTrue(sizes.Contains(new Vector2Int(96,160)));
            Assert.AreEqual(7,regions.FindAll(r=>r.Key.StartsWith("skin/")).Count);
            Assert.Greater(ui,30);
            Assert.AreEqual(goodsReferences,goods);
            Assert.AreEqual(25,regions.Count);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator DispatchAndSweepAllCargo()
        {
            var game=CreateGame();
            var provider=host.GetComponent<AtlasProvider>();
            var regions=new List<AtlasProvider.Region>();
            float deadline=Time.realtimeSinceStartup+20;
            do
            {
                yield return null;
                provider.ReadRegions(regions);
            } while (!game.IsReady && Time.realtimeSinceStartup<deadline);
            Assert.IsTrue(game.IsReady);
            CheckBindings(regions,19);
            Assert.IsNotNull(host.GetComponentInChildren<RawImage>().texture);
            var bins=game.FirstSlot.transform.parent.parent;
            float min=1,max=0;
            var pageSizes=new HashSet<Vector2>();
            for(int i=0;i<16;i++)
            {
                var goods=bins.Find("Bin "+i+"/Goods").GetComponent<Image>();
                Assert.IsTrue(goods.preserveAspect);
                Assert.IsTrue(pageSizes.Add(goods.sprite.rect.size));
                min=Mathf.Min(min,goods.rectTransform.localScale.x);
                max=Mathf.Max(max,goods.rectTransform.localScale.x);
            }
            Assert.AreEqual(.78f,min,.001f);
            Assert.AreEqual(1,max,.001f);
            var ledger=host.transform.Find("Cloud Post/Ledger").GetComponent<Image>();
            Assert.AreEqual(Image.Type.Sliced,ledger.type);
            Assert.AreEqual(Vector4.one*24,ledger.sprite.border);
            Assert.AreEqual(56,ledger.sprite.rect.width);
            Assert.AreSame(game.FirstSlot.sprite.texture,ledger.sprite.texture);
            game.FindItem(2);
            foreach(int i in new[]{2,0,1})
            {
                int id=game.RequestedItem(i);
                Assert.AreEqual(id/16,game.Page);
                Assert.AreEqual(id%16,game.HighlightedSlot);
                while(!game.PageReady && Time.realtimeSinceStartup<deadline) yield return null;
                Assert.IsTrue(game.PageReady);
                yield return null;
                var focus=host.transform.Find("Cloud Post/Ledger/Warehouse/Locator").GetComponent<Image>();
                Assert.AreEqual(Color.white,focus.color);
                Assert.AreEqual(((RectTransform)game.FirstSlot.transform.parent.parent.Find("Bin "+(id%16))).anchoredPosition,focus.rectTransform.anchoredPosition);
#if UNITY_EDITOR
                if(i==2) yield return DrawProof(host,"Dock");
                if(i==0)
                {
                    game.ToggleLanguage();
                    Assert.AreEqual(1,game.Loaded);
                    Assert.IsTrue(game.English);
                    Assert.IsTrue(System.Array.Exists(host.GetComponentsInChildren<Text>(),t=>t.text=="Cloud Post"));
                    yield return DrawProof(host,"English");
                    game.ToggleLanguage();
                }
#endif
                game.Pick(id%16);
            }
            Assert.AreEqual(3,game.Loaded);
            Assert.AreEqual(-1,game.HighlightedSlot);
            provider.ReadRegions(regions);
            CheckBindings(regions,19);
            game.Depart();
            Assert.AreEqual(1,game.Delivered);
            game.ShowPage(110); game.ShowPage(255); game.FindItem(0);
            game.ToggleMap();
            game.StartReplay();
            int peak=0, maxUnique=0, maxRegions=0;
            bool repacked=false;
            while(Time.realtimeSinceStartup<deadline+40)
            {
                yield return null;
                peak=Mathf.Max(peak,game.Flying);
                maxUnique=Mathf.Max(maxUnique,provider.UniqueIcons);
                provider.ReadRegions(regions);
                maxRegions=Mathf.Max(maxRegions,regions.Count);
                if (!repacked && game.TotalLaunched>=1024 && !provider.Manager.IsRepacking)
                {
                    game.Repack();
                    repacked=true;
#if UNITY_EDITOR
                    yield return new WaitForSecondsRealtime(.2f);
                    yield return DrawProof(host,"Atlas");
#endif
                }
                if(game.TotalLaunched>=4160 && game.Flying==0 && regions.Count==25) break;
            }
            Debug.Log($"[CloudPost] sweep={game.TotalLaunched-64}, peak={peak}, maxKeys={maxUnique}, maxRegions={maxRegions}, remaining={regions.Count}, refs={provider.IconReferences}, failures={provider.Failures}, repacked={provider.RepackedRegions}");
            Assert.AreEqual(4160,game.TotalLaunched);
            Assert.Greater(peak,0);
            Assert.LessOrEqual(peak,384);
            Assert.Greater(maxRegions,64);
            Assert.Greater(provider.RepackedRegions,0);
            Assert.AreEqual(0,game.Flying);
            Assert.AreEqual(0,provider.Failures);
            CheckBindings(regions,19);
            Assert.AreEqual(25,provider.UniqueIcons);
            Assert.AreEqual(game.FirstSlot.TargetImage,game.FirstSlot.CurrentImage);
            Assert.AreSame(provider.Manager.runtimeAtlas,game.FirstSlot.sprite.texture);
            Assert.AreSame(provider.Manager.runtimeAtlas,ledger.sprite.texture);
            Assert.AreEqual(Vector4.one*24,ledger.sprite.border);
        }

#if UNITY_EDITOR
        static IEnumerator DrawProof(GameObject owner, string name)
        {
            var canvas=owner.GetComponent<Canvas>();
            var camera=new GameObject("Proof Camera",typeof(Camera)).GetComponent<Camera>();
            var target=new RenderTexture(1280,720,24);
            var image=new Texture2D(1280,720,TextureFormat.RGB24,false);
            var old=RenderTexture.active;
            try
            {
                camera.orthographic=true;
                camera.targetTexture=target;
                camera.clearFlags=CameraClearFlags.SolidColor;
                canvas.renderMode=RenderMode.ScreenSpaceCamera;
                canvas.worldCamera=camera;
                yield return null;
                yield return null;
                RenderTexture.active=target;
                image.ReadPixels(new Rect(0,0,1280,720),0,0);
                System.IO.Directory.CreateDirectory("Logs");
                System.IO.File.WriteAllBytes("Logs/CloudPost"+name+".png",image.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active=old;
                camera.targetTexture=null;
                canvas.worldCamera=null;
                canvas.renderMode=RenderMode.ScreenSpaceOverlay;
                Object.Destroy(camera.gameObject);
                Object.Destroy(target);
                Object.Destroy(image);
            }
        }
#endif
    }
}
