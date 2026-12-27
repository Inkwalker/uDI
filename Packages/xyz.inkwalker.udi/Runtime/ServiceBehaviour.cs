using UnityEngine;

namespace uDI
{
    /// <summary>
    /// Base class for services in the global scope. A service registers itself with
    /// <see cref="ServiceRegistry"/> and can also inject its own dependencies (including other services).
    /// </summary>
    [DefaultExecutionOrder(-5000)]
    public abstract class ServiceBehaviour : InjectableBehaviour
    {
        bool registered;

        protected override void Awake()
        {
            // A scene-placed copy of an already-registered service destroys itself so the original wins.
            if (ServiceRegistry.TryGet(GetType(), out var existing) && !ReferenceEquals(existing, this))
            {
                Debug.LogWarning($"[DI] Duplicate service {GetType().Name}, destroying '{name}'.", this);
                Destroy(gameObject);
                return;
            }

            // Register everything that is waking together with this service before injecting any of it, so
            // that services can depend on each other regardless of the order Unity wakes them in.
            if (!registered)
                SceneServiceRegistrar.RegisterWakingWith(this);

            EnsureRegistered();
            base.Awake();
        }

        /// <summary>
        /// Registers this service if it has not been registered yet. Called by <see cref="ServiceBootstrap"/>
        /// for persistent services and by <see cref="SceneServiceRegistrar"/> for scene services. Idempotent.
        /// </summary>
        public void EnsureRegistered()
        {
            if (registered)
                return;

            registered = true;
            ServiceRegistry.Register(this);
        }

        protected virtual void OnDestroy()
        {
            if (registered)
                ServiceRegistry.Unregister(this);
        }
    }
}
