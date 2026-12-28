using System.Collections.Generic;
using CK.UIAssetProxy.Runtime;
using NUnit.Framework;

namespace CK.UIAssetProxy.Tests.Editor
{
    public class BindingTests : IAssetProvider
    {
        readonly List<AssetTicket> requests = new List<AssetTicket>();
        int released;
        object displayed;
        AssetBinding binding;
        IAssetProvider previous;
        bool synchronous;

        [SetUp]
        public void Setup()
        {
            previous = UIAssets.Provider;
            UIAssets.Provider = this;
            requests.Clear();
            released = 0;
            synchronous = false;
            binding = new AssetBinding(AssetKind.Sprite, o => displayed = o);
        }

        [TearDown]
        public void Cleanup()
        {
            binding.Dispose();
            UIAssets.Provider = previous;
            Assert.AreEqual(requests.Count, released);
        }

        public void Acquire(AssetTicket ticket)
        {
            requests.Add(ticket);
            ticket.OnRelease(() => released++);
            if (synchronous) ticket.Publish(ticket.Key);
        }

        [Test] public void CurrentSurvivesSupersessionAndRepack()
        {
            binding.Set("A"); requests[0].Publish("a1");
            binding.Set("B"); binding.Set("B");
            Assert.AreEqual(2, requests.Count);
            requests[0].Publish("a2");
            Assert.AreEqual("a2", displayed);
            Assert.AreEqual("B", binding.Loading);
            Assert.AreEqual("A", binding.Current);
            binding.Set("A");
            requests[1].Publish("late");
            Assert.AreEqual("a2", displayed);
            Assert.IsNull(binding.Loading);
            Assert.AreEqual(1, released);
        }

        [Test] public void FailedRetryAndOldGenerationDoNotStealTheView()
        {
            binding.Set("A"); binding.Set("B"); binding.Set("A");
            requests[0].Publish("late");
            Assert.IsNull(binding.Current);
            requests[2].Publish(null);
            Assert.IsTrue(binding.Failed);
            synchronous = true;
            binding.Set("A"); binding.Set("B");
            Assert.AreEqual("B", displayed);
            Assert.IsNull(binding.Loading);
            binding.Set(null);
            Assert.IsNull(displayed);
            Assert.AreEqual(5, released); // A, B, failed A, retried A, B.
        }

        [Test] public void ProviderMayArriveAfterTheView()
        {
            UIAssets.Provider = null;
            binding.Set("A");
            synchronous = true;
            UIAssets.Provider = this;
            Assert.AreEqual("A", binding.Current);
            UIAssets.Provider = null;
            Assert.IsNull(displayed);
            Assert.AreEqual(1, released);
        }
    }
}
