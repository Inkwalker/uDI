using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace uDI.Demo.Tests
{
    public class InjectorTests
    {
        public interface IService { }
        sealed class Service : IService { }

        public abstract class ConsumerBase : MonoBehaviour
        {
            [Inject] IService service = null;
            public IService Service => service;
        }

        public sealed class Consumer : ConsumerBase
        {
            [InjectSelf] public Transform Self;
            [InjectParent] public BoxCollider Parent;
            [InjectChildren] public SphereCollider Child;
            [InjectSelf(Optional = true)] public Rigidbody Optional;
            public Transform Unmarked;
        }

        readonly Service service = new();
        GameObject root;
        Consumer consumer;
        BoxCollider parent;
        SphereCollider child;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("Root");
            root.SetActive(false);
            parent = root.AddComponent<BoxCollider>();
            var target = new GameObject("Target");
            target.transform.SetParent(root.transform);
            consumer = target.AddComponent<Consumer>();
            var descendant = new GameObject("Child");
            descendant.transform.SetParent(target.transform);
            child = descendant.AddComponent<SphereCollider>();
        }

        [TearDown]
        public void TearDown()
        {
            ServiceRegistry.Unregister(service);
            Object.DestroyImmediate(root);
        }

        [Test]
        public void InjectsInheritedPrivateFieldAndSearchesInactiveHierarchy()
        {
            ServiceRegistry.Register(service);
            Injector.Inject(consumer);

            Assert.That(consumer.Service, Is.SameAs(service));
            Assert.That(consumer.Self, Is.SameAs(consumer.transform));
            Assert.That(consumer.Parent, Is.SameAs(parent));
            Assert.That(consumer.Child, Is.SameAs(child));
            Assert.That(consumer.Optional, Is.Null);
            Assert.That(consumer.Unmarked, Is.Null);
        }

        [Test]
        public void MissingRequiredServiceReportsFieldAndTarget()
        {
            LogAssert.Expect(LogType.Error, new Regex(
                @"Missing required dependency 'service' \(IService, Global\).*'Consumer'.*GameObject 'Target'"));
            Injector.Inject(consumer);

            Assert.That(consumer.Service, Is.Null);
            Assert.That(consumer.Self, Is.SameAs(consumer.transform));
        }

        [Test]
        public void InspectionResolvesWithoutAssigningFields()
        {
            ServiceRegistry.Register(service);
            var points = Injector.GetInjectionPoints(typeof(Consumer));
            var global = points.Single(point => point.IsGlobal);
            var optional = points.Single(point => point.Optional);

            Assert.That(global.Resolve(consumer), Is.SameAs(service));
            Assert.That(consumer.Service, Is.Null);
            Assert.That(optional.Field.Name, Is.EqualTo(nameof(Consumer.Optional)));
            Assert.That(optional.Source, Is.EqualTo("Self"));
            Assert.That(points, Has.Length.EqualTo(5));
        }
    }
}
