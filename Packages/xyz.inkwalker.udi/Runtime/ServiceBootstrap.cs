using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace uDI
{
    /// <summary>
    /// Instantiates and registers every persistent service prefab found under
    /// <c>Assets/Resources/Services/</c> before any scene loads. Inactive services are instantiated but
    /// not registered; they register themselves in Awake if activated later.
    /// </summary>
    // Statics are reset manually in ResetStatics, which also works in Unity versions without automatic cleanup.
    [NoAutoStaticsCleanup]
    internal static class ServiceBootstrap
    {
        /// <summary>Folder under a Resources directory that holds persistent service prefabs.</summary>
        public const string ResourceFolder = "Services";

        static bool initialized;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => initialized = false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Init()
        {
            if (initialized)
                return;
            initialized = true;

            var root = new GameObject("[Services]");
            Object.DontDestroyOnLoad(root);

            // Phase A: instantiate inactive so no service Awakes before all are registered.
            root.SetActive(false);
            var prefabs = Resources.LoadAll<GameObject>(ResourceFolder);
            foreach (var prefab in prefabs)
                Object.Instantiate(prefab, root.transform);

            // Phase B: register every service that will Awake in phase C. Registering an inactive one
            // would let consumers resolve it uninitialized.
            var services = root.GetComponentsInChildren<ServiceBehaviour>(true);
            foreach (var service in services)
            {
                if (IsActiveUnder(service.transform, root.transform))
                {
                    service.EnsureRegistered();
                    continue;
                }

                Debug.LogWarning(
                    $"[DI] Service '{service.GetType().Name}' on '{service.name}' is inactive and was not " +
                    "registered. It will register when its GameObject is activated.",
                    service);
            }

            // Phase C: activate — Awake runs, dependencies inject.
            root.SetActive(true);
        }

        // activeInHierarchy is always false here because the root itself is still inactive.
        static bool IsActiveUnder(Transform transform, Transform root)
        {
            for (var t = transform; t != root; t = t.parent)
            {
                if (!t.gameObject.activeSelf)
                    return false;
            }

            return true;
        }
    }
}
