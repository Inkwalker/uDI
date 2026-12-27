using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace uDI
{
    /// <summary>
    /// Registers scene services that wake together before any of them is injected, so that they can depend
    /// on each other. The scene counterpart of <see cref="ServiceBootstrap"/>.
    /// </summary>
    // The static lists are scratch buffers that every scan overwrites, so they never need a reset.
    [NoAutoStaticsCleanup]
    internal static class SceneServiceRegistrar
    {
        // Reused by every scan so that it does not allocate per root object.
        static readonly List<GameObject> roots = new();
        static readonly List<ServiceBehaviour> found = new();
        static readonly List<ServiceBehaviour> waking = new();

        /// <summary>
        /// Registers every active service that is waking together with <paramref name="service"/>. Services
        /// with several waking copies are skipped and must register themselves in Awake.
        /// </summary>
        public static void RegisterWakingWith(ServiceBehaviour service)
        {
            waking.Clear();
            var scene = service.gameObject.scene;
            if (IsWaking(scene))
            {
                scene.GetRootGameObjects(roots);
                foreach (var root in roots)
                    CollectActiveServices(root);
                roots.Clear();
            }
            else
            {
                // The scene is already running, so only this hierarchy can be waking: it was instantiated
                // or activated. This avoids rescanning the whole scene.
                CollectActiveServices(service.transform.root.gameObject);
            }

            // Unity does not guarantee the order of root objects. Sorting keeps [RegisterAs] conflicts
            // resolving the same way on every load, and puts duplicates next to each other.
            waking.Sort((a, b) => string.CompareOrdinal(a.GetType().FullName, b.GetType().FullName));
            for (int i = 0; i < waking.Count; i++)
            {
                var type = waking[i].GetType();
                var duplicated = (i > 0 && waking[i - 1].GetType() == type) ||
                                 (i + 1 < waking.Count && waking[i + 1].GetType() == type);

                // Leave duplicates to Awake, where the first one to wake wins and the others are destroyed.
                if (!duplicated && !ServiceRegistry.IsRegistered(type))
                    waking[i].EnsureRegistered();
            }

            waking.Clear();
        }

        static void CollectActiveServices(GameObject root)
        {
            if (!root.activeSelf)
                return;

            root.GetComponentsInChildren(false, found);
            waking.AddRange(found);
            found.Clear();
        }

        // Unity marks a scene as loaded only after its objects have woken.
        static bool IsWaking(Scene scene)
        {
#if UNITY_EDITOR
            // With scene reload disabled, entering play mode wakes a scene that is already marked as loaded.
            if (UnityEditor.EditorSettings.enterPlayModeOptionsEnabled &&
                (UnityEditor.EditorSettings.enterPlayModeOptions & UnityEditor.EnterPlayModeOptions.DisableSceneReload) != 0)
                return true;
#endif
            return !scene.isLoaded;
        }
    }
}
