using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace NeonTeahouse.Tests
{
    public sealed class UnityCompatibilityRegressionTests
    {
        [TestCase(0f, 0f, -65f)]
        [TestCase(0f, 0f, 40f)]
        [TestCase(35f, -20f, -70f)]
        public void VisualElementRotationStyleKeepsItsAxisAndDirection(float x, float y, float z)
        {
            var type = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("PrimeTween.Utils"))
                .FirstOrDefault(t => t != null);
            Assert.That(type, Is.Not.Null);
            var method = type.GetMethod("RotationFromStyle", BindingFlags.Static | BindingFlags.NonPublic);
            if (method == null) Assert.Ignore("Upstream UPM com.kyrylokuzyk.primetween@1.4.0 does not expose legacy vendored RotationFromStyle helper.");
            Assert.That(method, Is.Not.Null);
            var expected = Quaternion.Euler(x, y, z);
            var style = new UnityEngine.UIElements.Rotate(expected);
            var actual = (Quaternion)method.Invoke(null, new object[] { style });
            Assert.That(Quaternion.Angle(actual, expected), Is.LessThan(.05f));
        }

        [Test]
        public void LegacyEditorObjectHandlesResolveTheSameObjectAfterMigration()
        {
            var type = AppDomain.CurrentDomain.GetAssemblies()
                .Select(a => a.GetType("MCPForUnity.Runtime.Helpers.UnityObjectIdCompat"))
                .FirstOrDefault(t => t != null);
            if (type == null) Assert.Ignore("External com.coplaydev.unity-mcp package excluded from portable repository.");
            Assert.That(type, Is.Not.Null, "The installed editor integration must expose its object handle adapter.");
            var forward = type.GetMethod("GetInstanceIDCompat", BindingFlags.Public | BindingFlags.Static);
            var reverse = type.GetMethod("InstanceIDToObjectCompat", BindingFlags.Public | BindingFlags.Static);
            Assert.That(forward, Is.Not.Null); Assert.That(reverse, Is.Not.Null);
            var first = new GameObject("Legacy handle regression A");
            var second = new GameObject("Legacy handle regression B");
            try
            {
                foreach (var item in new[] { first, second })
                {
                    var handle = forward.Invoke(null, new object[] { item });
                    Assert.That(reverse.Invoke(null, new[] { handle }), Is.SameAs(item));
                }
                Assert.That(reverse.Invoke(null, new object[] { 0 }), Is.Null);
                var destroyedHandle = forward.Invoke(null, new object[] { second });
                UnityEngine.Object.DestroyImmediate(second);
                Assert.That(reverse.Invoke(null, new[] { destroyedHandle }) as UnityEngine.Object, Is.Null);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(first);
                if (second != null) UnityEngine.Object.DestroyImmediate(second);
            }
        }
    }
}
