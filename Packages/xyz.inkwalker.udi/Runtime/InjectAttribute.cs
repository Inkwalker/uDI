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
    }

    /// <summary>Resolves a field from the global <see cref="ServiceRegistry"/>.</summary>
    public sealed class InjectAttribute : InjectionAttribute
    {
        internal override string Source => "Global";
        internal override object Resolve(MonoBehaviour target, Type type) =>
            ServiceRegistry.TryGet(type, out var service) ? service : null;
    }

    /// <summary>Resolves a component on the target's own GameObject.</summary>
    public sealed class InjectSelfAttribute : InjectionAttribute
    {
        internal override string Source => "Self";
        internal override object Resolve(MonoBehaviour target, Type type) => target.GetComponent(type);
    }

    /// <summary>Searches the target and its parents, including inactive GameObjects.</summary>
    public sealed class InjectParentAttribute : InjectionAttribute
    {
        internal override string Source => "Parent";
        internal override object Resolve(MonoBehaviour target, Type type) => target.GetComponentInParent(type, true);
    }

    /// <summary>Searches the target and its children, including inactive GameObjects.</summary>
    public sealed class InjectChildrenAttribute : InjectionAttribute
    {
        internal override string Source => "Children";
        internal override object Resolve(MonoBehaviour target, Type type) => target.GetComponentInChildren(type, true);
    }
}
