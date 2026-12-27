using UnityEngine;

namespace uDI
{
    /// <summary>
    /// Base class for any script that wants automatic dependency injection. Mark fields with
    /// an <see cref="InjectionAttribute"/> and they are resolved in Awake.
    /// </summary>
    public abstract class InjectableBehaviour : MonoBehaviour
    {
        bool injected;

        /// <summary>True once injection has run. Read by the editor inspector in play mode.</summary>
        public bool IsInjected => injected;

        protected virtual void Awake()
        {
            // Injection may already have been triggered manually while the object was inactive.
            if (!injected)
                Injector.Inject(this);
        }

        /// <summary>Called by <see cref="Injector"/> after it has filled this script's fields.</summary>
        internal void NotifyInjected()
        {
            injected = true;
            OnInjected();
        }

        /// <summary>
        /// Called right after this script's dependencies have been injected. Override to run setup that
        /// needs them. May run before Awake if injection was triggered manually, and runs again each time
        /// the script is reinjected with <see cref="Injector.Inject(InjectableBehaviour)"/>.
        /// </summary>
        protected virtual void OnInjected() { }
    }
}
