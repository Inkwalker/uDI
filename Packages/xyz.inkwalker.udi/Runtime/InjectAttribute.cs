using System;
using UnityEngine;

namespace uDI
{
    /// <summary>
    /// Common options for fields on <see cref="InjectableBehaviour"/> subclasses.
    /// Apply one injection attribute per field.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field)]
    public abstract class InjectionAttribute : Attribute
    {
        internal InjectionAttribute() { }

        /// <summary>When true, a missing dependency is allowed without logging an error.</summary>
        public bool Optional { get; set; }

        internal abstract string Source { get; }
        internal abstract object Resolve(MonoBehaviour target, Type type);
        internal virtual Component[] ResolveAll(MonoBehaviour target, Type elementType) =>
            throw new NotSupportedException();

        // In the Editor, GetComponent returns a placeholder for a missing component that isn't a real null
        // when compared as an object. TryGetComponent returns a real null.
        private protected static Component GetComponentOrNull(MonoBehaviour target, Type type) =>
            target.TryGetComponent(type, out var component) ? component : null;
    }

    /// <summary>Resolves a field from the global <see cref="ServiceRegistry"/>.</summary>
    public sealed class InjectAttribute : InjectionAttribute
    {
        internal override string Source => "Global";
        internal override object Resolve(MonoBehaviour target, Type type) =>
            ServiceRegistry.TryGet(type, out var service) ? service : null;
    }

    /// <summary>Resolves components on the target's own GameObject.</summary>
    public sealed class InjectSelfAttribute : InjectionAttribute
    {
        internal override string Source => "Self";
        internal override object Resolve(MonoBehaviour target, Type type) => GetComponentOrNull(target, type);
        internal override Component[] ResolveAll(MonoBehaviour target, Type elementType) =>
            target.GetComponents(elementType);
    }

    /// <summary>Searches the target and its parents.</summary>
    public sealed class InjectParentAttribute : InjectionAttribute
    {
        /// <summary>Whether to search inactive ancestors. Defaults to false.</summary>
        public bool IncludeInactive { get; set; }

        internal override string Source => "Parent";
        internal override object Resolve(MonoBehaviour target, Type type) =>
            target.GetComponentInParent(type, IncludeInactive);
        internal override Component[] ResolveAll(MonoBehaviour target, Type elementType) =>
            target.GetComponentsInParent(elementType, IncludeInactive);
    }

    /// <summary>Searches the target and its children.</summary>
    public sealed class InjectChildAttribute : InjectionAttribute
    {
        /// <summary>Whether to search inactive descendants. Defaults to false.</summary>
        public bool IncludeInactive { get; set; }

        internal override string Source => "Child";
        // An inactive target has no active descendants, even if a child's activeSelf is true.
        internal override object Resolve(MonoBehaviour target, Type type) =>
            !IncludeInactive && !target.gameObject.activeInHierarchy
                ? GetComponentOrNull(target, type)
                : target.GetComponentInChildren(type, IncludeInactive);
        internal override Component[] ResolveAll(MonoBehaviour target, Type elementType) =>
            !IncludeInactive && !target.gameObject.activeInHierarchy
                ? target.GetComponents(elementType)
                : target.GetComponentsInChildren(elementType, IncludeInactive);
    }
}
