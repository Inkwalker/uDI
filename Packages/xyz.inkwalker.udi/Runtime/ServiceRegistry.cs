using System;
using System.Collections.Generic;
using UnityEngine;

namespace uDI
{
    /// <summary>
    /// The single global service scope. Services (see <see cref="ServiceBehaviour"/>) register themselves
    /// here and consumers resolve them by type through <see cref="Injector"/>.
    ///
    /// There are no containers or child scopes: this static registry is the only scope.
    /// </summary>
    public static class ServiceRegistry
    {
        static readonly Dictionary<Type, object> services = new();

        // Reset static state when domain reload is disabled (Enter Play Mode Options). Mirrors the
        // pattern used by MusicPlayer.ResetStatics.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => services.Clear();

        /// <summary>
        /// Registers <paramref name="service"/> under its concrete type, every base type up to
        /// (but excluding) <see cref="ServiceBehaviour"/>, and every non-framework interface it implements.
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

            foreach (var key in RegistrationKeys(service.GetType()))
            {
                if (services.TryGetValue(key, out var existing))
                {
                    if (!ReferenceEquals(existing, service))
                    {
                        Debug.LogWarning(
                            $"[DI] Service key '{key.Name}' is already registered to " +
                            $"'{existing.GetType().Name}'; keeping it and ignoring '{service.GetType().Name}'.",
                            service as UnityEngine.Object);
                    }
                    continue;
                }

                services[key] = service;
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
        public static bool TryGet(Type type, out object service) => services.TryGetValue(type, out service);

        /// <summary>
        /// Resolves a service, throwing if it is not registered. This is the manual escape hatch for
        /// call sites that can handle the failure; attribute injection never throws.
        /// </summary>
        public static T Get<T>() where T : class
        {
            if (services.TryGetValue(typeof(T), out var service))
                return (T)service;

            throw new InvalidOperationException(
                $"[DI] No service registered for '{typeof(T).Name}'. Services must be registered before use.");
        }

        /// <summary>True if a service is registered under <paramref name="type"/>. Used by the editor inspector.</summary>
        public static bool IsRegistered(Type type) => services.ContainsKey(type);

        static IEnumerable<Type> RegistrationKeys(Type concrete)
        {
            // Concrete type and every base up to (excluding) ServiceBehaviour / MonoBehaviour.
            for (var t = concrete;
                 t != null && t != typeof(ServiceBehaviour) && t != typeof(MonoBehaviour) && t != typeof(object);
                 t = t.BaseType)
            {
                yield return t;
            }

            // Interfaces, excluding framework ones (System.*, Unity*). GetInterfaces is AOT-safe.
            foreach (var i in concrete.GetInterfaces())
            {
                var ns = i.Namespace;
                if (ns != null && (ns.StartsWith("System") || ns.StartsWith("Unity")))
                    continue;
                yield return i;
            }
        }
    }
}
