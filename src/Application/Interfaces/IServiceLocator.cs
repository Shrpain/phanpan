using System;

namespace PanbotWin.Application.Interfaces
{
    /// <summary>
    /// Dependency injection container interface
    /// </summary>
    public interface IServiceLocator
    {
        T GetService<T>() where T : class;
        object GetService(Type serviceType);
        void Register<TInterface, TImplementation>() where TInterface : class where TImplementation : class, TInterface;
        void RegisterSingleton<TInterface, TImplementation>() where TInterface : class where TImplementation : class, TInterface;
    }
}
