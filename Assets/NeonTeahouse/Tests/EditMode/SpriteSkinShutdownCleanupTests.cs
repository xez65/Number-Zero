using System;
using System.Reflection;
using NeonTeahouse.UI;
using NUnit.Framework;
using UnityEngine;

namespace NeonTeahouse.Tests
{
    public sealed class SpriteSkinShutdownCleanupTests
    {
        [Test]
        public void PackageFallbackIsExplicitlyReleasedEvenWhenNoSpriteSkinManagerWasCreated()
        {
            var system = Type.GetType("UnityEngine.U2D.Animation.GpuDeformationSystem, Unity.2D.Animation.Runtime");
            Assert.That(system, Is.Not.Null);
            var create = system.GetMethod("CreateFallbackBuffer", BindingFlags.Static | BindingFlags.NonPublic);
            var field = system.GetField("s_FallbackBuffer", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(create, Is.Not.Null); Assert.That(field, Is.Not.Null);
            create.Invoke(null, null);
            var buffer = field.GetValue(null) as ComputeBuffer;
            Assert.That(buffer, Is.Not.Null);
            try
            {
                Assert.That(buffer.IsValid(), Is.True);
                SpriteSkinShutdownCleanup.ReleaseFallbackBuffer();
                Assert.That(field.GetValue(null), Is.Null);
                Assert.That(buffer.IsValid(), Is.False);
                SpriteSkinShutdownCleanup.ReleaseFallbackBuffer();
                Assert.That(field.GetValue(null), Is.Null);
            }
            finally { SpriteSkinShutdownCleanup.ReleaseFallbackBuffer(); }
        }
    }
}
