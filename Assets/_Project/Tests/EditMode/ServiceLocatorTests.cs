using System;
using NUnit.Framework;
using PatiPatlatma.Core.Services;

namespace PatiPatlatma.Tests.EditMode
{
    public class ServiceLocatorTests
    {
        private interface IFakeService { }
        private sealed class FakeService : IFakeService { }

        [SetUp] public void SetUp() => ServiceLocator.Reset();
        [TearDown] public void TearDown() => ServiceLocator.Reset();

        [Test]
        public void Register_ThenGet_ReturnsSameInstance()
        {
            var service = new FakeService();
            ServiceLocator.Register<IFakeService>(service);

            Assert.AreSame(service, ServiceLocator.Get<IFakeService>());
        }

        [Test]
        public void Get_Unregistered_Throws()
        {
            Assert.Throws<InvalidOperationException>(() => ServiceLocator.Get<IFakeService>());
        }

        [Test]
        public void Register_Twice_Throws()
        {
            ServiceLocator.Register<IFakeService>(new FakeService());
            Assert.Throws<InvalidOperationException>(() => ServiceLocator.Register<IFakeService>(new FakeService()));
        }

        [Test]
        public void Unregister_OnlyRemovesMatchingInstance()
        {
            var registered = new FakeService();
            ServiceLocator.Register<IFakeService>(registered);

            Assert.IsFalse(ServiceLocator.Unregister<IFakeService>(new FakeService()));
            Assert.IsTrue(ServiceLocator.IsRegistered<IFakeService>());

            Assert.IsTrue(ServiceLocator.Unregister<IFakeService>(registered));
            Assert.IsFalse(ServiceLocator.TryGet<IFakeService>(out _));
        }
    }
}
