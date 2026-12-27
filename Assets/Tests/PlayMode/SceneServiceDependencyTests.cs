using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace uDI.Demo.Tests
{
    public class SceneServiceDependencyTests
    {
        public sealed class PlainService : ServiceBehaviour { }

        [DefaultExecutionOrder(-6000)]
        public sealed class Destroyer : ServiceBehaviour
        {
            [Inject] public LinkedServiceA Target;

            protected override void OnInjected()
            {
                Target.gameObject.SetActive(false);
                Destroy(Target.gameObject);
            }
        }

        GameObject root;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("Test root");
            root.SetActive(false);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Object.Destroy(root);
            yield return null;
        }

        T AddService<T>(string name = null) where T : ServiceBehaviour
        {
            var child = new GameObject(name ?? typeof(T).Name);
            child.transform.SetParent(root.transform);
            return child.AddComponent<T>();
        }

#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator ServicesInLoadedSceneInjectEachOther()
        {
            const string path = "Assets/Tests/PlayMode/LinkedServices.unity";
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                path, new LoadSceneParameters(LoadSceneMode.Additive));
            yield return null;

            var a = ServiceRegistry.Get<LinkedServiceA>();
            var b = ServiceRegistry.Get<LinkedServiceB>();
            Assert.That(a.transform.root, Is.Not.SameAs(b.transform.root));
            Assert.That(a.Other, Is.SameAs(b));
            Assert.That(b.Other, Is.SameAs(a));

            yield return SceneManager.UnloadSceneAsync(SceneManager.GetSceneByPath(path));
            Assert.That(ServiceRegistry.IsRegistered(typeof(LinkedServiceA)), Is.False);
            Assert.That(ServiceRegistry.IsRegistered(typeof(LinkedServiceB)), Is.False);
        }
#endif

        [Test]
        public void ServicesActivatedTogetherInjectEachOtherAndSkipInactiveOnes()
        {
            var a = AddService<LinkedServiceA>();
            var b = AddService<LinkedServiceB>();
            var inactive = AddService<PlainService>();
            inactive.gameObject.SetActive(false);

            root.SetActive(true);

            Assert.That(a.Other, Is.SameAs(b));
            Assert.That(b.Other, Is.SameAs(a));
            Assert.That(ServiceRegistry.IsRegistered(typeof(PlainService)), Is.False);

            inactive.gameObject.SetActive(true);
            Assert.That(ServiceRegistry.Get<PlainService>(), Is.SameAs(inactive));
        }

        [UnityTest]
        public IEnumerator DuplicatesActivatedTogetherKeepOneInstance()
        {
            AddService<PlainService>("Copy");
            AddService<PlainService>("Copy");
            LogAssert.Expect(LogType.Warning, "[DI] Duplicate service PlainService, destroying 'Copy'.");

            root.SetActive(true);
            yield return null;

            var remaining = root.GetComponentsInChildren<PlainService>();
            Assert.That(remaining, Has.Length.EqualTo(1));
            Assert.That(ServiceRegistry.Get<PlainService>(), Is.SameAs(remaining[0]));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator ServiceDestroyedBeforeItsAwakeIsNoLongerResolved()
        {
            // Unity does not call OnDestroy on an object that never woke, so the service cannot unregister itself.
            var a = AddService<LinkedServiceA>();
            var destroyer = AddService<Destroyer>();

            root.SetActive(true);
            Assert.That(ReferenceEquals(destroyer.Target, a));
            Assert.That(a.IsInjected, Is.False);
            yield return null;

            Assert.That(ServiceRegistry.IsRegistered(typeof(LinkedServiceA)), Is.False);
        }
    }
}
