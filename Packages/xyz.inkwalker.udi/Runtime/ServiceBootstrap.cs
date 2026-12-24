using UnityEngine;

namespace uDI
{
    /// <summary>
    /// Instantiates and registers every persistent service prefab found under
    /// <c>Assets/Resources/Services/</c> before any scene loads.
    /// </summary>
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

            // Phase B: register everything.
            var services = root.GetComponentsInChildren<ServiceBehaviour>(true);
            foreach (var service in services)
                service.EnsureRegistered();

            // Phase C: activate — Awake runs, dependencies inject.
            root.SetActive(true);
        }
    }
}
