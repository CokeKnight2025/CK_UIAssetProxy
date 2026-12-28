using System.Collections;
using System.Collections.Generic;
using CK.UIAssetProxy.Atlas;
using CK.UIAssetProxy.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace CK.CloudPost.Tests
{
    public class ViewTests : IAssetProvider
    {
        readonly List<AssetTicket> tickets = new List<AssetTicket>();
        GameObject root;
        public void Acquire(AssetTicket ticket) => tickets.Add(ticket);

        [SetUp] public void Setup()
        {
            tickets.Clear();
            root = new GameObject("Test");
        }

        [TearDown] public void Cleanup()
        {
            Object.DestroyImmediate(root);
            UIAssets.Provider = null;
        }

        T View<T>() where T : Graphic
        {
            var go = new GameObject(typeof(T).Name, typeof(RectTransform));
            go.transform.SetParent(root.transform);
            return go.AddComponent<T>();
        }

        [Test] public void CloneMidFlight()
        {
            UIAssets.Provider = this;
            var image = View<Image>();
            var raw = View<RawImage>();
            var sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0,0,1,1), Vector2.zero);
            try
            {
                image.TargetImage = "A";
                tickets[0].Publish(sprite);
                raw.TargetTexture = "cover";
                tickets[1].Publish(Texture2D.whiteTexture);
                image.TargetImage = "B";
                raw.TargetTexture = "next";
                var inactive = new GameObject("Copies");
                inactive.transform.SetParent(root.transform);
                inactive.SetActive(false);
                var clone = Object.Instantiate(image, inactive.transform);
                var other = Object.Instantiate(raw, inactive.transform);
                Assert.AreEqual("B", clone.TargetImage);
                Assert.AreEqual("next", other.TargetTexture);
                Assert.IsNull(clone.LoadingImage);
                Assert.IsNull(clone.CurrentImage);
                Assert.IsNull(clone.sprite);
                Assert.IsNull(other.LoadingTexture);
                Assert.IsNull(other.CurrentTexture);
                Assert.IsNull(other.texture);
                Assert.IsNull(typeof(Image).GetProperty("sprite").GetSetMethod());
                Assert.IsNull(typeof(RawImage).GetProperty("texture").GetSetMethod());
#if UNITY_EDITOR
                var imageData = new UnityEditor.SerializedObject(image);
                var rawData = new UnityEditor.SerializedObject(raw);
                Assert.IsNull(imageData.FindProperty("m_Sprite"));
                Assert.IsNull(rawData.FindProperty("m_Texture"));
                Assert.AreEqual("B", imageData.FindProperty("m_TargetImage").stringValue);
                Assert.AreEqual("next", rawData.FindProperty("m_TargetTexture").stringValue);
                Assert.AreEqual("post01/item0064", AssetPreviewKey.Resolve(
                    AssetPreviewKey.Load<Sprite>("post01/item0064")));
                Assert.AreEqual("CloudPost/Backdrop/harbor", AssetPreviewKey.Resolve(
                    AssetPreviewKey.Load<Texture>("CloudPost/Backdrop/harbor")));
#endif
                inactive.SetActive(true);
                Assert.AreEqual(6, tickets.Count);
                Assert.AreEqual("B", clone.LoadingImage);
                Assert.AreEqual("next", other.LoadingTexture);
                image.TargetImage = null;
                raw.TargetTexture = null;
                tickets[2].Publish(sprite);
                tickets[3].Publish(Texture2D.whiteTexture);
                Assert.IsNull(image.sprite);
                Assert.IsNull(raw.texture);
                Assert.IsFalse(tickets[4].IsDisposed);
                Assert.IsFalse(tickets[5].IsDisposed);
            }
            finally { Object.DestroyImmediate(sprite); }
        }

        [UnityTest] public IEnumerator SharedIconAndRealRepack()
        {
            var provider = root.AddComponent<AtlasProvider>();
            var a = View<Image>(); var b = View<Image>();
            var raw = View<RawImage>();
            a.TargetImage = b.TargetImage = "post01/item0064";
            raw.TargetTexture = "CloudPost/Backdrop/harbor";
            float end = Time.realtimeSinceStartup + 15;
            while ((!a.sprite || !raw.texture) && Time.realtimeSinceStartup < end) yield return null;
            Assert.IsTrue(raw.texture);
            Assert.IsTrue(a.sprite);
            Assert.AreSame(a.sprite, b.sprite);
            Assert.AreEqual(2, provider.IconReferences);
            var sprite = a.sprite;
            provider.Manager.RepackImmediate();
            Assert.AreNotSame(sprite, a.sprite);
            Assert.AreSame(a.sprite, b.sprite);
            Assert.AreSame(provider.Manager.runtimeAtlas, a.sprite.texture);
            a.gameObject.SetActive(false);
            Assert.AreEqual(1, provider.IconReferences);
            Assert.IsTrue(b.sprite);
            b.TargetImage = null;
            raw.TargetTexture = null;
            Assert.AreEqual(0, provider.UniqueIcons);
            Assert.AreEqual(0, provider.TextureCount);
            Assert.AreEqual(0, provider.Manager.GetActualUsagePercentage());
        }
    }
}
