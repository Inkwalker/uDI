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
        sealed class Clock : ClockBase, IClock, IDisposable
        {
            public void Dispose() { }
        }

        sealed class OtherClock : IClock { }

        readonly Clock clock = new();
        readonly OtherClock other = new();

        [TearDown]
        public void TearDown()
        {
            ServiceRegistry.Unregister(clock);
            ServiceRegistry.Unregister(other);
        }

        [Test]
        public void RegistersConcreteTypeBaseAndApplicationInterface()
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
