#if !UNITY_6000_5_OR_NEWER
using System;

namespace Unity.Scripting.LifecycleManagement
{
    /// <summary>
    /// Stand-in for the attribute that Unity 6000.5 added, so that the package compiles in older versions.
    /// It has no effect there.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class)]
    internal sealed class NoAutoStaticsCleanupAttribute : Attribute { }
}
#endif
