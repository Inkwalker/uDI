using System;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace uDI.Demo.Tests
{
    public class ServiceRegistryTests
    {
        interface IClock { }
        abstract class ClockBase { }

        [RegisterAs(typeof(IClock))]
        [RegisterAs(typeof(ClockBase))]
        class Clock : ClockBase, IClock, IDisposable
        {
            public void Dispose() { }
        }

        [RegisterAs(typeof(IClock))]
        sealed class OtherClock : IClock { }

        sealed class PlainClock : ClockBase, IClock { }
        sealed class DerivedClock : Clock { }

        [RegisterAs(typeof(IClock))]
        [RegisterAs(null)]
        sealed class InvalidClock { }

        readonly Clock clock = new();
        readonly OtherClock other = new();
        readonly PlainClock plain = new();
        readonly DerivedClock derived = new();
        readonly InvalidClock invalid = new();

        [TearDown]
        public void TearDown()
        {
            ServiceRegistry.Unregister(clock);
            ServiceRegistry.Unregister(other);
            ServiceRegistry.Unregister(plain);
            ServiceRegistry.Unregister(derived);
            ServiceRegistry.Unregister(invalid);
        }

        [Test]
        public void RegistersOnlyConcreteTypeByDefault()
        {
            ServiceRegistry.Register(plain);

            Assert.That(ServiceRegistry.Get<PlainClock>(), Is.SameAs(plain));
            Assert.That(ServiceRegistry.IsRegistered(typeof(ClockBase)), Is.False);
            Assert.That(ServiceRegistry.IsRegistered(typeof(IClock)), Is.False);
        }

        [Test]
        public void SubclassInheritsRegisterAs()
        {
            ServiceRegistry.Register(derived);

            Assert.That(ServiceRegistry.Get<DerivedClock>(), Is.SameAs(derived));
            Assert.That(ServiceRegistry.Get<IClock>(), Is.SameAs(derived));
            Assert.That(ServiceRegistry.IsRegistered(typeof(Clock)), Is.False);
        }

        [Test]
        public void InvalidRegisterAsReportsErrorAndKeepsConcreteType()
        {
            LogAssert.Expect(LogType.Error,
                "[DI] 'InvalidClock' cannot be registered as 'IClock' because it does not implement or inherit from it.");
            LogAssert.Expect(LogType.Error,
                "[DI] 'InvalidClock' cannot be registered as 'null' because it does not implement or inherit from it.");
            ServiceRegistry.Register(invalid);

            Assert.That(ServiceRegistry.Get<InvalidClock>(), Is.SameAs(invalid));
            Assert.That(ServiceRegistry.IsRegistered(typeof(IClock)), Is.False);
        }

        [Test]
        public void RegistersConcreteTypeAndEveryRegisterAsType()
        {
            ServiceRegistry.Register(clock);

            Assert.That(ServiceRegistry.Get<Clock>(), Is.SameAs(clock));
            Assert.That(ServiceRegistry.Get<ClockBase>(), Is.SameAs(clock));
            Assert.That(ServiceRegistry.Get<IClock>(), Is.SameAs(clock));
            Assert.That(ServiceRegistry.IsRegistered(typeof(IDisposable)), Is.False);
            Assert.That(ServiceRegistry.IsRegistered(typeof(object)), Is.False);
        }

        [Test]
        public void ConflictingInterfaceKeepsOriginalAndRegistersDistinctConcreteType()
        {
            ServiceRegistry.Register(clock);
            LogAssert.Expect(LogType.Warning,
                "[DI] Service key 'IClock' is already registered to 'Clock'; keeping it and ignoring 'OtherClock'.");
            ServiceRegistry.Register(other);

            Assert.That(ServiceRegistry.Get<IClock>(), Is.SameAs(clock));
            Assert.That(ServiceRegistry.Get<OtherClock>(), Is.SameAs(other));
            ServiceRegistry.Unregister(other);
            Assert.That(ServiceRegistry.Get<IClock>(), Is.SameAs(clock));
        }

        [Test]
        public void OneUnregisterRemovesEveryKeyAfterRepeatedRegistration()
        {
            ServiceRegistry.Register(clock);
            ServiceRegistry.Register(clock);
            ServiceRegistry.Unregister(clock);

            Assert.That(ServiceRegistry.IsRegistered(typeof(Clock)), Is.False);
            Assert.That(ServiceRegistry.IsRegistered(typeof(ClockBase)), Is.False);
            Assert.That(ServiceRegistry.TryGet(typeof(IClock), out var value), Is.False);
            Assert.That(value, Is.Null);
            Assert.Throws<InvalidOperationException>(() => ServiceRegistry.Get<IClock>());
        }

        [Test]
        public void NullRegistrationReportsAnError()
        {
            LogAssert.Expect(LogType.Error, "[DI] Attempted to register a null service.");
            ServiceRegistry.Register(null);
        }
    }
}
