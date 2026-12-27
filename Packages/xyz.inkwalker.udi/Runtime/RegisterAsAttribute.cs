using System;

namespace uDI
{
    /// <summary>
    /// Registers a service under <see cref="Type"/> in addition to its concrete type.
    /// Apply it several times to register several types. Subclasses inherit it.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
    public sealed class RegisterAsAttribute : Attribute
    {
        /// <summary>An interface or base class of the service.</summary>
        public Type Type { get; }

        public RegisterAsAttribute(Type type) => Type = type;
    }
}
