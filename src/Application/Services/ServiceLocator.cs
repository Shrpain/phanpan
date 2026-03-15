using System;
using System.Collections.Concurrent;
using System.Linq;

namespace PanbotWin.Application.Services
{
    /// <summary>
    /// Simple service locator for dependency injection
    /// </summary>
    public class ServiceLocator : Application.Interfaces.IServiceLocator
    {
        private readonly ConcurrentDictionary<Type, Func<object>> _factories = new ConcurrentDictionary<Type, Func<object>>();
        private readonly ConcurrentDictionary<Type, object> _singletons = new ConcurrentDictionary<Type, object>();
        private readonly ConcurrentDictionary<Type, Type> _registrations = new ConcurrentDictionary<Type, Type>();

        public void Register<TInterface, TImplementation>()
            where TInterface : class
            where TImplementation : class, TInterface
        {
            _registrations[typeof(TInterface)] = typeof(TImplementation);
        }

        public void RegisterSingleton<TInterface, TImplementation>()
            where TInterface : class
            where TImplementation : class, TInterface
        {
            _factories[typeof(TInterface)] = () =>
            {
                var instance = CreateInstance(typeof(TImplementation));
                _singletons[typeof(TInterface)] = instance;
                return instance;
            };
        }

        // Allow registering a singleton via a factory to support types that require
        // runtime parameters or have constructors that shouldn't be auto-resolved.
        public void RegisterSingleton<TInterface>(Func<TInterface> factory)
            where TInterface : class
        {
            _factories[typeof(TInterface)] = () =>
            {
                var instance = factory();
                _singletons[typeof(TInterface)] = instance;
                return instance;
            };
        }

        public T GetService<T>() where T : class
        {
            return (T)GetService(typeof(T));
        }

        public object GetService(Type serviceType)
        {
            if (_singletons.TryGetValue(serviceType, out var singleton))
            {
                return singleton;
            }

            if (_factories.TryGetValue(serviceType, out var factory))
            {
                return factory();
            }

            if (_registrations.TryGetValue(serviceType, out var implementationType))
            {
                return CreateInstance(implementationType);
            }

            // If the requested type is a value type, return its default value
            // For string (no parameterless ctor) return null instead of attempting Activator.CreateInstance
            if (serviceType.IsValueType)
            {
                try
                {
                    return Activator.CreateInstance(serviceType);
                }
                catch (Exception ex)
                {
                    throw new InvalidOperationException($"Cannot create default instance for value type '{serviceType.FullName}'. Register the type or provide a factory/singleton.", ex);
                }
            }

            if (serviceType == typeof(string))
            {
                return null; // string has no parameterless ctor; treat as unresolved (null)
            }

            return CreateInstance(serviceType);
        }

        private object CreateInstance(Type type)
        {
            // Cannot create an instance of an interface or abstract class
            if (type.IsInterface || type.IsAbstract)
            {
                throw new InvalidOperationException($"Cannot create instance of interface or abstract type '{type.FullName}'. Register a concrete implementation or a factory before resolving this type.");
            }

            var constructors = type.GetConstructors();
            if (constructors.Length == 0)
            {
                try
                {
                    return Activator.CreateInstance(type);
                }
                catch (MissingMethodException)
                {
                    throw new InvalidOperationException($"No parameterless constructor defined for type '{type.FullName}'. Register the type or provide a factory/singleton registration.");
                }
            }

            var constructor = constructors
                .OrderByDescending(c => c.GetParameters().Length)
                .First();

            var parameters = constructor.GetParameters()
                .Select(p =>
                {
                    // Try resolve from container
                    var service = GetService(p.ParameterType);

                    if (service == null)
                    {
                        // If parameter has a default value, use it
                        if (p.HasDefaultValue)
                        {
                            service = p.DefaultValue;
                        }
                        // For value types, use default(T)
                        else if (p.ParameterType.IsValueType)
                        {
                            service = Activator.CreateInstance(p.ParameterType);
                        }
                        // For string parameters, allow null (many constructors accept null/default)
                        else if (p.ParameterType == typeof(string))
                        {
                            service = null;
                        }
                        else
                        {
                            throw new InvalidOperationException($"Cannot resolve dependency '{p.ParameterType.FullName}' for parameter '{p.Name}' of constructor on type '{type.FullName}'. Register the dependency before resolving this type.");
                        }
                    }

                    return service;
                })
                .ToArray();

            return constructor.Invoke(parameters);
        }
    }
}
