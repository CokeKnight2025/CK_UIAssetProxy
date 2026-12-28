using NUnit.Framework;
using UnityEngine;

namespace CK.UIAssetProxy.Tests.PlayMode
{
    public class AssetBundleEnvironmentTests
    {
        [Test]
        public void AssetBundleModuleIsAvailable()
        {
            Assert.That(AssetBundle.GetAllLoadedAssetBundles(), Is.Not.Null);
        }
    }
}
