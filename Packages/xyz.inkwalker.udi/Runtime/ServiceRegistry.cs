using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace uDI
{
    /// <summary>
    /// The single global service scope. Services (see <see cref="ServiceBehaviour"/>) register themselves
    /// here and consumers resolve them by type through <see cref="Injector"/>.
    ///
    /// There are no containers or child scopes: this static registry is the only scope.
    /// </summary>
    // Statics are reset manually in ResetStatics, which also works in Unity versions without automatic cleanup.
    [NoAutoStaticsCleanup]
    public static class ServiceRegistry
    {
        static readonly Dictionary<Type, object> services = new();

        // Reset static state when domain reload is disabled (Enter Play Mode Options). Mirrors the
        // pattern used by MusicPlayer.ResetStatics.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => services.Clear();

        /// <summary>
        /// Registers <paramref name="service"/> under its concrete type and every type listed
        /// with <see cref="RegisterAsAttribute"/>.
        /// If a key is already taken by a different instance, the existing registration is kept and a
        /// warning is logged.
        /// </summary>
        public static void Register(object service)
        {
            if (service == null)
            {
                Debug.LogError("[DI] Attempted to register a null service.");
                return;
            }

            var concrete = service.GetType();
            AddKey(concrete, service);

            foreach (RegisterAsAttribute attribute in concrete.GetCustomAttributes(typeof(RegisterAsAttribute), true))
            {
                if (attribute.Type == null || !attribute.Type.IsInstanceOfType(service))
                {
                    Debug.LogError(
                        $"[DI] '{concrete.Name}' cannot be registered as '{attribute.Type?.Name ?? "null"}' " +
                        "because it does not implement or inherit from it.",
                        service as UnityEngine.Object);
                    continue;
                }

                AddKey(attribute.Type, service);
            }
        }

        /// <summary>Removes every registry key that currently maps to <paramref name="service"/>.</summary>
        public static void Unregister(object service)
        {
            if (service == null)
                return;

            // Collect first, then remove, to avoid mutating the dictionary while enumerating.
            List<Type> toRemove = null;
            foreach (var pair in services)
            {
                if (ReferenceEquals(pair.Value, service))
                    (toRemove ??= new List<Type>()).Add(pair.Key);
            }

            if (toRemove == null)
                return;

            foreach (var key in toRemove)
                services.Remove(key);
        }

        /// <summary>Tries to resolve a service registered under <paramref name="type"/>.</summary>
        public static bool TryGet(Type type, out object service)
        {
            if (!services.TryGetValue(type, out service))
                return false;

            // Unity skips OnDestroy on objects that never woke, so a service registered ahead of its Awake
            // can be destroyed without unregistering.
            if (service is UnityEngine.Object unityObject && unityObject == null)
            {
                services.Remove(type);
                service = null;
                return false;
            }

            return true;
        }

        /// <summary>
        /// Resolves a service, throwing if it is not registered. This is the manual escape hatch for
        /// call sites that can handle the failure; attribute injection never throws.
        /// </summary>
        public static T Get<T>() where T : class
        {
            if (TryGet(typeof(T), out var service))
                return (T)service;

            throw new InvalidOperationException(
                $"[DI] No service registered for '{typeof(T).Name}'. Services must be registered before use.");
        }

        /// <summary>True if a service is registered under <paramref name="type"/>. Used by the editor inspector.</summary>
        public static bool IsRegistered(Type type) => TryGet(type, out _);

        static void AddKey(Type key, object service)
        {
            if (TryGet(key, out var existing))
            {
                if (!ReferenceEquals(existing, service))
                {
                    Debug.LogWarning(
                        $"[DI] Service key '{key.Name}' is already registered to " +
                        $"'{existing.GetType().Name}'; keeping it and ignoring '{service.GetType().Name}'.",
                        service as UnityEngine.Object);
                }
                return;
            }

            services[key] = service;
        }
    }
}
