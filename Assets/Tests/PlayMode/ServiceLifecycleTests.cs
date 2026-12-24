using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace uDI.Demo.Tests
{
    public class ServiceLifecycleTests
    {
        public sealed class SceneService : ServiceBehaviour
        {
            [InjectSelf] public Transform Self;
        }

        public sealed class Client : InjectableBehaviour
        {
            [Inject] public SceneService Service;
        }

        GameObject root;

        [SetUp]
        public void SetUp() => root = new GameObject("Test root");

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Object.Destroy(root);
            yield return null;
        }

        GameObject CreateChild(string name)
        {
            var child = new GameObject(name);
            child.transform.SetParent(root.transform);
            return child;
        }

        [Test]
        public void BootstrapRegistersLiveInstanceOfDemoPrefab()
        {
            var prefab = Resources.Load<GameObject>("Services/Global Service");
            Assert.That(prefab, Is.Not.Null);
            var template = prefab.GetComponent<ServiceBehaviour>();
            Assert.That(ServiceRegistry.TryGet(template.GetType(), out var registered), Is.True);
            var instance = (ServiceBehaviour)registered;
            Assert.That(instance, Is.Not.SameAs(template));
            Assert.That(instance.isActiveAndEnabled, Is.True);
            Assert.That(instance.IsInjected, Is.True);
        }

        [UnityTest]
        public IEnumerator AwakeRegistersAndInjectsThenDestructionUnregisters()
        {
            var service = CreateChild("Service").AddComponent<SceneService>();
            var client = root.AddComponent<Client>();
            Assert.That(service.Self, Is.SameAs(service.transform));
            Assert.That(client.Service, Is.SameAs(service));

            Object.Destroy(service.gameObject);
            yield return null;
            Assert.That(ServiceRegistry.IsRegistered(typeof(SceneService)), Is.False);
        }

        [UnityTest]
        public IEnumerator DuplicateDestroysItsOwnObjectAndOriginalRemainsRegistered()
        {
            var original = root.AddComponent<SceneService>();
            var duplicate = CreateChild("Duplicate");
            LogAssert.Expect(LogType.Warning, "[DI] Duplicate service SceneService, destroying 'Duplicate'.");
            duplicate.AddComponent<SceneService>();
            yield return null;

            Assert.That(duplicate == null, Is.True);
            Assert.That(ServiceRegistry.Get<SceneService>(), Is.SameAs(original));
        }

        [Test]
        public void ManualInjectionReachesInactiveChildrenAndAwakeDoesNotReinject()
        {
            var service = root.AddComponent<SceneService>();
            var group = CreateChild("Inactive group");
            group.SetActive(false);
            var child = CreateChild("Client");
            child.transform.SetParent(group.transform);
            var client = child.AddComponent<Client>();
            Assert.That(client.IsInjected, Is.False);

            Injector.Inject(group);
            Assert.That(client.Service, Is.SameAs(service));
            Assert.That(client.IsInjected, Is.True);

            client.Service = null;
            Injector.Inject(group);
            group.SetActive(true);
            Assert.That(client.Service, Is.Null);
        }
    }
}
