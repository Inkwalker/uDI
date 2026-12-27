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

        protected virtual void Awake() => EnsureInjected();

        /// <summary>
        /// Runs injection if it has not run yet. Idempotent, so calling it manually (e.g. via
        /// <see cref="Injector.Inject(GameObject)"/> for an inactive instance) and the later natural Awake
        /// compose safely.
        /// </summary>
        public void EnsureInjected()
        {
            if (injected)
                return;

            injected = true;
            Injector.Inject(this);
            OnInjected();
        }

        /// <summary>
        /// Called once, right after this script's dependencies have been injected. Override to run
        /// setup that needs them. May run before Awake if injection was triggered manually.
        /// </summary>
        protected virtual void OnInjected() { }
    }
}
