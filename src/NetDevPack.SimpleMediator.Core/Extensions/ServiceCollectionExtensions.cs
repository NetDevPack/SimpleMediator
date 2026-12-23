using Microsoft.Extensions.DependencyInjection;
using System;
using System.Linq;
using System.Reflection;

namespace NetDevPack.SimpleMediator
{

    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddSimpleMediator(
        this IServiceCollection services,
        params object[] args)
        {
            return AddSimpleMediator(services, ServiceLifetime.Singleton, ServiceLifetime.Transient, args);
        }

        /// <summary>
        /// Registers the mediator and all handlers using the given <paramref name="lifetime"/>.
        /// Use <see cref="ServiceLifetime.Scoped"/> when handlers depend on scoped services.
        /// </summary>
        public static IServiceCollection AddSimpleMediator(
        this IServiceCollection services,
        ServiceLifetime lifetime,
        params object[] args)
        {
            // The mediator resolves handlers from the provider it was created with, so it must
            // share their lifetime: a singleton mediator would resolve them from the root provider.
            return AddSimpleMediator(services, lifetime, lifetime, args);
        }

        private static IServiceCollection AddSimpleMediator(
        IServiceCollection services,
        ServiceLifetime mediatorLifetime,
        ServiceLifetime handlerLifetime,
        object[] args)
        {
            var assemblies = ResolveAssemblies(args);

            services.Add(new ServiceDescriptor(typeof(IMediator), typeof(Mediator), mediatorLifetime));

            RegisterHandlers(services, assemblies, typeof(INotificationHandler<>), handlerLifetime);
            RegisterHandlers(services, assemblies, typeof(IRequestHandler<,>), handlerLifetime);

            return services;
        }

        private static Assembly[] ResolveAssemblies(object[] args)
        {
            // Return ALL
            if (args == null || args.Length == 0)
            {
                return AppDomain.CurrentDomain
                    .GetAssemblies()
                    .Where(a => !a.IsDynamic && !string.IsNullOrWhiteSpace(a.FullName))
                    .ToArray();
            }

            // Return all informed (same behavior as above)
            if (args.All(a => a is Assembly))
                return args.Cast<Assembly>().ToArray();

            // Return filtered by namespace (most performatic)
            if (args.All(a => a is string))
            {
                var prefixes = args.Cast<string>().ToArray();
                return AppDomain.CurrentDomain
                    .GetAssemblies()
                    .Where(a =>
                        !a.IsDynamic &&
                        !string.IsNullOrWhiteSpace(a.FullName) &&
                        prefixes.Any(p => a.FullName!.StartsWith(p)))
                    .ToArray();
            }

            throw new ArgumentException("Invalid parameters for AddSimpleMediator(). Use: no arguments, Assembly[], or prefix strings.");
        }


        private static void RegisterHandlers(IServiceCollection services, Assembly[] assemblies, Type handlerInterface, ServiceLifetime lifetime)
        {
            var types = assemblies.SelectMany(a => a.GetTypes())
                .Where(t => t.IsClass && !t.IsAbstract)
                .ToList();

            foreach (var type in types)
            {
                var interfaces = type.GetInterfaces()
                    .Where(i =>
                        i.IsGenericType &&
                        i.GetGenericTypeDefinition() == handlerInterface);

                foreach (var iface in interfaces)
                {
                    services.Add(new ServiceDescriptor(iface, type, lifetime));
                }
            }
        }
    }
}