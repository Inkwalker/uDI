using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace uDI
{
    /// <summary>
    /// Resolves and assigns fields marked with an <see cref="InjectionAttribute"/>. Reflection metadata is discovered once
    /// per type and cached.
    /// </summary>
    // Statics are reset manually in ResetStatics, which also works in Unity versions without automatic cleanup.
    [NoAutoStaticsCleanup]
    public static class Injector
    {
        /// <summary>A single injectable field discovered on a type.</summary>
        public readonly struct InjectionPoint
        {
            readonly InjectionAttribute attribute;
            readonly Type elementType;

            public readonly FieldInfo Field;
            public string Source => attribute.Source;
            public bool Optional => attribute.Optional;
            public bool IsGlobal => attribute is InjectAttribute;
            public bool IsCollection => elementType != null;

            internal InjectionPoint(FieldInfo field, InjectionAttribute attribute)
            {
                Field = field;
                this.attribute = attribute;
                elementType = null;
                if (attribute is InjectAttribute)
                    return;

                var type = field.FieldType;
                if (type.IsArray && type.GetArrayRank() == 1)
                    elementType = type.GetElementType();
                else if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>))
                    elementType = type.GetGenericArguments()[0];
            }

            /// <summary>Looks up the dependency without assigning it to the field.</summary>
            public object Resolve(MonoBehaviour target)
            {
                if (!IsCollection)
                    return attribute.Resolve(target, Field.FieldType);

                var matches = attribute.ResolveAll(target, elementType);
                if (Field.FieldType.IsArray)
                {
                    var array = Array.CreateInstance(elementType, matches.Length);
                    Array.Copy(matches, array, matches.Length);
                    return array;
                }

                var list = (IList)Activator.CreateInstance(Field.FieldType);
                foreach (var match in matches)
                    list.Add(match);
                return list;
            }
        }

        static readonly Dictionary<Type, InjectionPoint[]> cache = new();

        static readonly InjectionPoint[] empty = Array.Empty<InjectionPoint>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => cache.Clear();

        /// <summary>
        /// Returns the injectable fields for <paramref name="type"/>, including inherited private fields,
        /// caching the result. Safe to call from editor code.
        /// </summary>
        public static InjectionPoint[] GetInjectionPoints(Type type)
        {
            if (type == null)
                return empty;

            if (cache.TryGetValue(type, out var cached))
                return cached;

            List<InjectionPoint> points = null;

            // Walk the hierarchy level by level. DeclaredOnly per level is what lets us see private fields
            // declared on base classes (a plain GetFields would skip inherited privates).
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public |
                                       BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

            for (var t = type; t != null && t != typeof(MonoBehaviour) && t != typeof(object); t = t.BaseType)
            {
                foreach (var field in t.GetFields(flags))
                {
                    var attributes = field.GetCustomAttributes(typeof(InjectionAttribute), false);
                    if (attributes.Length == 0)
                        continue;

                    if (attributes.Length > 1)
                    {
                        Debug.LogError(
                            $"[DI] Field '{t.FullName}.{field.Name}' has multiple injection attributes. Apply only one.");
                        continue;
                    }

                    (points ??= new List<InjectionPoint>()).Add(
                        new InjectionPoint(field, (InjectionAttribute)attributes[0]));
                }
            }

            var result = points == null ? empty : points.ToArray();
            cache[type] = result;
            return result;
        }

        /// <summary>
        /// Resolves and assigns every injectable field on <paramref name="target"/>. Only touches the fields:
        /// it does not call OnInjected or mark an <see cref="InjectableBehaviour"/> as injected.
        /// </summary>
        public static void Inject(MonoBehaviour target)
        {
            if (target == null)
                return;

            InjectFields(target);
        }

        /// <summary>
        /// Injects a single <see cref="InjectableBehaviour"/> and calls its OnInjected. Always runs, so it can
        /// be used to reinject a script; check <see cref="InjectableBehaviour.IsInjected"/> first to inject only
        /// once. Do not call it from OnInjected on the same script, as that would recurse.
        /// </summary>
        public static void Inject(InjectableBehaviour target)
        {
            if (target == null)
                return;

            InjectFields(target);
            target.NotifyInjected();
        }

        /// <summary>
        /// Manually injects every <see cref="InjectableBehaviour"/> under <paramref name="go"/> (including
        /// inactive ones). Only needed when injected fields must be read before the object is activated;
        /// active objects inject themselves in Awake. Respects the idempotence flag, so a later Awake is a
        /// no-op.
        /// </summary>
        public static void Inject(GameObject go)
        {
            if (go == null)
                return;

            var behaviours = go.GetComponentsInChildren<InjectableBehaviour>(true);
            for (int i = 0; i < behaviours.Length; i++)
            {
                if (!behaviours[i].IsInjected)
                    Inject(behaviours[i]);
            }
        }

        static void InjectFields(MonoBehaviour target)
        {
            var points = GetInjectionPoints(target.GetType());
            for (int i = 0; i < points.Length; i++)
                Resolve(target, points[i]);
        }

        static void Resolve(MonoBehaviour target, in InjectionPoint point)
        {
            var value = point.Resolve(target);

            if (!point.Optional && (value == null || (point.IsCollection && ((ICollection)value).Count == 0)))
                LogMissing(target, point);

            if (value != null)
                point.Field.SetValue(target, value);
        }

        static void LogMissing(MonoBehaviour target, in InjectionPoint point)
        {
            var scene = target.gameObject.scene;
            var sceneName = scene.IsValid() ? scene.name : "prefab";
            Debug.LogError(
                $"[DI] Missing required dependency '{point.Field.Name}' " +
                $"({point.Field.FieldType.Name}, {point.Source}) on '{target.GetType().Name}' — " +
                $"GameObject '{target.gameObject.name}' in scene '{sceneName}'.",
                target);
        }
    }
}
