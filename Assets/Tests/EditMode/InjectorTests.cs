using System.Collections.Generic;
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
        [RegisterAs(typeof(IService))]
        sealed class Service : IService { }

        public abstract class ConsumerBase : MonoBehaviour
        {
            [Inject] IService service = null;
            public IService Service => service;
        }

        public sealed class Consumer : ConsumerBase
        {
            [InjectSelf] public Transform Self;
            [InjectParent(IncludeInactive = true)] public BoxCollider Parent;
            [InjectChild(IncludeInactive = true)] public SphereCollider Child;
            [InjectSelf(Optional = true)] public Rigidbody Optional;
            public Transform Unmarked;
        }

        public sealed class CollectionConsumer : InjectableBehaviour
        {
            [InjectSelf] public Collider[] Self;
            [InjectSelf] public List<Collider> SelfList;
            [InjectParent(IncludeInactive = true)] public Collider[] Parents;
            [InjectParent(IncludeInactive = true)] public List<Collider> ParentList;
            [InjectChild(IncludeInactive = true)] public Collider[] Children;
            [InjectChild(IncludeInactive = true)] public List<Collider> ChildList;
        }

        public sealed class CallbackConsumer : InjectableBehaviour
        {
            [InjectParent(IncludeInactive = true)] public BoxCollider Parent;
            public int InjectedCount;
            public BoxCollider ParentInCallback;

            protected override void OnInjected()
            {
                InjectedCount++;
                ParentInCallback = Parent;
            }
        }

        public sealed class ActiveOnlyConsumer : MonoBehaviour
        {
            [InjectParent(Optional = true)] public BoxCollider Parent;
            [InjectParent(Optional = true)] public Collider[] Parents;
            [InjectChild(Optional = true)] public SphereCollider Child;
            [InjectChild(Optional = true)] public List<Collider> Children;
        }

        public sealed class EmptyConsumer : MonoBehaviour
        {
            [InjectSelf] public Rigidbody[] Required;
            [InjectChild(Optional = true)] public List<Rigidbody> Optional;
        }

        public sealed class MissingConsumer : MonoBehaviour
        {
            [InjectSelf] public Rigidbody RequiredSelf;
            [InjectSelf(Optional = true)] public Rigidbody OptionalSelf;
            [InjectChild] public Rigidbody RequiredChild;
            [InjectChild(Optional = true)] public Rigidbody OptionalChild;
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
        public void ExcludesInactiveRelativesByDefaultUntilTheyBecomeActive()
        {
            var target = consumer.gameObject.AddComponent<ActiveOnlyConsumer>();
            Injector.Inject(target);

            Assert.That(target.Parent, Is.Null);
            Assert.That(target.Parents, Is.Empty);
            Assert.That(target.Child, Is.Null);
            Assert.That(target.Children, Is.Empty);

            root.SetActive(true);
            child.gameObject.SetActive(false);
            Injector.Inject(target);

            Assert.That(target.Child, Is.Null);
            Assert.That(target.Children, Is.Empty);

            child.gameObject.SetActive(true);
            Injector.Inject(target);

            Assert.That(target.Parent, Is.SameAs(parent));
            Assert.That(target.Parents, Is.EqualTo(new[] { parent }));
            Assert.That(target.Child, Is.SameAs(child));
            Assert.That(target.Children, Is.EqualTo(new[] { child }));
        }

        [Test]
        public void InjectingSingleBehaviourReinjectsAndInvokesCallbackOnlyOnThatScript()
        {
            var target = consumer.gameObject.AddComponent<CallbackConsumer>();
            var sibling = consumer.gameObject.AddComponent<CallbackConsumer>();

            Injector.Inject(target);

            Assert.That(target.IsInjected, Is.True);
            Assert.That(target.InjectedCount, Is.EqualTo(1));
            Assert.That(target.ParentInCallback, Is.SameAs(parent));
            Assert.That(sibling.IsInjected, Is.False);

            // The GameObject overload injects the sibling but skips the script that is already injected.
            Injector.Inject(target.gameObject);
            Assert.That(target.InjectedCount, Is.EqualTo(1));
            Assert.That(sibling.InjectedCount, Is.EqualTo(1));

            var newParent = new GameObject("New parent").AddComponent<BoxCollider>();
            newParent.transform.SetParent(root.transform);
            target.transform.SetParent(newParent.transform);
            Injector.Inject(target);

            Assert.That(target.InjectedCount, Is.EqualTo(2));
            Assert.That(target.ParentInCallback, Is.SameAs(newParent));
            Assert.That(sibling.InjectedCount, Is.EqualTo(1));
        }

        [Test]
        public void RelativeCollectionsIncludeAllMatchesInScopeOnInactiveObjects()
        {
            var target = consumer.gameObject;
            var first = target.AddComponent<BoxCollider>();
            var second = target.AddComponent<SphereCollider>();
            var collections = target.AddComponent<CollectionConsumer>();

            Injector.Inject(collections);

            Assert.That(collections.Self, Is.EqualTo(new Collider[] { first, second }));
            Assert.That(collections.SelfList, Is.EqualTo(collections.Self));
            Assert.That(collections.Parents, Is.EqualTo(new Collider[] { first, second, parent }));
            Assert.That(collections.ParentList, Is.EqualTo(collections.Parents));
            Assert.That(collections.Children, Is.EqualTo(new Collider[] { first, second, child }));
            Assert.That(collections.ChildList, Is.EqualTo(collections.Children));
        }

        [Test]
        public void NoMatchesAssignsEmptyCollectionsAndOnlyReportsRequiredFields()
        {
            var empty = consumer.gameObject.AddComponent<EmptyConsumer>();
            LogAssert.Expect(LogType.Error, new Regex("Missing required dependency 'Required'"));
            Injector.Inject(empty);

            Assert.That(empty.Required, Is.Empty);
            Assert.That(empty.Optional, Is.Empty);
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

        [TestCase(false)]
        [TestCase(true)]
        public void MissingComponentsReportOnlyRequiredFieldsAndStayNull(bool active)
        {
            var target = consumer.gameObject.AddComponent<MissingConsumer>();
            root.SetActive(active);

            LogAssert.Expect(LogType.Error, new Regex("Missing required dependency 'RequiredSelf'"));
            LogAssert.Expect(LogType.Error, new Regex("Missing required dependency 'RequiredChild'"));
            Injector.Inject(target);

            // In the Editor, GetComponent returns a placeholder that only Unity's == treats as null.
            Assert.That(ReferenceEquals(target.RequiredSelf, null));
            Assert.That(ReferenceEquals(target.OptionalSelf, null));
            Assert.That(ReferenceEquals(target.RequiredChild, null));
            Assert.That(ReferenceEquals(target.OptionalChild, null));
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
