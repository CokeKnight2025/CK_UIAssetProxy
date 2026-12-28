using System.Linq;
using NUnit.Framework;
using UnityEditor.Compilation;

namespace CK.UIAssetProxy.Tests.Editor
{
    public class PackageLayoutTests
    {
        [Test]
        public void PlayerIncludesRuntimeWithoutEditorOrToolDependencies()
        {
            var assemblies = CompilationPipeline.GetAssemblies(AssembliesType.Player);
            var runtime = assemblies.Single(a => a.name == "CK.UIAssetProxy.Runtime");
            Assert.That(assemblies.Any(a => a.name == "CK.UIAssetProxy.Editor"), Is.False);
            // Unity can supply uGUI as a compiler reference even if no code uses it.
            var loaded = System.AppDomain.CurrentDomain.GetAssemblies()
                .Single(a => a.GetName().Name == runtime.name);
            var used = loaded.GetReferencedAssemblies().Select(a => a.Name).ToArray();
            Assert.That(used, Has.None.EqualTo("UnityEngine.UI"));
            Assert.That(used.Any(name =>
                name.StartsWith("UnitySkills.") || name.StartsWith("MCPForUnity.")), Is.False);
        }
    }
}
